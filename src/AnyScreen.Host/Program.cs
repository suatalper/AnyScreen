using AnyScreen.Host.Capture;
using AnyScreen.Host.Encoding;
using AnyScreen.Host.Streaming;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Windows.Forms;

Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

var options = HostOptions.Parse(args);
var displays = Screen.AllScreens;
if (options.ListDisplays)
{
    for (var i = 0; i < displays.Length; i++)
        Console.WriteLine($"{i + 1}: {displays[i].DeviceName} ({displays[i].Bounds.Width} x {displays[i].Bounds.Height}){(displays[i].Primary ? " [primary]" : "")}");
    return;
}

var screen = options.DisplayDevice is not null
    ? displays.FirstOrDefault(item => string.Equals(item.DeviceName, options.DisplayDevice, StringComparison.OrdinalIgnoreCase))
    : options.Display == 0
        ? Screen.PrimaryScreen
        : options.Display <= displays.Length ? displays[options.Display - 1] : null;
if (screen is null)
    throw new ArgumentException("Display not found. Run with --list-displays to see the available numbers.");

IFrameSource source = new DesktopFrameSource(screen.Bounds);
IFrameEncoder encoder = new JpegFrameEncoder(options.Width);
if (options.CaptureCheck)
{
    byte[] sample;
    using (var frame = source.CaptureFrame())
        sample = encoder.Encode(frame);
    if (sample.Length < 4 || sample[0] != 0xFF || sample[1] != 0xD8 ||
        sample[^2] != 0xFF || sample[^1] != 0xD9)
        throw new InvalidOperationException("Ekran yakalama geçerli bir JPEG üretmedi.");
    Console.WriteLine($"Ekran yakalama başarılı: {screen.Bounds.Width} × {screen.Bounds.Height}, JPEG {sample.Length} bayt.");
    return;
}
var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders(); // Avoid recording access URLs containing the session token.
builder.WebHost.UseUrls($"http://0.0.0.0:{options.Port}");
var app = builder.Build();
var viewerSlot = new SemaphoreSlim(1, 1);
var stream = new MjpegStreamService(source, encoder, options.Fps, viewerSlot);
H264StreamService? h264 = null;
if (options.Ffmpeg is not null)
{
    var videoWidth = Math.Min(screen.Bounds.Width, options.Width) & ~1;
    var videoHeight = Math.Max(2, (int)Math.Round(screen.Bounds.Height * (double)videoWidth / screen.Bounds.Width) & ~1);
    h264 = new H264StreamService(source, options.Ffmpeg, videoWidth, videoHeight, options.Fps, viewerSlot);
}

app.MapGet("/", (HttpContext context) =>
{
    if (!IsAuthorized(context)) return Results.NotFound();
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.Content(ViewerPage.Html, "text/html; charset=utf-8");
});

app.MapGet("/stream", async (HttpContext context) =>
{
    if (!IsAuthorized(context))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await stream.StreamAsync(context);
});

app.MapGet("/status", (HttpContext context) =>
{
    if (!IsAuthorized(context)) return Results.NotFound();
    context.Response.Headers.CacheControl = "no-store";
    return Results.Json(stream.Health);
});

app.MapGet("/h264", async (HttpContext context) =>
{
    if (!IsAuthorized(context) || h264 is null)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await h264.StreamAsync(context);
});

Console.WriteLine("AnyScreen • ilk yansıtma denemesi");
Console.WriteLine($"Paylaşılan ekran: {screen.DeviceName} ({screen.Bounds.Width} × {screen.Bounds.Height})");
Console.WriteLine($"Akış: {options.Fps} fps, en fazla {options.Width} px genişlik, port {options.Port}");
if (h264 is not null) Console.WriteLine("H.264 deneme uç noktası etkin: Android uygulamasında aynı adresi kullan.");
Console.WriteLine("Telefon/tablet ile aynı yerel ağa bağlanıp adreslerden birini aç:");
foreach (var address in LocalIPv4Addresses())
    Console.WriteLine($"  http://{address}:{options.Port}/?token={token}");
Console.WriteLine("Durdurmak için Ctrl+C. Bu adresi yalnızca güvendiğin kişilerle paylaş.");
await app.RunAsync();

bool IsAuthorized(HttpContext context)
{
    var supplied = context.Request.Query["token"].ToString();
    return supplied.Length == token.Length &&
           CryptographicOperations.FixedTimeEquals(
               System.Text.Encoding.ASCII.GetBytes(supplied),
               System.Text.Encoding.ASCII.GetBytes(token));
}

static IEnumerable<IPAddress> LocalIPv4Addresses() =>
    NetworkInterface.GetAllNetworkInterfaces()
        .Where(nic => nic.OperationalStatus == OperationalStatus.Up &&
                      nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
        .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork &&
                          !IPAddress.IsLoopback(address.Address) &&
                          !address.Address.ToString().StartsWith("169.254.", StringComparison.Ordinal))
        .Select(address => address.Address)
        .Distinct();


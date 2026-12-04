using AnyScreen.Host.Capture;
using AnyScreen.Host.Encoding;
using AnyScreen.Host.Streaming;
using Microsoft.AspNetCore.Http;
using System.Drawing;
using System.Text;

await CheckH264Framing();
CheckOptions();
await CheckMjpegDisconnect();
await CheckMjpegCaptureFailure();
await CheckMjpegTransportFailure();
Console.WriteLine("All local protocol and recovery checks passed.");

static async Task CheckH264Framing()
{
    // AUD markers cross two-byte reads, and the first unit starts after junk bytes.
    byte[] first = [0, 0, 0, 1, 9, 0x10, 0, 0, 0, 1, 7, 0x42, 0x55];
    byte[] second = [0, 0, 1, 9, 0x10, 0, 0, 1, 5, 0x88];
    var input = new byte[] { 0x11, 0x22 }.Concat(first).Concat(second).ToArray();
    await using var stream = new ChunkedStream(input);
    var units = new List<byte[]>();
    await foreach (var unit in H264AccessUnitReader.ReadAsync(stream, CancellationToken.None))
        units.Add(unit);

    Require(units.Count == 2 && units[0].SequenceEqual(first) && units[1].SequenceEqual(second),
        "H.264 access unit boundary was lost across short reads.");
    Console.WriteLine("H.264 framing: OK");
}

static void CheckOptions()
{
    var device = HostOptions.Parse(["--display-device", @"\\.\DISPLAY7", "--fps", "15"]);
    Require(device.DisplayDevice == @"\\.\DISPLAY7" && device.Fps == 15, "Display device option was not parsed.");
    ExpectArgumentError(["--display", "2", "--display-device", @"\\.\DISPLAY7"]);
    ExpectArgumentError(["--fps", "0"]);
    Console.WriteLine("Host options: OK");
}

static async Task CheckMjpegDisconnect()
{
    var slot = new SemaphoreSlim(1, 1);
    var service = new MjpegStreamService(new FakeSource(), new FakeEncoder(), 30, slot);
    for (var attempt = 0; attempt < 2; attempt++)
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        using var body = new MemoryStream();
        var context = new DefaultHttpContext();
        context.RequestAborted = cancel.Token;
        context.Response.Body = body;
        var streaming = service.StreamAsync(context);

        while (service.Health.LastFrameUnixMs == 0 || body.Length < 4)
        {
            Require(!streaming.IsCompleted && !cancel.IsCancellationRequested, "Stream ended before the first frame.");
            await Task.Delay(10);
        }
        cancel.Cancel();
        await streaming;
        var output = body.ToArray();
        var header = Encoding.ASCII.GetString(output);
        Require(header.Contains("--frame\r\nContent-Type: image/jpeg\r\nContent-Length: 4\r\n\r\n"),
            "MJPEG frame header is invalid.");
        Require(output.AsSpan().IndexOf(new byte[] { 0xff, 0xd8, 0xff, 0xd9 }) >= 0, "JPEG bytes were not sent.");
        Require(slot.CurrentCount == 1 && !service.Health.Active, "Viewer slot was not released after disconnect.");
    }
    Console.WriteLine("MJPEG disconnect and reconnect: OK");
}

static async Task CheckMjpegCaptureFailure()
{
    var slot = new SemaphoreSlim(1, 1);
    var service = new MjpegStreamService(new FailingSource(), new FakeEncoder(), 10, slot);
    for (var attempt = 0; attempt < 2; attempt++)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        await service.StreamAsync(context);
        Require(context.Response.StatusCode == 503 && slot.CurrentCount == 1 && !service.Health.Active,
            "Capture failure did not return 503 and release the viewer slot.");
    }
    Console.WriteLine("Capture failure and next attempt: OK");
}

static async Task CheckMjpegTransportFailure()
{
    var slot = new SemaphoreSlim(1, 1);
    var service = new MjpegStreamService(new FakeSource(), new FakeEncoder(), 10, slot);
    var context = new DefaultHttpContext();
    context.Response.Body = new FailingStream();
    await service.StreamAsync(context);
    Require(slot.CurrentCount == 1 && !service.Health.Active, "Transport failure retained the viewer slot.");
    Console.WriteLine("Transport failure cleanup: OK");
}

static void ExpectArgumentError(string[] args)
{
    try { HostOptions.Parse(args); }
    catch (ArgumentException) { return; }
    throw new Exception("Expected a command-line argument error.");
}

static void Require(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

internal sealed class ChunkedStream(byte[] bytes) : MemoryStream(bytes)
{
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        base.ReadAsync(buffer[..Math.Min(buffer.Length, 2)], cancellationToken);
}

internal sealed class FakeSource : IFrameSource
{
    public Bitmap CaptureFrame() => new(2, 2);
}

internal sealed class FailingSource : IFrameSource
{
    public Bitmap CaptureFrame() => throw new InvalidOperationException("Synthetic capture failure");
}

internal sealed class FakeEncoder : IFrameEncoder
{
    public byte[] Encode(Bitmap frame) => [0xff, 0xd8, 0xff, 0xd9];
}

internal sealed class FailingStream : MemoryStream
{
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
        ValueTask.FromException(new IOException("Synthetic client disconnect"));
}

using AnyScreen.Host.Capture;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Http;

namespace AnyScreen.Host.Streaming;

// Optional experimental path. FFmpeg is a separate executable supplied by the user.
internal sealed class H264StreamService(IFrameSource source, string ffmpegPath, int width, int height, int fps, SemaphoreSlim viewerSlot)
{
    private readonly int _width = Math.Max(2, width & ~1);
    private readonly int _height = Math.Max(2, height & ~1);

    public async Task StreamAsync(HttpContext context)
    {
        bool acquired;
        try { acquired = await viewerSlot.WaitAsync(TimeSpan.FromSeconds(3), context.RequestAborted); }
        catch (OperationCanceledException) { return; }
        if (!acquired)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        Process? process = null;
        Task? producer = null;
        Task<string>? errors = null;
        try
        {
            process = StartEncoder();
            errors = process.StandardError.ReadToEndAsync();
            producer = WriteFramesAsync(process.StandardInput.BaseStream, stop.Token);
            var sent = false;
            await foreach (var unit in H264AccessUnitReader.ReadAsync(process.StandardOutput.BaseStream, stop.Token))
            {
                if (!sent)
                {
                    context.Response.ContentType = "application/octet-stream";
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                    var header = new byte[9]; // ASV1, width, height, fps.
                    "ASV1"u8.CopyTo(header);
                    BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(4), checked((ushort)_width));
                    BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(6), checked((ushort)_height));
                    header[8] = checked((byte)fps);
                    await context.Response.Body.WriteAsync(header, stop.Token);
                    sent = true;
                }

                var size = new byte[4];
                BinaryPrimitives.WriteUInt32BigEndian(size, checked((uint)unit.Length));
                await context.Response.Body.WriteAsync(size, stop.Token);
                await context.Response.Body.WriteAsync(unit, stop.Token);
                await context.Response.Body.FlushAsync(stop.Token);
            }
            if (!sent && !context.RequestAborted.IsCancellationRequested)
            {
                var detail = errors is null ? "" : (await errors).Trim();
                Console.Error.WriteLine($"FFmpeg kare üretmedi. {detail}");
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (IOException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"H.264 akışı başlatılamadı veya kesildi: {ex.Message}");
            if (context.Response.HasStarted) context.Abort();
            else context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        }
        finally
        {
            stop.Cancel();
            if (process is not null)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                try { if (producer is not null) await producer; }
                catch (Exception ex) { Console.Error.WriteLine($"H.264 kare kaynağı durdu: {ex.Message}"); }
                if (errors is not null) await errors;
                process.Dispose();
            }
            viewerSlot.Release();
        }
    }

    private Process StartEncoder()
    {
        var start = new ProcessStartInfo(ffmpegPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in new[]
        {
            "-hide_banner", "-loglevel", "error", "-f", "rawvideo", "-pixel_format", "bgr24",
            "-video_size", $"{_width}x{_height}", "-framerate", fps.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "-i", "pipe:0", "-an", "-c:v", "libx264", "-preset", "ultrafast", "-tune", "zerolatency",
            "-pix_fmt", "yuv420p", "-x264-params", $"aud=1:repeat-headers=1:keyint={fps * 2}:bframes=0",
            "-f", "h264", "pipe:1"
        }) start.ArgumentList.Add(argument);
        return Process.Start(start) ?? throw new InvalidOperationException("FFmpeg process did not start.");
    }

    private async Task WriteFramesAsync(Stream input, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using var frame = source.CaptureFrame();
                using var scaled = new Bitmap(_width, _height, PixelFormat.Format24bppRgb);
                using (var graphics = Graphics.FromImage(scaled))
                    graphics.DrawImage(frame, 0, 0, _width, _height);

                var data = scaled.LockBits(new Rectangle(0, 0, _width, _height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] bytes;
                try
                {
                    var rowBytes = _width * 3;
                    bytes = new byte[rowBytes * _height];
                    for (var y = 0; y < _height; y++)
                        Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), bytes, y * rowBytes, rowBytes);
                }
                finally { scaled.UnlockBits(data); }

                await input.WriteAsync(bytes, cancellationToken);
                await input.FlushAsync(cancellationToken);
                await Task.Delay(TimeSpan.FromSeconds(1.0 / fps), cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        finally { try { input.Close(); } catch (IOException) { } }
    }
}

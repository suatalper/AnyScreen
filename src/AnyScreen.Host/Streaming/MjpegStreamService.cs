using AnyScreen.Host.Capture;
using AnyScreen.Host.Encoding;
using Microsoft.AspNetCore.Http;

namespace AnyScreen.Host.Streaming;

internal sealed class MjpegStreamService(IFrameSource source, IFrameEncoder encoder, int fps, SemaphoreSlim viewerSlot)
{
    private int _active;
    private long _lastFrameUnixMs;

    public StreamHealth Health => new(
        Interlocked.CompareExchange(ref _active, 0, 0) != 0,
        Interlocked.Read(ref _lastFrameUnixMs));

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

        try
        {
            Interlocked.Exchange(ref _active, 1);
            context.Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
            context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";

            while (!context.RequestAborted.IsCancellationRequested)
            {
                byte[] encoded;
                try
                {
                    using var frame = source.CaptureFrame();
                    encoded = encoder.Encode(frame);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Console.Error.WriteLine($"Ekran karesi hazırlanamadı: {ex.Message}");
                    if (context.Response.HasStarted) context.Abort();
                    else context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    break;
                }

                await context.Response.WriteAsync($"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {encoded.Length}\r\n\r\n", context.RequestAborted);
                await context.Response.Body.WriteAsync(encoded, context.RequestAborted);
                await context.Response.WriteAsync("\r\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
                Interlocked.Exchange(ref _lastFrameUnixMs, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                await Task.Delay(TimeSpan.FromSeconds(1.0 / fps), context.RequestAborted);
            }
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (IOException) { } // The viewer may disconnect in the middle of a frame.
        finally
        {
            Interlocked.Exchange(ref _active, 0);
            viewerSlot.Release();
        }
    }
}

internal sealed record StreamHealth(bool Active, long LastFrameUnixMs);

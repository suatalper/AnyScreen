using System.Drawing;
using System.Drawing.Imaging;

namespace AnyScreen.Host.Capture;

internal sealed class DesktopFrameSource(Rectangle bounds) : IFrameSource
{
    public Bitmap CaptureFrame()
    {
        var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
        try
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }
}

using System.Drawing;

namespace AnyScreen.Host.Capture;

// An indirect display can later supply frames through the same interface.
internal interface IFrameSource
{
    Bitmap CaptureFrame();
}

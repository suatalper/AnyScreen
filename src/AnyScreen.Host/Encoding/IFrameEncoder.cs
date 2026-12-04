using System.Drawing;

namespace AnyScreen.Host.Encoding;

internal interface IFrameEncoder
{
    byte[] Encode(Bitmap frame);
}

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AnyScreen.Host.Encoding;

internal sealed class JpegFrameEncoder(int maxWidth, long quality = 65) : IFrameEncoder
{
    private static readonly ImageCodecInfo JpegCodec = ImageCodecInfo.GetImageEncoders()
        .First(codec => codec.MimeType == "image/jpeg");

    public byte[] Encode(Bitmap frame)
    {
        var width = Math.Min(frame.Width, maxWidth);
        var height = Math.Max(1, (int)Math.Round(frame.Height * (double)width / frame.Width));
        using var scaled = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(scaled))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
            graphics.DrawImage(frame, 0, 0, width, height);
        }

        using var output = new MemoryStream();
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
        scaled.Save(output, JpegCodec, parameters);
        return output.ToArray();
    }
}

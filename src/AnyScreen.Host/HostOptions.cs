internal sealed record HostOptions(int Display, int Port, int Fps, int Width, string? Ffmpeg, bool ListDisplays, bool CaptureCheck)
{
    public static HostOptions Parse(string[] args)
    {
        var display = 0; // 0 means the primary display.
        var port = 49370;
        var fps = 10;
        var width = 1280;
        string? ffmpeg = null;
        var listDisplays = false;
        var captureCheck = false;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (argument == "--list-displays") { listDisplays = true; continue; }
            if (argument == "--capture-check") { captureCheck = true; continue; }
            if (argument == "--ffmpeg")
            {
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                    throw new ArgumentException("--ffmpeg requires a path to ffmpeg.exe.");
                ffmpeg = args[++i];
                continue;
            }

            if (argument is not ("--display" or "--port" or "--fps" or "--width") ||
                i + 1 >= args.Length || !int.TryParse(args[++i], out var value))
                throw new ArgumentException($"Invalid argument: {argument}. Use --list-displays, --display N, --port N, --fps N, --width N, or --capture-check.");

            switch (argument)
            {
                case "--display" when value >= 1: display = value; break;
                case "--port" when value is >= 1024 and <= 65535: port = value; break;
                case "--fps" when value is >= 1 and <= 30: fps = value; break;
                case "--width" when value is >= 320 and <= 3840: width = value; break;
                default: throw new ArgumentOutOfRangeException(argument, value, "Display must be positive; port 1024–65535; fps 1–30; width 320–3840.");
            }
        }

        return new HostOptions(display, port, fps, width, ffmpeg, listDisplays, captureCheck);
    }
}

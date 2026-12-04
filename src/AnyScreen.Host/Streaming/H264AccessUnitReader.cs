using System.Runtime.CompilerServices;

namespace AnyScreen.Host.Streaming;

// The encoder is configured to put an AUD NAL before every access unit.
internal static class H264AccessUnitReader
{
    public static async IAsyncEnumerable<byte[]> ReadAsync(Stream input, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var pending = new List<byte>();
        var buffer = new byte[16 * 1024];
        var synchronized = false;

        while (true)
        {
            var count = await input.ReadAsync(buffer, cancellationToken);
            if (count == 0) break;
            pending.AddRange(buffer.AsSpan(0, count).ToArray());

            var first = FindAud(pending, 0);
            if (!synchronized)
            {
                if (first < 0)
                {
                    if (pending.Count > 16) pending.RemoveRange(0, pending.Count - 16);
                    continue;
                }
                if (first > 0) pending.RemoveRange(0, first);
                synchronized = true;
            }

            while (true)
            {
                var next = FindAud(pending, 5);
                if (next < 0) break;
                var unit = pending.GetRange(0, next).ToArray();
                pending.RemoveRange(0, next);
                yield return unit;
            }

            if (pending.Count > 8 * 1024 * 1024)
                throw new InvalidDataException("H.264 access unit exceeded 8 MiB.");
        }

        if (synchronized && pending.Count > 0) yield return pending.ToArray();
    }

    private static int FindAud(List<byte> bytes, int start)
    {
        for (var i = start; i + 4 < bytes.Count; i++)
        {
            if (bytes[i] != 0 || bytes[i + 1] != 0) continue;
            if (bytes[i + 2] == 0 && bytes[i + 3] == 1 && (bytes[i + 4] & 0x1F) == 9) return i;
            if (bytes[i + 2] == 1 && (bytes[i + 3] & 0x1F) == 9 &&
                (i == 0 || bytes[i - 1] != 0)) return i;
        }
        return -1;
    }
}

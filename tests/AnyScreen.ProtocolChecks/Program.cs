using AnyScreen.Host.Streaming;

// AUD start codes cross every two-byte read boundary, with junk before the first unit.
byte[] first = [0, 0, 0, 1, 9, 0x10, 0, 0, 0, 1, 7, 0x42, 0x55];
byte[] second = [0, 0, 1, 9, 0x10, 0, 0, 1, 5, 0x88];
var input = new byte[] { 0x11, 0x22 }.Concat(first).Concat(second).ToArray();
await using var stream = new ChunkedStream(input);
var units = new List<byte[]>();
await foreach (var unit in H264AccessUnitReader.ReadAsync(stream, CancellationToken.None))
    units.Add(unit);

if (units.Count != 2 || !units[0].SequenceEqual(first) || !units[1].SequenceEqual(second))
{
    Console.Error.WriteLine(string.Join(" | ", units.Select(Convert.ToHexString)));
    throw new Exception("H.264 access unit boundaries were not preserved across short reads.");
}
Console.WriteLine("H.264 framing check passed (two access units, split start codes).");

internal sealed class ChunkedStream(byte[] bytes) : MemoryStream(bytes)
{
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        base.ReadAsync(buffer[..Math.Min(buffer.Length, 2)], cancellationToken);
}

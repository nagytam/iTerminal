using System.Buffers.Binary;
using System.Text;

namespace iTerminal.Application.Formats.MacOs;

/// <summary>
/// Reads a macOS icon file (<c>.icns</c>): a list of pictures, each under a four-character type that gives its nominal
/// size. The lines list every picture with its type, its size and its encoding. A PNG picture's real size is read from its
/// header, and the picture itself is not decoded; a JPEG 2000 or run-length picture is named by its type only. Every chunk
/// length is checked against the file, so a damaged file gives <see cref="FormatException"/>.
/// </summary>
public static class IcnsSummary
{
    private const uint Magic = 0x69636E73; // 'icns'
    private const int HeaderSize = 8;
    private const int ChunkHeaderSize = 8;
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg2000Signature = [0x00, 0x00, 0x00, 0x0C, 0x6A, 0x50, 0x20, 0x20];

    /// <summary>The nominal size of each picture type, in pixels on a side. A type not in the table is listed without one.</summary>
    private static readonly Dictionary<string, int> NominalSizes = new(StringComparer.Ordinal)
    {
        ["ICON"] = 32, ["ICN#"] = 32, ["icm#"] = 16, ["icm4"] = 16, ["icm8"] = 16,
        ["ics#"] = 16, ["ics4"] = 16, ["ics8"] = 16, ["is32"] = 16, ["s8mk"] = 16,
        ["icl4"] = 32, ["icl8"] = 32, ["il32"] = 32, ["l8mk"] = 32, ["ih32"] = 48, ["h8mk"] = 48,
        ["it32"] = 128, ["t8mk"] = 128, ["icp4"] = 16, ["icp5"] = 32, ["icp6"] = 64,
        ["ic04"] = 16, ["ic05"] = 32, ["ic07"] = 128, ["ic08"] = 256, ["ic09"] = 512, ["ic10"] = 1024,
        ["ic11"] = 32, ["ic12"] = 64, ["ic13"] = 256, ["ic14"] = 512,
    };

    /// <summary>True when the bytes start with the <c>icns</c> header.</summary>
    public static bool IsIcns(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= HeaderSize && BinaryPrimitives.ReadUInt32BigEndian(bytes) == Magic;

    /// <summary>The lines for an icon file. Throws <see cref="FormatException"/> when the bytes are not an icon file.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        if (!IsIcns(bytes))
        {
            throw new FormatException("the file does not start with the icns header");
        }

        long declared = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(4));
        int end = (int)Math.Min(declared, bytes.Length);
        if (declared < HeaderSize)
        {
            throw new FormatException("the icon file's length is smaller than its header");
        }

        var chunks = new List<Chunk>();
        int position = HeaderSize;
        while (position + ChunkHeaderSize <= end)
        {
            string type = Encoding.ASCII.GetString(bytes, position, 4);
            long length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position + 4));
            if (length < ChunkHeaderSize || position + length > end)
            {
                throw new FormatException("a picture runs past the end of the icon file");
            }

            chunks.Add(new Chunk(type, position + ChunkHeaderSize, (int)(length - ChunkHeaderSize)));
            position += (int)length;
        }

        if (chunks.Count == 0)
        {
            throw new FormatException("the icon file holds no pictures");
        }

        var lines = new List<string>
        {
            "Apple icon file (icns)",
            $"Size: {declared:N0} bytes",
            $"Pictures: {chunks.Count}",
            string.Empty,
        };

        foreach (Chunk chunk in chunks)
        {
            lines.Add(Describe(bytes, chunk));
        }

        return lines;
    }

    private static string Describe(byte[] bytes, Chunk chunk)
    {
        ReadOnlySpan<byte> data = bytes.AsSpan(chunk.Offset, chunk.Length);
        string size = NominalSizes.TryGetValue(chunk.Type, out int nominal) ? $"{nominal} × {nominal}" : "size not given";
        if (chunk.Type == "info")
        {
            return $"{chunk.Type,-5} property list (metadata), {chunk.Length:N0} bytes";
        }

        if (data.Length >= PngSignature.Length && data[..PngSignature.Length].SequenceEqual(PngSignature) && data.Length >= 24)
        {
            int width = BinaryPrimitives.ReadInt32BigEndian(data[16..]);
            int height = BinaryPrimitives.ReadInt32BigEndian(data[20..]);
            return $"{chunk.Type,-5} {width} × {height}  PNG           {chunk.Length:N0} bytes";
        }

        if (data.Length >= Jpeg2000Signature.Length && data[..Jpeg2000Signature.Length].SequenceEqual(Jpeg2000Signature))
        {
            return $"{chunk.Type,-5} {size,-10}  JPEG 2000     {chunk.Length:N0} bytes";
        }

        return $"{chunk.Type,-5} {size,-10}  raw or RLE    {chunk.Length:N0} bytes";
    }

    private readonly record struct Chunk(string Type, int Offset, int Length);
}

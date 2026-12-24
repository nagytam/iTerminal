using System.Buffers.Binary;
using System.Text;

namespace iTerminal.Application.Formats.Fonts;

/// <summary>
/// Reads a TrueType or OpenType collection (<c>.ttc</c>, the <c>ttcf</c> header): the number of fonts it holds and each
/// font's names and metrics, read by <see cref="FontFileReader"/> from the offset the header gives. The faces share their
/// table data in the file, so each one is read through its own table directory. Only the bytes are read; no font is loaded
/// or drawn. A face whose directory is damaged is reported on its own line and the others are still shown.
/// </summary>
public static class TrueTypeCollection
{
    private const uint CollectionTag = 0x74746366; // 'ttcf'
    private const uint Version1 = 0x00010000;
    private const uint Version2 = 0x00020000;
    private const int MaxFaces = 256;

    /// <summary>True when the bytes start with the collection header.</summary>
    public static bool IsCollection(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 12 && BinaryPrimitives.ReadUInt32BigEndian(bytes) == CollectionTag;

    /// <summary>The lines for a collection. Throws <see cref="FormatException"/> when the header is not a collection header.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        if (!IsCollection(bytes))
        {
            throw new FormatException("the file does not start with a collection header");
        }

        uint version = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(4));
        uint faces = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8));
        if (version is not (Version1 or Version2))
        {
            throw new FormatException("the collection has an unknown version");
        }

        if (faces == 0 || faces > MaxFaces || 12 + (long)faces * 4 > bytes.Length)
        {
            throw new FormatException("the collection's font count does not fit the file");
        }

        var lines = new List<string>
        {
            "TrueType collection (.ttc)",
            $"Header version: {version >> 16}.{version & 0xFFFF}",
            $"Fonts in the collection: {faces}",
        };

        for (int i = 0; i < faces; i++)
        {
            uint offset = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(12 + 4 * i));
            lines.Add(string.Empty);
            lines.Add($"── Font {i + 1} of {faces} " + new string('─', 40));
            try
            {
                FontInfo info = FontFileReader.Read(bytes, checked((int)offset));
                lines.AddRange(FaceLines(info));
            }
            catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentOutOfRangeException)
            {
                lines.Add("[This font's table directory could not be read]");
            }
        }

        return lines;
    }

    private static IEnumerable<string> FaceLines(FontInfo info)
    {
        yield return $"Full name: {Shown(info.FullName)}";
        yield return $"Family: {Shown(info.FamilyName)}";
        yield return $"Style: {Shown(info.SubfamilyName)}";
        yield return $"PostScript name: {Shown(info.PostScriptName)}";
        yield return $"Outlines: {info.Outlines}";
        yield return $"Glyphs: {info.GlyphCount}";
        yield return $"Characters mapped: {info.CharacterCount}";
    }

    private static string Shown(string? value) => string.IsNullOrWhiteSpace(value) ? "(none)" : value;
}

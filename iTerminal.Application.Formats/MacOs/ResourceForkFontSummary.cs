using System.Buffers.Binary;
using System.Text;
using iTerminal.Application.Formats.Fonts;

namespace iTerminal.Application.Formats.MacOs;

/// <summary>
/// Reads a Mac resource-fork font (<c>.dfont</c>): a resource file kept in the data fork, with its fonts as <c>sfnt</c>
/// resources. The lines name each font resource (its ID and resource name) and read the font inside it with
/// <see cref="FontFileReader"/>, as the font files are read. Other resource types are counted and not decoded. Every
/// offset and length is checked against the file, so a damaged map gives <see cref="FormatException"/> and the file is
/// shown as text.
/// </summary>
public static class ResourceForkFontSummary
{
    private const int HeaderSize = 16;
    private const int MapHeaderSize = 28;
    private const int TypeEntrySize = 8;
    private const int ReferenceSize = 12;
    private const int MaxFonts = 256;
    private const int MaxReferences = 100_000;
    private const ushort NoName = 0xFFFF;

    /// <summary>The lines for the file. Throws <see cref="FormatException"/> when the bytes are not a resource fork.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        Resource[] resources = ReadMap(bytes);
        int fonts = resources.Count(resource => resource.Type == "sfnt");

        var lines = new List<string>
        {
            "Mac resource-fork font (.dfont)",
            $"Resources: {resources.Length}",
            $"Font resources: {fonts}",
        };

        foreach (var group in resources.GroupBy(resource => resource.Type).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            lines.Add($"  {group.Key}: {group.Count()}");
        }

        foreach (Resource resource in resources.Where(resource => resource.Type == "sfnt").Take(MaxFonts))
        {
            lines.Add(string.Empty);
            lines.Add($"── Font resource {resource.Id}" + (resource.Name is null ? string.Empty : $" \"{resource.Name}\"") + " " + new string('─', 30));
            lines.AddRange(FontLines(bytes, resource));
        }

        return lines;
    }

    private static List<string> FontLines(byte[] bytes, Resource resource)
    {
        FontInfo info;
        try
        {
            byte[] font = bytes.AsSpan(resource.DataOffset, resource.DataLength).ToArray();
            info = FontFileReader.Read(font);
        }
        catch (FormatException)
        {
            return ["[This resource is not a readable sfnt font]"];
        }

        return
        [
            $"Full name: {Shown(info.FullName)}",
            $"Family: {Shown(info.FamilyName)}",
            $"Style: {Shown(info.SubfamilyName)}",
            $"PostScript name: {Shown(info.PostScriptName)}",
            $"Outlines: {info.Outlines}",
            $"Glyphs: {info.GlyphCount}",
        ];
    }

    private static string Shown(string? value) => string.IsNullOrWhiteSpace(value) ? "(none)" : value;

    private sealed record Resource(string Type, short Id, string? Name, int DataOffset, int DataLength);

    /// <summary>Walks the header, the map and the reference lists, and checks each resource's data against the file.</summary>
    private static Resource[] ReadMap(byte[] bytes)
    {
        if (bytes.Length < HeaderSize + MapHeaderSize)
        {
            throw new FormatException("the file is too short to hold a resource fork");
        }

        long dataOffset = BinaryPrimitives.ReadUInt32BigEndian(bytes);
        long mapOffset = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(4));
        long dataLength = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8));
        long mapLength = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(12));
        if (dataOffset + dataLength > bytes.Length || mapOffset + mapLength > bytes.Length || mapLength < MapHeaderSize)
        {
            throw new FormatException("the resource fork's data or map lies outside the file");
        }

        int map = (int)mapOffset;
        int mapEnd = (int)(mapOffset + mapLength);
        int typeListOffset = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(map + 24));
        int nameListOffset = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(map + 26));
        int typeList = map + typeListOffset;
        int nameList = map + nameListOffset;
        if (typeList + 2 > mapEnd || nameList > mapEnd)
        {
            throw new FormatException("the resource map's lists lie outside the map");
        }

        int typeCount = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(typeList)) + 1;
        var resources = new List<Resource>();
        for (int t = 0; t < typeCount; t++)
        {
            int entry = typeList + 2 + t * TypeEntrySize;
            if (entry + TypeEntrySize > mapEnd)
            {
                throw new FormatException("the resource type list runs past the map");
            }

            string type = Encoding.ASCII.GetString(bytes, entry, 4);
            int referenceCount = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(entry + 4)) + 1;
            int referenceList = typeList + BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(entry + 6));
            for (int r = 0; r < referenceCount; r++)
            {
                if (resources.Count >= MaxReferences)
                {
                    throw new FormatException("the resource fork has too many resources");
                }

                int reference = referenceList + r * ReferenceSize;
                if (reference + ReferenceSize > mapEnd)
                {
                    throw new FormatException("a resource reference runs past the map");
                }

                short id = BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(reference));
                ushort nameOffset = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(reference + 2));
                int resourceData = (bytes[reference + 5] << 16) | (bytes[reference + 6] << 8) | bytes[reference + 7];
                long valueOffset = dataOffset + resourceData;
                if (valueOffset + 4 > dataOffset + dataLength || valueOffset + 4 > bytes.Length)
                {
                    throw new FormatException("a resource's data lies outside the data area");
                }

                long valueLength = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan((int)valueOffset));
                if (valueOffset + 4 + valueLength > dataOffset + dataLength)
                {
                    throw new FormatException("a resource runs past the data area");
                }

                resources.Add(new Resource(type, id, NameOf(bytes, nameList, nameOffset, mapEnd), (int)valueOffset + 4, (int)valueLength));
            }
        }

        return resources.ToArray();
    }

    private static string? NameOf(byte[] bytes, int nameList, ushort nameOffset, int mapEnd)
    {
        if (nameOffset == NoName)
        {
            return null;
        }

        int at = nameList + nameOffset;
        if (at >= mapEnd)
        {
            return null;
        }

        int length = bytes[at];
        if (at + 1 + length > mapEnd)
        {
            return null;
        }

        return Encoding.Latin1.GetString(bytes, at + 1, length);
    }
}

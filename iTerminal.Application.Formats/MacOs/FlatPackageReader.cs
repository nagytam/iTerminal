using System.Buffers.Binary;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace iTerminal.Application.Formats.MacOs;

/// <summary>
/// Reads a macOS flat installer package (.pkg, which is an xar archive) into lines: the package identifier, version and
/// install location from its <c>PackageInfo</c>, the title from its <c>Distribution</c>, and the table of contents, the
/// file names with their sizes. The table of contents is read from the archive's zlib-compressed XML; the payload (a
/// gzip-compressed cpio) and the scripts are not extracted or run. A distribution package (a folder with a bundle
/// inside) is not a flat file and is not read. Every read is bounds-checked, so a damaged package gives a notice and
/// not an exception.
/// </summary>
public static class FlatPackageReader
{
    private const uint XarMagic = 0x78617221; // "xar!"
    private const int MinHeaderSize = 28;
    private const int MaxListed = 500;
    private const int MaxTocBytes = 64 * 1024 * 1024;

    public static bool IsFlatPackage(byte[] content) =>
        content.Length >= MinHeaderSize && BinaryPrimitives.ReadUInt32BigEndian(content) == XarMagic;

    public static IReadOnlyList<string> Read(byte[] content)
    {
        try
        {
            return Describe(content);
        }
        catch (Exception exception) when (exception is ArgumentException or IndexOutOfRangeException or OverflowException or XmlException or InvalidDataException or FormatException)
        {
            return [$"[Could not read the package: {exception.Message}]"];
        }
    }

    private static List<string> Describe(byte[] content)
    {
        List<string> lines = [];
        if (!IsFlatPackage(content))
        {
            lines.Add("[Not a flat macOS package: no xar header at the start of the file]");
            return lines;
        }

        int headerSize = BinaryPrimitives.ReadUInt16BigEndian(content.AsSpan(4));
        ulong tocCompressed = BinaryPrimitives.ReadUInt64BigEndian(content.AsSpan(8));
        ulong tocUncompressed = BinaryPrimitives.ReadUInt64BigEndian(content.AsSpan(16));
        if (headerSize < MinHeaderSize || tocCompressed == 0 || tocCompressed > MaxTocBytes
            || (ulong)headerSize + tocCompressed > (ulong)content.Length || tocUncompressed > MaxTocBytes)
        {
            lines.Add("[The package's table of contents is missing or lies outside the file]");
            return lines;
        }

        byte[] tocBytes = Inflate(content.AsSpan(headerSize, (int)tocCompressed));
        XDocument toc = LoadXml(tocBytes);
        long heapStart = headerSize + (long)tocCompressed;
        List<(string Path, XElement Entry)> entries = [];
        Collect(toc.Root?.Element("toc"), "", entries);

        lines.Add("macOS flat installer package (.pkg)");
        lines.Add($"Files: {entries.Count(e => Kind(e.Entry) == "file")}");
        lines.Add("");

        AddPackageInfo(lines, content, heapStart, entries);
        AddDistribution(lines, content, heapStart, entries);

        lines.Add("Contents:");
        foreach ((string path, XElement entry) in entries.Take(MaxListed))
        {
            string kind = Kind(entry);
            string size = kind == "file" && long.TryParse(entry.Element("data")?.Element("size")?.Value, out long bytes)
                ? $"  {Size(bytes)}"
                : string.Empty;
            lines.Add($"  {(kind == "directory" ? path + "/" : path)}{size}");
        }

        if (entries.Count > MaxListed)
        {
            lines.Add($"  ... {entries.Count - MaxListed} more entries not shown");
        }

        return lines;
    }

    private static void Collect(XElement? parent, string prefix, List<(string Path, XElement Entry)> entries)
    {
        if (parent is null)
        {
            return;
        }

        foreach (XElement file in parent.Elements("file"))
        {
            string name = file.Element("name")?.Value ?? "(unnamed)";
            string path = prefix.Length == 0 ? name : string.Concat(prefix, '/', name);
            entries.Add((path, file));
            Collect(file, path, entries);
        }
    }

    private static string Kind(XElement entry) => entry.Element("type")?.Value ?? "file";

    private static void AddPackageInfo(List<string> lines, byte[] content, long heapStart, List<(string Path, XElement Entry)> entries)
    {
        byte[]? info = ReadEntry(content, heapStart, entries, "PackageInfo");
        if (info is null || LoadXml(info).Root is not { } root)
        {
            return;
        }

        lines.Add($"Identifier: {root.Attribute("identifier")?.Value ?? "-"}");
        lines.Add($"Version: {root.Attribute("version")?.Value ?? "-"}");
        lines.Add($"Install location: {root.Attribute("install-location")?.Value ?? "-"}");
        lines.Add("");
    }

    private static void AddDistribution(List<string> lines, byte[] content, long heapStart, List<(string Path, XElement Entry)> entries)
    {
        byte[]? distribution = ReadEntry(content, heapStart, entries, "Distribution");
        if (distribution is null)
        {
            return;
        }

        string? title = LoadXml(distribution).Root?.Element("title")?.Value.Trim();
        if (!string.IsNullOrEmpty(title))
        {
            lines.Add($"Title: {title}");
            lines.Add("");
        }
    }

    /// <summary>The bytes of a named top-level file, decompressed when the archive says how; null when it is absent or unreadable.</summary>
    private static byte[]? ReadEntry(byte[] content, long heapStart, List<(string Path, XElement Entry)> entries, string name)
    {
        XElement? entry = entries.FirstOrDefault(e => e.Path == name).Entry;
        XElement? data = entry?.Element("data");
        if (data is null || !long.TryParse(data.Element("offset")?.Value, out long offset)
            || !long.TryParse(data.Element("length")?.Value, out long length) || offset < 0 || length < 0)
        {
            return null;
        }

        long start = heapStart + offset;
        if (start > content.Length || length > content.Length - start)
        {
            return null;
        }

        byte[] stored = content.AsSpan((int)start, (int)length).ToArray();
        string style = data.Element("encoding")?.Attribute("style")?.Value ?? string.Empty;
        // xar's "application/x-gzip" is the zlib format (the same as the table of contents), not a gzip file.
        if (style.Contains("gzip", StringComparison.OrdinalIgnoreCase))
        {
            return Inflate(stored);
        }

        return style.Length == 0 || style.EndsWith("none", StringComparison.OrdinalIgnoreCase) ? stored : null;
    }

    private static byte[] Inflate(ReadOnlySpan<byte> compressed)
    {
        using MemoryStream input = new(compressed.ToArray());
        using ZLibStream zlib = new(input, CompressionMode.Decompress);
        using MemoryStream output = new();
        zlib.CopyTo(output);
        return output.ToArray();
    }

    /// <summary>Parses XML without a DTD or external resources, so a hostile package cannot expand entities or reach the network.</summary>
    private static XDocument LoadXml(byte[] bytes)
    {
        using MemoryStream stream = new(bytes);
        using XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    private static string Size(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / (1024.0 * 1024):0.#} MB",
    };
}

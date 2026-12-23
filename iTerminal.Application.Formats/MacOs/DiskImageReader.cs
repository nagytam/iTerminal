using System.Buffers.Binary;
using System.Xml;
using System.Xml.Linq;

namespace iTerminal.Application.Formats.MacOs;

/// <summary>
/// Reads the structure of an Apple disk image (.dmg, the UDIF format) into lines: the image size and its compressed
/// size, the checksum and encryption notes, and each partition with its sector count and the compression of its
/// blocks. The image is located through its 512-byte <c>koly</c> trailer at the end of the file, and the partition
/// table is the XML property list the trailer points to. The partitions' contents are not decompressed, and the file
/// system inside them (HFS+, APFS) is not read, so the files are not listed; the Finder and <c>hdiutil</c> do that.
/// Every read is bounds-checked, so a damaged file gives a notice and not an exception.
/// </summary>
public static class DiskImageReader
{
    private const int TrailerSize = 512;
    private const int MishHeaderSize = 204;
    private const int RunSize = 40;
    private const int MaxPartitions = 256;
    private const int MaxRunsPerPartition = 1_000_000;
    private const int SectorSize = 512;
    private const uint RunUnused = 0x00000000;
    private const uint RunEnd = 0xFFFFFFFF;

    private static readonly byte[] Signature = "koly"u8.ToArray();

    /// <summary>True when the bytes end with a UDIF trailer; anything else is not a disk image.</summary>
    public static bool IsDiskImage(byte[] content) =>
        content.Length >= TrailerSize && content.AsSpan(content.Length - TrailerSize, 4).SequenceEqual(Signature);

    public static IReadOnlyList<string> Read(byte[] content)
    {
        try
        {
            return Describe(content);
        }
        catch (Exception exception) when (exception is ArgumentException or IndexOutOfRangeException or OverflowException or XmlException or FormatException)
        {
            return [$"[Could not read the disk image: {exception.Message}]"];
        }
    }

    private static List<string> Describe(byte[] content)
    {
        List<string> lines = [];
        if (!IsDiskImage(content))
        {
            lines.Add("[Not an Apple disk image: no UDIF trailer at the end of the file]");
            return lines;
        }

        ReadOnlySpan<byte> trailer = content.AsSpan(content.Length - TrailerSize);
        uint version = BinaryPrimitives.ReadUInt32BigEndian(trailer[4..]);
        ulong dataForkLength = BinaryPrimitives.ReadUInt64BigEndian(trailer[32..]);
        uint dataChecksumType = BinaryPrimitives.ReadUInt32BigEndian(trailer[80..]);
        uint masterChecksumType = BinaryPrimitives.ReadUInt32BigEndian(trailer[352..]);
        ulong xmlOffset = BinaryPrimitives.ReadUInt64BigEndian(trailer[216..]);
        ulong xmlLength = BinaryPrimitives.ReadUInt64BigEndian(trailer[224..]);
        uint imageVariant = BinaryPrimitives.ReadUInt32BigEndian(trailer[488..]);
        ulong sectorCount = BinaryPrimitives.ReadUInt64BigEndian(trailer[492..]);

        lines.Add("Apple disk image (UDIF)");
        lines.Add($"Format version: {version}");
        lines.Add($"Image variant: {ImageVariant(imageVariant)}");
        lines.Add($"Uncompressed size: {Size(sectorCount * SectorSize)} ({sectorCount} sectors)");
        lines.Add($"Compressed data: {Size(dataForkLength)}");
        lines.Add($"Checksum of the image: {ChecksumName(masterChecksumType)}");
        lines.Add($"Checksum of the data: {ChecksumName(dataChecksumType)}");

        if (xmlLength == 0 || xmlOffset > (ulong)content.Length || xmlLength > (ulong)content.Length - xmlOffset)
        {
            lines.Add("[The partition table is missing or lies outside the file]");
            return lines;
        }

        XDocument document = Parse(content.AsSpan((int)xmlOffset, (int)xmlLength));
        List<XElement> blocks = Blocks(document);
        if (blocks.Count == 0)
        {
            lines.Add("[The image has no partition table]");
            return lines;
        }

        bool encrypted = blocks.Any(block => ValueOf(block, "Name") is { } name && name.Contains("CoreEncrypted", StringComparison.Ordinal))
            || document.ToString().Contains("cdsaencr", StringComparison.Ordinal);
        lines.Add(encrypted
            ? "Encryption: encrypted; the contents need the password, which is not asked for here"
            : "Encryption: none");
        lines.Add("");
        lines.Add($"Partitions: {blocks.Count}");

        foreach (XElement block in blocks.Take(MaxPartitions))
        {
            lines.Add(Partition(block));
        }

        if (blocks.Count > MaxPartitions)
        {
            lines.Add($"... {blocks.Count - MaxPartitions} more partitions not shown");
        }

        return lines;
    }

    /// <summary>One partition line: its name, its size, and the compression of its runs of blocks.</summary>
    private static string Partition(XElement block)
    {
        string name = ValueOf(block, "Name") is { Length: > 0 } text ? text : "(unnamed)";
        byte[]? table = DataOf(block, "Data");
        if (table is null || table.Length < MishHeaderSize || !table.AsSpan(0, 4).SequenceEqual("mish"u8))
        {
            return $"  {name}: no block table";
        }

        ulong partitionSectors = BinaryPrimitives.ReadUInt64BigEndian(table.AsSpan(16));
        uint runCount = BinaryPrimitives.ReadUInt32BigEndian(table.AsSpan(200));
        if (runCount > MaxRunsPerPartition || MishHeaderSize + (long)runCount * RunSize > table.Length)
        {
            return $"  {name}: {Size(partitionSectors * SectorSize)}, block table is damaged";
        }

        Dictionary<string, int> kinds = [];
        for (int i = 0; i < runCount; i++)
        {
            uint type = BinaryPrimitives.ReadUInt32BigEndian(table.AsSpan(MishHeaderSize + i * RunSize));
            if (type == RunEnd)
            {
                break;
            }

            if (type == RunUnused)
            {
                continue;
            }

            string kind = RunKind(type);
            kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
        }

        string runs = kinds.Count == 0
            ? "no blocks"
            : string.Join(", ", kinds.Select(pair => $"{pair.Value} {pair.Key}"));
        return $"  {name}: {Size(partitionSectors * SectorSize)}, {runs}";
    }

    private static string RunKind(uint type) => type switch
    {
        0x00000001 => "raw",
        0x00000002 => "zero-filled",
        0x80000004 => "ADC",
        0x80000005 => "zlib",
        0x80000006 => "bzip2",
        0x80000007 => "LZFSE",
        0xFFFFFFFE => "comment",
        _ => $"type 0x{type:X8}",
    };

    private static string ImageVariant(uint variant) => variant switch
    {
        1 => "read-only compressed (UDZO or UDBZ, or ADC)",
        2 => "read-only (UDRO)",
        3 => "read/write (UDRW)",
        4 => "sparse bundle or sparse image",
        5 => "compressed (UDCO)",
        _ => $"unknown ({variant})",
    };

    private static string ChecksumName(uint type) => type switch
    {
        0 => "none",
        2 => "CRC-32",
        _ => $"type {type}",
    };

    private static XDocument Parse(ReadOnlySpan<byte> xml)
    {
        // The property list carries a DOCTYPE, which is skipped; with no resolver it fetches nothing and expands nothing.
        XmlReaderSettings settings = new() { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        using MemoryStream stream = new(xml.ToArray());
        using XmlReader reader = XmlReader.Create(stream, settings);
        return XDocument.Load(reader);
    }

    /// <summary>The partition entries: the array under <c>resource-fork</c> then <c>blkx</c>, one dictionary each.</summary>
    private static List<XElement> Blocks(XDocument document)
    {
        XElement? root = document.Root?.Element("dict");
        XElement? resourceFork = root is null ? null : DictValue(root, "resource-fork");
        XElement? array = resourceFork is null ? null : DictValue(resourceFork, "blkx");
        return array?.Elements("dict").ToList() ?? [];
    }

    private static XElement? DictValue(XElement dict, string key)
    {
        using IEnumerator<XElement> items = dict.Elements().GetEnumerator();
        while (items.MoveNext())
        {
            if (items.Current.Name.LocalName == "key" && items.Current.Value == key && items.MoveNext())
            {
                return items.Current;
            }
        }

        return null;
    }

    private static string? ValueOf(XElement dict, string key) => DictValue(dict, key)?.Value;

    private static byte[]? DataOf(XElement dict, string key)
    {
        XElement? data = DictValue(dict, key);
        return data is null ? null : Convert.FromBase64String(data.Value.Trim());
    }

    private static string Size(ulong bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024UL * 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.#} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):0.##} GB",
    };
}

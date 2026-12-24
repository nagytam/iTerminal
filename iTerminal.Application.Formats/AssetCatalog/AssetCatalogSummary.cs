using System.Buffers.Binary;
using System.Text;

namespace iTerminal.Application.Formats.AssetCatalog;

/// <summary>
/// Reads a compiled asset catalog (<c>Assets.car</c>), the file Xcode's asset compiler writes for an app's images and
/// icons. The file is a Bill of Materials store (<c>BOMStore</c>) of named blocks. The lines give the store's block count,
/// its named blocks, and the header of the CoreUI block (<c>CARHEADER</c>): the CoreUI version, the storage version, the
/// number of renditions and the tool that wrote the file. The renditions themselves are not decoded, so no image is listed.
/// Every offset is checked against the file, so a damaged store gives <see cref="FormatException"/>.
/// </summary>
public static class AssetCatalogSummary
{
    private const int HeaderSize = 32;
    private const int CarHeaderMinimum = 152;
    private const int MaxBlocks = 1_000_000;
    private const int MaxNamedBlocks = 1024;
    private const int CreatorOffset = 24;
    private const int CreatorLength = 128;
    private static readonly byte[] StoreMagic = "BOMStore"u8.ToArray();
    private static readonly byte[] HeaderMagic = "RATC"u8.ToArray();

    /// <summary>True when the bytes start with the Bill of Materials header.</summary>
    public static bool IsBomStore(ReadOnlySpan<byte> bytes) => bytes.Length >= HeaderSize && bytes[..StoreMagic.Length].SequenceEqual(StoreMagic);

    /// <summary>The lines for the catalog. Throws <see cref="FormatException"/> when the store or its CoreUI header is not there.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        if (!IsBomStore(bytes))
        {
            throw new FormatException("the file does not start with the BOM store header");
        }

        uint version = BigEndian(bytes, 8);
        uint blockCount = BigEndian(bytes, 12);
        uint indexOffset = BigEndian(bytes, 16);
        uint variablesOffset = BigEndian(bytes, 24);
        uint variablesLength = BigEndian(bytes, 28);
        if (blockCount == 0 || blockCount > MaxBlocks || indexOffset + 4UL > (ulong)bytes.Length || variablesOffset + (ulong)variablesLength > (ulong)bytes.Length)
        {
            throw new FormatException("the store's header points outside the file");
        }

        var blocks = ReadBlockIndex(bytes, (int)indexOffset);
        Dictionary<string, uint> named = ReadNamedBlocks(bytes, (int)variablesOffset, (int)variablesLength);
        if (!named.TryGetValue("CARHEADER", out uint headerBlock) || headerBlock >= blocks.Count)
        {
            throw new FormatException("the store has no CoreUI header block");
        }

        var (headerOffset, headerLength) = blocks[(int)headerBlock];
        if (headerLength < CarHeaderMinimum || headerOffset + (ulong)headerLength > (ulong)bytes.Length
            || !bytes.AsSpan((int)headerOffset, 4).SequenceEqual(HeaderMagic))
        {
            throw new FormatException("the CoreUI header block is not a catalog header");
        }

        ReadOnlySpan<byte> header = bytes.AsSpan((int)headerOffset, (int)headerLength);
        uint coreUi = BinaryPrimitives.ReadUInt32LittleEndian(header[4..]);
        uint storage = BinaryPrimitives.ReadUInt32LittleEndian(header[8..]);
        uint renditions = BinaryPrimitives.ReadUInt32LittleEndian(header[16..]);
        string creator = Text(header.Slice(CreatorOffset, CreatorLength));

        var lines = new List<string>
        {
            "Compiled asset catalog (Assets.car)",
            $"Size: {bytes.Length:N0} bytes",
            $"Store version: {version}, blocks: {blockCount}",
            $"CoreUI version: {coreUi}",
            $"Storage version: {storage}",
            $"Renditions in the header: {renditions:N0}",
            $"Written by: {(creator.Length == 0 ? "(not given)" : creator)}",
            string.Empty,
            "Named blocks:",
        };

        foreach (KeyValuePair<string, uint> block in named.OrderBy(pair => pair.Value))
        {
            lines.Add($"  {block.Key}");
        }

        return lines;
    }

    /// <summary>The block index: each block's offset and length, in block-number order.</summary>
    private static List<(ulong Offset, uint Length)> ReadBlockIndex(byte[] bytes, int indexOffset)
    {
        uint count = BigEndian(bytes, indexOffset);
        if (count > MaxBlocks || (ulong)indexOffset + 4UL + (ulong)count * 8 > (ulong)bytes.Length)
        {
            throw new FormatException("the block index runs past the file");
        }

        var blocks = new List<(ulong, uint)>((int)count);
        for (int i = 0; i < count; i++)
        {
            int entry = indexOffset + 4 + i * 8;
            blocks.Add((BigEndian(bytes, entry), BigEndian(bytes, entry + 4)));
        }

        return blocks;
    }

    /// <summary>The named blocks: each name with the number of the block it names.</summary>
    private static Dictionary<string, uint> ReadNamedBlocks(byte[] bytes, int offset, int length)
    {
        int end = offset + length;
        uint count = BigEndian(bytes, offset);
        if (count > MaxNamedBlocks)
        {
            throw new FormatException("the store names too many blocks");
        }

        var named = new Dictionary<string, uint>(StringComparer.Ordinal);
        int position = offset + 4;
        for (int i = 0; i < count; i++)
        {
            if (position + 5 > end)
            {
                throw new FormatException("the store's names run past their block");
            }

            uint block = BigEndian(bytes, position);
            int nameLength = bytes[position + 4];
            if (position + 5 + nameLength > end)
            {
                throw new FormatException("a block name runs past the store's names");
            }

            named.TryAdd(Encoding.ASCII.GetString(bytes, position + 5, nameLength), block);
            position += 5 + nameLength;
        }

        return named;
    }

    private static uint BigEndian(byte[] bytes, int at)
    {
        if (at < 0 || at + 4 > bytes.Length)
        {
            throw new FormatException("a value runs past the end of the file");
        }

        return BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(at));
    }

    private static string Text(ReadOnlySpan<byte> field)
    {
        int end = field.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? field : field[..end]).Trim();
    }
}

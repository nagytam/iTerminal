using System.Buffers.Binary;
using System.Text;

namespace iTerminal.Application.Formats.Nib;

/// <summary>
/// Reads a compiled Interface Builder nib (<c>.nib</c>, the <c>NIBArchive</c> format, also the scene files inside a
/// storyboard): the format version, the size, and the key names the objects use, such as <c>NSSubviews</c> or
/// <c>NSWindowRect</c>, which say which properties the interface sets. The header gives the key count, the key table's
/// offset and the offset where the object table starts; the key table is walked and must end exactly where the object
/// table starts, or the file is refused. The objects, their classes and their values are not decoded, so the classes
/// the interface uses are not listed.
/// </summary>
public static class NibArchiveSummary
{
    private const int MagicLength = 10;
    private const int HeaderSize = 10 + 4 * 9;
    private const int MaxKeys = 100_000;
    private static readonly byte[] Magic = "NIBArchive"u8.ToArray();

    /// <summary>True when the bytes start with the <c>NIBArchive</c> signature.</summary>
    public static bool IsNibArchive(ReadOnlySpan<byte> bytes) => bytes.Length >= MagicLength && bytes[..MagicLength].SequenceEqual(Magic);

    /// <summary>The lines for the nib. Throws <see cref="FormatException"/> when the header or the key table does not hold together.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        if (!IsNibArchive(bytes) || bytes.Length < HeaderSize)
        {
            throw new FormatException("the file does not start with the NIBArchive header");
        }

        uint version = Word(bytes, 0);
        uint keyCount = Word(bytes, 4);
        uint keysOffset = Word(bytes, 5);
        uint objectsOffset = Word(bytes, 7);
        if (version != 1 || keyCount > MaxKeys || keysOffset < HeaderSize || objectsOffset > bytes.Length || keysOffset > objectsOffset)
        {
            throw new FormatException("the NIBArchive header does not hold together");
        }

        List<string> keys = ReadKeys(bytes, (int)keysOffset, (int)keyCount);
        if (keys.Count != keyCount)
        {
            throw new FormatException("the key table does not end where the objects begin");
        }

        var lines = new List<string>
        {
            "Interface Builder nib (NIBArchive)",
            $"Format version: {version}",
            $"Size: {bytes.Length:N0} bytes",
            $"Keys used by the objects: {keys.Count}",
            string.Empty,
        };

        lines.AddRange(keys.Select(key => "  " + key));
        lines.Add(string.Empty);
        lines.Add("The objects, their classes and values are not decoded.");
        return lines;
    }

    /// <summary>
    /// Reads the key table: each key is a length byte, whose low seven bits give the length, followed by the key's ASCII
    /// characters. The walk must end at the object table, so a key table that is cut short or shifted is refused.
    /// </summary>
    private static List<string> ReadKeys(byte[] bytes, int start, int count)
    {
        var keys = new List<string>(count);
        int position = start;
        int objectsOffset = (int)Word(bytes, 7);
        for (int i = 0; i < count; i++)
        {
            if (position >= objectsOffset)
            {
                throw new FormatException("the key table runs into the objects");
            }

            int length = bytes[position] & 0x7F;
            if (position + 1 + length > objectsOffset)
            {
                throw new FormatException("a key runs into the objects");
            }

            ReadOnlySpan<byte> name = bytes.AsSpan(position + 1, length);
            if (name.ContainsAnyExceptInRange((byte)0x20, (byte)0x7E))
            {
                throw new FormatException("a key is not ASCII");
            }

            keys.Add(Encoding.ASCII.GetString(name));
            position += 1 + length;
        }

        if (position != objectsOffset)
        {
            throw new FormatException("the key table does not end where the objects begin");
        }

        return keys;
    }

    /// <summary>The header's words are little-endian; word 0 is the first after the magic.</summary>
    private static uint Word(byte[] bytes, int index) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(MagicLength + 4 * index));
}

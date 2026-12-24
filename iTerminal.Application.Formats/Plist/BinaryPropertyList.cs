using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace iTerminal.Application.Formats.Plist;

/// <summary>A dictionary read from a property list, in the order the file gives its keys.</summary>
public sealed record PlistDictionary(IReadOnlyList<KeyValuePair<string, object?>> Entries)
{
    /// <summary>The value under a key, or null when the dictionary has no such key.</summary>
    public object? this[string key] => Entries.FirstOrDefault(entry => entry.Key == key).Value;
}

/// <summary>An array read from a property list.</summary>
public sealed record PlistArray(IReadOnlyList<object?> Items);

/// <summary>The raw bytes of a property list's data item.</summary>
public sealed record PlistData(byte[] Bytes);

/// <summary>A UID, the reference a keyed archive uses in place of an object.</summary>
public sealed record PlistUid(ulong Value);

/// <summary>
/// Reads an Apple binary property list (the <c>bplist00</c> format) into plain values: dictionaries, arrays, strings,
/// integers, reals, booleans, dates, data and UIDs. Every offset, count and length is checked against the file, and
/// nesting is limited, so a damaged file gives <see cref="FormatException"/> rather than an exception from the array
/// code. <see cref="Lines"/> writes the values as an indented outline, which is how the viewer shows them.
/// </summary>
public static class BinaryPropertyList
{
    private const int HeaderSize = 8;
    private const int TrailerSize = 32;
    private const int MaxDepth = 64;
    private const int MaxObjects = 1_000_000;
    private static readonly DateTime ReferenceDate = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly byte[] Signature = "bplist00"u8.ToArray();

    /// <summary>True when the bytes start with the <c>bplist00</c> signature.</summary>
    public static bool IsBinaryPropertyList(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= HeaderSize && bytes[..HeaderSize].SequenceEqual(Signature);

    /// <summary>The top-level value of the property list. Throws <see cref="FormatException"/> when the bytes are not one.</summary>
    public static object? Read(byte[] bytes)
    {
        if (!IsBinaryPropertyList(bytes) || bytes.Length < HeaderSize + TrailerSize)
        {
            throw new FormatException("the file is not a binary property list");
        }

        int trailer = bytes.Length - TrailerSize;
        int offsetSize = bytes[trailer + 6];
        int referenceSize = bytes[trailer + 7];
        ulong objectCount = BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan(trailer + 8));
        ulong topObject = BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan(trailer + 16));
        ulong offsetTable = BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan(trailer + 24));
        if (offsetSize is < 1 or > 8 || referenceSize is < 1 or > 8 || objectCount == 0 || objectCount > MaxObjects || topObject >= objectCount)
        {
            throw new FormatException("the property list's trailer is damaged");
        }

        if (offsetTable > (ulong)trailer || offsetTable + objectCount * (ulong)offsetSize > (ulong)trailer)
        {
            throw new FormatException("the property list's offset table lies outside the file");
        }

        var reader = new Reader(bytes, (int)offsetTable, offsetSize, referenceSize, (int)objectCount, trailer);
        return reader.ReadObject((int)topObject, 0);
    }

    /// <summary>The value as an indented outline: a key and its value on one line, a nested dictionary or array below its key.</summary>
    public static IReadOnlyList<string> Lines(object? value)
    {
        var lines = new List<string>();
        Append(value, string.Empty, lines);
        return lines;
    }

    private static void Append(object? value, string indent, List<string> lines)
    {
        switch (value)
        {
            case PlistDictionary dictionary:
                foreach (KeyValuePair<string, object?> entry in dictionary.Entries)
                {
                    if (entry.Value is PlistDictionary or PlistArray)
                    {
                        lines.Add($"{indent}{entry.Key}:");
                        Append(entry.Value, indent + "  ", lines);
                    }
                    else
                    {
                        lines.Add($"{indent}{entry.Key}: {Scalar(entry.Value)}");
                    }
                }

                break;
            case PlistArray array:
                foreach (object? item in array.Items)
                {
                    if (item is PlistDictionary or PlistArray)
                    {
                        lines.Add($"{indent}-");
                        Append(item, indent + "  ", lines);
                    }
                    else
                    {
                        lines.Add($"{indent}- {Scalar(item)}");
                    }
                }

                break;
            default:
                lines.Add(indent + Scalar(value));
                break;
        }
    }

    private static string Scalar(object? value) => value switch
    {
        null => "(null)",
        bool flag => flag ? "true" : "false",
        string text => text,
        long number => number.ToString(CultureInfo.InvariantCulture),
        ulong number => number.ToString(CultureInfo.InvariantCulture),
        double real => real.ToString("R", CultureInfo.InvariantCulture),
        DateTime date => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC",
        PlistData data => $"<{data.Bytes.Length:N0} bytes of data>",
        PlistUid uid => $"uid {uid.Value}",
        _ => value.ToString() ?? string.Empty,
    };

    /// <summary>Reads the objects of one file. Each read is bounds-checked against the object region before the bytes are used.</summary>
    private sealed class Reader(byte[] bytes, int offsetTable, int offsetSize, int referenceSize, int objectCount, int limit)
    {
        /// <summary>The value of the object a reference names.</summary>
        public object? ReadObject(int reference, int depth)
        {
            if (depth > MaxDepth || reference < 0 || reference >= objectCount)
            {
                throw new FormatException("an object reference is outside the property list");
            }

            ulong offset = ReadSized(offsetTable + reference * offsetSize, offsetSize);
            if (offset < HeaderSize || offset >= (ulong)limit)
            {
                throw new FormatException("an object lies outside the property list");
            }

            int at = (int)offset;
            byte marker = bytes[at];
            int info = marker & 0x0F;
            switch (marker & 0xF0)
            {
                case 0x00:
                    return info switch
                    {
                        0x00 or 0x0F => null,
                        0x08 => false,
                        0x09 => true,
                        _ => throw new FormatException("an unknown simple object"),
                    };
                case 0x10:
                    return ReadInteger(at, info);
                case 0x20:
                    return info switch
                    {
                        2 => (double)BitConverter.Int32BitsToSingle(unchecked((int)(uint)ReadSized(at + 1, 4))),
                        3 => BitConverter.Int64BitsToDouble(unchecked((long)ReadSized(at + 1, 8))),
                        _ => throw new FormatException("an unknown real size"),
                    };
                case 0x30:
                    return ReferenceDate.AddSeconds(BitConverter.Int64BitsToDouble(unchecked((long)ReadSized(at + 1, 8))));
                case 0x40:
                {
                    (int length, int start) = Length(at, info);
                    return new PlistData(Slice(start, length));
                }
                case 0x50:
                {
                    (int length, int start) = Length(at, info);
                    return Encoding.Latin1.GetString(Slice(start, length));
                }
                case 0x60:
                {
                    (int length, int start) = Length(at, info);
                    return Encoding.BigEndianUnicode.GetString(Slice(start, length * 2));
                }
                case 0x80:
                    return new PlistUid(ReadSized(at + 1, info + 1));
                case 0xA0:
                case 0xC0:
                {
                    (int count, int start) = Length(at, info);
                    var items = new List<object?>(count);
                    for (int i = 0; i < count; i++)
                    {
                        items.Add(ReadObject(ReadReference(start + i * referenceSize), depth + 1));
                    }

                    return new PlistArray(items);
                }
                case 0xD0:
                {
                    (int count, int start) = Length(at, info);
                    var entries = new List<KeyValuePair<string, object?>>(count);
                    for (int i = 0; i < count; i++)
                    {
                        object? key = ReadObject(ReadReference(start + i * referenceSize), depth + 1);
                        object? value = ReadObject(ReadReference(start + (count + i) * referenceSize), depth + 1);
                        entries.Add(new KeyValuePair<string, object?>(key as string ?? key?.ToString() ?? string.Empty, value));
                    }

                    return new PlistDictionary(entries);
                }
                default:
                    throw new FormatException("an unknown object type in the property list");
            }
        }

        private object ReadInteger(int at, int info)
        {
            int size = 1 << info;
            if (size > 8)
            {
                throw new FormatException("an integer wider than 64 bits");
            }

            ulong raw = ReadSized(at + 1, size);
            if (size == 8)
            {
                return unchecked((long)raw);
            }

            return (long)raw;
        }

        /// <summary>A length: the marker's own count, or an integer object that follows it when the count is 15.</summary>
        private (int Length, int Start) Length(int at, int info)
        {
            if (info != 0x0F)
            {
                return (info, at + 1);
            }

            byte marker = bytes[SafeIndex(at + 1)];
            if ((marker & 0xF0) != 0x10 || (marker & 0x0F) > 3)
            {
                throw new FormatException("a length is not an integer");
            }

            int size = 1 << (marker & 0x0F);
            ulong length = ReadSized(at + 2, size);
            if (length > MaxObjects * 16UL)
            {
                throw new FormatException("a length is too large");
            }

            return ((int)length, at + 2 + size);
        }

        private int ReadReference(int at)
        {
            ulong reference = ReadSized(at, referenceSize);
            return reference < (ulong)objectCount ? (int)reference : -1;
        }

        /// <summary>Reads a big-endian unsigned number of <paramref name="size"/> bytes that lies inside the object region.</summary>
        private ulong ReadSized(int at, int size)
        {
            if (size is < 1 or > 8 || at < 0 || at + size > limit)
            {
                throw new FormatException("a value runs past the property list");
            }

            ulong value = 0;
            for (int i = 0; i < size; i++)
            {
                value = (value << 8) | bytes[at + i];
            }

            return value;
        }

        private byte[] Slice(int start, int length)
        {
            if (start < 0 || length < 0 || (long)start + length > limit)
            {
                throw new FormatException("a string or data item runs past the property list");
            }

            return bytes.AsSpan(start, length).ToArray();
        }

        private int SafeIndex(int at) => at < limit ? at : throw new FormatException("a length runs past the property list");
    }
}

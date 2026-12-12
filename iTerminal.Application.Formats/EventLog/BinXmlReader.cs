using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace iTerminal.Application.Formats.EventLog;

/// <summary>An element read from a binary XML record: its name, its attributes and its content.</summary>
internal sealed class XmlElement
{
    public string Name { get; init; } = string.Empty;
    public List<XmlAttribute> Attributes { get; } = [];

    /// <summary>The text, child elements and unresolved substitutions, in document order.</summary>
    public List<object> Content { get; } = [];

    /// <summary>The value of an attribute, or null when the element has none by that name.</summary>
    public string? Attribute(string name) =>
        Attributes.FirstOrDefault(attribute => attribute.Name == name)?.Text;

    /// <summary>The text of the element's content, without its children.</summary>
    public string Text() => string.Concat(Content.OfType<string>());

    /// <summary>The first child element with this name.</summary>
    public XmlElement? Child(string name) => Content.OfType<XmlElement>().FirstOrDefault(element => element.Name == name);
}

/// <summary>An attribute: its name and its value, which is text once the template's values are resolved.</summary>
internal sealed class XmlAttribute
{
    public string Name { get; init; } = string.Empty;
    public List<object> Value { get; } = [];

    public string Text => string.Concat(Value.OfType<string>());
}

/// <summary>A placeholder in a template definition: the value at <see cref="Id"/> is put here.</summary>
internal readonly record struct Substitution(int Id);

/// <summary>
/// Decodes the binary XML that an event record holds (the XML of a Windows event log, in its compact binary form) into
/// its element tree. Template instances are resolved: the template's placeholders are replaced by the values the record
/// gives. Only the value types that event logs use are decoded; a record with another one is reported as unreadable.
/// </summary>
internal sealed class BinXmlReader
{
    private const byte EndOfFile = 0x00;
    private const byte OpenElement = 0x01;
    private const byte CloseStart = 0x02;
    private const byte CloseEmpty = 0x03;
    private const byte EndElement = 0x04;
    private const byte ValueToken = 0x05;
    private const byte AttributeToken = 0x06;
    private const byte TemplateInstance = 0x0C;
    private const byte NormalSubstitution = 0x0D;
    private const byte OptionalSubstitution = 0x0E;
    private const byte FragmentHeader = 0x0F;
    private const int TemplateHeaderSize = 24;

    private readonly byte[] _chunk;
    private readonly Dictionary<int, string> _names = [];

    /// <summary>Takes the bytes of one chunk; every offset read from a record is an offset into these.</summary>
    public BinXmlReader(byte[] chunk)
    {
        _chunk = chunk;
    }

    /// <summary>The root element of the record's binary XML, which starts at <paramref name="start"/> and ends at <paramref name="end"/>.</summary>
    public XmlElement? ReadRecord(int start, int end)
    {
        int position = start;
        var items = new List<object>();
        ReadItems(ref position, end, items, inElement: false);
        XmlElement? root = items.OfType<XmlElement>().FirstOrDefault();
        return root;
    }

    /// <summary>Reads tokens into <paramref name="sink"/> until the end of the fragment, or of the element when <paramref name="inElement"/>.</summary>
    private void ReadItems(ref int position, int end, List<object> sink, bool inElement)
    {
        while (position < end)
        {
            byte token = _chunk[position];
            switch (token & 0x3F)
            {
                case EndOfFile:
                    position++;
                    return;
                case FragmentHeader:
                    position += 4;
                    break;
                case OpenElement:
                    sink.Add(ReadElement(ref position, end));
                    break;
                case EndElement:
                    position++;
                    if (inElement)
                    {
                        return;
                    }

                    break;
                case ValueToken:
                    sink.Add(ReadInlineValue(ref position));
                    break;
                case TemplateInstance:
                    sink.AddRange(ReadTemplate(ref position));
                    break;
                case NormalSubstitution:
                case OptionalSubstitution:
                    sink.Add(ReadSubstitution(ref position));
                    break;
                default:
                    throw new FormatException("an unknown binary XML token " + token.ToString("X2", CultureInfo.InvariantCulture));
            }
        }
    }

    private XmlElement ReadElement(ref int position, int end)
    {
        bool hasAttributes = (_chunk[position] & 0x40) != 0;
        position++;

        // The dependency identifier and the size of the element are not needed to read it.
        position += 6;
        var element = new XmlElement { Name = ReadName(ref position) };
        if (hasAttributes)
        {
            // The attribute list is preceded by its size, which is not needed: the attributes end at their own tokens.
            position += 4;
            while (position < end && (_chunk[position] & 0x3F) == AttributeToken)
            {
                position++;
                var attribute = new XmlAttribute { Name = ReadName(ref position) };
                while (position < end && (_chunk[position] & 0x3F) is ValueToken or NormalSubstitution or OptionalSubstitution)
                {
                    if ((_chunk[position] & 0x3F) == ValueToken)
                    {
                        attribute.Value.Add(ReadInlineValue(ref position));
                    }
                    else
                    {
                        attribute.Value.Add(ReadSubstitution(ref position));
                    }
                }

                element.Attributes.Add(attribute);
            }
        }

        if (position < end && _chunk[position] == CloseEmpty)
        {
            position++;
            return element;
        }

        if (position < end && _chunk[position] == CloseStart)
        {
            position++;
        }

        ReadItems(ref position, end, element.Content, inElement: true);
        return element;
    }

    /// <summary>A name: a 32-bit offset of its entry in the chunk. The first use writes the entry inline, right after the offset.</summary>
    private string ReadName(ref int position)
    {
        int offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(_chunk.AsSpan(position));
        int inlineStart = position + 4;
        if (_names.TryGetValue(offset, out string? cached) && offset != inlineStart)
        {
            position += 4;
            return cached;
        }

        int entry = offset == inlineStart ? inlineStart : offset;
        string name = ReadNameEntry(entry, out int entryEnd);
        _names[offset] = name;
        position = offset == inlineStart ? entryEnd : position + 4;
        return name;
    }

    private string ReadNameEntry(int entry, out int entryEnd)
    {
        // The entry is: a next-entry offset (4), a hash (2), the character count (2), the characters, and a NUL (2).
        int count = BinaryPrimitives.ReadUInt16LittleEndian(_chunk.AsSpan(entry + 6));
        string name = Encoding.Unicode.GetString(_chunk, entry + 8, count * 2);
        entryEnd = entry + 8 + count * 2 + 2;
        return name;
    }

    private string ReadInlineValue(ref int position)
    {
        // The value token, then the type byte, then the value in the form that type takes.
        position++;
        int type = _chunk[position];
        position++;
        switch (type)
        {
            case 0x01:
            case 0x02:
            case 0x0E:
                int count = BinaryPrimitives.ReadUInt16LittleEndian(_chunk.AsSpan(position));
                position += 2;
                int bytes = type == 0x01 ? count * 2 : count;
                string text = DecodeValue(type, _chunk.AsSpan(position, bytes));
                position += bytes;
                return text;
            default:
                int size = FixedSize(type);
                string value = DecodeValue(type, _chunk.AsSpan(position, size));
                position += size;
                return value;
        }
    }

    private static int FixedSize(int type) => type switch
    {
        0x00 => 0,
        0x03 or 0x04 => 1,
        0x05 or 0x06 => 2,
        0x07 or 0x08 or 0x0B or 0x0D or 0x14 => 4,
        0x09 or 0x0A or 0x0C or 0x11 or 0x15 => 8,
        0x0F => 16,
        0x12 => 16,
        _ => throw new FormatException("the binary XML value type " + type.ToString("X2", CultureInfo.InvariantCulture) + " is not supported"),
    };

    /// <summary>The text of a value of the given type. Arrays (the high bit of the type) are their elements, separated by commas.</summary>
    private static string DecodeValue(int type, ReadOnlySpan<byte> data)
    {
        if ((type & 0x80) != 0)
        {
            return DecodeArray(type & 0x7F, data);
        }

        switch (type)
        {
            case 0x00:
                return string.Empty;
            case 0x01:
                return Encoding.Unicode.GetString(data).TrimEnd('\0');
            case 0x02:
                return Encoding.ASCII.GetString(data).TrimEnd('\0');
            case 0x03:
                return ((sbyte)data[0]).ToString(CultureInfo.InvariantCulture);
            case 0x04:
                return data[0].ToString(CultureInfo.InvariantCulture);
            case 0x05:
                return BinaryPrimitives.ReadInt16LittleEndian(data).ToString(CultureInfo.InvariantCulture);
            case 0x06:
                return BinaryPrimitives.ReadUInt16LittleEndian(data).ToString(CultureInfo.InvariantCulture);
            case 0x07:
                return BinaryPrimitives.ReadInt32LittleEndian(data).ToString(CultureInfo.InvariantCulture);
            case 0x08:
                return BinaryPrimitives.ReadUInt32LittleEndian(data).ToString(CultureInfo.InvariantCulture);
            case 0x09:
                return BinaryPrimitives.ReadInt64LittleEndian(data).ToString(CultureInfo.InvariantCulture);
            case 0x0A:
                return BinaryPrimitives.ReadUInt64LittleEndian(data).ToString(CultureInfo.InvariantCulture);
            case 0x0B:
                return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(data)).ToString(CultureInfo.InvariantCulture);
            case 0x0C:
                return BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(data)).ToString(CultureInfo.InvariantCulture);
            case 0x0D:
                return BinaryPrimitives.ReadUInt32LittleEndian(data) != 0 ? "true" : "false";
            case 0x0E:
                return Convert.ToHexString(data);
            case 0x0F:
                return new Guid(data).ToString("D", CultureInfo.InvariantCulture);
            case 0x11:
                return FileTime(BinaryPrimitives.ReadInt64LittleEndian(data));
            case 0x12:
                return SystemTime(data);
            case 0x13:
                return Sid(data);
            case 0x14:
                return "0x" + BinaryPrimitives.ReadUInt32LittleEndian(data).ToString("X8", CultureInfo.InvariantCulture);
            case 0x15:
                return "0x" + BinaryPrimitives.ReadUInt64LittleEndian(data).ToString("X16", CultureInfo.InvariantCulture);
            default:
                // Nested binary XML (0x21) and other types are not needed for the summary; they show as empty.
                return string.Empty;
        }
    }

    private static string DecodeArray(int elementType, ReadOnlySpan<byte> data)
    {
        if (elementType == 0x01)
        {
            var strings = new List<string>();
            string text = Encoding.Unicode.GetString(data);
            foreach (string part in text.Split('\0'))
            {
                if (part.Length > 0)
                {
                    strings.Add(part);
                }
            }

            return string.Join(", ", strings);
        }

        int size = FixedSize(elementType);
        var values = new List<string>();
        for (int offset = 0; size > 0 && offset + size <= data.Length; offset += size)
        {
            values.Add(DecodeValue(elementType, data.Slice(offset, size)));
        }

        return string.Join(", ", values);
    }

    private static string FileTime(long ticks)
    {
        if (ticks <= 0)
        {
            return string.Empty;
        }

        return DateTime.FromFileTimeUtc(ticks).ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture);
    }

    private static string SystemTime(ReadOnlySpan<byte> data)
    {
        int year = BinaryPrimitives.ReadUInt16LittleEndian(data);
        int month = BinaryPrimitives.ReadUInt16LittleEndian(data[2..]);
        int day = BinaryPrimitives.ReadUInt16LittleEndian(data[6..]);
        int hour = BinaryPrimitives.ReadUInt16LittleEndian(data[8..]);
        int minute = BinaryPrimitives.ReadUInt16LittleEndian(data[10..]);
        int second = BinaryPrimitives.ReadUInt16LittleEndian(data[12..]);
        int millisecond = BinaryPrimitives.ReadUInt16LittleEndian(data[14..]);
        return $"{year:D4}-{month:D2}-{day:D2}T{hour:D2}:{minute:D2}:{second:D2}.{millisecond:D3}0000Z";
    }

    private static string Sid(ReadOnlySpan<byte> data)
    {
        int count = data[1];
        long authority = 0;
        for (int i = 0; i < 6; i++)
        {
            authority = (authority << 8) | data[2 + i];
        }

        var sb = new StringBuilder("S-").Append(data[0]).Append("-").Append(authority);
        for (int i = 0; i < count; i++)
        {
            sb.Append('-').Append(BinaryPrimitives.ReadUInt32LittleEndian(data[(8 + 4 * i)..]));
        }

        return sb.ToString();
    }

    private Substitution ReadSubstitution(ref int position)
    {
        int id = BinaryPrimitives.ReadUInt16LittleEndian(_chunk.AsSpan(position + 1));
        position += 4;
        return new Substitution(id);
    }

    /// <summary>
    /// A template instance: the template's definition (inline, or at an earlier offset of the chunk), then the values
    /// that fill its placeholders. Returns the template's content with the values put in.
    /// </summary>
    private List<object> ReadTemplate(ref int position)
    {
        int definitionOffset = (int)BinaryPrimitives.ReadUInt32LittleEndian(_chunk.AsSpan(position + 6));
        int cursor = position + 10;
        var body = new List<object>();
        if (definitionOffset == cursor)
        {
            int size = (int)BinaryPrimitives.ReadUInt32LittleEndian(_chunk.AsSpan(cursor + 20));
            int bodyStart = cursor + TemplateHeaderSize;
            int bodyPosition = bodyStart;
            ReadItems(ref bodyPosition, bodyStart + size, body, inElement: false);
            cursor = bodyStart + size;
        }
        else
        {
            int bodyStart = definitionOffset + TemplateHeaderSize;
            int size = (int)BinaryPrimitives.ReadUInt32LittleEndian(_chunk.AsSpan(definitionOffset + 20));
            int bodyPosition = bodyStart;
            ReadItems(ref bodyPosition, bodyStart + size, body, inElement: false);
        }

        // The values: a count, one descriptor (size and type) for each, then the values in the same order.
        int valueCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(_chunk.AsSpan(cursor));
        cursor += 4;
        var descriptors = new List<(int Size, int Type)>();
        for (int i = 0; i < valueCount; i++)
        {
            descriptors.Add((BinaryPrimitives.ReadUInt16LittleEndian(_chunk.AsSpan(cursor)), _chunk[cursor + 2]));
            cursor += 4;
        }

        var values = new List<string>();
        foreach ((int size, int type) in descriptors)
        {
            values.Add(DecodeValue(type, _chunk.AsSpan(cursor, size)));
            cursor += size;
        }

        position = cursor;
        Resolve(body, values);
        return body;
    }

    private static void Resolve(List<object> items, IReadOnlyList<string> values)
    {
        for (int i = 0; i < items.Count; i++)
        {
            switch (items[i])
            {
                case Substitution substitution:
                    items[i] = substitution.Id < values.Count ? values[substitution.Id] : string.Empty;
                    break;
                case XmlElement element:
                    foreach (XmlAttribute attribute in element.Attributes)
                    {
                        ResolveAttribute(attribute, values);
                    }

                    Resolve(element.Content, values);
                    break;
            }
        }
    }

    private static void ResolveAttribute(XmlAttribute attribute, IReadOnlyList<string> values)
    {
        for (int i = 0; i < attribute.Value.Count; i++)
        {
            if (attribute.Value[i] is Substitution substitution)
            {
                attribute.Value[i] = substitution.Id < values.Count ? values[substitution.Id] : string.Empty;
            }
        }
    }
}

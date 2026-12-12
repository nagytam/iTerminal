using System.Globalization;
using System.Text;

namespace iTerminal.Application.Formats.Asn1;

/// <summary>
/// One element of a DER (or BER with definite lengths) encoding: its tag, its content and the whole of its bytes. The
/// element borrows the array it was read from, so it is only as long-lived as that array.
/// </summary>
public readonly record struct DerNode(byte Tag, ReadOnlyMemory<byte> Content, ReadOnlyMemory<byte> Raw)
{
    /// <summary>True for a constructed element, whose content is a sequence of further elements.</summary>
    public bool IsConstructed => (Tag & 0x20) != 0;

    /// <summary>The elements inside this one; empty for a primitive.</summary>
    public IReadOnlyList<DerNode> Children() => DerReader.ReadAll(Content);
}

/// <summary>
/// A small reader for the tag-length-value encoding that X.509 certificates, certificate revocation lists, requests and
/// PKCS containers use. It reads definite lengths only, and throws <see cref="FormatException"/> on any byte that does
/// not fit, so a truncated or foreign file is reported rather than read past its end.
/// </summary>
public static class DerReader
{
    public const byte Boolean = 0x01;
    public const byte Integer = 0x02;
    public const byte BitString = 0x03;
    public const byte OctetString = 0x04;
    public const byte Null = 0x05;
    public const byte ObjectIdentifier = 0x06;
    public const byte Enumerated = 0x0A;
    public const byte Utf8String = 0x0C;
    public const byte Sequence = 0x30;
    public const byte Set = 0x31;
    public const byte PrintableString = 0x13;
    public const byte T61String = 0x14;
    public const byte Ia5String = 0x16;
    public const byte UtcTime = 0x17;
    public const byte GeneralizedTime = 0x18;
    public const byte UniversalString = 0x1C;
    public const byte BmpString = 0x1E;

    /// <summary>Reads the element at the start of <paramref name="data"/>.</summary>
    public static DerNode ReadOne(ReadOnlyMemory<byte> data)
    {
        int offset = 0;
        return ReadAt(data, ref offset);
    }

    /// <summary>Reads every element of <paramref name="data"/> in order, up to its end.</summary>
    public static IReadOnlyList<DerNode> ReadAll(ReadOnlyMemory<byte> data)
    {
        var nodes = new List<DerNode>();
        int offset = 0;
        while (offset < data.Length)
        {
            nodes.Add(ReadAt(data, ref offset));
        }

        return nodes;
    }

    private static DerNode ReadAt(ReadOnlyMemory<byte> data, ref int offset)
    {
        ReadOnlySpan<byte> span = data.Span;
        int start = offset;
        if (offset >= span.Length)
        {
            throw new FormatException("the encoding ends where an element was expected");
        }

        // A tag in the high-tag-number form, with the number in base-128 groups, is read but not used by the formats here.
        byte tag = span[offset++];
        if ((tag & 0x1F) == 0x1F)
        {
            do
            {
                if (offset >= span.Length)
                {
                    throw new FormatException("the encoding ends inside a tag");
                }
            }
            while ((span[offset++] & 0x80) != 0);
        }

        if (offset >= span.Length)
        {
            throw new FormatException("the encoding ends inside a length");
        }

        int length;
        byte first = span[offset++];
        if (first == 0x80)
        {
            throw new FormatException("an indefinite length is not a DER encoding");
        }

        if ((first & 0x80) == 0)
        {
            length = first;
        }
        else
        {
            int count = first & 0x7F;
            if (count is 0 or > 4 || offset + count > span.Length)
            {
                throw new FormatException("the length is not readable");
            }

            length = 0;
            for (int i = 0; i < count; i++)
            {
                length = (length << 8) | span[offset++];
            }
        }

        if (length < 0 || offset + length > span.Length)
        {
            throw new FormatException("an element is longer than the data that holds it");
        }

        ReadOnlyMemory<byte> content = data.Slice(offset, length);
        offset += length;
        return new DerNode(tag, content, data.Slice(start, offset - start));
    }

    /// <summary>The dotted object identifier, such as <c>1.2.840.113549.1.1.11</c>.</summary>
    public static string ReadOid(DerNode node)
    {
        if (node.Tag != ObjectIdentifier || node.Content.Length == 0)
        {
            throw new FormatException("an object identifier was expected");
        }

        ReadOnlySpan<byte> bytes = node.Content.Span;
        var parts = new List<string>();
        var value = new System.Numerics.BigInteger(0);
        bool first = true;
        foreach (byte b in bytes)
        {
            value = (value << 7) | (b & 0x7F);
            if ((b & 0x80) != 0)
            {
                continue;
            }

            if (first)
            {
                // The first two arcs share one byte: 40 * x + y.
                int x = value < 80 ? (int)(value / 40) : 2;
                parts.Add(x.ToString(CultureInfo.InvariantCulture));
                parts.Add((value - 40 * x).ToString(CultureInfo.InvariantCulture));
                first = false;
            }
            else
            {
                parts.Add(value.ToString(CultureInfo.InvariantCulture));
            }

            value = 0;
        }

        return string.Join('.', parts);
    }

    /// <summary>The value of an INTEGER as hexadecimal bytes (used for serial numbers, which can be longer than 64 bits).</summary>
    public static string ReadHexInteger(DerNode node)
    {
        if (node.Tag != Integer)
        {
            throw new FormatException("an integer was expected");
        }

        ReadOnlySpan<byte> bytes = node.Content.Span;
        int skip = 0;
        while (skip < bytes.Length - 1 && bytes[skip] == 0)
        {
            skip++;
        }

        return Convert.ToHexString(bytes[skip..]);
    }

    /// <summary>The value of a small INTEGER or ENUMERATED, such as a version number or a CRL reason code.</summary>
    public static long ReadLong(DerNode node)
    {
        if (node.Tag is not (Integer or Enumerated) || node.Content.Length is 0 or > 8)
        {
            throw new FormatException("a small integer was expected");
        }

        long value = 0;
        foreach (byte b in node.Content.Span)
        {
            value = (value << 8) | b;
        }

        return value;
    }

    /// <summary>The time in a UTCTime or GeneralizedTime element, in UTC.</summary>
    public static DateTimeOffset ReadTime(DerNode node)
    {
        string text = Encoding.ASCII.GetString(node.Content.Span);
        string[] formats = node.Tag switch
        {
            UtcTime => ["yyMMddHHmmss'Z'", "yyMMddHHmm'Z'"],
            GeneralizedTime => ["yyyyMMddHHmmss'Z'", "yyyyMMddHHmm'Z'"],
            _ => throw new FormatException("a time was expected"),
        };
        if (!DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime time))
        {
            throw new FormatException("the time is not in a DER form");
        }

        return new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Utc));
    }

    /// <summary>The text of a string element, decoded from its character set.</summary>
    public static string ReadString(DerNode node) => node.Tag switch
    {
        Utf8String => Encoding.UTF8.GetString(node.Content.Span),
        PrintableString or Ia5String or T61String => Encoding.Latin1.GetString(node.Content.Span),
        BmpString => Encoding.BigEndianUnicode.GetString(node.Content.Span),
        UniversalString => Encoding.UTF32.GetString(node.Content.Span),
        _ => throw new FormatException("a string was expected"),
    };

    /// <summary>
    /// A distinguished name (a SEQUENCE of sets of attribute and value pairs) as <c>CN=...,O=...</c>. The common attribute
    /// types have their short names; any other is written by its object identifier.
    /// </summary>
    public static string ReadName(DerNode node)
    {
        if (node.Tag != Sequence)
        {
            throw new FormatException("a name was expected");
        }

        var parts = new List<string>();
        foreach (DerNode rdn in node.Children())
        {
            var attributes = new List<string>();
            foreach (DerNode attribute in rdn.Children())
            {
                IReadOnlyList<DerNode> pair = attribute.Children();
                if (pair.Count != 2)
                {
                    continue;
                }

                string type = ReadOid(pair[0]);
                string value = TryReadString(pair[1]);
                attributes.Add($"{AttributeName(type)}={value}");
            }

            parts.Add(string.Join('+', attributes));
        }

        return string.Join(", ", parts);
    }

    private static string TryReadString(DerNode node)
    {
        try
        {
            return ReadString(node);
        }
        catch (FormatException)
        {
            return Convert.ToHexString(node.Content.Span);
        }
    }

    private static string AttributeName(string oid) => oid switch
    {
        "2.5.4.3" => "CN",
        "2.5.4.4" => "SN",
        "2.5.4.5" => "serialNumber",
        "2.5.4.6" => "C",
        "2.5.4.7" => "L",
        "2.5.4.8" => "ST",
        "2.5.4.9" => "street",
        "2.5.4.10" => "O",
        "2.5.4.11" => "OU",
        "2.5.4.12" => "title",
        "2.5.4.42" => "GN",
        "2.5.4.43" => "initials",
        "2.5.4.46" => "dnQualifier",
        "0.9.2342.19200300.100.1.1" => "UID",
        "0.9.2342.19200300.100.1.25" => "DC",
        "1.2.840.113549.1.9.1" => "emailAddress",
        _ => oid,
    };

    /// <summary>The name of a signature, hash, key or other algorithm, or its object identifier when it is not listed.</summary>
    public static string AlgorithmName(string oid) => oid switch
    {
        "1.2.840.113549.1.1.1" => "RSA encryption",
        "1.2.840.113549.1.1.5" => "sha1WithRSAEncryption",
        "1.2.840.113549.1.1.11" => "sha256WithRSAEncryption",
        "1.2.840.113549.1.1.12" => "sha384WithRSAEncryption",
        "1.2.840.113549.1.1.13" => "sha512WithRSAEncryption",
        "1.2.840.113549.1.1.10" => "RSASSA-PSS",
        "1.2.840.10045.2.1" => "EC public key",
        "1.2.840.10045.4.3.2" => "ecdsa-with-SHA256",
        "1.2.840.10045.4.3.3" => "ecdsa-with-SHA384",
        "1.2.840.10045.4.3.4" => "ecdsa-with-SHA512",
        "1.2.840.10040.4.1" => "DSA",
        "1.3.101.112" => "Ed25519",
        "1.3.101.113" => "Ed448",
        "1.3.14.3.2.26" => "sha1",
        "2.16.840.1.101.3.4.2.1" => "sha256",
        "2.16.840.1.101.3.4.2.2" => "sha384",
        "2.16.840.1.101.3.4.2.3" => "sha512",
        "1.2.840.113549.2.5" => "md5",
        "1.2.840.113549.2.7" => "hmacWithSHA1",
        "1.2.840.113549.2.9" => "hmacWithSHA256",
        "1.2.840.113549.2.11" => "hmacWithSHA512",
        "1.2.840.10045.3.1.7" => "P-256 (prime256v1)",
        "1.3.132.0.34" => "P-384 (secp384r1)",
        "1.3.132.0.35" => "P-521 (secp521r1)",
        _ => oid,
    };
}

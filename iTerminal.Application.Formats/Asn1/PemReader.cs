using System.Text;

namespace iTerminal.Application.Formats.Asn1;

/// <summary>
/// Reads the first block of a PEM file: the text between <c>-----BEGIN label-----</c> and <c>-----END label-----</c>,
/// base64-decoded. Header lines inside a block (such as <c>Proc-Type:</c>) are skipped.
/// </summary>
public static class PemReader
{
    /// <summary>True when the bytes start (after a byte-order mark or spaces) with a PEM begin line.</summary>
    public static bool IsPem(ReadOnlySpan<byte> content)
    {
        ReadOnlySpan<byte> bom = [0xEF, 0xBB, 0xBF];
        if (content.StartsWith(bom))
        {
            content = content[bom.Length..];
        }

        int start = 0;
        while (start < content.Length && char.IsWhiteSpace((char)content[start]))
        {
            start++;
        }

        return content[start..].StartsWith("-----BEGIN "u8);
    }

    /// <summary>The label and the decoded bytes of the first block; null when the file has no complete block.</summary>
    public static (string Label, byte[] Der)? DecodeFirst(byte[] content)
    {
        string text = Encoding.UTF8.GetString(content);
        const string begin = "-----BEGIN ";
        int start = text.IndexOf(begin, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        int labelStart = start + begin.Length;
        int labelEnd = text.IndexOf("-----", labelStart, StringComparison.Ordinal);
        if (labelEnd < 0)
        {
            return null;
        }

        string label = text[labelStart..labelEnd];
        int bodyStart = labelEnd + 5;
        string end = "-----END " + label + "-----";
        int bodyEnd = text.IndexOf(end, bodyStart, StringComparison.Ordinal);
        if (bodyEnd < 0)
        {
            return null;
        }

        var base64 = new StringBuilder();
        foreach (string line in text[bodyStart..bodyEnd].Split('\n'))
        {
            string trimmed = line.Trim();
            // A header line (Proc-Type, DEK-Info, Comment) has a colon; base64 never does.
            if (trimmed.Length == 0 || trimmed.Contains(':', StringComparison.Ordinal))
            {
                continue;
            }

            base64.Append(trimmed);
        }

        try
        {
            return (label, Convert.FromBase64String(base64.ToString()));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

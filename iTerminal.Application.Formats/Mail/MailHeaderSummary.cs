using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Mail;

/// <summary>
/// The summary the F3 viewer puts above a mail header block (an <c>.eml</c> message's headers, or a file of headers
/// alone): the addresses and subject, the route the message took through the <c>Received</c> headers in order, the
/// checks the receiving server recorded in <c>Authentication-Results</c> and <c>Received-SPF</c>, the domain that signed
/// the message with DKIM, and notes where the sender domains do not agree. It reports what the headers say. It does
/// not resolve a name, query DNS or check a signature.
/// </summary>
public static partial class MailHeaderSummary
{
    /// <summary>The longest header block read; a message is read only as far as the blank line that ends its headers.</summary>
    private const int MaxHeaderBlock = 256 * 1024;

    private const int MaxListed = 50;

    /// <summary>True when the file name is a header file the summary applies to (a message, .eml, is read by its own reader).</summary>
    public static bool Applies(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        return extension.Equals(".headers", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".mailheader", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The summary lines. Throws <see cref="FormatException"/> when the text has no header field at its start, so a file
    /// that is not a mail header is shown as text.
    /// </summary>
    public static IReadOnlyList<string> Summarize(string text)
    {
        List<(string Name, string Value)> fields = Fields(text.Length > MaxHeaderBlock ? text[..MaxHeaderBlock] : text);
        if (fields.Count == 0)
        {
            throw new FormatException("the text has no mail header field");
        }

        var lines = new List<string> { "Header fields: " + fields.Count };
        string? from = Value(fields, "From");
        string? returnPath = Value(fields, "Return-Path");
        string? replyTo = Value(fields, "Reply-To");
        AddIfPresent(lines, "From", from);
        AddIfPresent(lines, "To", Value(fields, "To"));
        AddIfPresent(lines, "Cc", Value(fields, "Cc"));
        AddIfPresent(lines, "Subject", DecodeWords(Value(fields, "Subject")));
        AddIfPresent(lines, "Date", Value(fields, "Date"));
        AddIfPresent(lines, "Message-ID", Value(fields, "Message-ID"));
        AddIfPresent(lines, "Reply-To", replyTo);
        AddIfPresent(lines, "Return-Path", returnPath);

        AddRoute(lines, fields.Where(field => field.Name.Equals("Received", StringComparison.OrdinalIgnoreCase)).Select(field => field.Value).ToList());
        AddAuthentication(lines, fields);

        string? dkim = Value(fields, "DKIM-Signature");
        string? dkimDomain = null;
        if (dkim is not null)
        {
            dkimDomain = Tag(dkim, "d");
            lines.Add($"DKIM signature: domain {dkimDomain ?? "unknown"}, selector {Tag(dkim, "s") ?? "unknown"}, algorithm {Tag(dkim, "a") ?? "unknown"}");
        }

        AddNotes(lines, from, returnPath, replyTo, dkimDomain);
        return lines;
    }

    /// <summary>The header fields, unfolded (a line that starts with a space or tab continues the one before it).</summary>
    private static List<(string Name, string Value)> Fields(string text)
    {
        var fields = new List<(string Name, string Value)>();
        string[] raw = text.Replace("\r\n", "\n").Split('\n');
        foreach (string line in raw)
        {
            if (line.Length == 0)
            {
                break;
            }

            if ((line[0] == ' ' || line[0] == '\t') && fields.Count > 0)
            {
                var last = fields[^1];
                fields[^1] = (last.Name, last.Value + " " + line.Trim());
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon <= 0 || line[..colon].Contains(' ', StringComparison.Ordinal))
            {
                // Not a header line. Before any field this means the text is not a mail header block.
                if (fields.Count == 0)
                {
                    break;
                }

                continue;
            }

            fields.Add((line[..colon].Trim(), line[(colon + 1)..].Trim()));
        }

        return fields;
    }

    private static string? Value(List<(string Name, string Value)> fields, string name)
    {
        foreach (var field in fields)
        {
            if (field.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return field.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// Decodes the RFC 2047 encoded words of a header value (<c>=?UTF-8?Q?Your_report?=</c>, <c>=?UTF-8?B?...?=</c>). White
    /// space between two adjacent encoded words is dropped, as the standard requires. Unknown character sets fall back to
    /// Latin-1, so a value is always shown.
    /// </summary>
    private static string? DecodeWords(string? value)
    {
        if (value is null || !value.Contains("=?", StringComparison.Ordinal))
        {
            return value;
        }

        string joined = Regex.Replace(value, @"(\?=)\s+(=\?)", "$1$2");
        return Regex.Replace(joined, @"=\?([^?\s]+)\?([QqBb])\?([^?\s]*)\?=", match =>
        {
            Encoding encoding = CharacterSet(match.Groups[1].Value);
            string text = match.Groups[2].Value.Equals("B", StringComparison.OrdinalIgnoreCase)
                ? DecodeBase64Word(match.Groups[3].Value, encoding)
                : DecodeQuotedWord(match.Groups[3].Value, encoding);
            return text;
        });
    }

    private static string DecodeQuotedWord(string text, Encoding encoding)
    {
        var bytes = new List<byte>();
        int position = 0;
        while (position < text.Length)
        {
            if (text[position] == '_')
            {
                bytes.Add((byte)' ');
                position++;
            }
            else if (text[position] == '=' && position + 2 < text.Length && byte.TryParse(text.AsSpan(position + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte hex))
            {
                bytes.Add(hex);
                position += 3;
            }
            else
            {
                bytes.Add((byte)text[position]);
                position++;
            }
        }

        return encoding.GetString(bytes.ToArray());
    }

    private static string DecodeBase64Word(string text, Encoding encoding)
    {
        try
        {
            return encoding.GetString(Convert.FromBase64String(text));
        }
        catch (FormatException)
        {
            return text;
        }
    }

    private static Encoding CharacterSet(string name)
    {
        try
        {
            return Encoding.GetEncoding(name);
        }
        catch (ArgumentException)
        {
            return Encoding.Latin1;
        }
    }

    private static void AddIfPresent(List<string> lines, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            lines.Add($"{label}: {value}");
        }
    }

    /// <summary>
    /// The hops, oldest first. Each <c>Received</c> header is added by one server, and the newest is at the top, so the
    /// list is read from the bottom. The delay is the time between one hop and the next.
    /// </summary>
    private static void AddRoute(List<string> lines, List<string> received)
    {
        if (received.Count == 0)
        {
            lines.Add("Route: no Received headers");
            return;
        }

        lines.Add("Route: " + received.Count + " hop(s), oldest first");
        DateTimeOffset? previous = null;
        var hops = received.AsEnumerable().Reverse().ToList();
        for (int i = 0; i < hops.Count && i < MaxListed; i++)
        {
            string value = hops[i];
            Match from = FromPattern().Match(value);
            Match by = ByPattern().Match(value);
            int semicolon = value.LastIndexOf(';');
            DateTimeOffset? time = null;
            if (semicolon >= 0 && DateTimeOffset.TryParse(value[(semicolon + 1)..].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTimeOffset parsed))
            {
                time = parsed;
            }

            string delay = previous is not null && time is not null
                ? " (+" + (time.Value - previous.Value).TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture) + " s)"
                : string.Empty;
            string when = time is null ? "time not given" : time.Value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
            lines.Add($"  {i + 1}. from {(from.Success ? from.Groups[1].Value : "?")} by {(by.Success ? by.Groups[1].Value : "?")}, {when}{delay}");
            if (time is not null)
            {
                previous = time;
            }
        }

        if (hops.Count > MaxListed)
        {
            lines.Add($"  ... and {hops.Count - MaxListed} more");
        }
    }

    private static void AddAuthentication(List<string> lines, List<(string Name, string Value)> fields)
    {
        foreach (var field in fields)
        {
            if (field.Name.Equals("Authentication-Results", StringComparison.OrdinalIgnoreCase))
            {
                AuthenticationResultsReader.Summary? summary = AuthenticationResultsReader.Parse(field.Value);
                if (summary is null)
                {
                    continue;
                }

                string checks = summary.Checks.Count == 0
                    ? "none"
                    : string.Join(", ", summary.Checks.Select(check => $"{check.Method}={check.Result}"));
                lines.Add($"Authentication results (by {summary.Server}): {checks}");
            }
        }

        string? spf = Value(fields, "Received-SPF");
        if (spf is not null)
        {
            string result = spf.Split([' ', '\t', ';'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "unknown";
            lines.Add("SPF result (Received-SPF): " + result);
        }
    }

    private static void AddNotes(List<string> lines, string? from, string? returnPath, string? replyTo, string? dkimDomain)
    {
        string? fromDomain = Domain(from);
        var notes = new List<string>();
        if (fromDomain is not null)
        {
            string? returnDomain = Domain(returnPath);
            if (returnDomain is not null && !Aligned(fromDomain, returnDomain))
            {
                notes.Add($"the Return-Path domain ({returnDomain}) is not the From domain ({fromDomain})");
            }

            string? replyDomain = Domain(replyTo);
            if (replyDomain is not null && !Aligned(fromDomain, replyDomain))
            {
                notes.Add($"the Reply-To domain ({replyDomain}) is not the From domain ({fromDomain})");
            }

            if (dkimDomain is not null && !Aligned(fromDomain, dkimDomain))
            {
                notes.Add($"the DKIM signing domain ({dkimDomain}) is not the From domain ({fromDomain})");
            }
        }

        foreach (string note in notes)
        {
            lines.Add("Note: " + note);
        }

        if (notes.Count == 0 && fromDomain is not null)
        {
            lines.Add("Note: the sender domains agree");
        }
    }

    /// <summary>Two domains are aligned when one is the other or a subdomain of it.</summary>
    private static bool Aligned(string first, string second) =>
        first.Equals(second, StringComparison.OrdinalIgnoreCase)
        || first.EndsWith("." + second, StringComparison.OrdinalIgnoreCase)
        || second.EndsWith("." + first, StringComparison.OrdinalIgnoreCase);

    /// <summary>The domain of the last address in a header value, such as <c>Name &lt;user@example.org&gt;</c>.</summary>
    private static string? Domain(string? value)
    {
        if (value is null)
        {
            return null;
        }

        Match match = DomainPattern().Match(value);
        return match.Success ? match.Groups[1].Value.TrimEnd('.').ToLowerInvariant() : null;
    }

    /// <summary>The value of a tag in a DKIM-Signature (<c>d=example.org;</c>).</summary>
    private static string? Tag(string dkim, string tag)
    {
        Match match = Regex.Match(dkim, @"(?:^|;)\s*" + tag + @"\s*=\s*([^;\s]+)");
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex(@"\bfrom\s+([^\s(;]+)", RegexOptions.IgnoreCase)]
    private static partial Regex FromPattern();

    [GeneratedRegex(@"\bby\s+([^\s(;]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ByPattern();

    [GeneratedRegex(@"@([A-Za-z0-9.-]+)")]
    private static partial Regex DomainPattern();
}

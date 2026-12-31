using iTerminal.Application.Formats.Mail;
using iTerminal.Application.Formats.Services;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// E-mail: a MIME message (.eml), an Apple Mail message (.emlx), an Outlook message (.msg) and an mbox mailbox. The text
/// is the headers, the body and the attachments' names; attachments are not opened. A single message's subject is the
/// title and its sender the author.
/// </summary>
public sealed class MailTextExtractor : ReaderTextExtractor
{
    public override IReadOnlyCollection<string> Extensions { get; } = [".eml", ".emlx", ".msg", ".mbox"];

    protected override DocumentTextResult Read(string extension, byte[] content)
    {
        if (extension == ".mbox")
        {
            return FromLines(MboxTextReader.Read(content));
        }

        IReadOnlyList<string> lines = extension switch
        {
            ".emlx" => EmlxReader.Read(content),
            ".msg" => OutlookMessageReader.Read(content),
            _ => MimeMessageReader.Read(content),
        };

        return FromLines(lines) with
        {
            Title = HeaderValue(lines, "Subject: "),
            Author = HeaderValue(lines, "From: "),
        };
    }

    /// <summary>A field of the header block, which is the lines before the first empty one.</summary>
    private static string HeaderValue(IReadOnlyList<string> lines, string label) =>
        lines.TakeWhile(line => line.Length > 0)
            .FirstOrDefault(line => line.StartsWith(label, StringComparison.Ordinal))?[label.Length..] ?? string.Empty;
}

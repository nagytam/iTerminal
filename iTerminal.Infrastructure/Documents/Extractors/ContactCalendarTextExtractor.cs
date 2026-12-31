using iTerminal.Application.Formats.Services;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>vCard contacts (.vcf) and iCalendar files (.ics), laid out as the viewer shows them, so folded and escaped values match.</summary>
public sealed class ContactCalendarTextExtractor : ReaderTextExtractor
{
    public override IReadOnlyCollection<string> Extensions { get; } = [".vcf", ".ics"];

    protected override DocumentTextResult Read(string extension, byte[] content) =>
        FromReader(extension == ".vcf" ? VCardTextReader.Read(content) : ICalendarTextReader.Read(content));
}

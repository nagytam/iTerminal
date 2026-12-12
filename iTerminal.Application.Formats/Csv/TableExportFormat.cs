namespace iTerminal.Application.Formats.Csv;

/// <summary>The formats the table viewers export rows in. CSV comes first, so Enter in the format prompt picks it.</summary>
public enum TableExportFormat
{
    Csv,
    Json,
    Xml,
}

/// <summary>
/// A format as a choice in the format prompt. It is a reference type on purpose: a cancelled selection comes back as null, and an enum
/// would come back as its default value (CSV) instead.
/// </summary>
public sealed record TableExportChoice(TableExportFormat Format);

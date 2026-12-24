namespace iTerminal.Application.Formats.Qif;

/// <summary>A QIF file: its sections in file order. A section starts at a <c>!</c> header and holds the records under it.</summary>
public sealed record QifDocument(IReadOnlyList<QifSection> Sections);

/// <summary>A section such as <c>Type:Bank</c>, <c>Account</c>, <c>Cat</c> or <c>Option:AutoSwitch</c>, and its records.</summary>
public sealed record QifSection(string Header, IReadOnlyList<QifRecord> Records)
{
    /// <summary>The name after <c>Type:</c>, such as <c>Bank</c> or <c>CCard</c>; the header itself when it has no type.</summary>
    public string Type => Header.StartsWith("Type:", StringComparison.OrdinalIgnoreCase) ? Header[5..] : Header;

    private static readonly string[] ListTypes = ["Cat", "Class", "Security", "Prices"];

    /// <summary>True for a transaction list: a <c>Type:</c> section that is not a category, class, security or price list.</summary>
    public bool IsTransactionList => Header.StartsWith("Type:", StringComparison.OrdinalIgnoreCase) && !ListTypes.Contains(Type, StringComparer.OrdinalIgnoreCase);
}

/// <summary>One record, ended by <c>^</c>: its fields in file order, each a one-letter code and its text.</summary>
public sealed record QifRecord(IReadOnlyList<QifField> Fields)
{
    /// <summary>The text of the first field with this code, or null when the record has none.</summary>
    public string? First(char code) => Fields.Where(field => field.Code == code).Select(field => (string?)field.Value).FirstOrDefault();

    /// <summary>The text of every field with this code, in order (addresses, split lines).</summary>
    public IEnumerable<string> All(char code) => Fields.Where(field => field.Code == code).Select(field => field.Value);
}

/// <summary>One line of a record: its code letter (D, T, P, L, ...) and the text after it.</summary>
public readonly record struct QifField(char Code, string Value);

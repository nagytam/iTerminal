using System.Text;

namespace iTerminal.Application.Formats.Dbf;

/// <summary>A field of a dBase table: its name, its type letter, and its width in bytes.</summary>
public sealed record DbfField(string Name, char Type, int Length, int DecimalCount);

/// <summary>
/// A dBase table (dBase III and IV, Visual FoxPro) read into its field names and rows. Every value is text: a date reads as
/// <c>2026-03-05</c>, a logical as <c>true</c> or <c>false</c>, an empty value as nothing. A memo field's text lives in a
/// separate <c>.dbt</c> file, which is not read, so a memo shows as <c>(memo)</c>. The bytes are read by
/// <c>IDbfDocumentParser</c>, which lives in <c>iTerminal.Application.Formats</c>.
/// </summary>
/// <param name="Version">The first header byte, which names the dBase variant.</param>
/// <param name="LastUpdated">The date the table was last written, or null when the header holds no valid date.</param>
/// <param name="Fields">The columns, in record order.</param>
/// <param name="Rows">The live records (deleted ones are not kept), as text, one value per field.</param>
/// <param name="DeletedCount">Records marked deleted, which are not in <paramref name="Rows"/>.</param>
/// <param name="CodePage">The code page the text was read with, from the header's language driver byte.</param>
/// <param name="Truncated">True when the table had more than <see cref="MaxRows"/> records and only the first were read.</param>
public sealed record DbfDocument(
    int Version,
    DateOnly? LastUpdated,
    IReadOnlyList<DbfField> Fields,
    IReadOnlyList<string[]> Rows,
    int DeletedCount,
    Encoding CodePage,
    bool Truncated)
{
    /// <summary>The most records read; a larger table keeps its first records and says so.</summary>
    public const int MaxRows = 500_000;
}

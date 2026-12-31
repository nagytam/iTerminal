namespace iTerminal.Application.Formats.Office;

/// <summary>The three Office families the editor opens.</summary>
public enum OfficeKind
{
    /// <summary>A Word document: its body paragraphs, one per row.</summary>
    Word,

    /// <summary>An Excel workbook: one section per sheet, its cells as rows and columns.</summary>
    Spreadsheet,

    /// <summary>A PowerPoint presentation: one section per slide, its text paragraphs as rows.</summary>
    Presentation,
}

/// <summary>
/// An editable view of an Office Open XML document, as sections of rows and columns of text. Word and PowerPoint have one column: a row
/// is a paragraph. Excel's rows and columns are its cells. Only the text changes; the rest of the package (styles, tables, pictures,
/// charts, formulas that are not edited) is written back as it was read.
/// <para>Indexes are zero-based. Implementations are not thread-safe: one thread at a time.</para>
/// </summary>
public interface IOfficeDocument : IDisposable
{
    OfficeKind Kind { get; }

    /// <summary>The sections: Word's body, Excel's sheets, PowerPoint's slides. A presentation may have none.</summary>
    IReadOnlyList<string> SectionNames { get; }

    int RowCount(int section);

    int ColumnCount(int section);

    /// <summary>The text shown in a cell: a formula's cached value, or <c>=formula</c> when it has none.</summary>
    string GetText(int section, int row, int column);

    /// <summary>The text an edit starts from: a cell's formula where it has one, otherwise <see cref="GetText"/>.</summary>
    string GetEditText(int section, int row, int column) => GetText(section, row, column);

    /// <summary>
    /// Replaces the text of a cell or paragraph. An Excel text that starts with <c>=</c> becomes a formula, and one that starts with an
    /// apostrophe is kept as text. A cell that cannot be changed safely throws <see cref="InvalidOperationException"/>.
    /// </summary>
    void SetText(int section, int row, int column, string text);

    /// <summary>True when rows can be added and removed (Word and PowerPoint). An Excel sheet keeps its grid.</summary>
    bool CanInsertRows { get; }

    /// <summary>Adds an empty paragraph after a row.</summary>
    void InsertRowAfter(int section, int row);

    /// <summary>Removes a paragraph. The last one of a text body is cleared rather than removed, since a body keeps one.</summary>
    void DeleteRow(int section, int row);

    /// <summary>The document as a package, ready to write to the file.</summary>
    byte[] Save();
}

/// <summary>Opens Office documents for the editor, choosing the implementation by the file's kind.</summary>
public static class OfficeDocuments
{
    /// <summary>The kind of an editable Office file, by its extension; null for any other file.</summary>
    public static OfficeKind? KindOf(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".docx" or ".docm" or ".dotx" or ".dotm" => OfficeKind.Word,
        ".xlsx" or ".xlsm" or ".xltx" or ".xltm" => OfficeKind.Spreadsheet,
        ".pptx" or ".pptm" or ".potx" or ".potm" or ".ppsx" or ".ppsm" => OfficeKind.Presentation,
        _ => null,
    };

    /// <summary>Opens the package from its bytes. A damaged package throws <see cref="InvalidDataException"/>.</summary>
    public static IOfficeDocument Open(byte[] content, OfficeKind kind)
    {
        MemoryStream stream = new();
        stream.Write(content);
        stream.Position = 0;
        try
        {
            return kind switch
            {
                OfficeKind.Word => new WordOfficeDocument(stream),
                OfficeKind.Spreadsheet => new SpreadsheetOfficeDocument(stream),
                _ => new PresentationOfficeDocument(stream),
            };
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}

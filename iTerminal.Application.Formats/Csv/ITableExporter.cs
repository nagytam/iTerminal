namespace iTerminal.Application.Formats.Csv;

/// <summary>Writes a table's rows in one of the export formats, and names the exported file. The implementation lives in iTerminal.Application.Formats.</summary>
public interface ITableExporter
{
    /// <summary>The text of the table in the given format.</summary>
    string Build(TableExportFormat format, IReadOnlyList<string> headers, IEnumerable<string[]> rows);

    /// <summary>The file extension of the format, with its dot.</summary>
    string Extension(TableExportFormat format);

    /// <summary>The name with the extension of the format, replacing any extension it already has.</summary>
    string WithExtension(string name, TableExportFormat format);
}

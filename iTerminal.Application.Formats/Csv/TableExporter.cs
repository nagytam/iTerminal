using iTerminal.Application.Formats.Csv;

namespace iTerminal.Application.Formats.Csv;

/// <summary>Writes a table as CSV, JSON or XML, behind <see cref="ITableExporter"/>.</summary>
public sealed class TableExporter : ITableExporter
{
    public string Build(TableExportFormat format, IReadOnlyList<string> headers, IEnumerable<string[]> rows) =>
        TableExport.Build(format, headers, rows);

    public string Extension(TableExportFormat format) => TableExport.Extension(format);

    public string WithExtension(string name, TableExportFormat format) => TableExport.WithExtension(name, format);
}

using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// An Excel workbook: each sheet is a section, its cells are rows and columns. Cells are written in place by their address, so the
/// sheet keeps its layout. Text is written as an inline string, so the shared string table is left as it was. Numbers and TRUE/FALSE are
/// written as values; a text that starts with <c>=</c> becomes a formula that Excel recalculates on open. Rows are not inserted or
/// removed: the grid keeps its shape, with one empty row and column past the last used one to type into.
/// </summary>
internal sealed class SpreadsheetOfficeDocument : IOfficeDocument
{
    private readonly MemoryStream _stream;
    private readonly SpreadsheetDocument _document;
    private readonly List<string> _names = [];
    private readonly List<SheetData> _data = [];

    /// <summary>Takes ownership of the stream, which holds the package.</summary>
    public SpreadsheetOfficeDocument(MemoryStream stream)
    {
        _stream = stream;
        _document = SpreadsheetDocument.Open(stream, true);
        WorkbookPart workbook = _document.WorkbookPart ?? throw new InvalidDataException("The workbook has no workbook part.");
        foreach (Sheet sheet in workbook.Workbook?.Sheets?.Elements<Sheet>() ?? [])
        {
            if (sheet.Id?.Value is { } id && workbook.GetPartById(id) is WorksheetPart part)
            {
                _names.Add(sheet.Name?.Value ?? "Sheet");
                _data.Add(EnsureSheetData(part.Worksheet ?? throw new InvalidDataException("A sheet has no worksheet.")));
            }
        }

        if (_data.Count == 0)
        {
            throw new InvalidDataException("The workbook has no sheet.");
        }
    }

    public OfficeKind Kind => OfficeKind.Spreadsheet;

    public IReadOnlyList<string> SectionNames => _names;

    public bool CanInsertRows => false;

    /// <summary>The last used row, plus one empty row to type into.</summary>
    public int RowCount(int section) => _data[section].Elements<Row>().Select(row => (int)(row.RowIndex?.Value ?? 0)).DefaultIfEmpty(0).Max() + 1;

    /// <summary>The last used column, plus one empty column to type into.</summary>
    public int ColumnCount(int section)
    {
        int last = -1;
        foreach (Cell cell in _data[section].Elements<Row>().SelectMany(row => row.Elements<Cell>()))
        {
            last = Math.Max(last, OfficeTextRenderer.ColumnIndex(cell.CellReference?.Value));
        }

        return last + 2;
    }

    public string GetText(int section, int row, int column)
    {
        Cell? cell = FindRow(_data[section], row + 1) is { } found ? FindCell(found, column) : null;
        return cell is null ? string.Empty : CellText(cell);
    }

    public void SetText(int section, int row, int column, string text)
    {
        SheetData data = _data[section];
        Row target = FindRow(data, row + 1) ?? InsertRow(data, row + 1);
        Cell cell = FindCell(target, column) ?? InsertCell(target, row + 1, column);

        // The cell's value, formula and type are replaced as a whole; its style (the number format, the fill) stays.
        foreach (OpenXmlElement child in cell.ChildElements.ToList())
        {
            child.Remove();
        }
        cell.DataType = null;

        if (text.Length == 0)
        {
            return;
        }

        if (text.Length > 1 && text[0] == '=')
        {
            cell.CellFormula = new CellFormula(text[1..]);
            Workbook workbook = _document.WorkbookPart?.Workbook ?? throw new InvalidDataException("The workbook has no workbook element.");
            workbook.CalculationProperties ??= new CalculationProperties();
            workbook.CalculationProperties.FullCalculationOnLoad = true;
            return;
        }

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number))
        {
            cell.CellValue = new CellValue(number.ToString("R", CultureInfo.InvariantCulture));
            return;
        }

        if (text.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || text.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
        {
            cell.DataType = CellValues.Boolean;
            cell.CellValue = new CellValue(text.Equals("TRUE", StringComparison.OrdinalIgnoreCase) ? "1" : "0");
            return;
        }

        cell.DataType = CellValues.InlineString;
        InlineString inline = new();
        inline.AppendChild(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        cell.InlineString = inline;
    }

    public void InsertRowAfter(int section, int row) => throw new NotSupportedException("A sheet keeps its grid; type into the empty row below instead.");

    public void DeleteRow(int section, int row) => throw new NotSupportedException("A sheet keeps its grid; clear the cells instead.");

    public byte[] Save()
    {
        using MemoryStream output = new();
        _document.Clone(output);
        return output.ToArray();
    }

    public void Dispose()
    {
        _document.Dispose();
        _stream.Dispose();
    }

    private string CellText(Cell cell)
    {
        if (cell.DataType?.Value == CellValues.SharedString
            && int.TryParse(cell.CellValue?.InnerText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index)
            && _document.WorkbookPart?.SharedStringTablePart?.SharedStringTable?.Elements<SharedStringItem>().ElementAtOrDefault(index) is { } item)
        {
            return item.InnerText;
        }

        if (cell.DataType?.Value == CellValues.InlineString)
        {
            return cell.InlineString?.InnerText ?? string.Empty;
        }

        if (cell.DataType?.Value == CellValues.Boolean)
        {
            return cell.CellValue?.InnerText == "1" ? "TRUE" : "FALSE";
        }

        // A formula shows the value it was last calculated to; one that was never calculated shows the formula itself.
        if (cell.CellValue is { } value)
        {
            return value.InnerText;
        }

        return cell.CellFormula?.InnerText is { Length: > 0 } formula ? "=" + formula : string.Empty;
    }

    private static SheetData EnsureSheetData(Worksheet worksheet)
    {
        if (worksheet.GetFirstChild<SheetData>() is { } existing)
        {
            return existing;
        }

        // The sheet data follows the elements that come before it in the schema; a sheet with none of them gets it first.
        SheetData data = new();
        OpenXmlElement? before = worksheet.ChildElements.LastOrDefault(child => child is SheetProperties or SheetDimension or SheetViews or SheetFormatProperties or Columns);
        if (before is null)
        {
            worksheet.PrependChild(data);
        }
        else
        {
            before.InsertAfterSelf(data);
        }

        return data;
    }

    private static Row? FindRow(SheetData data, int number) => data.Elements<Row>().FirstOrDefault(row => row.RowIndex?.Value == (uint)number);

    private static Cell? FindCell(Row row, int column) => row.Elements<Cell>().FirstOrDefault(cell => OfficeTextRenderer.ColumnIndex(cell.CellReference?.Value) == column);

    private static Row InsertRow(SheetData data, int number)
    {
        Row row = new() { RowIndex = (uint)number };
        Row? before = data.Elements<Row>().LastOrDefault(existing => existing.RowIndex?.Value < (uint)number);
        if (before is null)
        {
            data.PrependChild(row);
        }
        else
        {
            before.InsertAfterSelf(row);
        }

        return row;
    }

    private static Cell InsertCell(Row row, int number, int column)
    {
        Cell cell = new() { CellReference = OfficeTextRenderer.ColumnName(column) + number };
        Cell? before = row.Elements<Cell>().LastOrDefault(existing => OfficeTextRenderer.ColumnIndex(existing.CellReference?.Value) < column);
        if (before is null)
        {
            row.PrependChild(cell);
        }
        else
        {
            before.InsertAfterSelf(cell);
        }

        return cell;
    }
}

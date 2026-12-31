using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Text = DocumentFormat.OpenXml.Spreadsheet.Text;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// An Excel workbook: each sheet is a section, its cells are rows and columns. Cells are written in place by their address, so the
/// sheet keeps its layout. Text is written as an inline string, so the shared string table is left as it was. Plain numbers and TRUE/FALSE
/// are written as values (a leading zero, more than 15 digits or a leading apostrophe keeps text); a text that starts with <c>=</c>
/// becomes a formula. Excel recalculates on open. Rows are not inserted or
/// removed: the grid keeps its shape, with one empty row and column past the last used one to type into.
/// </summary>
internal sealed partial class SpreadsheetOfficeDocument : IOfficeDocument
{
    private readonly MemoryStream _stream;
    private readonly SpreadsheetDocument _document;
    private readonly List<string> _names = [];
    private readonly List<SheetData> _data = [];
    private readonly List<Dictionary<int, Row>> _rows = [];
    private readonly List<(int Row, int Column)> _used = [];
    private readonly string[] _shared;
    private readonly bool _hasFormulas;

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

        _shared = [.. workbook.SharedStringTablePart?.SharedStringTable?.Elements<SharedStringItem>()
            .Select(item => string.Concat(item.Descendants<Text>().Where(text => text.Parent is not PhoneticRun).Select(text => text.Text))) ?? []];
        foreach (SheetData data in _data)
        {
            _rows.Add(Index(data, out (int, int) used));
            _used.Add(used);
        }
        _hasFormulas = _data.Exists(data => data.Descendants<CellFormula>().Any());
    }

    public OfficeKind Kind => OfficeKind.Spreadsheet;

    public IReadOnlyList<string> SectionNames => _names;

    public bool CanInsertRows => false;

    /// <summary>The last used row, plus one empty row to type into.</summary>
    public int RowCount(int section) => _used[section].Row + 1;

    /// <summary>The last used column, plus one empty column to type into.</summary>
    public int ColumnCount(int section) => _used[section].Column + 2;

    public string GetText(int section, int row, int column) => Find(section, row, column) is { } cell ? CellText(cell) : string.Empty;

    public string GetEditText(int section, int row, int column) =>
        Find(section, row, column) is { CellFormula.InnerText: { Length: > 0 } formula } ? "=" + formula : GetText(section, row, column);

    public void SetText(int section, int row, int column, string text)
    {
        text = TextSplicer.Printable(text);
        Cell? existing = Find(section, row, column);
        if (existing is null && text.Length == 0)
        {
            return;
        }

        // Other cells are calculated from a shared or array formula's first cell; replacing it alone would damage the sheet.
        if (existing?.CellFormula?.FormulaType?.Value is { } type && type != CellFormulaValues.Normal)
        {
            throw new InvalidOperationException(iConsole.Localization.UiText.Get("Office.SharedFormula", "This cell is part of a shared or array formula; edit it in Excel."));
        }

        if (!_rows[section].TryGetValue(row + 1, out Row? target))
        {
            _rows[section][row + 1] = target = InsertRow(_data[section], row + 1);
        }
        Cell cell = existing ?? InsertCell(target, row + 1, column);
        bool hadFormula = cell.CellFormula is not null;
        _used[section] = (Math.Max(_used[section].Row, row + 1), Math.Max(_used[section].Column, column));

        // The cell's value, formula and type are replaced as a whole; its style (the number format, the fill) stays.
        foreach (OpenXmlElement child in cell.ChildElements.ToList())
        {
            child.Remove();
        }
        cell.DataType = null;

        WorkbookPart part = _document.WorkbookPart!;
        bool formula = text.Length > 1 && text[0] == '=';
        if (hadFormula && part.CalculationChainPart is { } chain)
        {
            // The calculation chain lists the formula cells; Excel rebuilds it, but reports a stale one as damage.
            part.DeletePart(chain);
        }

        if (formula || hadFormula || _hasFormulas)
        {
            Workbook workbook = part.Workbook ?? throw new InvalidDataException("The workbook has no workbook element.");
            workbook.CalculationProperties ??= new CalculationProperties();
            workbook.CalculationProperties.FullCalculationOnLoad = true;
        }

        if (text.Length == 0)
        {
            return;
        }

        if (formula)
        {
            cell.CellFormula = new CellFormula(text[1..]);
        }
        else if (IsNumber(text))
        {
            cell.CellValue = new CellValue(text);
        }
        else if (text.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || text.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
        {
            cell.DataType = CellValues.Boolean;
            cell.CellValue = new CellValue(text.Equals("TRUE", StringComparison.OrdinalIgnoreCase) ? "1" : "0");
        }
        else
        {
            cell.DataType = CellValues.InlineString;
            InlineString inline = new();
            inline.AppendChild(new Text(text[0] == '\'' ? text[1..] : text) { Space = SpaceProcessingModeValues.Preserve });
            cell.InlineString = inline;
        }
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
            && index >= 0 && index < _shared.Length)
        {
            return _shared[index];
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

    private Cell? Find(int section, int row, int column) =>
        _rows[section].TryGetValue(row + 1, out Row? found)
            ? found.Elements<Cell>().FirstOrDefault(cell => OfficeTextRenderer.ColumnIndex(cell.CellReference?.Value) == column)
            : null;

    /// <summary>The rows by number, and the last used row and column. A row or cell written without its address is given it.</summary>
    private static Dictionary<int, Row> Index(SheetData data, out (int Row, int Column) used)
    {
        Dictionary<int, Row> rows = [];
        int number = 0;
        int lastColumn = -1;
        foreach (Row row in data.Elements<Row>())
        {
            number = (int)(row.RowIndex?.Value ?? (uint)(number + 1));
            row.RowIndex = (uint)number;
            rows.TryAdd(number, row);
            int column = -1;
            foreach (Cell cell in row.Elements<Cell>())
            {
                if (cell.CellReference?.Value is null)
                {
                    cell.CellReference = OfficeTextRenderer.ColumnName(column + 1) + number;
                }
                column = OfficeTextRenderer.ColumnIndex(cell.CellReference?.Value);
                lastColumn = Math.Max(lastColumn, column);
            }
        }

        used = (rows.Count == 0 ? 0 : rows.Keys.Max(), lastColumn);
        return rows;
    }

    /// <summary>A number written the plain way, which a double holds without changing it: a code such as 007 stays text.</summary>
    private static bool IsNumber(string text) =>
        PlainNumber().Match(text) is { Success: true } match
        && match.Groups["mantissa"].Value.Replace(".", string.Empty, StringComparison.Ordinal).TrimStart('0').Length <= 15
        && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
        && double.IsFinite(number);

    [GeneratedRegex(@"^-?(?<mantissa>(0|[1-9][0-9]*)(\.[0-9]+)?|\.[0-9]+)([eE][+-]?[0-9]+)?\z", RegexOptions.ExplicitCapture, 1000)]
    private static partial Regex PlainNumber();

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

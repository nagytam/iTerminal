using iTerminal.Application.Formats.Office;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A question the editor asks with a y/n in the status line, waiting for the answer.</summary>
public enum OfficePending
{
    None,

    /// <summary>Removes the current paragraph, or clears the current cell of a sheet.</summary>
    DeleteRow,

    /// <summary>Closes the editor with changes that are not saved.</summary>
    Discard,
}

/// <summary>
/// F4 on a Word, Excel or PowerPoint file: the document as rows of text in a grid-like view, with the cursor on one cell or paragraph.
/// Arrows move, Enter edits the text, Ins adds a paragraph, Del removes one (or clears a cell), F2 saves. The file is read and written on
/// background tasks; the editor refuses edits while a save is running.
/// </summary>
public sealed class OfficeEditorModel : ObservableModel, IDisposable
{
    public const string Footer = "Arrows move  Ctrl+PgUp/PgDn sheet  Enter edit  Ins add  Del delete  F2 save  Esc close";

    private const int ColumnWidth = 16;
    private const int VisibleColumns = 6;

    private readonly string _path;
    private Task<IOfficeDocument>? _open;
    private Task? _save;
    private IOfficeDocument? _document;
    private int _section;
    private int _row;
    private int _column;
    private int _top;
    private int _firstColumn;
    private int _height = 20;
    private bool _dirty;
    private OfficePending _pending;
    private string _heading = "Opening…";
    private string _status = string.Empty;
    private IReadOnlyList<string> _lines = [];

    public OfficeEditorModel(string path)
    {
        _path = path;
        _open = Task.Run(() => OfficeDocuments.Open(File.ReadAllBytes(path), OfficeDocuments.KindOf(path) ?? throw new NotSupportedException("Not an Office file.")));
    }

    public string Heading { get => _heading; private set => Set(ref _heading, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public IReadOnlyList<string> Lines
    {
        get => _lines;
        private set
        {
            _lines = value;
            OnPropertyChanged(nameof(Lines));
        }
    }

    /// <summary>True once the file is read and shown.</summary>
    public bool IsReady => _document is not null;

    public bool IsDirty => _dirty;

    public OfficePending Pending => _pending;

    private bool Saving => _save is not null;

    private int SectionCount => _document?.SectionNames.Count ?? 0;

    private int RowCount => _document is null || _section >= SectionCount ? 0 : _document.RowCount(_section);

    private int ColumnCount => _document is null || _section >= SectionCount ? 0 : _document.ColumnCount(_section);

    /// <summary>True when the cursor is on a cell or paragraph that can be edited.</summary>
    public bool CanEdit => _document is not null && RowCount > 0 && !Saving;

    /// <summary>The text under the cursor, as the editor shows it.</summary>
    public string CurrentText => CanEdit ? _document!.GetText(_section, _row, _column) : string.Empty;

    /// <summary>Where the cursor is, in the words of the kind: a cell address, a paragraph number, or a slide and its paragraph.</summary>
    public string Address => _document?.Kind switch
    {
        OfficeKind.Spreadsheet => $"{OfficeTextRenderer.ColumnName(_column)}{_row + 1}",
        OfficeKind.Presentation => $"Slide {_section + 1}, paragraph {_row + 1}",
        OfficeKind.Word => $"Paragraph {_row + 1}",
        _ => string.Empty,
    };

    /// <summary>Takes the file read in the background, and the result of a save, once each is done. Called on idle.</summary>
    public void Tick()
    {
        if (_open is { IsCompleted: true } opened)
        {
            _open = null;
            if (opened.IsCompletedSuccessfully)
            {
                _document = opened.Result;
                if (SectionCount == 0)
                {
                    Status = "This presentation has no slides.";
                }
                Render();
            }
            else
            {
                Heading = $"{Path.GetFileName(_path)}  could not be opened: {opened.Exception?.GetBaseException().Message ?? "cancelled"}";
            }
        }

        if (_save is { IsCompleted: true } saved)
        {
            _save = null;
            if (saved.IsCompletedSuccessfully)
            {
                _dirty = false;
                Status = "Saved.";
            }
            else
            {
                Status = $"Could not save: {saved.Exception?.GetBaseException().Message ?? "cancelled"}";
            }
            Render();
        }
    }

    /// <summary>The height of the lines area, in rows. A sheet keeps one row of it for the column letters.</summary>
    public void Resize(int height)
    {
        if (height > 0 && height != _height)
        {
            _height = height;
            Render();
        }
    }

    /// <summary>Moves the cursor, keeping it inside the document.</summary>
    public void Move(int rows, int columns)
    {
        if (!CanEdit)
        {
            return;
        }

        _row = Math.Clamp(_row + rows, 0, RowCount - 1);
        _column = Math.Clamp(_column + columns, 0, Math.Max(0, ColumnCount - 1));
        Render();
    }

    /// <summary>Home or End: the first or the last row of the section.</summary>
    public void JumpRow(bool toEnd)
    {
        if (!CanEdit)
        {
            return;
        }

        _row = toEnd ? RowCount - 1 : 0;
        Render();
    }

    /// <summary>Ctrl+PgUp and Ctrl+PgDn: the previous or the next sheet or slide, wrapping round.</summary>
    public void Section(int step)
    {
        if (SectionCount == 0 || Saving)
        {
            return;
        }

        _section = (_section + step + SectionCount) % SectionCount;
        (_row, _column, _top, _firstColumn) = (0, 0, 0, 0);
        Render();
    }

    /// <summary>Writes new text to the cell or paragraph under the cursor. False when it is not changed or cannot be edited.</summary>
    public bool SetCurrent(string text)
    {
        if (!CanEdit || text == CurrentText)
        {
            return false;
        }

        _document!.SetText(_section, _row, _column, text);
        _dirty = true;
        Status = string.Empty;
        Render();
        return true;
    }

    /// <summary>Ins: adds an empty paragraph after the current one, where the kind has paragraphs (Word and PowerPoint).</summary>
    public void InsertRow()
    {
        if (Saving)
        {
            return;
        }

        if (!CanEdit || _document?.CanInsertRows != true)
        {
            Status = _document?.CanInsertRows == true ? "This slide has no text to add to." : "A sheet keeps its grid; type into the empty row below.";
            return;
        }

        _document.InsertRowAfter(_section, _row);
        _row++;
        _dirty = true;
        Status = "Paragraph added.";
        Render();
    }

    /// <summary>Del: asks before a paragraph is removed, or a sheet cell cleared.</summary>
    public void AskDelete()
    {
        if (!CanEdit)
        {
            return;
        }

        _pending = OfficePending.DeleteRow;
        Status = _document!.CanInsertRows ? $"Delete paragraph {_row + 1}? y/n" : $"Clear {Address}? y/n";
    }

    /// <summary>Esc with changes not saved: asks before the editor closes.</summary>
    public void AskDiscard()
    {
        _pending = OfficePending.Discard;
        Status = "Discard unsaved changes? y/n";
    }

    /// <summary>Answers the question asked. Returns what it was about, so the dialog can close on a discard.</summary>
    public OfficePending Answer(bool yes)
    {
        OfficePending asked = _pending;
        _pending = OfficePending.None;
        if (!yes)
        {
            Status = string.Empty;
            return asked;
        }

        switch (asked)
        {
            case OfficePending.DeleteRow when CanEdit:
                if (_document!.CanInsertRows)
                {
                    _document.DeleteRow(_section, _row);
                    Status = "Paragraph deleted.";
                    _row = Math.Min(_row, RowCount - 1);
                }
                else
                {
                    _document.SetText(_section, _row, _column, string.Empty);
                    Status = "Cell cleared.";
                }
                _dirty = true;
                Render();
                break;
        }

        return asked;
    }

    /// <summary>F2: writes the document to its file. The write runs in the background; edits wait until it is done.</summary>
    public void Save()
    {
        if (_document is null || Saving)
        {
            return;
        }

        Status = "Saving…";
        IOfficeDocument document = _document;
        _save = Task.Run(() => WriteAtomically(_path, document.Save()));
    }

    public void Dispose()
    {
        _save?.Wait(TimeSpan.FromSeconds(5));
        _document?.Dispose();
        _document = null;
    }

    /// <summary>Writes beside the file and replaces it, so a failed write leaves the file as it was.</summary>
    private static void WriteAtomically(string path, byte[] bytes)
    {
        string temp = Path.Combine(Path.GetDirectoryName(path)!, "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, path, true);
        }
        catch
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
            throw;
        }
    }

    /// <summary>Lays out the lines: a sheet as a grid with its column letters, a text as one paragraph per line, with the cursor marked.</summary>
    private void Render()
    {
        if (_document is null)
        {
            Lines = [];
            return;
        }

        string name = Path.GetFileName(_path) + (_dirty ? " *" : string.Empty);
        string section = _document.Kind == OfficeKind.Word ? string.Empty : _document.SectionNames.ElementAtOrDefault(_section) ?? string.Empty;
        string place = string.Join("  ", new[] { name, section, Address }.Where(part => part.Length > 0));
        Heading = RowCount == 0 ? place : $"{place}: {Display(CurrentText, 80)}";

        if (RowCount == 0)
        {
            Lines = [_document.Kind == OfficeKind.Presentation ? "(no text on this slide)" : "(empty)"];
            return;
        }

        bool grid = _document.Kind == OfficeKind.Spreadsheet;
        int visible = Math.Max(1, _height - (grid ? 1 : 0));
        if (_row < _top)
        {
            _top = _row;
        }
        if (_row >= _top + visible)
        {
            _top = _row - visible + 1;
        }
        _top = Math.Clamp(_top, 0, Math.Max(0, RowCount - 1));

        List<string> lines = [];
        if (grid)
        {
            if (_column < _firstColumn)
            {
                _firstColumn = _column;
            }
            if (_column >= _firstColumn + VisibleColumns)
            {
                _firstColumn = _column - VisibleColumns + 1;
            }
            _firstColumn = Math.Clamp(_firstColumn, 0, Math.Max(0, ColumnCount - 1));
            int columns = Math.Min(VisibleColumns, ColumnCount - _firstColumn);

            lines.Add("     " + string.Concat(Enumerable.Range(_firstColumn, columns).Select(c => Pad(OfficeTextRenderer.ColumnName(c), ColumnWidth))));
            for (int row = _top; row < Math.Min(RowCount, _top + visible); row++)
            {
                string cells = string.Concat(Enumerable.Range(_firstColumn, columns)
                    .Select(c => Pad(Display(_document.GetText(_section, row, c), ColumnWidth), ColumnWidth)));
                lines.Add($"{(row == _row ? '>' : ' ')}{row + 1,4} {cells}");
            }
        }
        else
        {
            for (int row = _top; row < Math.Min(RowCount, _top + visible); row++)
            {
                lines.Add($"{(row == _row ? '>' : ' ')}{row + 1,4}  {Display(_document.GetText(_section, row, 0), int.MaxValue)}");
            }
        }

        Lines = lines;
    }

    /// <summary>A text on one line, with the line breaks and tabs a cell or paragraph may hold made into spaces, and cut to a width.</summary>
    private static string Display(string text, int width)
    {
        string flat = text.ReplaceLineEndings(" ").Replace('\t', ' ');
        return flat.Length <= width ? flat : string.Concat(flat.AsSpan(0, Math.Max(0, width - 1)), "…");
    }

    private static string Pad(string text, int width) => text.Length >= width ? text[..(width - 1)] + " " : text.PadRight(width);
}

using iConsole.Localization;
using iTerminal.Application.Formats.Office;
using iTerminal.Application.Formats.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A question the editor asks with a y/n in the status line, waiting for the answer.</summary>
public enum OfficePending
{
    None,

    /// <summary>Removes the current paragraph, or clears the current cell of a sheet.</summary>
    DeleteRow,

    /// <summary>Saves over a file that another program changed since it was read.</summary>
    Overwrite,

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
    private const int ColumnWidth = 16;
    private const char TabMark = '⇥';
    private const char BreakMark = '↵';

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
    private int _width = 102;
    private (DateTime Written, long Length) _stamp;
    private bool _dirty;
    private OfficePending _pending;
    private string _heading = UiText.Get("Office.Opening", "Opening…");
    private string _status = string.Empty;
    private IReadOnlyList<string> _lines = [];

    public OfficeEditorModel(string path)
    {
        _path = path;
        _open = Task.Run(() =>
        {
            // Stamped before the read, so a change made while reading is noticed at the save.
            _stamp = Stamp(path);
            return OfficeDocuments.Open(File.ReadAllBytes(path), OfficeDocuments.KindOf(path) ?? throw new NotSupportedException("Not an Office file."));
        });
    }

    /// <summary>The key hints under the document.</summary>
    public string Footer { get; } = UiText.Get("Office.Footer", "Enter edit  Ins add  Del delete  Ctrl+PgUp/Dn sheet  F2 save  Esc close");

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

    /// <summary>True while a save is being written; the editor stays open until it is done.</summary>
    public bool Saving => _save is not null;

    private int SectionCount => _document?.SectionNames.Count ?? 0;

    private int RowCount => _document is null || _section >= SectionCount ? 0 : _document.RowCount(_section);

    private int ColumnCount => _document is null || _section >= SectionCount ? 0 : _document.ColumnCount(_section);

    /// <summary>True when the cursor is on a cell or paragraph that can be edited.</summary>
    public bool CanEdit => _document is not null && RowCount > 0 && !Saving;

    /// <summary>The text under the cursor, as the editor shows it.</summary>
    public string CurrentText => CanEdit ? _document!.GetText(_section, _row, _column) : string.Empty;

    /// <summary>The text Enter starts from: a cell's formula where it has one, with tabs and line breaks shown as marks.</summary>
    public string EditText => CanEdit ? _document!.GetEditText(_section, _row, _column).Replace('\t', TabMark).Replace('\n', BreakMark) : string.Empty;

    /// <summary>Where the cursor is, in the words of the kind: a cell address, a paragraph number, or a slide and its paragraph.</summary>
    public string Address => _document?.Kind switch
    {
        OfficeKind.Spreadsheet => $"{OfficeTextRenderer.ColumnName(_column)}{_row + 1}",
        OfficeKind.Presentation => Format("Office.AddressSlide", "Slide {0}, paragraph {1}", _section + 1, _row + 1),
        OfficeKind.Word => Format("Office.AddressParagraph", "Paragraph {0}", _row + 1),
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
                    Status = UiText.Get("Office.NoSlides", "This presentation has no slides.");
                }
                Render();
            }
            else
            {
                Heading = Format("Office.OpenFailed", "{0}  could not be opened: {1}", Path.GetFileName(_path), opened.Exception?.GetBaseException().Message);
            }
        }

        if (_save is { IsCompleted: true } saved)
        {
            _save = null;
            if (saved.IsCompletedSuccessfully)
            {
                _dirty = false;
                Status = UiText.Get("Office.Saved", "Saved.");
            }
            else
            {
                Status = Format("Office.SaveFailed", "Could not save: {0}", saved.Exception?.GetBaseException().Message);
            }
            Render();
        }
    }

    /// <summary>The size of the lines area. A sheet keeps one row of it for the column letters and fits its columns into the width.</summary>
    public void Resize(int height, int width = 0)
    {
        int newHeight = height > 0 ? height : _height;
        int newWidth = width > 0 ? width : _width;
        // Not while a save reads the document on another thread.
        if ((newHeight, newWidth) != (_height, _width) && !Saving)
        {
            (_height, _width) = (newHeight, newWidth);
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
        text = text.Replace(TabMark, '\t').Replace(BreakMark, '\n');
        if (!CanEdit || text == _document!.GetEditText(_section, _row, _column) || !Change(() => _document.SetText(_section, _row, _column, text)))
        {
            return false;
        }

        Status = string.Empty;
        Render();
        return true;
    }

    /// <summary>Applies an edit; one the document refuses is explained in the status line.</summary>
    private bool Change(Action edit)
    {
        try
        {
            edit();
        }
        catch (InvalidOperationException exception)
        {
            Status = exception.Message;
            return false;
        }

        _dirty = true;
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
            Status = _document?.CanInsertRows == true
                ? UiText.Get("Office.NoText", "This slide has no text to add to.")
                : UiText.Get("Office.KeepsGrid", "A sheet keeps its grid; type into the empty row below.");
            return;
        }

        _document.InsertRowAfter(_section, _row);
        _row++;
        _dirty = true;
        Status = UiText.Get("Office.Added", "Paragraph added.");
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
        Status = _document!.CanInsertRows
            ? Format("Office.ConfirmDelete", "Delete paragraph {0}? y/n", _row + 1)
            : Format("Office.ConfirmClear", "Clear {0}? y/n", Address);
    }

    /// <summary>Esc with changes not saved: asks before the editor closes.</summary>
    public void AskDiscard()
    {
        _pending = OfficePending.Discard;
        Status = UiText.Get("Office.ConfirmDiscard", "Discard unsaved changes? y/n");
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
                    if (Change(() => _document.DeleteRow(_section, _row)))
                    {
                        Status = UiText.Get("Office.Deleted", "Paragraph deleted.");
                        _row = Math.Min(_row, RowCount - 1);
                    }
                }
                else if (Change(() => _document.SetText(_section, _row, _column, string.Empty)))
                {
                    Status = UiText.Get("Office.Cleared", "Cell cleared.");
                }
                Render();
                break;
            case OfficePending.Overwrite:
                Write();
                break;
        }

        return asked;
    }

    /// <summary>
    /// F2: writes the document to its file, after a question when another program changed the file. The write runs in the background;
    /// edits wait until it is done.
    /// </summary>
    public void Save()
    {
        if (_document is null || Saving)
        {
            return;
        }

        if (Stamp(_path) != _stamp)
        {
            _pending = OfficePending.Overwrite;
            Status = UiText.Get("Office.ConfirmOverwrite", "The file changed on disk. Overwrite it? y/n");
            return;
        }

        Write();
    }

    public void Dispose()
    {
        // Never waits on the UI thread: work still running releases the document when it ends.
        if (_open is { } opening)
        {
            _ = opening.ContinueWith(task => task.Result.Dispose(), CancellationToken.None, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            _open = null;
        }

        if (_document is { } document)
        {
            if (_save is { IsCompleted: false } saving)
            {
                _ = saving.ContinueWith(_ => document.Dispose(), TaskScheduler.Default);
            }
            else
            {
                document.Dispose();
            }
            _document = null;
        }
    }

    private void Write()
    {
        if (_document is not { } document || Saving)
        {
            return;
        }

        Status = UiText.Get("Office.Saving", "Saving…");
        _save = Task.Run(() =>
        {
            // A link is followed, so the file it points at is written and the link stays.
            string target = new FileInfo(_path).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? _path;
            if (File.Exists(target) && new FileInfo(target).IsReadOnly)
            {
                throw new IOException(UiText.Get("Office.ReadOnly", "The file is read-only."));
            }

            FileReplacement.Replace(target, document.Save());
            _stamp = Stamp(_path);
        });
    }

    private static (DateTime Written, long Length) Stamp(string path)
    {
        FileInfo file = new(new FileInfo(path).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? path);
        return file.Exists ? (file.LastWriteTimeUtc, file.Length) : default;
    }

    private static string Format(string key, string fallback, params object?[] args) => string.Format(UiText.Get(key, fallback), args);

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
            Lines = [_document.Kind == OfficeKind.Presentation ? UiText.Get("Office.EmptySlide", "(no text on this slide)") : UiText.Get("Office.Empty", "(empty)")];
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
        int last = Math.Min(RowCount, _top + visible);
        int digits = Math.Max(4, last.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);

        List<string> lines = [];
        if (grid)
        {
            int fitting = Math.Max(1, (_width - digits - 2) / ColumnWidth);
            if (_column < _firstColumn)
            {
                _firstColumn = _column;
            }
            if (_column >= _firstColumn + fitting)
            {
                _firstColumn = _column - fitting + 1;
            }
            _firstColumn = Math.Clamp(_firstColumn, 0, Math.Max(0, ColumnCount - 1));
            int columns = Math.Min(fitting, ColumnCount - _firstColumn);

            lines.Add(new string(' ', digits + 2) + string.Concat(Enumerable.Range(_firstColumn, columns).Select(c => Cell(OfficeTextRenderer.ColumnName(c), false))));
            for (int row = _top; row < last; row++)
            {
                string cells = string.Concat(Enumerable.Range(_firstColumn, columns)
                    .Select(c => Cell(_document.GetText(_section, row, c), row == _row && c == _column)));
                lines.Add($"{(row == _row ? '>' : ' ')}{(row + 1).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(digits)} {cells}");
            }
        }
        else
        {
            for (int row = _top; row < last; row++)
            {
                lines.Add($"{(row == _row ? '>' : ' ')}{(row + 1).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(digits)}  {Display(_document.GetText(_section, row, 0), int.MaxValue)}");
            }
        }

        Lines = lines;
    }

    /// <summary>One cell of the grid, the one under the cursor in brackets.</summary>
    private static string Cell(string text, bool current) =>
        $"{(current ? '[' : ' ')}{Display(text, ColumnWidth - 2).PadRight(ColumnWidth - 2)}{(current ? ']' : ' ')}";

    /// <summary>A text on one line, with the line breaks and tabs a cell or paragraph may hold made into spaces, and cut to a width.</summary>
    private static string Display(string text, int width)
    {
        string flat = text.ReplaceLineEndings(" ").Replace('\t', ' ');
        return flat.Length <= width ? flat : string.Concat(flat.AsSpan(0, Math.Max(0, width - 1)), "…");
    }
}

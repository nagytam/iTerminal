using iConsole.Controls.Editors;
using iConsole.Services;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>
/// The studio's source view: a read-only text viewer (the cursor and selection keys, find, folding and bracket matching) that also
/// shows the studio's marks in its gutter. It never changes the file: the editing keys are declined, and the studio loads the text
/// into it with <see cref="TextEditorControl.ReplaceAllText"/>, which is not an edit. The studio sets the marks on the UI
/// thread; the editor draws them in the gutter's mark column, which is the fold marker's column, so folding is on.
/// </summary>
internal sealed class StudioSourceEditor : TextEditorControl
{
    private IReadOnlyDictionary<int, string> _marks = new Dictionary<int, string>();

    public StudioSourceEditor(IThemeService themeService, ISyntaxHighlightingService highlighting)
        : base(themeService)
    {
        Highlighting = highlighting;
        CanFocus = true;
        ShowLineNumbers = true;
        EnableFolding = true;
        IsReadOnly = true;
    }

    /// <summary>The marks by line index (counted from 0): the stop line, breakpoints, diagnostics and coverage. Replaced as a whole.</summary>
    public void SetMarks(IReadOnlyDictionary<int, string> marks)
    {
        _marks = marks;
        StateHasChanged();
    }

    /// <summary>The mark of the line, or null for none.</summary>
    public string? MarkAt(int line) => _marks.TryGetValue(line, out string? mark) ? mark : null;

    protected override string? GutterMark(int line) => MarkAt(line);
}

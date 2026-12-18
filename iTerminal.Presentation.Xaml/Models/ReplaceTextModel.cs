using System.ComponentModel;
using System.Runtime.CompilerServices;
using iConsole.Controls.Editors;
using iConsole.Localization;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The Ctrl+R replace of the editor: what to find, what to put in its place, the two options, and the replacing over the editor's
/// text. "Replace" does the next occurrence from the cursor, "Replace all" every one, as one undo step. The dialog starts from what
/// was asked last in the editor, and what it asks is remembered there.
/// </summary>
public sealed class ReplaceTextModel(TextEditorControl editor) : INotifyPropertyChanged
{
    private string _find = editor.LastFind;
    private string _replacement = editor.LastReplacement;
    private bool _matchCase = editor.LastMatchCase;
    private bool _useRegex = editor.LastUseRegex;
    private string _message = string.Empty;
    private bool _narrow;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string FindLabel { get; } = UiText.Get("Editor.Find", "Find");

    public string WithLabel { get; } = UiText.Get("Editor.With", "With");

    public string MatchCaseLabel { get; } = UiText.Get("Editor.MatchCase", "Match case");

    public string RegexLabel { get; } = UiText.Get("Editor.RegularExpression", "Regular expression");

    /// <summary>The text to find: a regular expression when <see cref="UseRegex"/> is set.</summary>
    public string Find
    {
        get => _find;
        set => Set(ref _find, value);
    }

    /// <summary>What the found text becomes; with a regular expression it may use <c>$1</c>.</summary>
    public string Replacement
    {
        get => _replacement;
        set => Set(ref _replacement, value);
    }

    public bool MatchCase
    {
        get => _matchCase;
        set => Set(ref _matchCase, value);
    }

    /// <summary>The find text is a regular expression, and the replacement may use <c>$1</c>.</summary>
    public bool UseRegex
    {
        get => _useRegex;
        set => Set(ref _useRegex, value);
    }

    /// <summary>
    /// Whether the dialog is too narrow for the two options side by side: the regular expression box then goes on the row below them.
    /// The dialog sets it from its size; the markup shows one of the two boxes by <see cref="RegexBeside"/> or <see cref="RegexBelow"/>.
    /// </summary>
    public void SetNarrow(bool narrow)
    {
        if (_narrow == narrow)
        {
            return;
        }
        _narrow = narrow;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RegexBeside)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RegexBelow)));
    }

    public bool RegexBeside => !_narrow;

    public bool RegexBelow => _narrow;

    /// <summary>What the dialog says above its buttons: empty, or why nothing was replaced.</summary>
    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    /// <summary>How many occurrences the last "Replace" or "Replace all" changed.</summary>
    public int ReplacedCount { get; private set; }

    /// <summary>
    /// Does the replacing. Returns true when something was replaced, so the dialog closes; false when there was nothing to replace,
    /// with <see cref="Message"/> saying why. The editor's own last-asked values are updated first, as the original does.
    /// </summary>
    public bool Replace(bool all)
    {
        if (Find.Length == 0)
        {
            ReplacedCount = 0;
            Message = UiText.Get("Msg.TypeFindText", "Type the text to find.");
            return false;
        }

        editor.LastFind = Find;
        editor.LastReplacement = Replacement;
        editor.LastMatchCase = MatchCase;
        editor.LastUseRegex = UseRegex;
        if (all)
        {
            ReplacedCount = editor.ReplaceAll(Find, Replacement, MatchCase, UseRegex);
        }
        else
        {
            ReplacedCount = editor.ReplaceNext(Find, Replacement, MatchCase, UseRegex) ? 1 : 0;
        }
        if (ReplacedCount == 0)
        {
            Message = string.Format(UiText.Get("Msg.NothingToReplace", "Nothing to replace: \"{0}\" was not found."), Find);
            return false;
        }

        Message = string.Empty;
        return true;
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

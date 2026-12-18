using System.Threading;
using iConsole.Commands;
using iConsole.Controls.Editors;
using iConsole.Prompts;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The F4 editor: a file's text in an editable text view, saved with Ctrl+S. Its layout is in <c>EditorDialog.xaml</c>.</summary>
public sealed partial class EditorDialog : XamlDialog
{
    private readonly IPromptService _prompts;
    private bool _discardConfirmed;
    private int _asking;
    private readonly int _line;

    public EditorDialog(IThemeService themeService, IServiceProvider services, string path, int line = 0)
        : base(path + "  Esc:close", themeService)
    {
        _line = line;
        _prompts = services.GetRequiredService<IPromptService>();
        ViewModel = new EditorModel(services.GetRequiredService<IFileSystemService>(), path);
        Save = new SaveTextCommand(this);
        SaveShortcut = new SaveTextShortcutCommand(this);
        GoToLine = new GoToLineCommand(this);
        Services = services;
        InitializeComponent(services, ViewModel);
        Search = new OpenSearchCommand(this, services, Text);
        FindNext = new iConsole.Commands.FindNextCommand(Text.SearchModel, Text.ScrollableModel);
        FindPrevious = new iConsole.Commands.FindPreviousCommand(Text.SearchModel, Text.ScrollableModel);
        ReadOnlyToggle = new ToggleReadOnlyCommand(Text);
        Replace = new ReplaceTextCommand(this, services);
    }

    /// <summary>
    /// The title as the original's editor draws it: the path and the close hint, then " (*)" once the text is changed and the file's line ending.
    /// A save or a read that fails puts its message in the place of the path, as the original's title does.
    /// </summary>
    public override string Title
    {
        get => (ViewModel.Status.Length > 0 ? ViewModel.Status : ViewModel.FilePath) + "  Esc:close"
            + (Text is { IsDirty: true } ? " (*)" : string.Empty)
            + " [" + TextEditorControl.LineEndingName(ViewModel.LineEnding) + "]";
        set => base.Title = value;
    }

    public override void OnIdle()
    {
        // Ln n/lines and Col n/width, as the original's status line: the column out of the longest line of the file, counted from 1.
        var lines = Text.TextModel.Lines;
        var width = lines.Count == 0 ? 0 : lines.Max(line => line.Length);
        // The key hints share the row with the position, as the original's status row does: its buttons, then the encoding and the position.
        // A button that does not fit is left out, the last first, so the position and the state stay on the row.
        var position = $"UTF-8     Ln {Text.CursorLine}/{Text.TextModel.Lines.Count} Col {Text.CursorColumn}/{width}     {(Text.IsReadOnly ? "Read-only" : "Writable")}  {(Text.IsDirty ? "Changed" : "Unchanged")}";
        var buttons = new List<string> { "[F2-Save]", "[F3-FindNext]", "[F6-ReadOnly]", "[F7-Search]", "[Ctrl-R-Replace]" };
        while (buttons.Count > 0 && string.Concat(buttons).Length + position.Length > InfoLine.ViewSize.Width && InfoLine.ViewSize.Width > 0)
        {
            buttons.RemoveAt(buttons.Count - 1);
        }
        InfoLine.Text = string.Concat(buttons) + position;
        base.OnIdle();
    }

    /// <summary>F7: asks for a text to find.</summary>
    public iConsole.Commands.ICommand Search { get; }

    /// <summary>F3: the next hit of the last search.</summary>
    public iConsole.Commands.ICommand FindNext { get; }

    /// <summary>Ctrl+F3: the previous hit of the last search.</summary>
    public iConsole.Commands.ICommand FindPrevious { get; }

    public EditorModel ViewModel { get; }

    /// <summary>Ctrl+S: writes the text back to the file.</summary>
    public ICommand Save { get; }

    /// <summary>F6: switches the editor between writable and read-only.</summary>
    public ICommand ReadOnlyToggle { get; }

    /// <summary>Ctrl+R: the replace dialog.</summary>
    public ICommand Replace { get; }

    /// <summary>Ctrl+S: the same save as F2.</summary>
    public ICommand SaveShortcut { get; }

    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("F2", "Save");
        yield return ("F3", "Find next");
        yield return ("F6", "Read-only");
        yield return ("F7", "Search");
        yield return ("Ctrl+R", "Replace");
        yield return ("Ctrl+G", "Go to line");
        yield return ("Esc", "Close");
    }

    /// <summary>Ctrl+G: asks for a line number.</summary>
    public ICommand GoToLine { get; }

    /// <summary>The application's services, for the dialogs the editor opens.</summary>
    public IServiceProvider Services { get; }

    /// <summary>The lines of the text as they are now, for the save.</summary>
    public IReadOnlyList<string> CurrentLines() => Text.TextModel.Lines.AsArray();

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Save);
        AddCommand(SaveShortcut);
        AddCommand(ReadOnlyToggle);
        AddCommand(Replace);
        AddCommand(GoToLine);
        AddCommand(Search);
        AddCommand(FindNext);
        AddCommand(FindPrevious);
    }

    /// <summary>
    /// Esc and the close command come here. Unsaved text is kept until the user answers the question; only a yes closes the editor.
    /// </summary>
    public override void Close()
    {
        if (_discardConfirmed || !Text.IsDirty)
        {
            base.Close();
            return;
        }
        if (Interlocked.Exchange(ref _asking, 1) == 0)
        {
            _ = AskThenCloseAsync();
        }
    }

    private async Task AskThenCloseAsync()
    {
        try
        {
            var discard = await _prompts.ConfirmAsync(new ConfirmationPrompt("Discard unsaved changes?"));
            if (discard == true)
            {
                _discardConfirmed = true;
                base.Close();
            }
        }
        finally
        {
            Interlocked.Exchange(ref _asking, 0);
        }
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        var lines = await ViewModel.LoadAsync();
        var list = new iConsole.Data.ConcurrentList<string>();
        list.ReplaceAll(lines);
        Text.TextModel.Lines = list;
        Text.TextModel.TriggerPropertyChanged();
        if (_line > 0)
        {
            Text.ShowLine(_line, 0);
        }
    }
}

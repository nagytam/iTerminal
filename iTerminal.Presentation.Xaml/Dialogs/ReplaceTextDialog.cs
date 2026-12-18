using iConsole.Controls.Buttons;
using iConsole.Controls.Editors;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+R in the editor: what to find and what to put in its place. "Replace" does the next occurrence from the cursor, "Replace all"
/// every one. Enter replaces the next one, Esc closes. The layout of the form is in <c>ReplaceTextDialog.xaml</c>; its three buttons
/// are placed here, on the bottom row, as the original dialog places them.
/// </summary>
public sealed partial class ReplaceTextDialog : FormXamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Replace the next occurrence");
        yield return ("Space", "Replace all, on its button");
    }

    private const int Width = 64;
    private const int Height = 11;
    private const int NarrowWidth = 56;

    private readonly IBeepService _beepService;
    private readonly Button _replaceButton;
    private readonly Button _replaceAllButton;
    private readonly Button _cancelButton;

    public ReplaceTextDialog(IThemeService themeService, IServiceProvider services, TextEditorControl editor)
        : base(UiText.Get("Editor.ReplaceText", "Replace text"), themeService)
    {
        _beepService = services.GetRequiredService<IBeepService>();
        ViewModel = new ReplaceTextModel(editor);
        InitializeComponent(services, ViewModel);
        FindBox.HotKeyChar = 'F';
        ReplaceBox.HotKeyChar = 'W';
        MessageLine.ForegroundColor = themeService.CurrentColorScheme.Error;

        var replaceTitle = UiText.Get("Editor.Replace", "Replace");
        var replaceAllTitle = UiText.Get("Editor.ReplaceAll", "Replace all");
        _replaceButton = new Button(replaceTitle, new ActionCommand(replaceTitle, () => Press(all: false)), themeService) { HotKeyChar = 'R' };
        _replaceAllButton = new Button(replaceAllTitle, new ActionCommand(replaceAllTitle, () => Press(all: true)), themeService)
        {
            HotKeyChar = HotKeys.VisibleIn(replaceAllTitle, 'A'),
        };
        _cancelButton = new CancelDialogButton(themeService);
        AddControl(_replaceButton);
        AddControl(_replaceAllButton);
        AddControl(_cancelButton);
    }

    public ReplaceTextModel ViewModel { get; }

    /// <summary>The form's rows are the original's: a blank line, the find and with boxes each over its own blank line, and the message above the buttons.</summary>
    protected override bool IsForm => true;

    /// <summary>A small dialog: centred on the editor, as the original's is.</summary>
    protected override Size? PreferredSize => new Size(Width, Height);

    /// <summary>Enter replaces the next occurrence; a dialog that has nothing to replace beeps and stays open.</summary>
    public override bool Accept() => Replace(all: false);

    /// <summary>
    /// As the original, Enter replaces the next occurrence from anywhere in the dialog, the Replace all button included, since that button
    /// has no key of its own. Only Cancel keeps its own Enter.
    /// </summary>
    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter
            && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && !ReferenceEquals(GetFocusedControl(), _cancelButton))
        {
            if (Accept())
            {
                Close();
            }
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Replace and Replace all: the dialog closes when something was replaced, and beeps when nothing was.</summary>
    private void Press(bool all)
    {
        if (Replace(all))
        {
            Close();
        }
    }

    private bool Replace(bool all)
    {
        if (ViewModel.Replace(all))
        {
            return true;
        }
        _beepService.Beep();
        return false;
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        // A narrow dialog (under 56 columns) moves the regular expression box to the row below the options, as the original does.
        var narrow = ViewSize.Width < NarrowWidth;
        ViewModel.SetNarrow(narrow);

        var buttonY = Math.Max(0, ViewSize.Height - 2);
        _replaceButton.Position = new Position(3, buttonY);
        _replaceButton.ViewSize = new Size(narrow ? 12 : 15, 1);
        _replaceAllButton.Position = new Position(narrow ? 16 : 20, buttonY);
        _replaceAllButton.ViewSize = new Size(narrow ? 14 : 17, 1);
        _cancelButton.Position = new Position(Math.Max(0, ViewSize.Width - (narrow ? 14 : 17)), buttonY);
        _cancelButton.ViewSize = new Size(narrow ? 12 : 15, 1);
    }
}

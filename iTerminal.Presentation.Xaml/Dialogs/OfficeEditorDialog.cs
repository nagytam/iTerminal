using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// F4 on a Word, Excel or PowerPoint file: the document's text in a grid-like view, edited in place and saved as the same kind of file.
/// Its layout is in <c>OfficeEditorDialog.xaml</c>. Esc with unsaved changes asks first; so does a delete.
/// </summary>
public sealed partial class OfficeEditorDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;
    private bool _discardConfirmed;

    public OfficeEditorDialog(IThemeService themeService, IServiceProvider services, OfficeEditorModel model, string title)
        : base(title, themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Content.CanFocus = true;
    }

    public OfficeEditorModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => Content;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    /// <summary>The key hints, in the key bar.</summary>
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Arrows", UiText.Get("Office.HintMove", "Move"));
        yield return ("Enter", UiText.Get("Office.HintEdit", "Edit"));
        yield return ("Ins", UiText.Get("Office.HintAdd", "Add paragraph"));
        yield return ("Del", UiText.Get("Office.HintDelete", "Delete or clear"));
        yield return ("Ctrl+PgUp/PgDn", UiText.Get("Office.HintSection", "Sheet or slide"));
        yield return ("F2", UiText.Get("Office.HintSave", "Save"));
        yield return ("Esc", UiText.Get("Office.HintClose", "Close"));
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        ViewModel.Resize((int)Content.ViewSize.Height, (int)Content.ViewSize.Width);
        base.OnIdle();
    }

    /// <summary>Esc and the close command come here. Unsaved changes wait for the answer to the question, which only a yes closes on.</summary>
    public override void Close()
    {
        // The save says whether it worked; the editor stays until it has.
        if (ViewModel.Saving)
        {
            return;
        }

        if (!_discardConfirmed && ViewModel.IsDirty)
        {
            ViewModel.AskDiscard();
            return;
        }

        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        // A question is up: y or n answers it, and nothing else moves the cursor under it.
        if (ViewModel.Pending != OfficePending.None)
        {
            if (keyEvent.ConsoleKey is ConsoleKey.Y or ConsoleKey.N or ConsoleKey.Escape)
            {
                OfficePending answered = ViewModel.Answer(keyEvent.ConsoleKey == ConsoleKey.Y);
                if (answered == OfficePending.Discard && keyEvent.ConsoleKey == ConsoleKey.Y)
                {
                    _discardConfirmed = true;
                    Close();
                }
            }
            return true;
        }

        ViewModel.Resize((int)Content.ViewSize.Height, (int)Content.ViewSize.Width);
        if (keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.PageUp:
                    ViewModel.Section(-1);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.Section(1);
                    return true;
                case ConsoleKey.S:
                    ViewModel.Save();
                    return true;
            }
        }
        else if (!keyEvent.Control && !keyEvent.Alt)
        {
            var page = Math.Max(1, (int)Content.ViewSize.Height - 1);
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F2:
                    ViewModel.Save();
                    return true;
                case ConsoleKey.UpArrow:
                    ViewModel.Move(-1, 0);
                    return true;
                case ConsoleKey.DownArrow:
                    ViewModel.Move(1, 0);
                    return true;
                case ConsoleKey.LeftArrow:
                    ViewModel.Move(0, -1);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Move(0, 1);
                    return true;
                case ConsoleKey.Tab:
                    ViewModel.Move(0, keyEvent.Shift ? -1 : 1);
                    return true;
                case ConsoleKey.PageUp:
                    ViewModel.Move(-page, 0);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.Move(page, 0);
                    return true;
                case ConsoleKey.Home:
                    ViewModel.JumpRow(toEnd: false);
                    return true;
                case ConsoleKey.End:
                    ViewModel.JumpRow(toEnd: true);
                    return true;
                case ConsoleKey.Enter:
                    await EditCurrentAsync();
                    return true;
                case ConsoleKey.Insert:
                    ViewModel.InsertRow();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Enter: the text under the cursor, in a prompt; Enter there writes it into the document.</summary>
    private async Task EditCurrentAsync()
    {
        if (!ViewModel.CanEdit)
        {
            return;
        }

        await ShowDialogAsync(new PromptDialog(_theme, _services, string.Format(UiText.Get("Office.EditTitle", "Edit {0}"), ViewModel.Address), new PromptModel(ViewModel.Address, ViewModel.EditText),
            text => ViewModel.SetCurrent(text)));
    }
}

using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The YubiKey dialog, from the command palette. The list has the focus: Enter acts on the highlighted row (chooses the key, tests slot 2,
/// reads an OATH code, or seals or unseals the password store), R reads the keys again, and Esc closes. Its layout is in
/// <c>YubiKeyDialog.xaml</c>.
/// </summary>
public sealed partial class YubiKeyDialog : XamlDialog
{
    public YubiKeyDialog(IThemeService themeService, IServiceProvider services, YubiKeyModel model)
        : base("YubiKey", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Refresh();
    }

    public YubiKeyModel ViewModel { get; }

    protected override IControl? InitialFocus => KeyList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", iConsole.Localization.UiText.Get("DialogHint.ChooseEntry", "Choose an entry"));
        yield return ("Enter", "Act on the highlighted row");
        yield return ("R", "Reread the keys");
    }

    public override void OnIdle()
    {
        ViewModel.PollWork();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }

        if (plain && KeyList.IsFocused)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.Activate();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Refresh();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}

using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.UserMenu;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F10: the user menu. Up/Down and Enter, or an entry's own key, run an entry: the dialog closes first and the entry runs on the
/// whole terminal, as Ctrl+O does. F4 opens the menu file for editing. Its layout is in <c>UserMenuDialog.xaml</c>.
/// </summary>
public sealed partial class UserMenuDialog : XamlDialog
{
    private readonly Action<UserMenuItem> _run;
    private readonly Action _edit;

    public UserMenuDialog(IThemeService themeService, IServiceProvider services, UserMenuModel model, Action<UserMenuItem> run, Action edit)
        : base("User menu", themeService)
    {
        ViewModel = model;
        _run = run;
        _edit = edit;
        InitializeComponent(services, ViewModel);
    }

    public UserMenuModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => EntryList;

    protected override Size? PreferredSize => Parent is null ? null
        : new Size(Math.Min(Math.Max(50, ViewModel.Entries.Select(row => row.Item.Title.Length + 12).DefaultIfEmpty(0).Max()), Parent.ViewSize.Width),
            Math.Min(Math.Max(3, ViewModel.Entries.Count) + 3, Parent.ViewSize.Height));

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            UserMenuItem? chosen = null;
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                chosen = ViewModel.Current?.Item;
            }
            else if (keyEvent.ConsoleKey == ConsoleKey.F4)
            {
                Close();
                _edit();
                return true;
            }
            else if (!char.IsControl(keyEvent.KeyChar))
            {
                chosen = ViewModel.ForKey(keyEvent.KeyChar);
            }
            if (chosen is not null)
            {
                Close();
                _run(chosen);
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

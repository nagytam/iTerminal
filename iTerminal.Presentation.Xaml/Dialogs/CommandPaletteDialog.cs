using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F1: runs a command by name. Typing narrows the list, Up/Down choose without leaving the query, Enter runs. Running closes the
/// palette first: closing gives the keyboard back to the panel, and a panel's commands act on the focused panel. Its layout is in
/// <c>CommandPaletteDialog.xaml</c>.
/// </summary>
public sealed partial class CommandPaletteDialog : XamlDialog
{
    public CommandPaletteDialog(IThemeService themeService, IServiceProvider services, CommandPaletteModel model)
        : base("Commands", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public CommandPaletteModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => QueryBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    if (ViewModel.Choose() is { } entry)
                    {
                        Close();
                        await entry.Command.RunAsync(null);
                    }
                    return true;
                case ConsoleKey.UpArrow when QueryBox.IsFocused:
                    ViewModel.Move(-1);
                    return true;
                case ConsoleKey.DownArrow when QueryBox.IsFocused:
                    ViewModel.Move(1);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

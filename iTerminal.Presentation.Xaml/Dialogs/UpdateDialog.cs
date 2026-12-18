using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>A newer release of iTerminal, and installing it. Its layout is in <c>UpdateDialog.xaml</c>.</summary>
public sealed partial class UpdateDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Install the update");
        yield return ("S", "Skip this version");
        yield return ("Esc", "Close and ask again later");
    }

    public UpdateDialog(IThemeService themeService, IServiceProvider services, UpdateModel model)
        : base("Update", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public UpdateModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => LogList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(11, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (ViewModel.InstallerRunning)
        {
            Close();
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                ViewModel.Install();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.S && !keyEvent.Shift)
            {
                ViewModel.Skip();
                Close();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

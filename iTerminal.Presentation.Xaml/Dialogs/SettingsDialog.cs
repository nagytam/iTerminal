using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Settings: eight pages on a vertical tab strip; Ctrl+Up/Down changes the page. Every change is saved at once. Its layout is in
/// <c>SettingsDialog.xaml</c>.
/// </summary>
public sealed partial class SettingsDialog : XamlDialog
{
    public SettingsDialog(IThemeService themeService, IServiceProvider services, SettingsModel model)
        : base("Settings", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public SettingsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => SixelBox;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Parent.ViewSize.Height * 9 / 10);
}

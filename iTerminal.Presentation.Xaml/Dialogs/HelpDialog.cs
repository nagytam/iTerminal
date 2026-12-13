using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The F1 help: the keys of the main screen. Its layout is in <c>HelpDialog.xaml</c>.</summary>
public sealed partial class HelpDialog : XamlDialog
{
    public HelpDialog(IThemeService themeService, IServiceProvider services)
        : base("Help", themeService)
    {
        ViewModel = new HelpModel();
        InitializeComponent(services, ViewModel);
    }

    public HelpModel ViewModel { get; }
}

using System.Reflection;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The About box. Its layout is in <c>AboutDialog.xaml</c>.</summary>
public sealed partial class AboutDialog : XamlDialog
{
    public AboutDialog(IThemeService themeService, IServiceProvider services)
        : base("About", themeService)
    {
        ViewModel = new AboutModel();
        InitializeComponent(services, ViewModel);
    }

    public AboutModel ViewModel { get; }
}

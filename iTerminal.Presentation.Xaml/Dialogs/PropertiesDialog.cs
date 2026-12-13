using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The properties of a file or folder. Its layout is in <c>PropertiesDialog.xaml</c>.</summary>
public sealed partial class PropertiesDialog : XamlDialog
{
    public PropertiesDialog(IThemeService themeService, IServiceProvider services, string path)
        : base("Properties", themeService)
    {
        ViewModel = new PropertiesModel(path);
        InitializeComponent(services, ViewModel);
    }

    public PropertiesModel ViewModel { get; }
}

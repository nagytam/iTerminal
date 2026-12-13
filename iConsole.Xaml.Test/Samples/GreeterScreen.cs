using iConsole.Controls;
using iConsole.Drivers;
using iConsole.Services;

namespace iConsole.Xaml.Test.Samples;

/// <summary>
/// The sample application: a screen whose page is <c>Greeter.xaml</c>. The partial class and its named members are generated
/// from the markup; this part supplies the data context and runs the generated <c>InitializeComponent</c>.
/// </summary>
public sealed partial class GreeterScreen : XamlScreen
{
    public GreeterScreen(IConsoleDriver consoleDriver, IThemeService themeService, IServiceProvider services)
        : base(consoleDriver, themeService, services)
    {
        ViewModel = new GreeterViewModel();
        InitializeComponent(services, ViewModel);
    }

    public GreeterViewModel ViewModel { get; }
}

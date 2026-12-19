using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>A message for the user, under the given title. Its layout is in <c>MessageDialog.xaml</c>.</summary>
public sealed partial class MessageDialog : XamlDialog
{
    public MessageDialog(IThemeService themeService, IServiceProvider services, string title, string text)
        : base(title, themeService)
    {
        ViewModel = new MessageModel(text);
        InitializeComponent(services, ViewModel);
    }

    public MessageModel ViewModel { get; }
}

using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Screens: the desktop's screens. Its layout is in <c>ScreensDialog.xaml</c>.</summary>
public sealed partial class ScreensDialog : XamlDialog
{
    public ScreensDialog(IThemeService themeService, IServiceProvider services, ScreensModel model)
        : base("Screen manager", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ScreensModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ScreenList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 8 / 10, Math.Min(10, Parent.ViewSize.Height));
}

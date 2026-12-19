using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Go > Location: a folder or a drive's URL for the active panel. Its layout is in <c>LocationDialog.xaml</c>.</summary>
public sealed partial class LocationDialog : FormXamlDialog
{
    private readonly Action<Url> _accept;

    public LocationDialog(IThemeService themeService, IServiceProvider services, LocationModel model, Action<Url> accept)
        : base("Go to location", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public LocationModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(7, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } url)
        {
            return false;
        }
        _accept(url);
        return true;
    }
}

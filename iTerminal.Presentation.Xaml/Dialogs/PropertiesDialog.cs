using iConsole.Data;
using iConsole.Services;
using Microsoft.Extensions.DependencyInjection;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The properties of a file or folder. Its layout is in <c>PropertiesDialog.xaml</c>.</summary>
public sealed partial class PropertiesDialog : XamlDialog
{
    public PropertiesDialog(IThemeService themeService, IServiceProvider services, string path)
        : base("Properties", themeService)
    {
        _services = services;
        ViewModel = new PropertiesModel(path, services.GetService<iTerminal.Application.Services.Properties.IFilePropertiesService>()
            ?? new iTerminal.Application.Services.Properties.FilePropertiesService(),
            services.GetService<iTerminal.Application.Services.Origin.IFileOriginService>());
        InitializeComponent(services, ViewModel);
    }

    private readonly IServiceProvider _services;

    public PropertiesModel ViewModel { get; }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(keyEvent.ConsoleKey == ConsoleKey.Y);
                return true;
            }
            if (keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && keyEvent.ConsoleKey == ConsoleKey.F)
            {
                ViewModel.AskRemoveOrigin();
                return true;
            }
            if (keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && keyEvent.ConsoleKey == ConsoleKey.P)
            {
                await ShowDialogAsync(new PermissionsDialog(ThemeService, _services, new PermissionsModel(
                    _services.GetRequiredService<iTerminal.Application.Services.AccessControl.IAccessControlService>(), ViewModel.Path)));
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

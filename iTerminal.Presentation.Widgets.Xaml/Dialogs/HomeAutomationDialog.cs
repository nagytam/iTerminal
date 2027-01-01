using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.HomeAutomation;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Home Automation: the entities of a Home Assistant instance and their states. Enter switches the entity under the cursor,
/// after a Y answer; R reads the states again; Esc closes. The address and the access token are set outside the dialog (see
/// <see cref="HomeAssistantConnection"/>). Its layout is in <c>HomeAutomationDialog.xaml</c>.
/// </summary>
public sealed partial class HomeAutomationDialog : XamlDialog
{
    private IReadOnlyList<HomeEntity>? _shown;

    public HomeAutomationDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Tools.HomeAutomation", "Home Automation"), themeService)
    {
        ViewModel = new HomeAutomationModel(services.GetRequiredService<ISettingsService>(), services.GetRequiredService<IPasswordManager>());
        InitializeComponent(services, ViewModel);
    }

    public HomeAutomationModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => EntityList;

    /// <summary>Four fifths of the screen, centred.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ViewModel.Refresh();
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (!ReferenceEquals(_shown, ViewModel.Entities))
        {
            _shown = ViewModel.Entities;
            EntityList.ItemsSource = _shown;
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        // A question waiting for an answer takes every key: Y says yes, any other key no.
        if (ViewModel.Prompt != HomePrompt.None)
        {
            ViewModel.Answer(keyEvent.ConsoleKey == ConsoleKey.Y && !keyEvent.Control && !keyEvent.Alt);
            return true;
        }

        if (!keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.RequestSwitch(EntityList.CurrentItem);
                    return true;
                case ConsoleKey.R:
                    ViewModel.Refresh();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

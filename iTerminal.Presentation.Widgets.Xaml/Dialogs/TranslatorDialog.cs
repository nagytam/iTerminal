using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.Translation;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Translator: the languages and the engine, the text, and its translation. F5 translates, F6 swaps, F7 detects, F8 clears. Its
/// layout and bindings are in <c>TranslatorDialog.xaml</c>.
/// </summary>
public sealed partial class TranslatorDialog : XamlDialog
{
    public TranslatorDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Menu.Translator", "Translator"), themeService)
    {
        ViewModel = new TranslatorModel(
            services.GetRequiredService<ITranslationService>(),
            services.GetRequiredService<ISettingsService>(),
            services.GetRequiredService<IOptions<TranslationOptions>>().Value);
        Translate = new TranslateCommand(this);
        Swap = new SwapLanguagesCommand(this);
        Detect = new DetectLanguageCommand(this);
        ClearText = new ClearTranslationCommand(this);
        InitializeComponent(services, ViewModel);
    }

    public TranslatorModel ViewModel { get; }

    /// <summary>True while one of the pickers is open: its keys come first then.</summary>
    public bool IsPickerOpen => FromBox.IsOpen || ToBox.IsOpen || EngineBox.IsOpen;

    public ICommand Translate { get; }

    public ICommand Swap { get; }

    public ICommand Detect { get; }

    public ICommand ClearText { get; }

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.9;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Translate);
        AddCommand(Swap);
        AddCommand(Detect);
        AddCommand(ClearText);
    }

    /// <summary>The text, so typing starts at once.</summary>
    protected override IControl? InitialFocus => Input;

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey != ConsoleKey.F8)
        {
            ViewModel.Disarm();
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.TranslationWidth = Math.Max(8, (int)Output.ViewSize.Width - 2);
        ViewModel.OnIdle();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }
}

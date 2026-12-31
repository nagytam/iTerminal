using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.Currency;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Currency Converter: an amount and two currencies, converted at the European Central Bank's daily rates. F5 downloads the
/// rates again, F6 swaps the currencies, Esc closes. Its layout and bindings are in <c>CurrencyConverterDialog.xaml</c>.
/// </summary>
public sealed partial class CurrencyConverterDialog : XamlDialog
{
    private readonly ICurrencyService _service;

    public CurrencyConverterDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Menu.CurrencyConverter", "Currency Converter"), themeService)
    {
        _service = services.GetRequiredService<ICurrencyService>();
        ViewModel = new CurrencyModel(_service, services.GetRequiredService<ISettingsService>());
        RefreshRates = new RefreshRatesCommand(ViewModel);
        Swap = new SwapCurrenciesCommand(ViewModel);
        InitializeComponent(services, ViewModel);
    }

    public CurrencyModel ViewModel { get; }

    /// <summary>F5: downloads the rates again.</summary>
    public ICommand RefreshRates { get; }

    /// <summary>F6: swaps the two currencies.</summary>
    public ICommand Swap { get; }

    /// <summary>Four fifths of the screen, centred.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(RefreshRates);
        AddCommand(Swap);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        AmountBox.SetFocus();
        if (_service.IsStale)
        {
            ViewModel.StartRefresh();
        }
    }

    /// <summary>A finished download lands here, on the UI thread.</summary>
    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.ApplyPending();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }
}

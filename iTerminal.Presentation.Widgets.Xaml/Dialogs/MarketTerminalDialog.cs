using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Widgets.Services.Stocks;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Market Terminal: a command line over the markets. Enter looks a security up, ↑↓ move on the monitor, F5 refreshes, F6 watches,
/// F8 steps the chart's period. Its layout and bindings are in <c>MarketTerminalDialog.xaml</c>.
/// </summary>
public sealed partial class MarketTerminalDialog : XamlDialog
{
    private int _columnsWidth = -1;

    public MarketTerminalDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Dialog.MarketTerminal", "Market Terminal"), themeService)
    {
        ViewModel = new MarketTerminalModel(services.GetRequiredService<IStockService>());
        LookUp = new LookUpSecurityCommand(this);
        RefreshMarket = new RefreshMarketCommand(this);
        Watch = new WatchSecurityCommand(this);
        Period = new ChartPeriodCommand(this);
        InitializeComponent(services, ViewModel);
        Monitor.RowForeground = StocksModel.RowColor;
    }

    public MarketTerminalModel ViewModel { get; }

    public ICommand LookUp { get; }

    public ICommand RefreshMarket { get; }

    public ICommand Watch { get; }

    public ICommand Period { get; }

    /// <summary>The command line keeps the keyboard: typing always looks up, and the monitor is driven from here.</summary>
    protected override IControl? InitialFocus => CommandLine;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(LookUp);
        AddCommand(RefreshMarket);
        AddCommand(Watch);
        AddCommand(Period);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ViewModel.Open();
    }

    /// <summary>
    /// The rows the page needs besides the monitor and the chart: the command line, the tape, the monitor's heading row, the security's
    /// heading and three lines, the status and the keys.
    /// </summary>
    private const int FixedRows = 9;

    /// <summary>The chart's heading and its five rows.</summary>
    private const int ChartRows = 6;

    public override void OnInitializeLayout()
    {
        FitChart();
        base.OnInitializeLayout();
        var width = (int)Monitor.ViewSize.Width;
        if (width > 0 && width != _columnsWidth)
        {
            _columnsWidth = width;
            ViewModel.Width = width;
            Monitor.Columns.Clear();
            Monitor.Columns.AddRange(StocksModel.WatchColumns(width));
        }
    }

    /// <summary>Showing a dialog makes every child visible: the chart is left out again when it does not fit.</summary>
    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        FitChart();
        OnInitializeLayout();
    }

    /// <summary>The chart goes first on a short screen, so the monitor keeps a row and the status stays.</summary>
    private void FitChart()
    {
        if (Parent is null)
        {
            return;
        }
        var fits = Parent.ViewSize.Height - FrameInset * 2 >= FixedRows + ChartRows + 1;
        if (ChartRow.IsVisible != fits || ChartHeadingLine.IsVisible != fits)
        {
            ChartRow.IsVisible = fits;
            ChartHeadingLine.IsVisible = fits;
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down
            && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await Monitor.HandleKeyEventAsync(keyEvent);
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.OnIdle();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }
}

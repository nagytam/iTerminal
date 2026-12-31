using iConsole.Display;
using iConsole.Localization;
using iTerminal.Presentation.Widgets.Services.Stocks;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>
/// The market terminal: a command line to look a security up by symbol or company name, a ticker tape and a monitor of the watchlist, the
/// security's price chart over a period, and its price, ranges and last trade. Enter looks the text up, or shows the monitor's row when the
/// line is empty; F5 refreshes, F6 watches the security or stops watching it, F8 steps the chart's period. A watched security follows the
/// watchlist's live quote. Lookups and the history each run through their own <see cref="LatestRequest{TOutcome}"/>.
/// </summary>
public sealed class MarketTerminalModel(IStockService service) : ObservableModel
{
    private readonly LatestRequest<Action> _request = new();
    private readonly LatestRequest<Action> _historyRequest = new();
    private IDisposable? _watch;
    private volatile bool _changed = true;

    private IReadOnlyList<WatchRow> _rows = [];
    private WatchRow? _current;
    private string _command = string.Empty;
    private StockQuote? _security;
    private IReadOnlyList<StockBar> _history = [];
    private bool _historyLoaded;
    private string? _historySymbol;
    private StockHistoryRange _range = StockHistoryRange.OneYear;
    private string _message = string.Empty;

    /// <summary>The width the lines are fitted to; set by the dialog.</summary>
    public int Width { get; set; } = 78;

    public string Command
    {
        get => _command;
        set => Set(ref _command, value ?? string.Empty);
    }

    public IReadOnlyList<WatchRow> Rows
    {
        get => _rows;
        private set
        {
            if (Set(ref _rows, value))
            {
                OnPropertyChanged(nameof(Tape));
            }
        }
    }

    public WatchRow? CurrentRow
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>Every quoted stock of the watchlist at a glance.</summary>
    public string Tape => MarketFormatting.FormatTape(
        _rows.Select(row => row.Quote).OfType<StockQuote>(), Width, UiText.Get("Stocks.Waiting", "waiting for the first quotes…"));

    /// <summary>The chart's heading: the period and how the price moved over it, or why there is no chart.</summary>
    public string ChartHeading
    {
        get
        {
            var period = UiText.Get("Market.Chart", "Chart") + "  " + MarketFormatting.RangeLabel(_range);
            if (_security is null)
            {
                return period;
            }
            if (!_historyLoaded)
            {
                return period + "   " + UiText.Get("Market.ChartLoading", "loading the history…");
            }
            return _history.Count == 0
                ? period + "   " + UiText.Get("Market.ChartNone", "no price history for this security")
                : MarketFormatting.FormatChartHeading(_range, _history, Width).TrimStart();
        }
    }

    /// <summary>The closes the chart plots; read once per history, not copied on every read.</summary>
    public IReadOnlyList<double> ChartValues { get; private set; } = [];

    /// <summary>Green when the period ends above where it began, red otherwise; none without a history.</summary>
    public Color? ChartColor
    {
        get
        {
            if (_history.Count == 0)
            {
                return null;
            }
            return _history[^1].Close >= _history[0].Close ? Color.Green : Color.Red;
        }
    }

    /// <summary>The highest close at the top of the scale, the lowest at the bottom.</summary>
    public string ChartScale => _history.Count == 0
        ? string.Empty
        : StockFormatting.FormatPrice(_history.Max(bar => bar.Close)) + "\n\n\n\n" + StockFormatting.FormatPrice(_history.Min(bar => bar.Close));

    public string SecurityHeading
    {
        get
        {
            var heading = UiText.Get("Market.Security", "Security");
            if (_security is not { } shown)
            {
                return heading;
            }
            var watched = IsWatched(shown.Symbol) ? "  · " + UiText.Get("Market.Watched", "watched") : string.Empty;
            return heading + "  " + shown.Symbol + watched;
        }
    }

    /// <summary>The security's name, price and range lines; how to get one when there is none.</summary>
    public string Security => _security is { } quote
        ? string.Join('\n', MarketFormatting.FormatSecurityTitle(quote, Width), MarketFormatting.FormatSecurityPrice(quote, Width), MarketFormatting.FormatSecurityRange(quote, Width))
        : " " + UiText.Get("Market.NoSecurity", "Type a symbol or company name and press Enter.");

    /// <summary>The last message, or the service's last error.</summary>
    public string Status => _message.Length > 0 ? _message : service.LastError;

    public static string Hints => MarketFormatting.KeyHints;

    /// <summary>True while a lookup, a refresh or a history download runs.</summary>
    public bool IsBusy => _request.IsBusy || _historyRequest.IsBusy;

    public Task RequestTask => _request.Task;

    public void Open()
    {
        service.Changed += OnServiceChanged;
        _watch ??= service.Watch();
        OnIdle();
    }

    public void Close()
    {
        service.Changed -= OnServiceChanged;
        _watch?.Dispose();
        _watch = null;
        _request.Cancel();
        _historyRequest.Cancel();
    }

    /// <summary>Enter: looks the text up; on an empty line, shows the monitor's row.</summary>
    public void Submit()
    {
        var query = _command.Trim();
        if (query.Length == 0)
        {
            if (_current?.Quote is { } quote)
            {
                ShowSecurity(quote);
                SetMessage(string.Empty);
            }
            else
            {
                SetMessage(UiText.Get("Market.NoSecurity", "Type a symbol or company name and press Enter."));
            }
            return;
        }
        SetMessage(string.Format(UiText.Get("Market.Looking", "Looking up {0}…"), query.ToUpperInvariant()));
        _request.Start(
            async token =>
            {
                // The symbol first; a company name has no quote of its own, so its best search hit is used.
                var quote = await service.QuoteAsync(query, token);
                if (quote is null && await service.SearchAsync(query, token) is { Count: > 0 } hits)
                {
                    quote = await service.QuoteAsync(hits[0].Symbol, token);
                }
                return () =>
                {
                    if (quote is null)
                    {
                        SetMessage(string.Format(UiText.Get("Market.NotFound", "No quote for {0}. Check the symbol; other exchanges add a suffix, such as VOD.L."), query.ToUpperInvariant()));
                        return;
                    }
                    ShowSecurity(quote);
                    Command = string.Empty;
                    SetMessage(string.Empty);
                };
            },
            exception => () => SetMessage(string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message)),
            () => () => { });
    }

    /// <summary>F5: the quotes, the security and its chart again.</summary>
    public void Refresh()
    {
        var symbol = _security?.Symbol;
        SetMessage(UiText.Get("Msg.UpdatingQuotes", "Updating quotes…"));
        _request.Start(
            async token =>
            {
                await service.RefreshAsync(token);
                var refreshed = symbol is null ? null : await service.QuoteAsync(symbol, token);
                return () =>
                {
                    if (refreshed is not null)
                    {
                        _security = refreshed;
                        OnSecurityChanged();
                    }
                    SetMessage(service.LastError);
                };
            },
            exception => () => SetMessage(string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message)),
            () => () => { });
        RequestHistory();
    }

    /// <summary>F6: watches the security, or stops watching it.</summary>
    public void ToggleWatch()
    {
        if (_security is not { } shown)
        {
            SetMessage(UiText.Get("Market.NoSecurityToWatch", "Look up a stock first, then press F6 to watch it."));
            return;
        }
        var symbol = shown.Symbol;
        if (IsWatched(symbol))
        {
            service.Remove(symbol);
            _changed = true;
            SetMessage(string.Format(UiText.Get("Stocks.Removed", "Removed {0}"), symbol));
            OnPropertyChanged(nameof(SecurityHeading));
            return;
        }
        SetMessage(string.Format(UiText.Get("Msg.AddingSymbol", "Adding {0}…"), symbol));
        _request.Start(
            async token =>
            {
                await service.AddAsync(symbol, cancellationToken: token);
                return () =>
                {
                    _changed = true;
                    SetMessage(string.Format(UiText.Get("Market.Added", "Added {0} to the watchlist"), symbol));
                    OnPropertyChanged(nameof(SecurityHeading));
                };
            },
            // The service words its refusals for the user (already listed, no quote).
            exception => () => SetMessage(exception is InvalidOperationException
                ? exception.Message
                : string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message)),
            () => () => { });
    }

    /// <summary>F8: the next period, one month to five years.</summary>
    public void CycleRange()
    {
        _range = _range == StockHistoryRange.FiveYears ? StockHistoryRange.OneMonth : _range + 1;
        _historySymbol = null;
        RequestHistory();
        OnChartChanged();
    }

    /// <summary>The idle pass: a finished lookup or history, the watchlist when the service changed it, and a watched security's live quote.</summary>
    public void OnIdle()
    {
        if (_request.TryTake(out var apply))
        {
            apply();
        }
        if (_historyRequest.TryTake(out var applyHistory))
        {
            applyHistory();
        }
        if (_changed)
        {
            _changed = false;
            var current = _current?.Stock.Symbol;
            Rows = [.. service.Watchlist.Select(stock => new WatchRow(stock, service.GetQuote(stock.Symbol)))];
            CurrentRow = Rows.FirstOrDefault(row => row.Stock.Symbol == current) ?? Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Status));
        }
        if (_security is { } shown && service.GetQuote(shown.Symbol) is { } latest && latest != shown)
        {
            _security = latest;
            OnSecurityChanged();
        }
    }

    private void OnServiceChanged(object? sender, EventArgs e) => _changed = true;

    private bool IsWatched(string symbol) =>
        service.Watchlist.Any(stock => string.Equals(stock.Symbol, symbol, StringComparison.OrdinalIgnoreCase));

    private void ShowSecurity(StockQuote quote)
    {
        _security = quote;
        OnSecurityChanged();
        RequestHistory();
    }

    /// <summary>Asks for the history at the period; a different stock starts with an empty chart, a refresh keeps the old one until the new lands.</summary>
    private void RequestHistory()
    {
        if (_security is not { } shown)
        {
            return;
        }
        var symbol = shown.Symbol;
        if (!string.Equals(symbol, _historySymbol, StringComparison.OrdinalIgnoreCase))
        {
            _history = [];
            ChartValues = [];
            _historyLoaded = false;
            _historySymbol = symbol;
            OnChartChanged();
        }
        var range = _range;
        _historyRequest.Start(
            async token =>
            {
                var bars = await service.HistoryAsync(symbol, range, token);
                return () => SetHistory(bars);
            },
            // No chart then: the heading says the security has no history.
            _ => () => SetHistory([]),
            () => () => { });
    }

    private void SetHistory(IReadOnlyList<StockBar> bars)
    {
        _history = bars;
        _historyLoaded = true;
        ChartValues = [.. bars.Select(bar => (double)bar.Close)];
        OnChartChanged();
    }

    private void OnSecurityChanged()
    {
        OnPropertyChanged(nameof(Security));
        OnPropertyChanged(nameof(SecurityHeading));
        OnPropertyChanged(nameof(ChartHeading));
    }

    private void OnChartChanged()
    {
        OnPropertyChanged(nameof(ChartHeading));
        OnPropertyChanged(nameof(ChartValues));
        OnPropertyChanged(nameof(ChartColor));
        OnPropertyChanged(nameof(ChartScale));
    }

    private void SetMessage(string message)
    {
        _message = message;
        OnPropertyChanged(nameof(Status));
    }
}

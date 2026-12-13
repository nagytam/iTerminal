using System.Globalization;
using iConsole.Controls;
using iConsole.Controls.Charts;
using iConsole.Display;
using iConsole.Localization;
using iTerminal.Presentation.Widgets.Dialogs.Stocks;
using iTerminal.Presentation.Widgets.Services.Stocks;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;
using Browser = iTerminal.Presentation.Widgets.Dialogs.Stocks.StockBrowserDialog;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A stock on the watchlist and its quote, when one has come.</summary>
public sealed record WatchRow(WatchedStock Stock, StockQuote? Quote);

/// <summary>
/// The stock watchlist: the stocks, their quotes as the service's loop updates them, and the add flow (a query, the stocks it finds, the
/// one to add). a adds, d or Delete removes after a y/n on the footer, r refreshes. The service raises its change from its own thread, so
/// the model only notes it there and re-reads the watchlist on the idle pass; every request lands the same way, through one
/// <see cref="LatestRequest{TOutcome}"/> whose outcome is the change to apply.
/// </summary>
public sealed class StocksModel : ObservableModel
{
    private readonly IStockService _service;
    private readonly LatestRequest<Action> _request = new();
    private IDisposable? _watch;
    private volatile bool _changed = true;
    private volatile bool _busy;
    private DateTime? _shownUpdate;

    private IReadOnlyList<WatchRow> _rows = [];
    private WatchRow? _current;
    private IReadOnlyList<StockSearchHit> _hits = [];
    private StockSearchHit? _currentHit;
    private bool _adding;
    private string _query = string.Empty;
    private string _searched = string.Empty;
    private string _message = string.Empty;
    private string? _confirmSymbol;

    public StocksModel(IStockService service)
    {
        _service = service;
    }

    public IReadOnlyList<WatchRow> Rows
    {
        get => _rows;
        private set
        {
            if (Set(ref _rows, value))
            {
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(Header));
            }
        }
    }

    public WatchRow? CurrentRow
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(Details));
            }
        }
    }

    public IReadOnlyList<StockSearchHit> Hits
    {
        get => _hits;
        private set => Set(ref _hits, value);
    }

    public StockSearchHit? CurrentHit
    {
        get => _currentHit;
        set => Set(ref _currentHit, value);
    }

    /// <summary>Whether the add flow is up: the query box and the hits in place of the watchlist.</summary>
    public bool IsAdding
    {
        get => _adding;
        private set
        {
            if (Set(ref _adding, value))
            {
                OnPropertyChanged(nameof(IsBrowsing));
                OnPropertyChanged(nameof(Header));
                OnPropertyChanged(nameof(Details));
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(Footer));
            }
        }
    }

    public bool IsBrowsing => !_adding;

    public string Query
    {
        get => _query;
        set => Set(ref _query, value ?? string.Empty);
    }

    public bool IsConfirming => _confirmSymbol is not null;

    /// <summary>The top line: how many stocks, and when the quotes were updated; or that a stock is being added.</summary>
    public string Header
    {
        get
        {
            if (_adding)
            {
                return UiText.Get("Stocks.HeaderAdd", "Stocks — add a stock");
            }
            var live = _service.LastUpdated is { } time
                ? string.Format(UiText.Get("Stocks.Live", "live, updated {0}"), time.ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                : UiText.Get("Stocks.Waiting", "waiting for the first quotes…");
            return Browser.FitParts([string.Format(UiText.Get("Stocks.HeaderCount", "Stocks — {0} on the list"), _rows.Count), live], Width);
        }
    }

    /// <summary>The stock under the cursor in more detail: the day's and the year's range, the previous close, the volume, the last trade.</summary>
    public string Details
    {
        get
        {
            if (_adding || _current?.Quote is not { } quote)
            {
                return string.Empty;
            }
            var parts = new List<string> { quote.Name };
            if (quote is { DayLow: { } dayLow, DayHigh: { } dayHigh })
            {
                parts.Add(string.Format(UiText.Get("Stocks.Day", "day {0}–{1}"), Browser.FormatPrice(dayLow), Browser.FormatPrice(dayHigh)));
            }
            if (quote is { YearLow: { } yearLow, YearHigh: { } yearHigh })
            {
                var position = yearHigh > yearLow ? (double)((quote.Price - yearLow) / (yearHigh - yearLow)) : 0;
                parts.Add(string.Format(UiText.Get("Stocks.Year", "52w {0} ▕{1}▏ {2}"), Browser.FormatPrice(yearLow), BarChart.BuildBar(position, 8), Browser.FormatPrice(yearHigh)));
            }
            parts.Add(string.Format(UiText.Get("Stocks.PrevClose", "prev close {0} {1}"), Browser.FormatPrice(quote.PreviousClose), quote.Currency));
            if (quote.Volume is { } volume)
            {
                parts.Add(string.Format(UiText.Get("Stocks.Volume", "vol {0}"), volume.ToString("N0", CultureInfo.InvariantCulture)));
            }
            if (quote.MarketTime is { } last)
            {
                parts.Add(string.Format(UiText.Get("Stocks.LastTrade", "last trade {0}"), last.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
            }
            return " " + Browser.FitParts(parts, Width - 1);
        }
    }

    /// <summary>How many are up and down since the previous close; while adding, what the add flow says.</summary>
    public string Summary
    {
        get
        {
            if (_adding)
            {
                return " " + _message;
            }
            var quotes = _rows.Where(row => row.Quote is not null).Select(row => row.Quote!).ToList();
            var up = quotes.Count(quote => quote.Change > 0);
            var down = quotes.Count(quote => quote.Change < 0);
            var parts = new List<string> { string.Format(UiText.Get("Stocks.Summary", "{0} up   {1} down   {2} unchanged"), up, down, quotes.Count - up - down) };
            if (_rows.Count > quotes.Count)
            {
                parts.Add(string.Format(UiText.Get("Stocks.NotQuoted", "{0} not quoted"), _rows.Count - quotes.Count));
            }
            return " " + Browser.FitParts(parts, Width - 1);
        }
    }

    /// <summary>The bottom line: a pending y/n question, or the last message and the keys.</summary>
    public string Footer
    {
        get
        {
            if (_confirmSymbol is { } symbol)
            {
                return string.Format(UiText.Get("Stocks.ConfirmRemove", "Remove {0} from the list?  y:yes  any other key:no"), symbol);
            }
            if (_adding)
            {
                return Browser.AddKeyHints;
            }
            var status = _message.Length > 0 ? _message : _service.LastError;
            return status.Length > 0 ? status + "  " + Browser.KeyHints : Browser.KeyHints;
        }
    }

    /// <summary>The width the lines are fitted to; set by the dialog from its own.</summary>
    public int Width { get; set; } = 78;

    public string Message
    {
        get => _message;
        private set
        {
            if (Set(ref _message, value))
            {
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(Footer));
            }
        }
    }

    public Task RequestTask => _request.Task;

    /// <summary>The dialog opened: follows the service's changes and starts its quote loop.</summary>
    public void Open()
    {
        _service.Changed += OnServiceChanged;
        _watch ??= _service.Watch();
        _changed = true;
        OnIdle();
    }

    /// <summary>On close: stops following the service and lets its loop go.</summary>
    public void Close()
    {
        _service.Changed -= OnServiceChanged;
        _watch?.Dispose();
        _watch = null;
        _request.Cancel();
    }

    /// <summary>a: the add flow, with an empty query.</summary>
    public void BeginAdding()
    {
        _searched = string.Empty;
        Hits = [];
        Query = string.Empty;
        Message = string.Empty;
        IsAdding = true;
    }

    /// <summary>Esc in the add flow: back to the watchlist.</summary>
    public void EndAdding()
    {
        Query = string.Empty;
        IsAdding = false;
    }

    /// <summary>Enter in the add flow: adds the chosen hit when the hits belong to the text, searches otherwise; a search that found nothing adds the text as a symbol.</summary>
    public void Submit()
    {
        var query = _query.Trim();
        if (_hits.Count > 0 && query == _searched)
        {
            if (_currentHit is { } hit)
            {
                Add(hit.Symbol, hit.Name);
            }
            return;
        }
        if (query.Length == 0 || _busy)
        {
            return;
        }
        if (query == _searched && _hits.Count == 0)
        {
            Add(query, null);
            return;
        }
        _busy = true;
        Message = UiText.Get("Msg.Searching", "Searching…");
        _request.Start(
            async token =>
            {
                var hits = await _service.SearchAsync(query, token);
                return () =>
                {
                    _searched = query;
                    Hits = hits;
                    CurrentHit = hits.FirstOrDefault();
                    Message = hits.Count == 0
                        ? string.Format(UiText.Get("Stocks.NoneFound", "No stock found for \"{0}\". Enter again adds it as a symbol (exchange suffix: VOD.L)."), query)
                        : string.Format(UiText.Get("Stocks.Found", "{0} found — ↑↓ choose, Enter adds the chosen one"), hits.Count);
                };
            },
            exception => () => Message = string.Format(UiText.Get("Msg.SearchFailed", "Error: search failed — {0}"), exception.Message),
            () => () => Message = UiText.Get("Msg.Cancelled", "Cancelled."));
    }

    /// <summary>d or Delete: asks on the footer before the stock under the cursor goes.</summary>
    public void AskRemove()
    {
        if (_current is null)
        {
            return;
        }
        _confirmSymbol = _current.Stock.Symbol;
        OnPropertyChanged(nameof(IsConfirming));
        OnPropertyChanged(nameof(Footer));
    }

    /// <summary>The answer to the y/n: y removes, any other key keeps it.</summary>
    public void Answer(bool yes)
    {
        var symbol = _confirmSymbol;
        _confirmSymbol = null;
        OnPropertyChanged(nameof(IsConfirming));
        if (!yes || symbol is null)
        {
            Message = string.Empty;
            OnPropertyChanged(nameof(Footer));
            return;
        }
        _request.Start(
            _ =>
            {
                var removed = _service.Remove(symbol);
                return Task.FromResult<Action>(() => Message = removed
                    ? string.Format(UiText.Get("Stocks.Removed", "Removed {0}"), symbol)
                    : string.Format(UiText.Get("Stocks.NotOnList", "{0} is not on the list"), symbol));
            },
            exception => () => Message = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message),
            () => () => Message = UiText.Get("Msg.Cancelled", "Cancelled."));
    }

    /// <summary>r: fetches the quotes now.</summary>
    public void Refresh()
    {
        if (_busy)
        {
            return;
        }
        _busy = true;
        Message = UiText.Get("Msg.UpdatingQuotes", "Updating quotes…");
        _request.Start(
            async token =>
            {
                await _service.RefreshAsync(token);
                return () => Message = _service.LastError;
            },
            exception => () => Message = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message),
            () => () => Message = UiText.Get("Msg.Cancelled", "Cancelled."));
    }

    /// <summary>The idle pass: applies a finished request, and re-reads the watchlist when the service changed it.</summary>
    public void OnIdle()
    {
        if (_request.TryTake(out var apply))
        {
            _busy = false;
            apply();
        }
        if (_changed)
        {
            _changed = false;
            var current = _current?.Stock.Symbol;
            Rows = [.. _service.Watchlist.Select(stock => new WatchRow(stock, _service.GetQuote(stock.Symbol)))];
            // The cursor stays on its stock when the quotes move under it.
            CurrentRow = Rows.FirstOrDefault(row => row.Stock.Symbol == current) ?? Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Details));
        }
        if (_service.LastUpdated != _shownUpdate)
        {
            _shownUpdate = _service.LastUpdated;
            OnPropertyChanged(nameof(Header));
        }
    }

    /// <summary>The watchlist's columns for this width: the name takes what the others leave, and the right-hand columns go first when it would get too few.</summary>
    public static List<ColumnDefinition<WatchRow>> WatchColumns(int width) =>
        [.. Browser.WatchlistColumns(width).Select(column => new ColumnDefinition<WatchRow>(
            column.Header, column.Width, row => column.ValueSelector(new Browser.StockRow(row.Stock, row.Quote)), column.Alignment))];

    /// <summary>The hits' columns for this width.</summary>
    public static List<ColumnDefinition<StockSearchHit>> HitColumns(int width) => Browser.HitColumns(width);

    /// <summary>A stock that rose is green, one that fell red.</summary>
    public static Color? RowColor(WatchRow row) => row.Quote?.Change switch
    {
        > 0 => Color.Green,
        < 0 => Color.Red,
        _ => null,
    };

    private void OnServiceChanged(object? sender, EventArgs e) => _changed = true;

    private void Add(string symbol, string? name)
    {
        if (_busy)
        {
            return;
        }
        _busy = true;
        Message = string.Format(UiText.Get("Msg.AddingSymbol", "Adding {0}…"), symbol.ToUpperInvariant());
        _request.Start(
            async token =>
            {
                var stock = await _service.AddAsync(symbol, name, token);
                return () =>
                {
                    EndAdding();
                    _changed = true;
                    Message = string.Format(UiText.Get("Msg.AddedSymbol", "Added {0}"), stock.Symbol);
                };
            },
            exception => () => Message = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message),
            () => () => Message = UiText.Get("Msg.Cancelled", "Cancelled."));
    }
}

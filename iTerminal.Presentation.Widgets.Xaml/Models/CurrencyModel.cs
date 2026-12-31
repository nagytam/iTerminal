using System.Globalization;
using iConsole.Localization;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.Currency;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>One currency to choose: its code and its name.</summary>
public sealed record CurrencyChoice(string Code)
{
    public override string ToString() => $"{Code}  {CurrencyNames.NameOf(Code)}";
}

/// <summary>
/// The currency converter: an amount, a currency to convert it from and one into, the result, and the rate both ways. The rates are the
/// widget's <see cref="ICurrencyService"/>'s (the European Central Bank's daily rates, kept for working offline). A download runs on a
/// background task and parks its outcome; <see cref="ApplyPending"/>, called from the dialog's idle pass, applies it on the UI thread.
/// Only the newest download may land. The amount and the two currencies are remembered under their existing settings keys.
/// </summary>
public sealed class CurrencyModel : ObservableModel
{
    public const string AmountKey = "CurrencyConverter.Amount";
    public const string FromKey = "CurrencyConverter.From";
    public const string ToKey = "CurrencyConverter.To";

    private sealed record Outcome(int Generation, CurrencyRates? Rates, string? Error);

    private readonly ICurrencyService _service;
    private readonly ISettingsService _settings;
    private readonly Lock _landGate = new();
    private CancellationTokenSource? _cancellation;
    private Outcome? _pending;
    private int _generation;

    private string _amount;
    private IReadOnlyList<CurrencyChoice> _currencies = [];
    private CurrencyChoice? _from;
    private CurrencyChoice? _to;
    private string _status = string.Empty;
    private bool _busy;

    public CurrencyModel(ICurrencyService service, ISettingsService settings)
    {
        _service = service;
        _settings = settings;
        var amount = settings.Get(AmountKey);
        _amount = string.IsNullOrWhiteSpace(amount) ? "1" : amount;
        Populate(settings.Get(FromKey) ?? "EUR", settings.Get(ToKey) ?? "USD");
        if (service.Current is { } rates)
        {
            _status = Say("Currency.Status.Rates", "Rates of {0}.", rates.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
    }

    /// <summary>The amount as typed: a point or a comma for the decimals, spaces for the thousands.</summary>
    public string Amount
    {
        get => _amount;
        set
        {
            if (Set(ref _amount, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(Result));
                OnPropertyChanged(nameof(ResultLine));
            }
        }
    }

    /// <summary>The currencies the rates know.</summary>
    public IReadOnlyList<CurrencyChoice> Currencies
    {
        get => _currencies;
        private set => Set(ref _currencies, value);
    }

    public CurrencyChoice? From
    {
        get => _from;
        set
        {
            if (Set(ref _from, value))
            {
                OnPropertyChanged(nameof(Result));
                OnPropertyChanged(nameof(ResultLine));
                OnPropertyChanged(nameof(ForwardTitle));
                OnPropertyChanged(nameof(ForwardRate));
                OnPropertyChanged(nameof(BackTitle));
                OnPropertyChanged(nameof(BackRate));
            }
        }
    }

    public CurrencyChoice? To
    {
        get => _to;
        set
        {
            if (Set(ref _to, value))
            {
                OnPropertyChanged(nameof(Result));
                OnPropertyChanged(nameof(ResultLine));
                OnPropertyChanged(nameof(ForwardTitle));
                OnPropertyChanged(nameof(ForwardRate));
                OnPropertyChanged(nameof(BackTitle));
                OnPropertyChanged(nameof(BackRate));
            }
        }
    }

    /// <summary>The status line: the date of the rates, a download under way, or why it failed.</summary>
    public string Status
    {
        get => _status;
        private set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusAndHints));
            }
        }
    }

    /// <summary>True while a download runs.</summary>
    public bool IsBusy
    {
        get => _busy;
        private set
        {
            if (Set(ref _busy, value))
            {
                OnPropertyChanged(nameof(Result));
                OnPropertyChanged(nameof(ResultLine));
            }
        }
    }

    public static string Hints => UiText.Get("Hints.CurrencyConverter", "Tab:next field  Up/Down:choose  F5:refresh rates  F6:swap  Esc:close");

    /// <summary>The footer row: the status first, then the key hints after "  │ ", both on one row.</summary>
    public string StatusAndHints => string.IsNullOrEmpty(_status) ? Hints : _status + "  │ " + Hints;

    /// <summary>The result line, indented a column.</summary>
    public string ResultLine => " " + Result;

    /// <summary>"100.00 EUR  =  108.23 USD", or the reason there is no result yet.</summary>
    public string Result
    {
        get
        {
            if (_service.Current is not { } rates)
            {
                return _busy ? Say("Currency.Result.Waiting", "Waiting for the rates…") : Say("Currency.Result.NoRates", "No rates yet — press F5 to download them.");
            }
            if (_from is null || _to is null)
            {
                return string.Empty;
            }
            if (string.IsNullOrWhiteSpace(_amount))
            {
                return Say("Currency.Result.TypeAmount", "Type an amount in {0} to convert it to {1}.", _from.Code, _to.Code);
            }
            if (!TryParseAmount(_amount, out var amount))
            {
                return Say("Currency.Result.NotANumber", "\"{0}\" is not a number.", _amount);
            }
            var converted = rates.Convert(amount, _from.Code, _to.Code);
            return converted is null
                ? Say("Currency.Result.NoRate", "No rate for {0} → {1}.", _from.Code, _to.Code)
                : $"{Format(amount)} {_from.Code}  =  {Format(converted.Value)} {_to.Code}";
        }
    }

    /// <summary>The rate's two tiles: "1 EUR" over "1.0823 USD", and the other way round. All empty while there is no rate.</summary>
    public string ForwardTitle => Title(_from, _to);

    public string ForwardRate => RateText(_from, _to);

    public string BackTitle => Title(_to, _from);

    public string BackRate => RateText(_to, _from);

    private string Title(CurrencyChoice? from, CurrencyChoice? to) => RateText(from, to).Length == 0 ? string.Empty : $" 1 {from!.Code}";

    private string RateText(CurrencyChoice? from, CurrencyChoice? to) =>
        _service.Current is { } rates && from is not null && to is not null && rates.RateBetween(from.Code, to.Code) is { } rate
            ? $" {Format(rate)} {to.Code}"
            : string.Empty;

    /// <summary>The download the model last started; a test awaits it instead of polling.</summary>
    public Task RequestTask { get; private set; } = Task.CompletedTask;

    /// <summary>F6: swaps the two currencies.</summary>
    public void Swap()
    {
        var from = _from;
        From = _to;
        To = from;
    }

    /// <summary>F5, and on opening with stale rates: downloads the rates on a background task; the old ones stay in use until the new ones land.</summary>
    public void StartRefresh()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        var generation = NextGeneration();
        IsBusy = true;
        Status = Say("Currency.Status.Downloading", "Downloading the rates…");
        RequestTask = Task.Run(async () =>
        {
            try
            {
                Land(new Outcome(generation, await _service.RefreshAsync(token), null));
            }
            catch (OperationCanceledException)
            {
                Land(new Outcome(generation, null, null));
            }
            catch (Exception exception)
            {
                Land(new Outcome(generation, null, exception.Message));
            }
        }, CancellationToken.None);
    }

    /// <summary>Applies a parked download outcome; the dialog calls it from its idle pass, on the UI thread.</summary>
    public void ApplyPending()
    {
        var outcome = Interlocked.Exchange(ref _pending, null);
        if (outcome is null || outcome.Generation != _generation)
        {
            return;
        }
        IsBusy = false;
        if (outcome.Rates is { } rates)
        {
            Populate(_from?.Code ?? _settings.Get(FromKey) ?? "EUR", _to?.Code ?? _settings.Get(ToKey) ?? "USD");
            Status = Say("Currency.Status.Downloaded", "Rates of {0} downloaded.", rates.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
        else if (outcome.Error is not null)
        {
            var kept = _service.Current is { } old
                ? Say("Currency.Status.UsingOld", " Using the rates of {0}.", old.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                : string.Empty;
            Status = outcome.Error + kept;
        }
        else
        {
            Status = Say("Currency.Status.Cancelled", "Cancelled.");
        }
        OnPropertyChanged(nameof(Result));
        OnPropertyChanged(nameof(ResultLine));
        OnPropertyChanged(nameof(ForwardTitle));
        OnPropertyChanged(nameof(ForwardRate));
        OnPropertyChanged(nameof(BackTitle));
        OnPropertyChanged(nameof(BackRate));
    }

    /// <summary>On close: remembers the amount and the currencies, and cancels a download under way (its late outcome is dropped).</summary>
    public void Close()
    {
        _settings.Set(AmountKey, _amount);
        if (_from is not null)
        {
            _settings.Set(FromKey, _from.Code);
        }
        if (_to is not null)
        {
            _settings.Set(ToKey, _to.Code);
        }
        _cancellation?.Cancel();
        NextGeneration();
    }

    /// <summary>Reads what was typed as an amount: a point or a comma for the decimals, spaces for the thousands.</summary>
    public static bool TryParseAmount(string text, out decimal amount)
    {
        var cleaned = text.Trim().Replace(" ", string.Empty);
        cleaned = cleaned.Contains(',') && !cleaned.Contains('.') ? cleaned.Replace(',', '.') : cleaned.Replace(",", string.Empty);
        return decimal.TryParse(cleaned, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out amount);
    }

    public static string Format(decimal value) => value.ToString("#,##0.00####", CultureInfo.InvariantCulture);

    private void Populate(string fromCode, string toCode)
    {
        IReadOnlyList<string> codes = _service.Current?.Codes ?? [];
        Currencies = [.. codes.Select(code => new CurrencyChoice(code))];
        From = Find(fromCode) ?? Currencies.FirstOrDefault();
        To = Find(toCode) ?? Currencies.FirstOrDefault();
    }

    private CurrencyChoice? Find(string code) =>
        Currencies.FirstOrDefault(choice => string.Equals(choice.Code, code, StringComparison.OrdinalIgnoreCase));

    private int NextGeneration()
    {
        lock (_landGate)
        {
            return ++_generation;
        }
    }

    private void Land(Outcome outcome)
    {
        lock (_landGate)
        {
            if (outcome.Generation == _generation)
            {
                _pending = outcome;
            }
        }
    }

    private static string Say(string key, string english, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, UiText.Get(key, english), args);
}

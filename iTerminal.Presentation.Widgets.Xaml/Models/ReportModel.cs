using iConsole.Localization;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>An alarm that a report dialog can switch: its state, and the setter that keeps it.</summary>
public sealed record AlarmSwitch(Func<bool> IsOn, Action<bool> Set);

/// <summary>
/// A report dialog's model: a text the load function builds on a background task (F5 builds it again), and the alarm's switch where the
/// widget has one. <see cref="ApplyPending"/>, called from the dialog's idle pass, shows the parked text on the UI thread; only the newest
/// load may land.
/// </summary>
public sealed class ReportModel : ObservableModel
{
    private readonly Func<CancellationToken, Task<string>> _load;
    private readonly AlarmSwitch? _alarm;
    private readonly LatestRequest<ReportOutcome> _request = new();
    private string _body = string.Empty;
    private string _status = string.Empty;
    private string _alarmLine = string.Empty;

    public ReportModel(Func<CancellationToken, Task<string>> load, AlarmSwitch? alarm)
    {
        _load = load;
        _alarm = alarm;
        _alarmLine = AlarmText();
    }

    private sealed record ReportOutcome(string? Body, bool Failed);

    /// <summary>The report's text, one line per row.</summary>
    public string Body
    {
        get => _body;
        private set => Set(ref _body, value);
    }

    /// <summary>The status: loading, or that the service could not be reached; empty when the report is up to date.</summary>
    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The alarm's state and the key that switches it; empty when the report has no alarm.</summary>
    public string AlarmLine
    {
        get => _alarmLine;
        private set => Set(ref _alarmLine, value);
    }

    /// <summary>The key hints of the footer.</summary>
    public string Hints => _alarm is null
        ? UiText.Get("Report.Hints", "F5 refresh. Esc closes.")
        : UiText.Get("Report.HintsAlarm", "F5 refresh. A switches the alarm. Esc closes.");

    /// <summary>True while a load is running, for the spinner.</summary>
    public bool IsBusy => _request.IsBusy;

    /// <summary>True when the report has an alarm the A key switches.</summary>
    public bool HasAlarm => _alarm is not null;

    /// <summary>Builds the report again on a background task.</summary>
    public void Refresh()
    {
        Status = UiText.Get("Report.Loading", "Loading...");
        _request.Start(
            async token => new ReportOutcome(await _load(token), Failed: false),
            _ => new ReportOutcome(null, Failed: true),
            () => new ReportOutcome(null, Failed: false));
    }

    /// <summary>Shows the parked outcome of the newest load, if one has arrived.</summary>
    public void ApplyPending()
    {
        if (_request.TryTake(out var outcome))
        {
            if (outcome.Body is not null)
            {
                Body = outcome.Body;
                Status = string.Empty;
            }
            else if (outcome.Failed)
            {
                Status = UiText.Get("Report.Failed", "The service could not be reached.");
            }
        }
    }

    /// <summary>A key: switches the alarm on or off.</summary>
    public void ToggleAlarm()
    {
        if (_alarm is null)
        {
            return;
        }

        _alarm.Set(!_alarm.IsOn());
        AlarmLine = AlarmText();
    }

    /// <summary>On close: a load still running is cancelled, and what it reports is dropped.</summary>
    public void Close() => _request.Cancel();

    private string AlarmText() => _alarm is null
        ? string.Empty
        : _alarm.IsOn()
            ? UiText.Get("Alarm.On", "Alarm on: press A to switch it off.")
            : UiText.Get("Alarm.Off", "Alarm off: press A to switch it on.");
}

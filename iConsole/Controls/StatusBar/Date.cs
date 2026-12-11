using System.Globalization;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;

namespace iConsole.Controls.StatusBar;

public sealed class Date : StatusBarItem, IDisposable, IHoverPanelSource
{
    // Increase interval to reduce cross-thread UI updates during tests and heavy IO operations.
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);

    /// <summary>The format of the text when none is set: the date and the time, to the second.</summary>
    public const string DefaultFormat = "yyyy-MM-dd HH:mm:ss";

    private readonly IDateTimeProviderService _dateTimeProviderService;
    private readonly Timer _timer;
    private volatile bool _isDisposed;
    private string _format = DefaultFormat;

    /// <summary>The custom date format of the text, such as <c>yyyy-MM-dd</c> for the date alone. Changing it redraws the text at once.</summary>
    public string Format
    {
        get => _format;
        set
        {
            if (_format == value)
            {
                return;
            }

            _format = value;
            _ = UpdateText(_dateTimeProviderService.Now);
        }
    }

    public Date(IThemeService themeService, IDateTimeProviderService dateTimeProviderService)
        : base(themeService)
    {
        _dateTimeProviderService = dateTimeProviderService;
        ViewSize = new Size(20, 1);

        _ = UpdateText(_dateTimeProviderService.Now);
        // Use Timer with dueTime = Timeout.Infinite to avoid firing during unit test construction
        // until explicitly started. Tests that need timer behavior can start it via Start().
        _timer = new Timer(OnTimerElapsed, null, Timeout.InfiniteTimeSpan, RefreshInterval);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        // Started here (production init path) rather than in the constructor so reflection/unit-test
        // construction does not spin up a live timer. Guarantees the clock advances every second
        // independently of the render-idle path.
        Start();
    }

    // Start the internal timer (tests can call this if they need live updates).
    public void Start()
    {
        try
        {
            _timer.Change(RefreshInterval, RefreshInterval);
        }
        catch
        {
            // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
        }
    }

    /// <summary>The date in full, the time, the week of the year, and the system's time zone with its UTC offset.</summary>
    public Control CreateHoverPanel()
    {
        var now = _dateTimeProviderService.Now;
        TimeZoneInfo zone = TimeZoneInfo.Local;
        TimeSpan offset = zone.GetUtcOffset(now);
        string dstState = UiText.Get(
            zone.IsDaylightSavingTime(now) ? "Dialog.DateTimeTimeZone.SummerTime" : "Dialog.DateTimeTimeZone.StandardTime",
            zone.IsDaylightSavingTime(now) ? "summer time" : "standard time");
        return new HoverInfoPanel(
        [
            now.ToString("D", CultureInfo.CurrentCulture),
            now.ToString("T", CultureInfo.CurrentCulture),
            string.Format(UiText.Get("Hover.Week", "Week {0}"), ISOWeek.GetWeekOfYear(now)),
            UiText.Get("Dialog.DateTimeTimeZone.TimeZone", "Time zone:") + " " + zone.DisplayName,
            string.Format(UiText.Get("Dialog.DateTimeTimeZone.UtcOffset", "UTC offset: {0} ({1})"), TimeZoneHelper.FormatOffset(offset), dstState),
        ], ThemeService);
    }

    public override void OnIdle()
    {
        _ = UpdateText(_dateTimeProviderService.Now);
        base.OnIdle();
    }

    private void OnTimerElapsed(object? state)
    {
        if (_isDisposed)
        {
            return;
        }

        _ = UpdateText(_dateTimeProviderService.Now);
    }

    private bool UpdateText(DateTime now)
    {
        var text = FormatText(now);
        if (text != Text)
        {
            Text = text;
            StateHasChanged();
            return true;
        }

        return false;
    }

    /// <summary>Formats the time with <see cref="Format"/>; a format the runtime refuses (such as a lone space) shows the default one instead of breaking the draw.</summary>
    private string FormatText(DateTime now)
    {
        try
        {
            return now.ToString(Format);
        }
        catch (FormatException)
        {
            return now.ToString(DefaultFormat);
        }
    }

    #region IDisposable
    public void Dispose()
    {
        Dispose(true);
    }

    private void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _timer.Dispose();
    }
    #endregion
}

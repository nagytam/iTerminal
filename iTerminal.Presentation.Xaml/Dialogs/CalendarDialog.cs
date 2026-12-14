using iConsole.Helper;
using iConsole.Localization;
using iTerminal.Application.Helper;
using iTerminal.Application.Services.NetworkTime;
using iTerminal.Presentation.Helper;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Services;
using System.Globalization;
using iTerminal.Presentation.Model.Calendar;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+D: the month, the day's meetings, the world map of the time zone and the clock against a time server. Its layout is in <c>CalendarDialog.xaml</c>.</summary>
public sealed partial class CalendarDialog : XamlDialog
{
    private const int DialogWidth = 72;
    private const int DialogHeight = 25;
    private const int GridWidth = iConsole.Controls.Calendar.Columns + iConsole.Controls.Calendar.WeekNumberWidth;
    private const int MeetingRows = 4;

    private int HintRows => (int)ViewSize.Height - 2 >= 23 ? 2 : 1;

    private int MessageY => Math.Min(18, (int)ViewSize.Height - 2 - HintRows - 2);

    private int VisibleMeetingRows => Math.Clamp(MessageY - 14, 1, MeetingRows);
    private const int MaxEntryLength = 80;

    private const double MarkerLatitude = 45;

    private static readonly TimeSpan DriftThreshold = TimeSpan.FromSeconds(1);

    private const int ClockRow = 20;

    private readonly IDateTimeProviderService _dateTimeProviderService;
    private Func<TimeZoneInfo> _localTimeZone = () => TimeZoneInfo.Local;
    private readonly MeetingStore _meetings;
    private readonly INetworkTimeService _networkTime;
    private readonly CalendarModel _calendar;

    private NetworkTimeSample? _clock;

    private bool _clockFailed;

    private bool _syncing;

    private Landed? _landed;

    private sealed record Landed(NetworkTimeSample? Sample);

    private string? _entry;
    private string? _entryError;

    private Meeting? _editing;

    private bool _confirmingDelete;

    private int _meetingCursor;
    private DateOnly _cursorDate;

    public CalendarDialog(IThemeService themeService, IServiceProvider services, IDateTimeProviderService dateTimeProviderService, MeetingStore meetings,
        INetworkTimeService networkTime)
        : base(iConsole.Localization.UiText.Get("Dialog.Calendar", "Calendar"), themeService)
    {
        _dateTimeProviderService = dateTimeProviderService;
        _meetings = meetings;
        _networkTime = networkTime;
        _calendar = new CalendarModel(Today());
        _cursorDate = _calendar.SelectedDate;
        InitializeComponent(services);
        // The dialog keeps the keyboard (meetings are typed here), so the grid takes no focus.
        Month.Model = _calendar;
        Month.ShowWeekNumbers = true;
        Month.ShowAdjacentDays = false;
        Month.AlwaysEmphasizeSelection = true;
        Month.CanFocus = false;
        Month.Culture = CultureInfo.CurrentCulture;
        Month.ValueChanged += (_, _) => OnSelectionChanged();
    }

    protected override Size? PreferredSize => new Size(DialogWidth, DialogHeight);


    private void OnSelectionChanged()
    {
        SyncCursorToSelectedDate();
        StateHasChanged();
    }

    public Func<TimeZoneInfo> LocalTimeZone
    {
        get => _localTimeZone;
        set => _localTimeZone = value ?? (() => TimeZoneInfo.Local);
    }

    private DateOnly Today() => DateOnly.FromDateTime(_dateTimeProviderService.Now);

    public override async Task ShowAsync()
    {
        _calendar.Reset(Today());
        _entry = null;
        _entryError = null;
        _editing = null;
        _confirmingDelete = false;
        SyncCursorToSelectedDate();
        await base.ShowAsync();

        // Every opening asks the time server again: the clock may have moved since the last one.
        StartSync();
    }

    private void StartSync()
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        _ = Task.Run(async () =>
        {
            Landed landed;
            try
            {
                landed = new Landed(await _networkTime.QueryAsync());
            }
            catch (Exception)
            {
                // Any failure reads as no answer; the line says so and S asks again.
                landed = new Landed(null);
            }

            Interlocked.Exchange(ref _landed, landed);
        });
        StateHasChanged();
    }

    public override void OnIdle()
    {
        if (Interlocked.Exchange(ref _landed, null) is { } landed)
        {
            _syncing = false;
            _clock = landed.Sample ?? _clock;
            _clockFailed = landed.Sample is null;
            StateHasChanged();
        }

        base.OnIdle();
    }

    private static CultureInfo LanguageCulture => iConsole.Localization.UiText.Current?.Culture ?? CultureInfo.CurrentCulture;

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Month.Culture = LanguageCulture;
        // Centred in the dialog, one row down from the top edge like the month heading it replaces.
        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        Month.Position = new Position(Math.Max(0, (innerWidth - GridWidth) / 2), 0);
    }


    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (_entry is not null)
        {
            yield return ("Enter", UiText.Get("DialogHint.SaveMeeting", "Save the meeting"));
            yield return ("Esc", UiText.Get("DialogHint.DiscardEntry", "Discard the entry"));
            yield break;
        }

        if (_confirmingDelete)
        {
            yield return ("Y", UiText.Get("DialogHint.DeleteMeeting", "Delete the meeting"));
            yield return ("Any other key", UiText.Get("DialogHint.KeepMeeting", "Keep the meeting"));
            yield break;
        }

        yield return ("Arrows", UiText.Get("DialogHint.MoveDayOrWeek", "Move by a day or a week"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.PreviousNextMonth", "Previous or next month"));
        yield return ("Ctrl+PageUp/PageDown", UiText.Get("Hint.PreviousNextYear", "Previous or next year"));
        yield return ("Home", UiText.Get("DialogHint.GoToToday", "Go to today"));
        yield return ("Alt+Up/Down", UiText.Get("DialogHint.ChooseMeetingOfDay", "Choose a meeting of the day"));
        yield return ("Enter/Insert/N", UiText.Get("DialogHint.AddMeeting", "Add a meeting"));
        yield return ("F2", UiText.Get("DialogHint.EditChosenMeeting", "Edit the chosen meeting"));
        yield return ("Delete", UiText.Get("DialogHint.DeleteChosenMeetingAsks", "Delete the chosen meeting (asks first)"));
        yield return ("S", UiText.Get("DialogHint.SyncTime", "Sync the clock with the time server"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (_entry is not null)
        {
            return HandleEntryKey(keyEvent);
        }

        if (_confirmingDelete && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            // Any key but y withdraws the question; Esc is the dialog's own and leaves it as it closes.
            _confirmingDelete = false;
            if (keyEvent.ConsoleKey == ConsoleKey.Y && !keyEvent.Control && !keyEvent.Alt)
            {
                DeleteHighlightedMeeting();
            }

            StateHasChanged();
            return true;
        }

        _confirmingDelete = false;

        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        var alt = keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift;
        var control = keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.LeftArrow when plain:
                return MoveDays(-1);
            case ConsoleKey.RightArrow when plain:
                return MoveDays(1);
            case ConsoleKey.UpArrow when plain:
                return MoveDays(-7);
            case ConsoleKey.DownArrow when plain:
                return MoveDays(7);
            case ConsoleKey.UpArrow when alt:
                return MoveMeetingCursor(-1);
            case ConsoleKey.DownArrow when alt:
                return MoveMeetingCursor(1);
            case ConsoleKey.PageUp when control:
                return MoveYears(-1);
            case ConsoleKey.PageDown when control:
                return MoveYears(1);
            case ConsoleKey.PageUp when plain:
                return MoveMonths(-1);
            case ConsoleKey.PageDown when plain:
                return MoveMonths(1);
            case ConsoleKey.Home when plain:
                _calendar.GoToToday();
                return Moved();
            case ConsoleKey.Enter when plain:
            case ConsoleKey.Insert when plain:
                OpenEntry();
                return true;
            case ConsoleKey.Delete when plain:
                AskToDelete();
                return true;
            case ConsoleKey.F2 when plain:
                EditHighlightedMeeting();
                return true;
        }

        if (plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'n')
        {
            OpenEntry();
            return true;
        }

        if (plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'd')
        {
            AskToDelete();
            return true;
        }

        if (plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'e')
        {
            EditHighlightedMeeting();
            return true;
        }

        if (plain && char.ToLowerInvariant(keyEvent.KeyChar) == 's')
        {
            StartSync();
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    private bool HandleEntryKey(KeyEvent keyEvent)
    {
        if (PasteHelper.IsDeleteWordKey(keyEvent))
        {
            _entry = PasteHelper.DeleteLastWord(_entry ?? string.Empty);
            _entryError = null;
            StateHasChanged();
            return true;
        }

        if (PasteHelper.IsPasteKey(keyEvent))
        {
            PasteHelper.Paste(text =>
            {
                _entry = ((_entry ?? string.Empty) + PasteHelper.SingleLine(text)) is { Length: > MaxEntryLength } longer ? longer[..MaxEntryLength] : (_entry ?? string.Empty) + PasteHelper.SingleLine(text);
                _entryError = null;
            }, StateHasChanged);
            return true;
        }

        if (keyEvent.Control && keyEvent.ConsoleKey == ConsoleKey.U)
        {
            _entry = string.Empty;
            _entryError = null;
            StateHasChanged();
            return true;
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.Escape:
                _entry = null;
                _entryError = null;
                _editing = null;
                break;
            case ConsoleKey.Enter:
                CommitEntry();
                break;
            case ConsoleKey.Backspace when _entry is { Length: > 0 }:
                _entry = _entry[..^1];
                _entryError = null;
                break;
            default:
                var printable = keyEvent.KeyChar != '\0' && !char.IsControl(keyEvent.KeyChar) && !keyEvent.Control && !keyEvent.Alt;
                if (printable && _entry!.Length < MaxEntryLength)
                {
                    _entry += keyEvent.KeyChar;
                    _entryError = null;
                }
                break;
        }

        StateHasChanged();
        return true;
    }

    private void OpenEntry()
    {
        _entry = string.Empty;
        _entryError = null;
        StateHasChanged();
    }

    private void CommitEntry()
    {
        var date = _calendar.SelectedDate;
        if (Meeting.TryParse(_entry!, date, out var meeting, out var error) && meeting is not null)
        {
            // Changing a meeting replaces it under the same identity, so a refused line loses nothing and the event stays the same.
            Meeting stored = _editing is null ? _meetings.Add(meeting) : _meetings.Replace(_editing, meeting);
            _editing = null;
            _entry = null;
            _entryError = null;
            // The cursor follows the stored copy: it carries the identity the store gave it.
            var index = _meetings.On(date).ToList().IndexOf(stored);
            _meetingCursor = Math.Max(0, index);
        }
        else
        {
            _entryError = error;
        }
    }

    private void EditHighlightedMeeting()
    {
        var list = _meetings.On(_calendar.SelectedDate);
        if (_meetingCursor < 0 || _meetingCursor >= list.Count)
        {
            return;
        }

        var meeting = list[_meetingCursor];
        _editing = meeting;
        _entry = $"{meeting.Start:HH\\:mm} {meeting.DurationMinutes} {meeting.Title}";
        _entryError = null;
        StateHasChanged();
    }

    private void AskToDelete()
    {
        var list = _meetings.On(_calendar.SelectedDate);
        if (_meetingCursor >= 0 && _meetingCursor < list.Count)
        {
            _confirmingDelete = true;
            StateHasChanged();
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.LeftClicked && IsOverSyncButton(mouseEvent.Position))
        {
            StartSync();
            return true;
        }

        if (_entry is null && !_confirmingDelete && IsOverMeetings(mouseEvent.Position))
        {
            if (mouseEvent.WheelDelta != 0)
            {
                return MoveMeetingCursor(mouseEvent.WheelDelta > 0 ? -1 : 1);
            }

            if (mouseEvent.LeftClicked)
            {
                int row = (int)(mouseEvent.Position.Y - (AbsolutePosition.Y + 1 + MeetingFirstRow));
                int first = _meetingCursor >= VisibleMeetingRows ? _meetingCursor - VisibleMeetingRows + 1 : 0;
                var count = _meetings.On(_calendar.SelectedDate).Count;
                int index = first + row;
                if (index < count)
                {
                    _meetingCursor = index;
                    StateHasChanged();
                    return true;
                }
            }
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private const int MeetingFirstRow = 14;

    private bool IsOverMeetings(Position position)
    {
        long row = position.Y - (AbsolutePosition.Y + 1 + MeetingFirstRow);
        long column = position.X - (AbsolutePosition.X + 1);
        return row >= 0 && row < VisibleMeetingRows && column >= 0 && column < ViewSize.Width - 2;
    }

    private void DeleteHighlightedMeeting()
    {
        var list = _meetings.On(_calendar.SelectedDate);
        if (_meetingCursor < 0 || _meetingCursor >= list.Count)
        {
            return;
        }

        _meetings.Remove(list[_meetingCursor]);
        _meetingCursor = Math.Clamp(_meetingCursor, 0, Math.Max(0, list.Count - 2));
        StateHasChanged();
    }

    private bool MoveDays(int days)
    {
        _calendar.MoveDays(days);
        return Moved();
    }

    private bool MoveMonths(int months)
    {
        _calendar.MoveMonths(months);
        return Moved();
    }

    private bool MoveYears(int years)
    {
        _calendar.MoveYears(years);
        return Moved();
    }

    private bool MoveMeetingCursor(int delta)
    {
        var count = _meetings.On(_calendar.SelectedDate).Count;
        _meetingCursor = Math.Clamp(_meetingCursor + delta, 0, Math.Max(0, count - 1));
        StateHasChanged();
        return true;
    }

    private bool Moved()
    {
        SyncCursorToSelectedDate();
        StateHasChanged();
        return true;
    }

    private void SyncCursorToSelectedDate()
    {
        if (_calendar.SelectedDate != _cursorDate)
        {
            _cursorDate = _calendar.SelectedDate;
            _meetingCursor = 0;
        }
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        if (ViewSize.IsEmpty)
        {
            return;
        }

        var iw = (int)ViewSize.Width - 2;
        var ih = (int)ViewSize.Height - 2;
        if (iw <= 0 || ih <= 0)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        var gridX = (int)Month.Position.X;
        var gridRows = (int)Month.ViewSize.Height;
        for (var row = 0; row < ih; row++)
        {
            if (row < gridRows)
            {
                // The grid paints its own cells; only the margins beside it are blanked here.
                Put(buffer, 0, row, gridX, string.Empty, colorScheme.Foreground, colorScheme.Background);
                var rightX = gridX + (int)Month.ViewSize.Width;
                Put(buffer, rightX, row, iw - rightX, string.Empty, colorScheme.Foreground, colorScheme.Background);
                continue;
            }

            Put(buffer, 0, row, iw, string.Empty, colorScheme.Foreground, colorScheme.Background);
        }

        DrawZoneMap(buffer, gridX, gridRows, colorScheme);
        DrawSelectedDay(buffer, iw, colorScheme);
        DrawTimeZone(buffer, iw, colorScheme);
        DrawMeetings(buffer, iw, colorScheme);
        DrawClock(buffer, iw, ih, colorScheme);
        DrawHints(buffer, iw, ih, colorScheme);
    }

    private void DrawClock(IBuffer buffer, int iw, int ih, ColorScheme colorScheme)
    {
        if (ClockRow >= ih - HintRows)
        {
            return;
        }

        string button = SyncButtonText;
        int buttonX = iw - 1 - button.Length;
        Put(buffer, buttonX, ClockRow, button.Length, button, colorScheme.SelectedFocusedForeground, colorScheme.Background);

        string server = _clock?.Server ?? string.Empty;
        string text;
        var foreground = colorScheme.Foreground;
        if (_syncing || (_clock is null && !_clockFailed))
        {
            text = iConsole.Localization.UiText.Get("Calendar.NtpChecking", "Time server: checking…");
            foreground = colorScheme.DisabledForeground;
        }
        else if (_clock is null || _clockFailed)
        {
            text = iConsole.Localization.UiText.Get("Calendar.NtpFailed", "Time server: no answer (S tries again)");
            foreground = colorScheme.DisabledForeground;
        }
        else
        {
            // Offset = server time − local clock: negative means the local clock is ahead.
            TimeSpan offset = _clock.Offset;
            string seconds = Math.Abs(offset.TotalSeconds).ToString("0.00", LanguageCulture);
            if (offset.Duration() < DriftThreshold)
            {
                text = string.Format(iConsole.Localization.UiText.Get("Calendar.NtpInStep", "Time server {0}: in step ({1} s)"), server, seconds);
            }
            else
            {
                text = string.Format(
                    offset < TimeSpan.Zero
                        ? iConsole.Localization.UiText.Get("Calendar.NtpFast", "Time server {0}: clock {1} s fast")
                        : iConsole.Localization.UiText.Get("Calendar.NtpSlow", "Time server {0}: clock {1} s slow"),
                    server,
                    seconds);
                foreground = colorScheme.Error;
            }
        }

        Put(buffer, 1, ClockRow, buttonX - 2, text, foreground, colorScheme.Background);
    }

    private string SyncButtonText => iConsole.Localization.UiText.Get("Calendar.SyncButton", "[ Sync time (S) ]");

    private bool IsOverSyncButton(Position position)
    {
        int iw = (int)ViewSize.Width - 2;
        string button = SyncButtonText;
        long row = position.Y - (AbsolutePosition.Y + 1 + ClockRow);
        long column = position.X - (AbsolutePosition.X + 1);
        long start = iw - 1 - button.Length;
        return row == 0 && column >= start && column < start + button.Length;
    }

    private void DrawZoneMap(IBuffer buffer, int gridX, int gridRows, ColorScheme colorScheme)
    {
        // One column of space is kept on each side of the map.
        int mapWidth = gridX - 2;
        if (mapWidth < 8 || gridRows <= 0)
        {
            return;
        }

        TimeSpan standardOffset = LocalTimeZone().BaseUtcOffset;
        string[] map = SchematicWorldMap.RenderBraille(mapWidth, gridRows, standardOffset.TotalHours * 15, MarkerLatitude);
        for (int row = 0; row < map.Length; row++)
        {
            Put(buffer, 1, row, mapWidth, map[row], colorScheme.Foreground, colorScheme.Background);
        }
    }

    private void DrawTimeZone(IBuffer buffer, int iw, ColorScheme colorScheme)
    {
        TimeZoneInfo zone = LocalTimeZone();
        TimeSpan offset = zone.GetUtcOffset(_dateTimeProviderService.UtcNow);
        string sign = offset < TimeSpan.Zero ? "-" : "+";
        TimeSpan magnitude = offset.Duration();
        string text = $"{iConsole.Localization.UiText.Get("Dialog.DateTimeTimeZone.TimeZone", "Time zone:")} {zone.DisplayName}  UTC{sign}{(int)magnitude.TotalHours:00}:{magnitude.Minutes:00}";
        Put(buffer, 0, 12, iw, Center(text, iw), colorScheme.Foreground, colorScheme.Background);
    }

    private void DrawSelectedDay(IBuffer buffer, int iw, ColorScheme colorScheme)
    {
        var selected = _calendar.SelectedDate;
        var daysInYear = DateTime.IsLeapYear(selected.Year) ? 366 : 365;
        var week = CalendarModel.IsoWeek(selected);
        var relative = CalendarModel.RelativeTo(selected, _calendar.Today);

        Put(buffer, 0, 10, iw, Center(selected.ToString("dddd, d MMMM yyyy", LanguageCulture), iw), colorScheme.SelectedFocusedForeground, colorScheme.Background);
        Put(buffer, 0, 11, iw, Center(string.Format(iConsole.Localization.UiText.Get("Calendar.WeekLine", "Week {0}  |  day {1} of {2}  |  {3}"), week, selected.DayOfYear, daysInYear, relative), iw), colorScheme.Foreground, colorScheme.Background);
    }

    private void DrawMeetings(IBuffer buffer, int iw, ColorScheme colorScheme)
    {
        var list = _meetings.On(_calendar.SelectedDate);
        var header = list.Count == 0 ? iConsole.Localization.UiText.Get("Calendar.NoMeetings", "No meetings on this day") : string.Format(iConsole.Localization.UiText.Get("Calendar.Meetings", "Meetings ({0})"), list.Count);
        Put(buffer, 1, 13, iw - 2, header, Color.Cyan, colorScheme.Background);

        var first = _meetingCursor >= VisibleMeetingRows ? _meetingCursor - VisibleMeetingRows + 1 : 0;
        for (var i = 0; i < VisibleMeetingRows; i++)
        {
            var index = first + i;
            var y = 14 + i;
            var remaining = list.Count - (first + VisibleMeetingRows);
            if (i == VisibleMeetingRows - 1 && remaining > 0)
            {
                Put(buffer, 1, y, iw - 2, $"… {remaining + 1} more", colorScheme.DisabledForeground, colorScheme.Background);
                continue;
            }

            if (index >= list.Count)
            {
                Put(buffer, 1, y, iw - 2, string.Empty, colorScheme.Foreground, colorScheme.Background);
                continue;
            }

            var highlighted = index == _meetingCursor;
            var text = (highlighted ? "> " : "  ") + list[index].Describe();
            var foreground = highlighted ? colorScheme.SelectedFocusedForeground : colorScheme.Foreground;
            var background = highlighted ? colorScheme.SelectedFocusedBackground : colorScheme.Background;
            Put(buffer, 1, y, iw - 2, text, foreground, background);
        }

        if (_confirmingDelete && _meetingCursor < list.Count)
        {
            Put(buffer, 1, MessageY, iw - 2, string.Format(iConsole.Localization.UiText.Get("Prompt.DeleteNamed", "Delete \"{0}\"? (y/n)"), list[_meetingCursor].Title), colorScheme.Error, colorScheme.Background);
        }
        else if (_entry is not null)
        {
            Put(buffer, 1, MessageY, iw - 2, string.Format(_editing is null ? iConsole.Localization.UiText.Get("Calendar.NewMeeting", "New meeting: {0}_") : iConsole.Localization.UiText.Get("Calendar.ChangeMeeting", "Change meeting: {0}_"), _entry), colorScheme.SelectedFocusedForeground, colorScheme.Background);
            if (_entryError is not null)
            {
                Put(buffer, 1, MessageY + 1, iw - 2, _entryError, colorScheme.Error, colorScheme.Background);
            }
        }
        else
        {
            Put(buffer, 1, MessageY, iw - 2, iConsole.Localization.UiText.Get("Calendar.AddHint", "N: add a meeting, e.g. 14:30 45 Standup"), colorScheme.DisabledForeground, colorScheme.Background);
        }
    }

    private void DrawHints(IBuffer buffer, int iw, int ih, ColorScheme colorScheme)
    {
        // Whole hints only, and on a short dialog just the second line, which is the one that says how to leave.
        var moving = iConsole.Localization.UiText.Get("Calendar.HintMoving", "Arrows day/week  PgUp/PgDn month  Ctrl+PgUp/PgDn year");
        var acting = iConsole.Localization.UiText.Get("Calendar.HintActing", "Home today  N add  E change  Alt+Up/Down choose  D remove  Esc close");
        if (HintRows == 2)
        {
            Put(buffer, 1, ih - 2, iw - 2, moving.FitHints(iw - 2), colorScheme.Foreground, colorScheme.Background);
        }

        Put(buffer, 1, ih - 1, iw - 2, acting.FitHints(iw - 2), colorScheme.Foreground, colorScheme.Background);
    }

    private void Put(IBuffer buffer, int x, int y, int width, string text, Color foreground, Color background)
    {
        // A row below the inner area would be drawn on the bottom border: a short dialog has no room for the meetings.
        if (width <= 0 || y < 0 || y >= (int)ViewSize.Height - 2)
        {
            return;
        }

        var clipped = text.Length > width ? text[..width] : text.PadRight(width);
        buffer.Write(
            ZOrder,
            new Position(AbsolutePosition.X + 1 + x, AbsolutePosition.Y + 1 + y),
            new Size(width, 1),
            new ConxelString(clipped, foreground, background));
    }

    private static string Center(string text, int width) =>
        text.Length >= width ? text[..width] : text.PadLeft((width + text.Length) / 2).PadRight(width);

    #region Test seams


    #endregion
}

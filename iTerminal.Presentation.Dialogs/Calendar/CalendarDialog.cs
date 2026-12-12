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

namespace iTerminal.Presentation.Dialogs.Calendar;

/// <summary>
/// A month calendar with the selected day's meetings under it. The arrows move the selection by day
/// and week, PgUp/PgDn by month and Ctrl+PgUp/PgDn by year. N (or Enter) types a new meeting for the
/// selected day as "HH:mm [minutes] title"; Alt+Up/Down choose one of the day's meetings and D removes it.
/// Meetings are kept by <see cref="MeetingStore"/>, so they survive a restart.
/// </summary>
public class CalendarDialog : Dialog
{
    private const int DialogWidth = 72;
    private const int DialogHeight = 25;
    private const int GridWidth = iConsole.Controls.Calendar.Columns + iConsole.Controls.Calendar.WeekNumberWidth;
    private const int MeetingRows = 4;

    /// <summary>Two hint lines when the dialog is tall, one when it is short; the prompt and the error sit above them.</summary>
    private int HintRows => (int)ViewSize.Height - 2 >= 23 ? 2 : 1;

    /// <summary>The row of the delete question, the new-meeting prompt and the idle hint (18 when tall); the error is the row under it.</summary>
    private int MessageY => Math.Min(18, (int)ViewSize.Height - 2 - HintRows - 2);

    /// <summary>Up to four meetings; fewer where a short dialog needs the rows for the prompt and the hints.</summary>
    private int VisibleMeetingRows => Math.Clamp(MessageY - 14, 1, MeetingRows);
    private const int MaxEntryLength = 80;

    /// <summary>The marker sits on the 45th parallel: the system gives the zone's meridian (its UTC offset), not a latitude.</summary>
    private const double MarkerLatitude = 45;

    /// <summary>A clock this far from the time server is drifted: the line says so, in the error colour.</summary>
    private static readonly TimeSpan DriftThreshold = TimeSpan.FromSeconds(1);

    /// <summary>The clock line, under the meetings' hints: the status on the left, the sync button on the right.</summary>
    private const int ClockRow = 20;

    private readonly IDateTimeProviderService _dateTimeProviderService;
    private Func<TimeZoneInfo> _localTimeZone = () => TimeZoneInfo.Local;
    private readonly MeetingStore _meetings;
    private readonly INetworkTimeService _networkTime;
    private readonly CalendarModel _calendar;
    private readonly iConsole.Controls.Calendar _grid;

    /// <summary>The last answer of the time server, or null before one has come.</summary>
    private NetworkTimeSample? _clock;

    /// <summary>True when the last query gave no answer.</summary>
    private bool _clockFailed;

    /// <summary>True while a query is out: one at a time, so S and the button do nothing until it lands.</summary>
    private bool _syncing;

    /// <summary>The result of a query, written by its thread and taken by <see cref="OnIdle"/> on the render thread.</summary>
    private Landed? _landed;

    /// <summary>What a query brought back: the reading, or null when the server gave none.</summary>
    private sealed record Landed(NetworkTimeSample? Sample);

    /// <summary>What is being typed for a new meeting, or null when no entry is open.</summary>
    private string? _entry;
    private string? _entryError;

    /// <summary>The meeting the entry line is changing, or null when it is typing a new one.</summary>
    private Meeting? _editing;

    /// <summary>True while "Delete this meeting? (y/n)" is up: the next key answers it.</summary>
    private bool _confirmingDelete;

    /// <summary>The highlighted meeting in the selected day's list.</summary>
    private int _meetingCursor;
    private DateOnly _cursorDate;

    public CalendarDialog(IDateTimeProviderService dateTimeProviderService, MeetingStore meetings, INetworkTimeService networkTime, IThemeService themeService)
        : base(nameof(CalendarDialog), themeService)
    {
        Title = iConsole.Localization.UiText.Get("Dialog.Calendar", "Calendar");
        _dateTimeProviderService = dateTimeProviderService;
        _meetings = meetings;
        _networkTime = networkTime;
        _calendar = new CalendarModel(Today());
        _cursorDate = _calendar.SelectedDate;

        // The month grid is the shared Calendar control, bound to the same model the keys below move. The
        // dialog keeps the keyboard (meetings are typed here, and the entry line must see every key), so the
        // grid takes no focus; it is what a click lands on and what the model's changes redraw.
        _grid = new iConsole.Controls.Calendar(themeService)
        {
            Model = _calendar,
            ShowWeekNumbers = true,
            ShowAdjacentDays = false,
            AlwaysEmphasizeSelection = true,
            CanFocus = false,
            Culture = CultureInfo.CurrentCulture,
        };
        _grid.ValueChanged += (_, _) => OnSelectionChanged();
        AddControl(_grid);
    }

    /// <summary>A click on the grid (or any other change of the model) shows the new day's meetings.</summary>
    private void OnSelectionChanged()
    {
        SyncCursorToSelectedDate();
        StateHasChanged();
    }

    /// <summary>The zone the time-zone line and the map describe. A test sets a fixed one; it defaults to the system's zone.</summary>
    public Func<TimeZoneInfo> LocalTimeZone
    {
        get => _localTimeZone;
        set => _localTimeZone = value ?? (() => TimeZoneInfo.Local);
    }

    private DateOnly Today() => DateOnly.FromDateTime(_dateTimeProviderService.Now);

    /// <summary>
    /// The dialog is built once and opened many times, so "today" is read on each opening and the
    /// selection starts there again rather than where the last visit left it.
    /// </summary>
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

    /// <summary>
    /// Asks the time server on a background thread. The answer is taken by <see cref="OnIdle"/>, so the dialog never waits
    /// for the network and never changes its state from another thread.
    /// </summary>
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

    /// <summary>Month and day names follow the language the user chose, not the one the process runs in.</summary>
    private static CultureInfo LanguageCulture => iConsole.Localization.UiText.Current?.Culture ?? CultureInfo.CurrentCulture;

    public override void OnInitializeLayout()
    {
        _grid.Culture = LanguageCulture;
        if (Parent is not null)
        {
            CenterInParent(new Size(DialogWidth, DialogHeight));
        }

        // Centred in the dialog, one row down from the top edge like the month heading it replaces.
        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        _grid.Position = new Position(1 + Math.Max(0, (innerWidth - GridWidth) / 2), 1);

        base.OnInitializeLayout();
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

    /// <summary>
    /// While a meeting is being typed, every key belongs to the entry — the arrows must not move the
    /// calendar under it. Esc abandons the entry rather than closing the dialog.
    /// </summary>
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

    /// <summary>E or F2: the highlighted meeting goes into the entry line as it would be typed, to be changed.</summary>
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

    /// <summary>
    /// The wheel over the meetings moves the highlight; a click on one highlights it. Nothing answers while a meeting
    /// is being typed or a deletion asked. Over the month grid the grid's own wheel and clicks apply.
    /// </summary>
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

    /// <summary>A different day has a different list, so the highlight goes back to its first meeting.</summary>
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
        var gridX = (int)_grid.Position.X - 1;
        var gridRows = (int)_grid.ViewSize.Height;
        for (var row = 0; row < ih; row++)
        {
            if (row < gridRows)
            {
                // The grid paints its own cells; only the margins beside it are blanked here.
                Put(buffer, 0, row, gridX, string.Empty, colorScheme.Foreground, colorScheme.Background);
                var rightX = gridX + (int)_grid.ViewSize.Width;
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

    /// <summary>
    /// The clock against the time server: the offset, in red once it is a second or more out, and the sync button on the right.
    /// The line is left out on a dialog too short for it, rather than drawn over the hints.
    /// </summary>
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

    /// <summary>A click on the sync button, which is drawn on the clock line at the right.</summary>
    private bool IsOverSyncButton(Position position)
    {
        int iw = (int)ViewSize.Width - 2;
        string button = SyncButtonText;
        long row = position.Y - (AbsolutePosition.Y + 1 + ClockRow);
        long column = position.X - (AbsolutePosition.X + 1);
        long start = iw - 1 - button.Length;
        return row == 0 && column >= start && column < start + button.Length;
    }

    /// <summary>
    /// The schematic world map in the margin left of the month grid, one map row per grid row, with the zone's meridian drawn
    /// as a line and its marker on it. The margin is blanked by <see cref="Draw"/>; a dialog too narrow for a map leaves it empty.
    /// </summary>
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

    /// <summary>The zone's name and its UTC offset as it is now, under the week line.</summary>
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

    internal CalendarModel CalendarForTest => _calendar;
    internal iConsole.Controls.Calendar GridForTest => _grid;
    internal string? EntryForTest => _entry;
    internal bool ConfirmingDeleteForTest => _confirmingDelete;
    internal string? EntryErrorForTest => _entryError;
    internal int MeetingCursorForTest => _meetingCursor;

    #endregion
}

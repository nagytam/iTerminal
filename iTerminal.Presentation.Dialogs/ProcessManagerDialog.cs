using iConsole.Localization;
using iConsole.Controls;
using iConsole.Commands;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using System.Globalization;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Lists the running processes with the memory, processor time and processor affinity each uses, sampled about once a second
/// while the dialog is shown. The table sorts by a click on a header or from the keyboard, and the filter narrows it by name or
/// id. Sampling runs on a worker thread and its result is picked up from <see cref="OnIdle"/>, so the control tree is only
/// touched on the UI thread. The cursor stays on the same process from one sample to the next.
/// The summary line totals the processes shown. Pause freezes the list (Pause and Resume toggle it, with the p key), so a row
/// does not move under the cursor; a kill refreshes it at once even then.
/// Delete, or the Kill button, asks on the summary line whether the selected process is ended; only y ends it.
/// </summary>
public class ProcessManagerDialog : Dialog, ITransientOverlayHost
{
    /// <summary>How often the processes are sampled while the dialog is open.</summary>
    internal static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);
    // After a kill, a paused list samples this often until the process is gone, for at most KillWatchTimeout.
    private static readonly TimeSpan KillWatchInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan KillWatchTimeout = TimeSpan.FromSeconds(10);

    private const int NameColumn = 0;
    private const int IdColumn = 1;
    private const int CpuColumn = 2;
    private const int MemoryColumn = 3;
    private const int AffinityColumn = 4;
    private const int ColumnCount = 5;
    private const int IdWidth = 7;
    private const int CpuWidth = 7;
    private const int MemoryWidth = 10;
    private const int AffinityWidth = 16;
    private const int ColumnGaps = 4;
    private const int KillButtonWidth = 16;
    private const int PauseButtonWidth = 14;

    private readonly ProcessService _processService;
    private readonly ITimeProvider _time;
    private readonly ConcurrentObservableCollection<ProcessSample> _rows = [];
    private readonly Table<ProcessSample> _table;
    private readonly Label _summary;
    private readonly TextBox _textbox;
    private readonly Button _killButton;
    private readonly Button _pauseButton;
    private readonly CloseButton _closeButton;

    // Written by the sampling worker under _gate, read on the UI thread.
    private readonly Lock _gate = new();
    private IReadOnlyList<ProcessSample> _latest = [];
    private int _latestVersion;

    // UI thread only.
    private int _shownVersion;
    private bool _viewChanged;
    private long _lastSampleStarted = -1;
    private int _sortColumn = CpuColumn;
    private bool _sortDescending = true;
    private volatile bool _sampling;
    // Set by the kill worker once the process has ended, so the list is sampled again at once, even while paused.
    private volatile bool _sampleAfterKill;
    // The process ended last, and until when the list keeps sampling for it: the system may still enumerate a terminated
    // process for a moment, and a paused list samples only on request, so one sample could keep the row. UI thread only.
    private int _killedId = -1;
    private long _killWatchUntil;
    // While paused the list stays as it is; the table is still sorted, filtered and can be used.
    private bool _paused;
    // The process a Delete is waiting to end, until its y or n. Shown on the summary line while it waits.
    private ProcessSample? _pendingKill;

    public ProcessManagerDialog(
        IBeepService beepService,
        ProcessService processService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService,
        ITimeProvider time)
        : base(nameof(ProcessManagerDialog), themeService)
    {
        _processService = processService ?? new ProcessService();
        _time = time;

        Title = UiText.Get("Dialog.ProcessManager", "Process manager");
        _textbox = new TextBox(beepService, dateTimeProviderService, themeService) { Label = UiText.Get("Field.Filter", "Filter"), Placeholder = UiText.Get("Field.ProcessNameOrId", "process name or id") };
        AddControl(_textbox);

        _table = new Table<ProcessSample>(_rows, themeService)
        {
            EmptyText = UiText.Get("Empty.Processes", " No process matches the filter."),
            SortColumn = _sortColumn,
            SortDescending = _sortDescending,
        };
        _table.SortRequested += (_, column) => SortBy(column);
        AddControl(_table);

        _summary = new Label(string.Empty, themeService);
        AddControl(_summary);

        // Subscribed once, here: the filter only marks the view as changed, and the next idle pass rebuilds the rows.
        _textbox.PropertyChanged += (_, _) => _viewChanged = true;
        string killText = UiText.Get("Button.KillProcess", "Kill process");
        _killButton = new Button(killText, new BeginKillCommand(this), themeService)
        {
            HotKeyChar = HotKeys.VisibleIn(killText, 'k'),
            IsDestructive = true,
        };
        AddControl(_killButton);
        _pauseButton = new Button(PauseText(), new TogglePauseCommand(this), themeService)
        {
            HotKeyChar = HotKeys.VisibleIn(PauseText(), 'p'),
        };
        AddControl(_pauseButton);
        _closeButton = new CloseButton(themeService);
        AddControl(_closeButton);
    }

    internal Table<ProcessSample> TableForTest => _table;
    internal TextBox FilterBoxForTest => _textbox;
    internal IReadOnlyList<ProcessSample> RowsForTest => [.. _rows.AsSnapshot()];
    internal int SortColumnForTest => _sortColumn;
    internal bool SortDescendingForTest => _sortDescending;
    internal bool IsAskingToKillForTest => _pendingKill is not null;
    internal Button KillButtonForTest => _killButton;
    internal Button PauseButtonForTest => _pauseButton;
    internal bool IsPausedForTest => _paused;

    public override void OnInitializeLayout()
    {
        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.8);
        }

        _textbox.Position = new Position(1, 1);
        _textbox.ViewSize = new Size(ViewSize.Width - 2, 1);
        _textbox.ScrollableModel.ViewSize = _textbox.ViewSize;

        // Rows 2 to Height-5 are the table, the line above the close button says how many are shown.
        _table.Position = new Position(1, 2);
        _table.ViewSize = new Size(ViewSize.Width - 2, ViewSize.Height - 5);
        _table.ScrollableModel.ViewSize = new Size(_table.ViewSize.Width, Math.Max(1, _table.ViewSize.Height - 1));
        ConfigureColumns();

        _summary.Position = new Position(1, ViewSize.Height - 3);
        _summary.ViewSize = new Size(ViewSize.Width - 2, 1);
        _killButton.Position = new Position(1, ViewSize.Height - 2);
        _killButton.ViewSize = new Size(KillButtonWidth, 1);
        _pauseButton.Position = new Position(KillButtonWidth + 2, ViewSize.Height - 2);
        _pauseButton.ViewSize = new Size(PauseButtonWidth, 1);
        int closeX = KillButtonWidth + PauseButtonWidth + 3;
        _closeButton.Position = new Position(closeX, ViewSize.Height - 2);
        _closeButton.ViewSize = new Size(Math.Max(1, ViewSize.Width - closeX - 1), 1);

        base.OnInitializeLayout();
    }

    /// <summary>
    /// The name takes the width that is left. Numbers are right-aligned, so each figure sits under the end of its header.
    /// The affinity is the list of processors the process may run on, such as "0-3,6", or "all".
    /// </summary>
    private void ConfigureColumns()
    {
        // The table leaves its last column one character short of its width, so the columns must fit in one less.
        int nameWidth = Math.Max(4, (int)_table.ViewSize.Width - IdWidth - CpuWidth - MemoryWidth - AffinityWidth - ColumnGaps - 1);
        _table.Columns.Clear();
        _table.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Name", "Name"), nameWidth, p => p.Name));
        _table.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Pid", "PID"), IdWidth,
            p => p.Id.ToString(CultureInfo.InvariantCulture), TextAlignment.Right));
        _table.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Cpu", "CPU"), CpuWidth,
            p => p.CpuPercent is { } cpu ? cpu.ToString("0.0", CultureInfo.InvariantCulture) + "%" : "-", TextAlignment.Right));
        _table.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Memory", "Memory"), MemoryWidth,
            p => p.WorkingSetBytes is { } bytes ? bytes.ToFileSize().Replace("  ", " ").Trim() : "-", TextAlignment.Right));
        _table.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Affinity", "Affinity"), AffinityWidth,
            p => FormatAffinity(p.AffinityMask, Environment.ProcessorCount)));
    }

    /// <summary>
    /// Writes a processor mask as the processor numbers it has, in ranges: "all" when every processor of the machine is
    /// included, "-" when the system did not say and "none" when the mask holds no processor of the machine.
    /// </summary>
    internal static string FormatAffinity(long? mask, int processorCount)
    {
        if (mask is not { } bits)
        {
            return "-";
        }

        int count = Math.Min(processorCount, 63);
        long all = count == 63 ? long.MaxValue : (1L << count) - 1;
        long allowed = bits & all;
        if (allowed == all)
        {
            return UiText.Get("Process.Affinity.All", "all");
        }
        if (allowed == 0)
        {
            return UiText.Get("Process.Affinity.None", "none");
        }

        var ranges = new List<string>();
        int start = -1;
        for (int cpu = 0; cpu <= count; cpu++)
        {
            bool set = cpu < count && (allowed & (1L << cpu)) != 0;
            if (set && start < 0)
            {
                start = cpu;
            }
            else if (!set && start >= 0)
            {
                int end = cpu - 1;
                ranges.Add(start == end ? start.ToString(CultureInfo.InvariantCulture) : $"{start}-{end}");
                start = -1;
            }
        }
        return string.Join(',', ranges);
    }

    public override void OnIdle()
    {
        base.OnIdle();

        long now = _time.MonotonicMilliseconds;
        bool due = _lastSampleStarted < 0 || now - _lastSampleStarted >= RefreshInterval.TotalMilliseconds;
        bool watchingKill = _killedId >= 0 && now - _lastSampleStarted >= KillWatchInterval.TotalMilliseconds;
        if (!_sampling && (_sampleAfterKill || (!_paused && due) || watchingKill))
        {
            _sampleAfterKill = false;
            StartSample(now);
        }

        int version;
        lock (_gate)
        {
            version = _latestVersion;
            // Stop watching once a sample no longer lists the ended process, or when the watch runs out.
            if (_killedId >= 0 && (now >= _killWatchUntil || !_latest.Any(p => p.Id == _killedId)))
            {
                _killedId = -1;
            }
        }

        // Nothing is shown before the first sample lands, so the list does not flash "no process" while it waits.
        if (version > 0 && (version != _shownVersion || _viewChanged))
        {
            _shownVersion = version;
            _viewChanged = false;
            Rebuild();
        }
    }

    private void StartSample(long now)
    {
        _sampling = true;
        _lastSampleStarted = now;
        _ = Task.Run(() =>
        {
            try
            {
                IReadOnlyList<ProcessSample> samples = _processService.Sample();
                lock (_gate)
                {
                    _latest = samples;
                    _latestVersion++;
                }
            }
            finally
            {
                _sampling = false;
            }
        });
    }

    private void Rebuild()
    {
        IReadOnlyList<ProcessSample> latest;
        lock (_gate)
        {
            latest = _latest;
        }

        string filter = _textbox.Text;
        List<ProcessSample> shown = [.. Sorted(latest.Where(p => Matches(p, filter)))];
        ProcessSample? pendingKill = _pendingKill;

        // The cursor stays on the same process while it is listed; otherwise it keeps its row number, clamped.
        int? selectedId = _table.SelectedRow?.Id;
        _table.SortColumn = _sortColumn;
        _table.SortDescending = _sortDescending;
        _rows.ReplaceAll(shown);

        long cursor = selectedId is { } id ? shown.FindIndex(p => p.Id == id) : -1;
        if (cursor < 0)
        {
            cursor = Math.Clamp(_table.ScrollableModel.CursorPosition.Y, 0, Math.Max(0, shown.Count - 1));
        }

        _table.ScrollableModel.CursorPosition.Y = cursor;
        _table.ScrollableModel.ScrollToVisible();
        // While a kill waits for its answer the question stays on the summary line; the count comes back after the answer.
        if (pendingKill is null)
        {
            _summary.Text = Summary(shown, latest.Count);
        }
    }

    /// <summary>
    /// "12 of 230 processes · 4.1 GB memory · 35.2% CPU": the totals are of the processes shown, so a filter narrows them too.
    /// The processor total is of the whole machine, the same scale as each row's share.
    /// </summary>
    private string Summary(IReadOnlyList<ProcessSample> shown, int total)
    {
        string memory = shown.Sum(p => p.WorkingSetBytes ?? 0).ToFileSize().Replace("  ", " ").Trim();
        string cpu = shown.Sum(p => p.CpuPercent ?? 0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        string summary = string.Format(UiText.Get("Process.Shown", "{0} of {1} processes · {2} memory · {3} CPU"),
            shown.Count, total, memory, cpu);
        return _paused ? UiText.Get("Process.Paused", "Paused") + " · " + summary : summary;
    }

    private string PauseText() => _paused
        ? UiText.Get("Process.Resume", "Resume")
        : UiText.Get("Process.Pause", "Pause");

    /// <summary>
    /// Freezes the list, so a process can be read or chosen while it is busy, and starts it again. The table keeps its filter,
    /// sort and cursor while paused; a kill still refreshes the list at once.
    /// </summary>
    private void TogglePause()
    {
        _paused = !_paused;
        string text = PauseText();
        _pauseButton.Title = text;
        _pauseButton.HotKeyChar = HotKeys.VisibleIn(text, 'p');
        _viewChanged = true;
    }

    private sealed class TogglePauseCommand(ProcessManagerDialog dialog) : Command
    {
        public override string Title => UiText.Title("Pause sampling");

        public override Task ExecuteAsync(object? args)
        {
            dialog.TogglePause();
            return Task.CompletedTask;
        }
    }

    private static bool Matches(ProcessSample process, string filter) =>
        process.Name.Contains(filter, StringComparison.InvariantCultureIgnoreCase)
        || process.Id.ToString(CultureInfo.InvariantCulture).Contains(filter, StringComparison.Ordinal);

    private IEnumerable<ProcessSample> Sorted(IEnumerable<ProcessSample> processes) => _sortColumn switch
    {
        NameColumn => Order(processes, p => p.Name, StringComparer.CurrentCultureIgnoreCase),
        IdColumn => Order(processes, p => p.Id),
        CpuColumn => Order(processes, p => p.CpuPercent ?? -1),
        AffinityColumn => Order(processes, p => p.AffinityMask ?? -1),
        _ => Order(processes, p => p.WorkingSetBytes ?? -1),
    };

    private IEnumerable<ProcessSample> Order<TKey>(IEnumerable<ProcessSample> processes, Func<ProcessSample, TKey> key, IComparer<TKey>? comparer = null) =>
        _sortDescending
            ? processes.OrderByDescending(key, comparer).ThenBy(p => p.Id)
            : processes.OrderBy(key, comparer).ThenBy(p => p.Id);

    /// <summary>
    /// Sorts by <paramref name="column"/>. Choosing the column that is already sorted reverses the order; a new column starts with
    /// the order that suits it: the biggest CPU and memory users first, names and ids in ascending order.
    /// </summary>
    private void SortBy(int column)
    {
        if (column == _sortColumn)
        {
            _sortDescending = !_sortDescending;
        }
        else
        {
            _sortColumn = column;
            _sortDescending = column is CpuColumn or MemoryColumn;
        }

        _viewChanged = true;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Type", UiText.Get("DialogHint.FilterProcesses", "Filter the processes"));
        yield return ("Up/Down", UiText.Get("DialogHint.MoveOverProcesses", "Move over the processes, even from the filter box"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.MovePageAtATime", "Move a page at a time"));
        yield return ("Ctrl+Home/End", UiText.Get("DialogHint.JumpFirstLastProcess", "Jump to the first or last process"));
        yield return ("Ctrl+Left/Right", UiText.Get("DialogHint.ProcessSortColumn", "Choose the column to sort by (table focused)"));
        yield return ("Ctrl+Down", UiText.Get("DialogHint.ProcessSortDirection", "Reverse the sort order"));
        yield return ("Delete", UiText.Get("DialogHint.KillProcess", "End the selected process (table focused)"));
    }

    /// <summary>Esc takes the kill question down and leaves the dialog open.</summary>
    public bool IsOverlayOpen => _pendingKill is not null;

    public void CloseOverlay() => CancelKill();

    /// <summary>
    /// Asks, on the summary line, whether the selected process is ended. The process is not ended until the user answers y.
    /// The dialog's own process is never offered, so the process manager cannot end itself.
    /// </summary>
    private void BeginKill()
    {
        if (_table.SelectedRow is not { } row || row.Id == Environment.ProcessId)
        {
            return;
        }

        _pendingKill = row;
        _summary.Text = string.Format(UiText.Get("Process.ConfirmKill", "End {0} (PID {1})?  y:yes  n:no"), row.Name, row.Id);
    }

    private void CancelKill()
    {
        _pendingKill = null;
        // The next idle pass puts the count back on the summary line.
        _viewChanged = true;
    }

    private void AnswerKill(bool yes)
    {
        ProcessSample? pending = _pendingKill;
        CancelKill();
        if (!yes || pending is null)
        {
            return;
        }

        // Ending a process is a system call, so it runs on a worker and the key handler does not wait for it; the next
        // sample shows the process gone.
        int id = pending.Id;
        _killedId = id;
        _killWatchUntil = _time.MonotonicMilliseconds + (long)KillWatchTimeout.TotalMilliseconds;
        _ = Task.Run(() =>
        {
            ProcessService.Kill(id);
            _sampleAfterKill = true;
        });
        _viewChanged = true;
    }

    private sealed class BeginKillCommand(ProcessManagerDialog dialog) : Command
    {
        public override string Title => UiText.Title("Kill a process");

        public override bool CanExecute() => dialog._table.SelectedRow is not null;

        public override Task ExecuteAsync(object? args)
        {
            dialog.BeginKill();
            return Task.CompletedTask;
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Esc is not an answer: it takes the question down through IsOverlayOpen and CloseOverlay, and the dialog stays open.
        if (_pendingKill is not null && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            // Shift is allowed so that Y answers yes too; Ctrl and Alt combinations are not answers.
            bool plain = !keyEvent.Control && !keyEvent.Alt;
            char answer = char.ToLowerInvariant(keyEvent.KeyChar);
            if (plain && (answer is 'y' or 'n' || (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Shift)))
            {
                AnswerKill(answer == 'y');
                return true;
            }
            // Any other key drops the question and then does what it does.
            AnswerKill(false);
        }

        if (_table.IsFocused && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.Delete)
        {
            BeginKill();
            return true;
        }

        if (_textbox.IsFocused
            && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await _table.HandleKeyEventAsync(keyEvent);
        }

        // Home and End belong to the filter's cursor, so Ctrl+Home and Ctrl+End reach the first and the last process.
        if (_textbox.IsFocused && keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.Home or ConsoleKey.End)
        {
            return await _table.HandleKeyEventAsync(new KeyEvent(keyEvent.KeyChar, keyEvent.ConsoleKey, false, false, false));
        }

        // Ctrl+Left and Ctrl+Right stay with the filter's word movement while it has focus.
        if (_table.IsFocused && keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
        {
            int step = keyEvent.ConsoleKey == ConsoleKey.RightArrow ? 1 : ColumnCount - 1;
            SortBy((_sortColumn + step) % ColumnCount);
            return true;
        }

        if (keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.DownArrow)
        {
            SortBy(_sortColumn);
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}

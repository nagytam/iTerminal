using iConsole.Localization;
using iConsole.Controls;
using iConsole.Commands;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Layouts;
using iConsole.Xaml;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using System.Globalization;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Alt+F12: the running processes with the memory, processor time and affinity each uses, sampled about once a second on a worker
/// while the dialog is shown. The table sorts by a header click or from the keyboard, the filter narrows it by name or id, Pause
/// freezes it, and a kill asks y or n on the summary line. Its layout is in <c>ProcessesDialog.xaml</c>.
/// </summary>
public sealed partial class ProcessesDialog : XamlDialog, ITransientOverlayHost
{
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
    private readonly Button _killButton;
    private readonly Button _pauseButton;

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
    // Why the last kill did not end its process, or why it was not tried. Set by the kill worker or on the UI thread, shown on
    // the summary line until the next key.
    private volatile string? _killNotice;
    // Set by the sampling worker when a sample fails; cleared by the next one that lands.
    private volatile bool _sampleFailed;
    private bool _failureShown;

    public ProcessesDialog(IThemeService themeService, IServiceProvider services, ProcessService processService, ITimeProvider time)
        : base(UiText.Get("Dialog.ProcessManager", "Process manager"), themeService)
    {
        _processService = processService;
        _time = time;
        InitializeComponent(services);

        FilterBox.Label = UiText.Get("Field.Filter", "Filter");
        FilterBox.Placeholder = UiText.Get("Field.ProcessNameOrId", "process name or id");
        Processes.EmptyText = UiText.Get("Empty.ProcessesReading", " Reading processes…");
        Processes.SortColumn = _sortColumn;
        Processes.SortDescending = _sortDescending;
        Processes.SortRequested += (_, column) => SortBy(column);
        // Subscribed once, here: the filter only marks the view as changed, and the next idle pass rebuilds the rows.
        FilterBox.PropertyChanged += (_, _) => _viewChanged = true;

        string killText = UiText.Get("Button.KillProcess", "Kill process");
        _killButton = new Button(killText, new BeginKillCommand(this), themeService)
        {
            HotKeyChar = HotKeys.VisibleIn(killText, 'k'),
            IsDestructive = true,
        };
        _pauseButton = new Button(PauseText(), new TogglePauseCommand(this), themeService)
        {
            HotKeyChar = HotKeys.VisibleIn(PauseText(), 'p'),
        };
        ButtonRow.Add(_killButton, SizeRule.Fixed(KillButtonWidth));
        ButtonRow.Add(_pauseButton, SizeRule.Fixed(PauseButtonWidth));
        ButtonRow.Add(new CloseButton(themeService), SizeRule.Fill(1));
    }

    protected override iConsole.Controls.IControl? InitialFocus => FilterBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Processes.ScrollableModel.ViewSize = new Size(Processes.ViewSize.Width, Math.Max(1, Processes.ViewSize.Height - 1));
        ConfigureColumns();
    }

    private void ConfigureColumns()
    {
        // The table leaves its last column one character short of its width, so the columns must fit in one less.
        int nameWidth = Math.Max(4, (int)Processes.ViewSize.Width - IdWidth - CpuWidth - MemoryWidth - AffinityWidth - ColumnGaps - 1);
        Processes.Columns.Clear();
        Processes.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Name", "Name"), nameWidth, p => p.Name));
        Processes.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Pid", "PID"), IdWidth,
            p => p.Id.ToString(CultureInfo.InvariantCulture), TextAlignment.Right));
        Processes.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Cpu", "CPU"), CpuWidth,
            p => p.CpuPercent is { } cpu ? cpu.ToString("0.0", CultureInfo.InvariantCulture) + "%" : "-", TextAlignment.Right));
        Processes.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Memory", "Memory"), MemoryWidth,
            p => p.WorkingSetBytes is { } bytes ? bytes.ToFileSize().Replace("  ", " ").Trim() : "-", TextAlignment.Right));
        Processes.Columns.Add(new ColumnDefinition<ProcessSample>(UiText.Get("Process.Column.Affinity", "Affinity"), AffinityWidth,
            p => FormatAffinity(p.AffinityMask, Environment.ProcessorCount)));
    }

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

        // Nothing is shown before the first sample lands; a failed first sample says so instead of reading forever.
        if (version == 0 && _sampleFailed && !_failureShown)
        {
            _failureShown = true;
            Processes.EmptyText = UiText.Get("Empty.ProcessesFailed", " Could not read the process list. Trying again.");
        }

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

                _sampleFailed = false;
            }
            catch (Exception)
            {
                _sampleFailed = true;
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

        string filter = FilterBox.Text;
        List<ProcessSample> shown = [.. Sorted(latest.Where(p => Matches(p, filter)))];
        ProcessSample? pendingKill = _pendingKill;

        // The cursor stays on the same process while it is listed; otherwise it keeps its row number, clamped.
        int? selectedId = Processes.SelectedRow?.Id;
        Processes.SortColumn = _sortColumn;
        Processes.SortDescending = _sortDescending;
        Processes.Items.ReplaceAll(shown);

        long cursor = selectedId is { } id ? shown.FindIndex(p => p.Id == id) : -1;
        if (cursor < 0)
        {
            cursor = Math.Clamp(Processes.ScrollableModel.CursorPosition.Y, 0, Math.Max(0, shown.Count - 1));
        }

        Processes.EmptyText = latest.Count == 0
            ? UiText.Get("Empty.ProcessesNone", " No processes listed.")
            : UiText.Get("Empty.Processes", " No process matches the filter.");
        Processes.ScrollableModel.CursorPosition.Y = cursor;
        Processes.ScrollableModel.ScrollToVisible();
        // While a kill waits for its answer the question stays on the summary line; the count comes back after the answer.
        if (pendingKill is null)
        {
            SummaryLine.Text = _killNotice ?? Summary(shown, latest.Count);
        }
    }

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

    private void TogglePause()
    {
        _paused = !_paused;
        string text = PauseText();
        _pauseButton.Title = text;
        _pauseButton.HotKeyChar = HotKeys.VisibleIn(text, 'p');
        _viewChanged = true;
    }

    private sealed class TogglePauseCommand(ProcessesDialog dialog) : Command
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

    public bool IsOverlayOpen => _pendingKill is not null;

    public void CloseOverlay() => CancelKill();

    private void BeginKill()
    {
        // A filter or sort typed since the last idle pass is not on screen yet: the question must name the row the table shows.
        if (_viewChanged)
        {
            _viewChanged = false;
            Rebuild();
        }

        if (Processes.SelectedRow is not { } row)
        {
            return;
        }

        if (row.Id == Environment.ProcessId)
        {
            _killNotice = UiText.Get("Process.KillOwn", "iTerminal does not end itself here. Use a shell to end it.");
            _viewChanged = true;
            return;
        }

        _pendingKill = row;
        SummaryLine.Text = string.Format(UiText.Get("Process.ConfirmKill", "End {0} (PID {1})?  y:yes  n:no"), row.Name, row.Id);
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
        string name = pending.Name;
        _killNotice = null;
        _ = Task.Run(() =>
        {
            // A process that is still listed after the refusal is one the system would not end: say so, and why.
            if (!ProcessService.Kill(id) && ProcessService.Exists(id))
            {
                _killNotice = string.Format(UiText.Get("Process.KillRefused",
                    "Could not end {0} (PID {1}): access denied. Run iTerminal as an administrator, or end it from a shell."), name, id);
            }

            _sampleAfterKill = true;
        });
        _viewChanged = true;
    }

    private sealed class BeginKillCommand(ProcessesDialog dialog) : Command
    {
        public override string Title => UiText.Title("Kill a process");

        public override bool CanExecute() => dialog.Processes.SelectedRow is not null;

        public override Task ExecuteAsync(object? args)
        {
            dialog.BeginKill();
            return Task.CompletedTask;
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // A notice about a kill stays until the next key, which takes it down and puts the count back.
        if (_killNotice is not null)
        {
            _killNotice = null;
            _viewChanged = true;
        }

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

        // Esc with a filter typed clears the filter first; the next Esc closes the dialog, as in the other monitors.
        if (keyEvent.ConsoleKey == ConsoleKey.Escape && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift
            && FilterBox.Text.Length > 0)
        {
            FilterBox.Text = string.Empty;
            return true;
        }

        if (Processes.IsFocused && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.Delete)
        {
            BeginKill();
            return true;
        }

        if (FilterBox.IsFocused
            && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await Processes.HandleKeyEventAsync(keyEvent);
        }

        // Home and End belong to the filter's cursor, so Ctrl+Home and Ctrl+End reach the first and the last process.
        if (FilterBox.IsFocused && keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.Home or ConsoleKey.End)
        {
            return await Processes.HandleKeyEventAsync(new KeyEvent(keyEvent.KeyChar, keyEvent.ConsoleKey, false, false, false));
        }

        // Ctrl+Left and Ctrl+Right stay with the filter's word movement while it has focus.
        if (Processes.IsFocused && keyEvent.Control && !keyEvent.Alt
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

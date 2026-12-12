using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Controls.ScrollBar;
using iConsole.Controls.Charts;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Model;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Application.Helper;
using iTerminal.Presentation.Helper;
using iTerminal.Presentation.Controls;
using iTerminal.Domain.Data;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Application.Services.Drives;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Alt+F9: the drives as a table (drive, label, type, file system, total, free and used share), the facts about the drive under
/// the cursor, and what can be done to it. Enter opens the drive in the panel; E ejects it, F formats it, M mounts or unmounts a
/// disk image and R reads the drive's facts and BitLocker again.
///
/// <list type="bullet">
/// <item>The columns are real columns with headers. A narrow dialog drops the optional ones (label, type, file system) before the
/// drive, usage, free and total columns, so the usage bar always shows.</item>
/// <item>A click on a header, or Ctrl+Left/Right, sorts by that column; a second choice reverses it. "/" focuses the filter, which
/// narrows the list by drive, label, type or file system, and T shows one kind of drive only. Esc clears the filter first.</item>
/// <item>Facts about a drive are read on a background task when the cursor arrives on it: a card reader or a locked volume can take
/// seconds, and <c>Draw</c> and the key handler must not wait for it.</item>
/// <item>An action is a task too, and the dialog says so ("Ejecting E:...") until it ends; the outcome is a toast as well as the
/// status line, since the dialog may be closed by then.</item>
/// <item>Format asks for the drive letter back in a dialog of its own and is refused outright for the system drive and for any
/// drive a panel, or this program, is using.</item>
/// </list>
/// </summary>
public class DiskManagerDialog : Dialog, ITransientOverlayHost
{
    /// <summary>Lines of facts under the table.</summary>
    private const int DetailRows = 6;

    /// <summary>Cells of the usage bar in a row and in the details pane.</summary>
    private const int UsageBarCells = 10;

    /// <summary>The usage bar as it is drawn: the bar, then the percentage in a field of three and a sign (" 76%" or "100%").</summary>
    private const int UsedWidth = UsageBarCells + 5;

    private const int TotalWidth = 9;
    private const int FreeWidth = 9;
    private const int LabelWidth = 14;
    private const int TypeWidth = 10;
    private const int FileSystemWidth = 11;

    /// <summary>The narrowest the drive column may get before an optional column is left out.</summary>
    private const int MinDriveWidth = 14;

    /// <summary>A volume this full is drawn in red: nearly no room is left on it.</summary>
    private const double FullFraction = 0.9;

    // Read on each use, so a language change shows in the empty text on the next rebuild.
    private static string ReadingText => " " + UiText.Get("DiskMgr.Reading", "Reading the drives…");
    private static string NoneText => " " + UiText.Get("DiskMgr.NoDrives", "No drives found.");
    private static string NoMatchText => " " + UiText.Get("DiskMgr.NoMatch", "No drive matches the filter.");

    /// <summary>The table's columns, in the order they are drawn.</summary>
    internal enum DriveColumn { Drive, Label, Type, FileSystem, Total, Free, Used }

    /// <summary>The kinds of drive the list can be narrowed to with T.</summary>
    private enum KindFilter { All, Fixed, Removable, Network, Optical }

    /// <summary>The columns a narrow dialog gives up, in the order it gives them up: the first is the first to go.</summary>
    private static readonly DriveColumn[] OptionalColumns = [DriveColumn.Label, DriveColumn.Type, DriveColumn.FileSystem];

    private TaskManager _taskManager { get; set; }
    private DriveInfoModel _driveInfoModel { get; set; }
    private readonly ConcurrentObservableCollection<Drive> _rows = [];
    private readonly Table<Drive> _table;
    private readonly ScrollBar _scrollBar;
    private readonly TextBox _filter;
    private readonly InfoLines _details;
    private readonly Label _statusLine;
    private readonly List<(Button Button, int Width)> _actionButtons = [];
    private readonly CloseButton _closeButton;
    private readonly IDriveActionsService? _driveActions;
    private readonly IContentModelService? _contentModelService;
    private readonly INotificationService? _notifications;
    private readonly FormatDriveDialog? _formatDialog;
    private readonly DiskImageDialog? _imageDialog;

    // UI thread only. The drives the rows were last built from: the job replaces a drive's object when it changes.
    private Drive[] _shownDrives = [];
    private List<DriveColumn> _visibleColumns = [];
    private DriveColumn? _sortColumn;
    private bool _sortDescending;
    private KindFilter _kindFilter = KindFilter.All;
    private string _countText = string.Empty;
    private bool _viewChanged;

    private string _shownRoot = string.Empty;
    private long _detailsGeneration;
    private volatile bool _detailsChanged;
    private IReadOnlyList<InfoLines.Line> _detailLines = [];
    private string _status = string.Empty;
    private bool _statusIsError;

    /// <summary>The root of the drive an eject question is asked about, while the summary line waits for y or n.</summary>
    private string? _pendingEject;
    private volatile bool _isBusy;

    public DiskManagerDialog(
        TaskManager taskManager,
        DriveInfoModel driveInfoModel,
        IThemeService themeService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IDriveActionsService? driveActions = null,
        IContentModelService? contentModelService = null,
        INotificationService? notifications = null,
        FormatDriveDialog? formatDialog = null,
        DiskImageDialog? imageDialog = null)
        : base(nameof(DiskManagerDialog), themeService)
    {
        // Support reflection-based instantiation in unit tests where dependencies
        // may be provided as null. Use simple defaults to avoid NullReferenceException
        // during construction while preserving normal DI behavior when non-null
        // instances are supplied.
        _taskManager = taskManager ?? new TaskManager();
        _driveInfoModel = driveInfoModel ?? new DriveInfoModel();
        _driveActions = driveActions;
        _contentModelService = contentModelService;
        _notifications = notifications;
        _formatDialog = formatDialog;
        _imageDialog = imageDialog;
        Title = UiText.Get("Dialog.DiskManager", "Disk manager");

        _filter = new TextBox(beepService, dateTimeProviderService, themeService)
        {
            Label = UiText.Get("Field.Filter", "Filter"),
            Placeholder = UiText.Get("Field.DriveFilter", "drive, label, type or file system"),
        };
        // The filter only marks the view as changed; the next idle pass rebuilds the rows.
        _filter.PropertyChanged += (_, _) => _viewChanged = true;

        _table = new Table<Drive>(_rows, themeService)
        {
            EmptyText = ReadingText,
            RowForeground = RowColor,
        };
        _table.SortRequested += (_, index) =>
        {
            if (index >= 0 && index < _visibleColumns.Count)
            {
                SortBy(_visibleColumns[index]);
            }
        };
        _table.RowActivated += (_, _) => _ = OpenSelectedAsync();
        _scrollBar = new ScrollBar(themeService)
        {
            ScrollableModel = _table.ScrollableModel
        };
        _details = new InfoLines(themeService);
        _statusLine = new Label(string.Empty, themeService);

        // The table comes first: the first control that can take focus gets it, and the letter keys act on the drive under the cursor.
        AddControl(_table);
        AddControl(_scrollBar);
        AddControl(_filter);
        AddControl(_details);
        AddControl(_statusLine);

        _actionButtons.Add(ActionButton(themeService, "DiskMgr.Button.Open", "Open", 'o', () => OpenSelectedAsync()));
        _actionButtons.Add(ActionButton(themeService, "DiskMgr.Button.Eject", "Eject", 'e', () => Eject()));
        _actionButtons.Add(ActionButton(themeService, "DiskMgr.Button.Format", "Format", 'f', () => FormatAsync()));
        _actionButtons.Add(ActionButton(themeService, "DiskMgr.Button.Image", "Disk image", 'm', () => ShowImageDialogAsync(string.Empty)));
        _actionButtons.Add(ActionButton(themeService, "DiskMgr.Button.Refresh", "Refresh", 'r', () => RefreshAsync()));
        _closeButton = new CloseButton(themeService);
        AddControl(_closeButton);
    }

    /// <summary>The drive under the cursor — the row, not the selection flag only Enter sets.</summary>
    public Drive? SelectedDrive => _table.SelectedRow;

    /// <summary>The facts shown for the drive under the cursor, as text, for a test to read.</summary>
    public string DetailsText => _details.Text;

    /// <summary>The last status line.</summary>
    public string Status => _status;

    /// <summary>The action or the details read started last; it exists so a test can wait for it.</summary>
    public Task PendingOperation { get; private set; } = Task.CompletedTask;

    /// <summary>The number of rows the table holds, after the filter and the kind; for a test.</summary>
    internal int ShownCount => _rows.Count;

    /// <summary>The column the table is sorted by, or null while it keeps the order the job listed the drives in; for a test.</summary>
    internal DriveColumn? SortColumnForTest => _sortColumn;

    /// <summary>The columns the table draws at its current width, in order; for a test.</summary>
    internal IReadOnlyList<DriveColumn> VisibleColumnsForTest => _visibleColumns;

    /// <summary>The filter box; for a test.</summary>
    internal TextBox FilterForTest => _filter;

    public override void OnIdle()
    {
        var drives = _driveInfoModel.Drives.AsSnapshot();
        if (_viewChanged || !drives.SequenceEqual(_shownDrives, ReferenceEqualityComparer.Instance))
        {
            _shownDrives = drives.ToArray();
            _viewChanged = false;
            Rebuild();
        }

        bool narrowed = _filter.Text.Length > 0 || _kindFilter != KindFilter.All;
        string emptyText = narrowed ? NoMatchText : NoneText;
        _table.EmptyText = _driveInfoModel.IsLoaded ? emptyText : ReadingText;
        FollowCursor();
        RefreshStatusLine();
        base.OnIdle();
    }

    public override void OnInitializeLayout()
    {
        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.8);
        }

        int width = (int)ViewSize.Width;
        int height = (int)ViewSize.Height;
        int buttonRow = height - 2;
        int statusRow = height - 3;
        int detailsTop = statusRow - DetailRows;
        // Rows 2 to detailsTop-2 are the table; the row above the details stays blank.
        int tableHeight = Math.Max(3, detailsTop - 3);

        _filter.Position = new Position(1, 1);
        _filter.ViewSize = new Size(Math.Max(1, width - 2), 1);
        _filter.ScrollableModel.ViewSize = _filter.ViewSize;

        _table.Position = new Position(1, 2);
        _table.ViewSize = new Size(Math.Max(1, width - 4), tableHeight);
        _table.ScrollableModel.ViewSize = new Size(_table.ViewSize.Width, Math.Max(1, _table.ViewSize.Height - 1));
        ConfigureColumns();

        _scrollBar.Position = new Position(width - 2, 2);
        _scrollBar.ViewSize = new Size(1, tableHeight);

        _details.Position = new Position(2, detailsTop);
        _details.ViewSize = new Size(Math.Max(1, width - 4), DetailRows);

        _statusLine.Position = new Position(2, statusRow);
        _statusLine.ViewSize = new Size(Math.Max(1, width - 4), 1);

        int x = 2;
        foreach (var (button, buttonWidth) in _actionButtons)
        {
            button.Position = new Position(x, buttonRow);
            button.ViewSize = new Size(buttonWidth, 1);
            x += buttonWidth + 1;
        }
        _closeButton.Position = new Position(x, buttonRow);
        _closeButton.ViewSize = new Size(Math.Max(8, width - x - 2), 1);

        base.OnInitializeLayout();
    }

    // ---- columns --------------------------------------------------------------------------------

    /// <summary>
    /// The columns that fit a table this wide. The drive column, the total, the free space and the usage are always there; the label,
    /// the type and the file system come in order while the drive column keeps <see cref="MinDriveWidth"/>.
    /// </summary>
    internal static List<DriveColumn> ColumnsFor(int tableWidth)
    {
        // The table leaves its last column one character short of its width, and the columns are separated by one space.
        int usable = tableWidth - 1;
        var chosen = new List<DriveColumn> { DriveColumn.Drive, DriveColumn.Total, DriveColumn.Free, DriveColumn.Used };
        foreach (var optional in OptionalColumns)
        {
            chosen.Add(optional);
            if (DriveWidthFor(chosen, usable) < MinDriveWidth)
            {
                chosen.Remove(optional);
            }
        }

        // The enum's order is the order the columns are drawn in.
        return [.. chosen.OrderBy(column => column)];
    }

    private static int DriveWidthFor(List<DriveColumn> columns, int usable) =>
        usable - columns.Sum(column => FixedWidthOf(column)) - (columns.Count - 1);

    private static int FixedWidthOf(DriveColumn column) => column switch
    {
        DriveColumn.Label => LabelWidth,
        DriveColumn.Type => TypeWidth,
        DriveColumn.FileSystem => FileSystemWidth,
        DriveColumn.Total => TotalWidth,
        DriveColumn.Free => FreeWidth,
        DriveColumn.Used => UsedWidth,
        _ => 0,
    };

    private void ConfigureColumns()
    {
        int tableWidth = (int)_table.ViewSize.Width;
        var columns = ColumnsFor(tableWidth);
        int driveWidth = Math.Max(4, DriveWidthFor(columns, tableWidth - 1));

        _visibleColumns = columns;
        _table.Columns.Clear();
        foreach (var column in columns)
        {
            _table.Columns.Add(DefinitionOf(column, driveWidth));
        }
        _table.SortColumn = _sortColumn is { } sort ? columns.IndexOf(sort) : -1;
        _table.SortDescending = _sortDescending;
    }

    private static ColumnDefinition<Drive> DefinitionOf(DriveColumn column, int driveWidth) => column switch
    {
        DriveColumn.Drive => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Drive", "Drive"), driveWidth, d => RootOf(d)),
        DriveColumn.Label => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Column.Label", "Label"), LabelWidth, d => d.VolumeLabel),
        DriveColumn.Type => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Type", "Type"), TypeWidth, d => TypeText(d)),
        DriveColumn.FileSystem => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Column.FileSystem", "File system"), FileSystemWidth, d => d.FileSystem),
        DriveColumn.Total => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Column.Total", "Total"), TotalWidth, d => SizeText(d.TotalBytes), TextAlignment.Right),
        DriveColumn.Free => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Column.Free", "Free"), FreeWidth, d => SizeText(d.FreeBytes), TextAlignment.Right),
        _ => new ColumnDefinition<Drive>(UiText.Get("DiskMgr.Column.Used", "Used"), UsedWidth, d => d.UsedFraction is { } used ? UsageBar(used) : "-", TextAlignment.Right),
    };

    /// <summary>A row of a volume this full is drawn in red; the others keep the table's colour.</summary>
    private static Color? RowColor(Drive drive) => drive.UsedFraction >= FullFraction ? Color.Red : null;

    /// <summary>A bar of <see cref="UsageBarCells"/> cells and the percentage it stands for.</summary>
    private static string UsageBar(double used) => Gauge.BuildBar(used, UsageBarCells) + $" {used * 100,3:0}%";

    private static string SizeText(long? bytes) => bytes is { } value ? FormatSize(value) : "-";

    private static string TypeText(Drive drive)
    {
        if (drive.IsCloud)
        {
            return UiText.Get("DiskMgr.KindCloud", "Cloud");
        }
        return drive.DriveInfo is null ? UiText.Get("DiskMgr.KindMemory", "Memory") : DriveTypeText.Of(drive.DriveInfo.DriveType);
    }

    // ---- rows, filter and sort ------------------------------------------------------------------

    /// <summary>Rebuilds the rows from the drives the job listed, keeping the cursor on the drive it was on.</summary>
    private void Rebuild()
    {
        string? cursor = SelectedDrive is { } selected ? RootOf(selected) : null;
        var all = _shownDrives;
        var shown = Sorted(all.Where(d => MatchesKind(d) && MatchesText(d, _filter.Text))).ToList();
        _rows.ReplaceAll(shown);

        int index = cursor is null ? -1 : shown.FindIndex(d => RootOf(d) == cursor);
        if (index < 0)
        {
            index = Math.Clamp((int)_table.ScrollableModel.CursorPosition.Y, 0, Math.Max(0, shown.Count - 1));
        }
        _table.ScrollableModel.CursorPosition.Y = index;
        _table.ScrollableModel.ScrollToVisible();

        string kind = _kindFilter == KindFilter.All
            ? UiText.Get("DiskMgr.AllTypes", "all types")
            : DriveTypeText.Of(KindType(_kindFilter));
        _countText = string.Format(UiText.Get("DiskMgr.Shown", "{0} of {1} drives, {2}"), shown.Count, all.Length, kind);
        StateHasChanged();
    }

    private bool MatchesKind(Drive drive) => _kindFilter == KindFilter.All || drive.DriveInfo?.DriveType == KindType(_kindFilter);

    private static DriveType? KindType(KindFilter filter) => filter switch
    {
        KindFilter.Fixed => DriveType.Fixed,
        KindFilter.Removable => DriveType.Removable,
        KindFilter.Network => DriveType.Network,
        KindFilter.Optical => DriveType.CDRom,
        _ => null,
    };

    /// <summary>A drive matches when the filter is in its root, label, type or file system; an empty filter matches all.</summary>
    private static bool MatchesText(Drive drive, string filter) =>
        filter.Length == 0
        || Contains(RootOf(drive), filter)
        || Contains(drive.VolumeLabel, filter)
        || Contains(TypeText(drive), filter)
        || Contains(drive.FileSystem, filter);

    private static bool Contains(string text, string filter) => text.Contains(filter, StringComparison.CurrentCultureIgnoreCase);

    private IEnumerable<Drive> Sorted(IEnumerable<Drive> drives) => _sortColumn switch
    {
        null => drives,
        DriveColumn.Label => Order(drives, d => d.VolumeLabel, StringComparer.CurrentCultureIgnoreCase),
        DriveColumn.Type => Order(drives, d => TypeText(d), StringComparer.CurrentCultureIgnoreCase),
        DriveColumn.FileSystem => Order(drives, d => d.FileSystem, StringComparer.CurrentCultureIgnoreCase),
        DriveColumn.Total => Order(drives, d => d.TotalBytes ?? -1),
        DriveColumn.Free => Order(drives, d => d.FreeBytes ?? -1),
        DriveColumn.Used => Order(drives, d => d.UsedFraction ?? -1),
        _ => Order(drives, d => RootOf(d), StringComparer.CurrentCultureIgnoreCase),
    };

    private IEnumerable<Drive> Order<TKey>(IEnumerable<Drive> drives, Func<Drive, TKey> key, IComparer<TKey>? comparer = null) =>
        _sortDescending
            ? drives.OrderByDescending(key, comparer).ThenBy(d => RootOf(d))
            : drives.OrderBy(key, comparer).ThenBy(d => RootOf(d));

    /// <summary>
    /// Sorts by <paramref name="column"/>. Choosing the column that is already sorted reverses the order; a new column starts with the
    /// order that suits it: the fullest, the largest and the emptiest first, names and labels in ascending order.
    /// </summary>
    private void SortBy(DriveColumn column)
    {
        if (column == _sortColumn)
        {
            _sortDescending = !_sortDescending;
        }
        else
        {
            _sortColumn = column;
            _sortDescending = column is DriveColumn.Total or DriveColumn.Free or DriveColumn.Used;
        }

        _viewChanged = true;
    }

    /// <summary>Ctrl+Left and Ctrl+Right move the sort to the next or previous visible column.</summary>
    private void StepSort(int step)
    {
        var columns = _visibleColumns;
        int current = _sortColumn is { } sort ? columns.IndexOf(sort) : -1;
        int next;
        if (current < 0) next = step > 0 ? 0 : columns.Count - 1;
        else next = (current + step + columns.Count) % columns.Count;
        SortBy(columns[next]);
    }

    private void CycleKindFilter()
    {
        _kindFilter = (KindFilter)(((int)_kindFilter + 1) % Enum.GetValues<KindFilter>().Length);
        _viewChanged = true;
        SetStatus(string.Empty, isError: false);
    }

    /// <summary>Esc takes an eject question away first, then the filter; the dialog closes on the next Esc.</summary>
    public bool IsOverlayOpen => _pendingEject is not null || _filter.Text.Length > 0;

    public void CloseOverlay()
    {
        if (_pendingEject is not null)
        {
            _pendingEject = null;
            SetStatus(string.Empty, isError: false);
            return;
        }
        _filter.Text = string.Empty;
        _viewChanged = true;
    }

    // ---- what is known about the drive under the cursor -----------------------------------------

    /// <summary>Starts reading the facts when the cursor arrived on another drive.</summary>
    private void FollowCursor()
    {
        var drive = SelectedDrive;
        var root = drive is null ? string.Empty : RootOf(drive);
        if (string.Equals(root, _shownRoot, StringComparison.Ordinal))
        {
            if (_detailsChanged)
            {
                _detailsChanged = false;
                _details.Lines = BuildLines();
            }
            return;
        }

        _shownRoot = root;
        // A message and an eject question were about the drive the cursor has left: the cursor on another drive clears them.
        _pendingEject = null;
        SetStatus(string.Empty, isError: false);
        var generation = Interlocked.Increment(ref _detailsGeneration);
        _detailLines = drive is null ? [] : [new InfoLines.Line(UiText.Get("DiskMgr.ReadingDetails", "Reading..."))];
        _detailsChanged = false;
        _details.Lines = BuildLines();
        if (drive is null)
        {
            return;
        }

        PendingOperation = Task.Run(async () =>
        {
            IReadOnlyList<InfoLines.Line> lines;
            try
            {
                lines = await ReadDetailsAsync(drive, root);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // A failed read is said on the pane; left alone, the "Reading the drive…" line stayed for ever.
                lines = [new InfoLines.Line(Say("Disk.ReadFailed", "Could not read {0}: {1}", root, exception.Message), Color.Red)];
            }
            // Only the drive still under the cursor may write: a slow read must not paint over a
            // faster one that belongs to the row the user moved to.
            if (Interlocked.Read(ref _detailsGeneration) == generation)
            {
                _detailLines = lines;
                _detailsChanged = true;
                StateHasChanged();
            }
        });
    }

    /// <summary>A label in a column of fixed width, then its value.</summary>
    private static string Detail(string key, string english, string value) => UiText.Get(key, english).PadRight(12) + value;

    private async Task<IReadOnlyList<InfoLines.Line>> ReadDetailsAsync(Drive drive, string root)
    {
        var lines = new List<InfoLines.Line>();
        var info = drive.DriveInfo;
        if (info is null)
        {
            lines.Add(new InfoLines.Line(Detail("DiskMgr.Drive", "Drive", root)));
            lines.Add(new InfoLines.Line(drive.IsCloud
                ? Detail("DiskMgr.Type", "Type", UiText.Get("DiskMgr.CloudDrive", "Cloud drive (lives on the provider's servers)"))
                : Detail("DiskMgr.Type", "Type", UiText.Get("DiskMgr.MemoryDrive", "Memory drive (lives in this program and is saved to its database)"))));
            return lines;
        }

        try
        {
            if (!info.IsReady)
            {
                lines.Add(new InfoLines.Line(Detail("DiskMgr.Drive", "Drive", root)));
                lines.Add(new InfoLines.Line(Detail("DiskMgr.Type", "Type", DriveTypeText.Of(info.DriveType))));
                lines.Add(new InfoLines.Line(Detail("DiskMgr.State", "State", UiText.Get("DiskMgr.NotReady", "Not ready (no media, or locked)"))));
                return lines;
            }

            var label = string.IsNullOrEmpty(info.VolumeLabel) ? UiText.Get("DiskMgr.NoLabel", "(no label)") : info.VolumeLabel;
            lines.Add(new InfoLines.Line(Detail("DiskMgr.Drive", "Drive", $"{root}   {label}")));
            lines.Add(new InfoLines.Line(Detail("DiskMgr.Type", "Type", $"{DriveTypeText.Of(info.DriveType)}   {info.DriveFormat}")));
            lines.Add(new InfoLines.Line(Detail("DiskMgr.Space", "Space", string.Format(UiText.Get("DiskMgr.FreeOf", "{0} free of {1}"), FormatSize(info.AvailableFreeSpace), FormatSize(info.TotalSize)))));
            if (drive.UsedFraction is { } used)
            {
                lines.Add(new InfoLines.Line(Detail("DiskMgr.Used", "Used", UsageBar(used)), Gauge.SeverityColor(used)));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            lines.Add(new InfoLines.Line(Detail("DiskMgr.Drive", "Drive", root)));
            lines.Add(new InfoLines.Line(Detail("DiskMgr.State", "State", exception.Message)));
        }

        if (_driveActions is not null)
        {
            var bitLocker = await _driveActions.GetBitLockerStatusAsync(root);
            var color = bitLocker.State switch
            {
                BitLockerState.On => (Color?)Color.Green,
                BitLockerState.Unavailable or BitLockerState.Unknown => Color.Yellow,
                _ => null,
            };
            lines.Add(new InfoLines.Line($"BitLocker   {bitLocker.Text}", color));
        }

        return lines;
    }

    private IReadOnlyList<InfoLines.Line> BuildLines()
    {
        // A long fact wraps under itself instead of running off the right edge.
        var lines = InfoLines.Wrap(_detailLines, (int)ViewSize.Width - 4).Take(DetailRows).ToList();
        while (lines.Count < DetailRows)
        {
            lines.Add(new InfoLines.Line(string.Empty));
        }
        return lines;
    }

    /// <summary>The status line says what the last action did; without one it says how many drives are shown, or that work is going on.</summary>
    private void RefreshStatusLine()
    {
        string text;
        Color color;
        if (_status.Length > 0)
        {
            text = _status;
            color = _statusIsError ? Color.Red : Color.Green;
        }
        else if (_isBusy)
        {
            text = UiText.Get("DiskMgr.Working", "Working...");
            color = ThemeService.CurrentColorScheme.Foreground;
        }
        else
        {
            text = _countText;
            color = ThemeService.CurrentColorScheme.Foreground;
        }

        if (_statusLine.Text != text)
        {
            _statusLine.Text = text;
        }
        _statusLine.ForegroundColor = color;
    }

    // ---- keys -----------------------------------------------------------------------------------

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("DialogHint.OpenDriveInPanel", "Open the drive in the panel"));
        yield return ("/", UiText.Get("DialogHint.FilterDrives", "Filter the drives (Esc clears the filter)"));
        yield return ("T", UiText.Get("DialogHint.DriveKindFilter", "Show one kind of drive, then all again"));
        yield return ("Ctrl+Left/Right", UiText.Get("DialogHint.DriveSortColumn", "Choose the column to sort by (table focused)"));
        yield return ("Ctrl+Down", UiText.Get("DialogHint.DriveSortDirection", "Reverse the sort order"));
        yield return ("R", UiText.Get("DialogHint.RefreshDrive", "Read the drive under the cursor again"));
        if (_driveActions is null)
        {
            yield break;
        }

        yield return ("E", UiText.Get("DialogHint.EjectDrive", "Eject the drive"));
        if (_driveActions.CanFormat)
        {
            yield return ("F", UiText.Get("DialogHint.FormatDrive", "Format the drive"));
        }
        yield return ("M", UiText.Get("DialogHint.MountDiskImage", "Mount a disk image"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // While the filter has focus, typing belongs to it. The keys that move over the list still reach the table.
        if (_pendingEject is { } question)
        {
            // An eject question takes y as yes. Any other key is no: the question goes, and n or Esc stop there.
            _pendingEject = null;
            if (IsPlainLetter(keyEvent, 'Y'))
            {
                _ = RunEjectAsync(question);
                return true;
            }

            SetStatus(string.Empty, isError: false);
            if (keyEvent.ConsoleKey == ConsoleKey.Escape || IsPlainLetter(keyEvent, 'N'))
            {
                return true;
            }
        }
        else if (_status.Length > 0)
        {
            // A message stays until the next key, so it can be read; the key that follows clears it.
            SetStatus(string.Empty, isError: false);
        }

        if (_filter.IsFocused)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && !keyEvent.Alt)
            {
                _ = OpenSelectedAsync();
                return true;
            }
            if (keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
            {
                return await _table.HandleKeyEventAsync(keyEvent);
            }
            // Home and End belong to the filter's cursor, so Ctrl+Home and Ctrl+End reach the first and the last drive.
            if (keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey is ConsoleKey.Home or ConsoleKey.End)
            {
                return await _table.HandleKeyEventAsync(new KeyEvent(keyEvent.KeyChar, keyEvent.ConsoleKey, false, false, false));
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }

        if (!keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            switch (char.ToUpperInvariant(keyEvent.KeyChar))
            {
                case 'E':
                    _ = Eject();
                    return true;
                case 'F':
                    await FormatAsync();
                    return true;
                case 'M':
                    await ShowImageDialogAsync(string.Empty);
                    return true;
                case 'R':
                    _ = RefreshAsync();
                    return true;
                case 'T':
                    CycleKindFilter();
                    return true;
                case '/':
                    _filter.SetFocus();
                    return true;
            }
        }

        // Ctrl+Left and Ctrl+Right choose the sort column while the table has focus; Ctrl+Down reverses the order anywhere.
        if (_table.IsFocused && keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
        {
            StepSort(keyEvent.ConsoleKey == ConsoleKey.RightArrow ? 1 : -1);
            return true;
        }

        if (keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.DownArrow)
        {
            SortBy(_sortColumn ?? DriveColumn.Drive);
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    // ---- actions --------------------------------------------------------------------------------

    /// <summary>Safely ejects the drive under the cursor on a background task.</summary>
    public Task EjectAsync() => Eject();

    private Task Eject()
    {
        if (_driveActions is null)
        {
            SetStatus(Say("Disk.Status.EjectNotHere", "Ejecting is not available here."), isError: true);
            return Task.CompletedTask;
        }

        if (SelectedDrive is null)
        {
            SetStatus(Say("Disk.Status.ChooseEject", "Choose a drive to eject."), isError: true);
            return Task.CompletedTask;
        }

        if (SelectedDrive.DriveInfo is null)
        {
            SetStatus(SelectedDrive.IsCloud
                ? Say("Disk.Status.EjectCloud", "A cloud drive has no media to eject.")
                : Say("Disk.Status.EjectMemory", "A memory drive is part of this program: there is nothing to eject."), isError: true);
            return Task.CompletedTask;
        }

        if (_isBusy)
        {
            SetStatus(Say("Common.StillWorking", "Still working on the last request."), isError: true);
            return PendingOperation;
        }

        var drive = SelectedDrive;
        var root = RootOf(drive);

        // A removable drive that no panel shows is ejected at once: nothing is lost, and it can be put back in. Any other drive
        // (a fixed or network one, or a drive a panel is reading) is asked about first, because a stray key must not unmount it.
        if (drive.DriveInfo?.DriveType == DriveType.Removable && !IsOpenInPanel(root))
        {
            return RunEjectAsync(root);
        }

        _pendingEject = root;
        SetStatus(IsOpenInPanel(root)
            ? Say("Disk.Status.ConfirmEjectInUse", "{0} is open in a panel. Eject it?  y:yes  n:no", root)
            : Say("Disk.Status.ConfirmEject", "Eject {0}?  y:yes  n:no", root), isError: false);
        return Task.CompletedTask;
    }

    /// <summary>Whether a panel shows the drive: its root is the start of a folder a panel has open.</summary>
    private bool IsOpenInPanel(string root) =>
        (_contentModelService?.ContentModels ?? [])
            .Select(m => m.Url)
            .Any(u => u is not null && u.ContainerType == ContainerType.FileSystem && u.Path.StartsWith(root, StringComparison.OrdinalIgnoreCase));

    private static bool IsPlainLetter(KeyEvent keyEvent, char letter) =>
        !keyEvent.Alt && !keyEvent.Control && char.ToUpperInvariant(keyEvent.KeyChar) == letter;

    /// <summary>Ejects <paramref name="root"/> on a background task, once the user has said yes or the drive needed no question.</summary>
    private Task RunEjectAsync(string root)
    {
        if (_driveActions is null)
        {
            SetStatus(Say("Disk.Status.EjectNotHere", "Ejecting is not available here."), isError: true);
            return Task.CompletedTask;
        }

        if (_isBusy)
        {
            SetStatus(Say("Common.StillWorking", "Still working on the last request."), isError: true);
            return PendingOperation;
        }

        var actions = _driveActions;
        _isBusy = true;
        SetStatus(Say("Disk.Status.Ejecting", "Ejecting {0}…", root), isError: false);
        PendingOperation = Task.Run(async () =>
        {
            try
            {
                var result = await actions.EjectAsync(root);
                SetStatus(result.Message, !result.Success);
                _notifications?.Notify(UiText.Get("Notify.Eject", "Eject"), result.Message, result.Success ? NotificationSeverity.Success : NotificationSeverity.Error);
            }
            finally
            {
                _isBusy = false;
                StateHasChanged();
            }
        });
        return PendingOperation;
    }

    /// <summary>Opens the format dialog for the drive under the cursor, unless it must not be formatted.</summary>
    public async Task FormatAsync()
    {
        if (_driveActions is null || _formatDialog is null || !_driveActions.CanFormat)
        {
            SetStatus(Say("Disk.Status.FormatNotHere", "Formatting is not available on this system."), isError: true);
            return;
        }

        if (SelectedDrive is null)
        {
            SetStatus(Say("Disk.Status.ChooseFormat", "Choose a drive to format."), isError: true);
            return;
        }

        if (SelectedDrive.DriveInfo is null)
        {
            SetStatus(SelectedDrive.IsCloud
                ? Say("Disk.Status.FormatCloud", "A cloud drive cannot be formatted: it lives on the provider's servers.")
                : Say("Disk.Status.FormatMemory", "A memory drive cannot be formatted: it lives in this program's database."), isError: true);
            return;
        }

        if (_isBusy)
        {
            SetStatus(Say("Common.StillWorking", "Still working on the last request."), isError: true);
            return;
        }

        var drive = SelectedDrive;

        var root = RootOf(drive);
        var inUse = (_contentModelService?.ContentModels ?? [])
            .Select(m => m.Url)
            .Where(u => u is not null && u.ContainerType == ContainerType.FileSystem)
            .Select(u => u.Path);
        if (_driveActions.WhyCannotFormat(root, inUse) is { } reason)
        {
            SetStatus(reason, isError: true);
            return;
        }

        string label = string.Empty, fileSystem = "NTFS";
        try
        {
            if (drive.DriveInfo is { IsReady: true } info)
            {
                label = info.VolumeLabel;
                fileSystem = info.DriveFormat;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Formatting is what fixes an unreadable volume: the dialog opens with its defaults.
        }

        _formatDialog.Load(root, label, fileSystem);
        SetStatus(string.Empty, isError: false);
        await ShowDialogAsync(_formatDialog);
    }

    /// <summary>Opens the disk-image dialog, with <paramref name="imagePath"/> already in its box.</summary>
    public async Task ShowImageDialogAsync(string imagePath)
    {
        if (_imageDialog is null)
        {
            return;
        }

        _imageDialog.Load(imagePath);
        await ShowDialogAsync(_imageDialog);
    }

    /// <summary>
    /// Opens the drive under the cursor in the panel, as the Disk usage dialog opens a folder: the dialog closes first. A cloud
    /// row whose sign-in is not configured says so instead.
    /// </summary>
    private async Task OpenSelectedAsync()
    {
        if (SelectedDrive is not { } drive)
        {
            SetStatus(Say("Disk.Status.ChooseOpen", "Choose a drive to open."), isError: true);
            return;
        }

        if (drive.IsCloud && !drive.IsCloudConfigured)
        {
            SetStatus(Say("Disk.Status.OpenCloudNotConfigured", "{0} is not set up: its sign-in is not configured.", RootOf(drive)), isError: true);
            return;
        }

        if (_contentModelService is null)
        {
            SetStatus(Say("Disk.Status.OpenNotHere", "Opening a drive is not available here."), isError: true);
            return;
        }

        Close();
        await _contentModelService.SetUrlAsync(drive.Url);
    }

    /// <summary>Reads the facts and BitLocker of the drive under the cursor again, without waiting for the next pass of the job.</summary>
    private Task RefreshAsync()
    {
        if (SelectedDrive is null)
        {
            SetStatus(Say("Disk.Status.ChooseRefresh", "Choose a drive to read again."), isError: true);
            return Task.CompletedTask;
        }

        // The next idle pass sees that the root no longer matches what was read, and starts the read.
        _shownRoot = string.Empty;
        return Task.CompletedTask;
    }

    /// <summary>A text in the chosen language, with its arguments filled in.</summary>
    private static string Say(string key, string english, params object[] args) => string.Format(UiText.Get(key, english), args);

    private void SetStatus(string text, bool isError)
    {
        _status = text;
        _statusIsError = isError;
        StateHasChanged();
    }

    /// <summary>A button and its width: the title and two spaces, so the row of buttons is as wide as its titles.</summary>
    private (Button Button, int Width) ActionButton(IThemeService themeService, string key, string english, char hotKey, Func<Task> run)
    {
        string title = UiText.Get(key, english);
        var button = new Button(title, new DiskAction(title, run), themeService)
        {
            HotKeyChar = HotKeys.VisibleIn(title, hotKey),
        };
        AddControl(button);
        return (button, title.Length + 2);
    }

    /// <summary>The drive's root, as the actions and the details name it. A cloud row takes it from its URL: its name carries the "not configured" suffix.</summary>
    private static string RootOf(Drive drive) =>
        drive.IsCloud ? drive.Url.FullUrl : drive.DriveInfo?.Name ?? drive.Name.Trim();

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB", "PB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0 ? $"{bytes} B" : $"{value:0.#} {units[unit]}";
    }

    /// <summary>A button's command: a title, and what it runs. The action itself says when it cannot run here.</summary>
    private sealed class DiskAction(string title, Func<Task> run) : Command
    {
        public override string Title => title;

        public override Task ExecuteAsync(object? args) => run();
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        if (_driveActions is null)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var hints = _driveActions.CanFormat
            ? " " + UiText.Get("DiskMgr.HintsFormat", "Enter:open  E:eject  F:format  M:disk image  R:refresh  /:filter  Esc:close") + " "
            : " " + UiText.Get("DiskMgr.Hints", "Enter:open  E:eject  M:disk image  R:refresh  /:filter  Esc:close") + " ";
        var footer = hints.FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }
}

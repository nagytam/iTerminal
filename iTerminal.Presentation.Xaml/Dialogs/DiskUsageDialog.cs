using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Charts;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Application.Services.DiskUsage;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+F12: where the space went under a folder, every level by size with bars. Its layout is in <c>DiskUsageDialog.xaml</c>.
/// </summary>
public sealed partial class DiskUsageDialog : XamlDialog
{
    private const int BarWidth = 16;
    private const int MinNameWidth = 16;

    private readonly IDiskUsageService _service;
    private readonly Func<string, Task>? _goTo;
    private DiskUsageScan? _scan;
    private DiskUsageNode? _current;
    private int _cursor;
    private int _top;
    private bool _sortByName;
    private bool _announcedEnd;
    private readonly Dictionary<DiskUsageNode, int> _cursorOf = [];

    public DiskUsageDialog(IThemeService themeService, IServiceProvider services, IDiskUsageService service, Func<string, Task>? goTo = null)
        : base(iConsole.Localization.UiText.Get("Dialog.DiskUsage", "Disk usage"), themeService)
    {
        _service = service;
        _goTo = goTo;
        InitializeComponent(services);
        Chart.IsVisible = false;
        Note.IsVisible = false;
    }

    protected override Size? PreferredSize => Parent is null ? null
        : new Size((int)Math.Min(Math.Max(60, Parent.ViewSize.Width - 6), 130), (int)Math.Max(12, Parent.ViewSize.Height - 4));


    private static readonly Color[] SliceColors = [Color.Cyan, Color.Green, Color.Yellow, Color.DarkMagenta, Color.Blue, Color.Red];

    public DiskUsageScan? Scan => _scan;

    public DiskUsageNode? Current => _current;

    public DiskUsageNode? Selected
    {
        get
        {
            var rows = Rows();
            return _cursor >= 0 && _cursor < rows.Count ? rows[_cursor] : null;
        }
    }

    public void Load(string folderPath)
    {
        _scan?.Cancel();
        _resumePath = null;
        StartScan(folderPath);
    }

    // The folder the view was on when R measured again; the new scan goes back to it, not to the top.
    private string? _resumePath;

    private void Rescan()
    {
        _resumePath = _current?.Path;
        StartScan(_scan!.Path);
    }

    private static DiskUsageNode? FindNode(DiskUsageNode node, string path)
    {
        if (string.Equals(node.Path, path, StringComparison.Ordinal))
        {
            return node;
        }

        foreach (DiskUsageNode child in node.Children)
        {
            // Only the children that lead to the path can hold it.
            if (path.StartsWith(child.Path, StringComparison.Ordinal) && FindNode(child, path) is { } found)
            {
                return found;
            }
        }

        return null;
    }


    private void StartScan(string path)
    {
        _scan?.Cancel();
        _scan = _service.Start(path);
        _current = null;
        _cursor = 0;
        _top = 0;
        _announcedEnd = false;
        _cursorOf.Clear();
        UpdateLines();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Surface.Place(Lines, 2, 1, Math.Max(1, ViewSize.Width - 4), Math.Max(1, ViewSize.Height - 2));
        PlaceChart();
        UpdateLines();
    }


    private const int BadgeRoom = 12;

    private void PlaceChart()
    {
        long width = Math.Max(1, Lines.ViewSize.Width);
        Surface.Place(Chart, 2, 3, Math.Max(1, width - BadgeRoom), 1);
        Surface.Place(Note, 2 + width - Note.ViewSize.Width, 3, Note.ViewSize.Width, Note.ViewSize.Height);
    }


    private void UpdateChart(List<DiskUsageNode> rows, bool visible)
    {
        if (!visible || _current is null || (_current.Size <= 0 && !_current.Inaccessible))
        {
            Chart.IsVisible = false;
            Note.IsVisible = false;
            return;
        }

        // A folder that could not be read (so is empty as far as can be seen) has no chart to show, but its badge
        // still says the picture is partial.
        if (_current.Size <= 0)
        {
            Chart.IsVisible = false;
            Note.Text = UiText.Get("DiskUsage.Partial", UiText.Get("DiskUsage.Partial", "PARTIAL"));
            Note.Kind = BadgeKind.Warning;
            PlaceChart();
            Note.IsVisible = true;
            return;
        }

        var items = rows
            .Where(r => r.Size > 0)
            .OrderByDescending(r => r.Size)
            .Take(SliceColors.Length)
            .Select((r, i) => new BreakdownChartItem(r.Name, r.Size, r.IsOther ? Color.Gray : SliceColors[i]))
            .ToList();
        Chart.Items = items;
        Chart.IsVisible = items.Count > 0;

        if (_current.Inaccessible) Note.Text = UiText.Get("DiskUsage.Partial", UiText.Get("DiskUsage.Partial", "PARTIAL"));
        else if (_sortByName) Note.Text = UiText.Get("DiskUsage.ByName", UiText.Get("DiskUsage.ByName", "BY NAME"));
        else Note.Text = UiText.Get("DiskUsage.BySize", UiText.Get("DiskUsage.BySize", "BY SIZE"));
        Note.Kind = _current.Inaccessible ? BadgeKind.Warning : BadgeKind.Info;
        PlaceChart();
        Note.IsVisible = true;
    }

    public override void OnIdle()
    {
        base.OnIdle();
        if (_scan is null)
        {
            return;
        }

        if (!_scan.IsComplete)
        {
            UpdateLines();
        }
        else if (!_announcedEnd)
        {
            _announcedEnd = true;
            _current = _resumePath is null ? _scan.Root : FindNode(_scan.Root, _resumePath) ?? _scan.Root;
            _resumePath = null;
            _cursor = 0;
            _top = 0;
            UpdateLines();
        }
    }

    private int VisibleRows => Math.Max(1, (int)Lines.ViewSize.Height - 3);

    private List<DiskUsageNode> Rows()
    {
        if (_current is null)
        {
            return [];
        }

        IEnumerable<DiskUsageNode> rows = _current.Children;
        if (_sortByName)
        {
            rows = rows
                .OrderBy(n => n.IsOther)
                .ThenByDescending(n => n.IsFolder)
                .ThenBy(n => n.Name, StringComparer.OrdinalIgnoreCase);
        }

        return rows.ToList();
    }

    internal static string FitPath(string? path, int width) => path.Shrink(Math.Max(10, width)) ?? string.Empty;

    private static string Percent(long part, long whole) =>
        whole <= 0 ? "  0%" : $"{Math.Min(100d, 100d * part / whole),3:0}%";

    private static string Bar(long part, long whole, int barWidth = BarWidth) =>
        BarChart.BuildBar(whole <= 0 ? 0 : (double)part / whole, barWidth).Replace(' ', '░');

    private void UpdateLines()
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var width = (int)Math.Max(20, Lines.ViewSize.Width);
        var lines = new List<InfoLines.Line>();

        UpdateChart([], false);
        if (_scan is null)
        {
            lines.Add(new(iConsole.Localization.UiText.Get("Disk.NothingToMeasure", "Nothing to measure."), Color.Yellow));
            Lines.Lines = lines;
            StateHasChanged();
            return;
        }

        if (!_scan.IsComplete)
        {
            lines.Add(new(string.Format(UiText.Get("DiskUsage.Measuring", "Measuring {0}"), FitPath(_scan.Path, width - 10)), colorScheme.Foreground));
            lines.Add(new(string.Format(UiText.Get("DiskUsage.SoFar", "{0} files, {1} so far"), _scan.FilesScanned.ToString("N0"), _scan.BytesScanned.ToFileSize()), Color.Yellow));
            lines.Add(new(FitPath(_scan.CurrentFolder, width), Color.Cyan));
            lines.Add(default);
            lines.Add(new(iConsole.Localization.UiText.Get("Disk.EscStops", "Esc stops and closes."), colorScheme.Foreground));
            Lines.Lines = lines;
            StateHasChanged();
            return;
        }

        if (_current is null)
        {
            lines.Add(new(_scan.WasCancelled ? iConsole.Localization.UiText.Get("Disk.Cancelled", "Cancelled.") : string.Format(iConsole.Localization.UiText.Get("Disk.CouldNotMeasure", "Could not measure {0}."), FitPath(_scan.Path, width - 20)), Color.Yellow));
            Lines.Lines = lines;
            StateHasChanged();
            return;
        }

        var root = _scan.Root!;
        lines.Add(new(FitPath(_current.Path, width), Color.Cyan));
        lines.Add(new(
            $"{_current.Size.ToFileSize()} in {_current.FileCount:N0} files, {_current.FolderCount:N0} folders"
            + (_current.Inaccessible ? "  (some of it could not be read)" : string.Empty)
            + (_current == root ? string.Empty : $"   — {Percent(_current.Size, root.Size).Trim()} of {root.Name}"),
            colorScheme.Foreground));
        lines.Add(default);

        var rows = Rows();
        _cursor = Math.Clamp(_cursor, 0, Math.Max(0, rows.Count - 1));
        var visible = VisibleRows;
        if (_cursor < _top)
        {
            _top = _cursor;
        }
        else if (_cursor >= _top + visible)
        {
            _top = _cursor - visible + 1;
        }

        // The file count is the first column to go: with it, a 60-column terminal left a name 8 characters ("readme.t").
        var withFiles = width - (2 + BarWidth + 2 + 10 + 2 + 4 + 2 + 10) >= MinNameWidth;
        // The bar shrinks where even an 8-character name and the size and percentage would not fit beside it (40 columns cut the "B" and the percentage).
        var barWidth = Math.Clamp(width - (2 + 8 + 2 + 10 + 2 + 4), 4, BarWidth);
        var nameWidth = Math.Max(8, width - (2 + barWidth + 2 + 10 + 2 + 4 + (withFiles ? 2 + 10 : 0)));
        if (rows.Count == 0)
        {
            lines.Add(new("  (empty)", colorScheme.Foreground));
        }

        for (var i = _top; i < rows.Count && i < _top + visible; i++)
        {
            var row = rows[i];
            var name = row.IsFolder ? row.Name + "/" : row.Name;
            var files = row.IsFolder ? $"{row.FileCount:N0}" : string.Empty;
            var text = $"{(i == _cursor ? "▶" : " ")} {name.Cut(nameWidth).ExpandRight(nameWidth)} "
                + $"{Bar(row.Size, _current.Size, barWidth)} {row.Size.ToFileSize(),10} {Percent(row.Size, _current.Size)}" + (withFiles ? $" {files,10}" : string.Empty);
            Color? color = null;
            if (i == _cursor) color = Color.Yellow;
            else if (row.IsFolder) color = Color.Cyan;
            else if (row.IsOther) color = Color.Gray;
            lines.Add(new(text, color));
        }

        Lines.Lines = lines;
        UpdateChart(rows, true);
        StateHasChanged();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", UiText.Get("DialogHint.MoveOverFolders", "Move the cursor over the folders"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.MovePageAtATime", "Move a page at a time"));
        yield return ("Home/End", UiText.Get("DialogHint.JumpFirstLastRow", "Jump to the first or last row"));
        yield return ("Enter/Right", UiText.Get("DialogHint.GoIntoFolder", "Go into the folder under the cursor"));
        yield return ("Backspace/Left", UiText.Get("Hint.GoUpFolder", "Go up one folder"));
        yield return ("S", UiText.Get("DialogHint.SortNameOrSize", "Sort by name or by size"));
        yield return ("R", UiText.Get("DialogHint.ScanAgain", "Scan again"));
        yield return ("G", UiText.Get("DialogHint.ShowFolderInPanel", "Show the folder in the panel"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (!keyEvent.Alt && !keyEvent.Control && _scan is { IsComplete: true } && _current is not null)
        {
            var rows = Rows();
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.UpArrow:
                    _cursor = Math.Max(0, _cursor - 1);
                    UpdateLines();
                    return true;
                case ConsoleKey.DownArrow:
                    _cursor = Math.Min(Math.Max(0, rows.Count - 1), _cursor + 1);
                    UpdateLines();
                    return true;
                case ConsoleKey.PageUp:
                    _cursor = Math.Max(0, _cursor - VisibleRows);
                    UpdateLines();
                    return true;
                case ConsoleKey.PageDown:
                    _cursor = Math.Min(Math.Max(0, rows.Count - 1), _cursor + VisibleRows);
                    UpdateLines();
                    return true;
                case ConsoleKey.Home:
                    _cursor = 0;
                    UpdateLines();
                    return true;
                case ConsoleKey.End:
                    _cursor = Math.Max(0, rows.Count - 1);
                    UpdateLines();
                    return true;
                case ConsoleKey.Enter:
                case ConsoleKey.RightArrow:
                    Enter();
                    return true;
                case ConsoleKey.Backspace:
                case ConsoleKey.LeftArrow:
                    GoUp();
                    return true;
                case ConsoleKey.S:
                    _sortByName = !_sortByName;
                    _cursor = 0;
                    _top = 0;
                    UpdateLines();
                    return true;
                case ConsoleKey.R:
                    Rescan();
                    return true;
                case ConsoleKey.G:
                    await GoToPanelAsync();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (_scan is { IsComplete: true } && _current is not null)
        {
            if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
            {
                _cursor = Math.Clamp(_cursor + (mouseEvent.WheelDelta > 0 ? -3 : 3), 0, Math.Max(0, Rows().Count - 1));
                UpdateLines();
                return true;
            }

            if (mouseEvent.LeftClicked
                && mouseEvent.Position.X >= Lines.AbsolutePosition.X
                && mouseEvent.Position.X < Lines.AbsolutePosition.X + Lines.ViewSize.Width)
            {
                // Three lines of heading (the folder, its totals, a blank) come before the first row.
                var row = (int)(mouseEvent.Position.Y - Lines.AbsolutePosition.Y) - 3;
                var index = _top + row;
                if (row >= 0 && row < VisibleRows && index < Rows().Count)
                {
                    if (index == _cursor)
                    {
                        Enter();
                    }
                    else
                    {
                        _cursor = index;
                        UpdateLines();
                    }

                    return true;
                }
            }
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    public void Enter()
    {
        if (Selected is { IsFolder: true } folder && _current is not null)
        {
            _cursorOf[_current] = _cursor;
            _current = folder;
            _cursor = 0;
            _top = 0;
            UpdateLines();
        }
    }

    public void GoUp()
    {
        if (_current?.Parent is { } parent)
        {
            var came = _current;
            _current = parent;
            var index = Rows().IndexOf(came);
            _cursor = index >= 0 ? index : _cursorOf.GetValueOrDefault(parent);
            _top = 0;
            UpdateLines();
        }
    }

    public async Task GoToPanelAsync()
    {
        var target = Selected is { IsFolder: true } folder ? folder.Path : _current?.Path;
        if (target is null || _goTo is null)
        {
            return;
        }

        Close();
        await _goTo(target.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar);
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        _scan?.Cancel();
        base.Close();
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var footer = (" " + UiText.Get("DiskUsage.Hints", "Enter:open  ←:up  g:go to panel  s:sort  r:rescan  Esc:close") + " ").FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }
}

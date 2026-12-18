using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F2: compares the two panels' folders (<see cref="FolderComparer"/>), lists every difference and marks in each panel what that
/// side has and the other lacks or holds an older copy of. F5 then synchronises the folders, after showing the plan. Its layout is in
/// <c>CompareDialog.xaml</c>.
/// </summary>
public sealed partial class CompareDialog : XamlDialog
{
    private readonly Url _left;
    private readonly Url _right;
    private readonly IFileSystem _files;
    private readonly Func<CompareResult, (int Left, int Right)> _mark;
    private readonly Func<SyncPlan, Task> _synchronize;
    private CancellationTokenSource? _cancellation;
    private volatile string _status = string.Empty;
    private volatile bool _statusIsError;
    private volatile string _progress = string.Empty;
    private volatile CompareResult? _result;
    private volatile IReadOnlyList<DiffItem>? _found;
    private SyncPlan? _pendingPlan;
    private Task _compare = Task.CompletedTask;

    public CompareDialog(IThemeService themeService, IServiceProvider services, string left, string right, IFileSystem files,
        Func<CompareResult, (int Left, int Right)> mark, Func<SyncPlan, Task> synchronize)
        : base(UiText.Get("Dialog.CompareAndSynchroniseFolders", "Compare and synchronise folders"), themeService)
    {
        _left = new Url(left);
        _right = new Url(right);
        _files = files;
        _mark = mark;
        _synchronize = synchronize;
        InitializeComponent(services);

        // The original shows each folder as its URL (file:///...), so the lines show the same form.
        LeftLine.Text = UiText.Get("Compare.Left", "Left: ") + " " + _left.FullUrl;
        RightLine.Text = UiText.Get("Compare.Right", "Right:") + " " + _right.FullUrl;
        ModeBox.DisplaySelector = DescribeMode;
        ModeBox.SetItems([CompareMode.SizeAndDate, CompareMode.SizeOnly, CompareMode.Content]);
        DirectionBox.DisplaySelector = DescribeDirection;
        DirectionBox.SetItems([SyncDirection.Both, SyncDirection.LeftToRight, SyncDirection.RightToLeft]);
        SubfoldersBox.Label = UiText.Get("Field.IncludeSubfolders", "Include subfolders");
        SubfoldersBox.HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(SubfoldersBox.Label, 'S');
        DeleteBox.Label = UiText.Get("Field.DeleteTargetLacksSource", "Delete what the target has and the source lacks (one-way only)");
        DeleteBox.HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(DeleteBox.Label, 'D');
        ModeForm.Attach(UiText.Get("Compare.FieldCompare", "Compare"));
        SyncForm.Attach(UiText.Get("Compare.FieldSync", "Sync (F5)"));
        _status = Say("Folders.Status.EnterCompares", "Enter compares.");
    }

    protected override Size? PreferredSize => Parent is null ? null
        : new Size(Math.Clamp((int)Parent.ViewSize.Width - 8, 60, 110), Math.Clamp((int)Parent.ViewSize.Height - 4, 19, 36));

    protected override IControl? InitialFocus => ModeBox;

    public override void OnIdle()
    {
        if (_found is { } found)
        {
            _found = null;
            Differences.SetItems(found);
        }
        // The status is written by the comparison's task and shown here, on the UI thread.
        var status = _progress.Length > 0 ? string.Format(UiText.Get("Compare.Comparing", "Comparing… {0}"), _progress) : _status;
        status = status.Shrink(Math.Max(0, (int)ViewSize.Width - 4)) ?? string.Empty;
        if (StatusLine.Text != status)
        {
            StatusLine.Text = status;
            StatusLine.ForegroundColor = _statusIsError ? ThemeService.CurrentColorScheme.Error : ThemeService.CurrentColorScheme.Foreground;
            StateHasChanged();
        }
        base.OnIdle();
    }

    private void StartCompare()
    {
        if (!_compare.IsCompleted)
        {
            return;
        }

        var options = new CompareOptions(ModeBox.SelectedItem, SubfoldersBox.IsChecked);
        var cancellation = new CancellationTokenSource();
        Interlocked.Exchange(ref _cancellation, cancellation)?.Cancel();
        _result = null;
        _pendingPlan = null;
        Differences.SetItems([]);
        SetStatus(Say("Folders.Status.Comparing", "Comparing…"), isError: false);
        var progress = new iTerminal.Application.Helper.SynchronousProgress<string>(path => _progress = path);

        _compare = Task.Run(async () =>
        {
            try
            {
                var result = await FolderComparer.CompareAsync(_left, _files, _right, _files, options, progress, cancellation.Token);
                _result = result;
                _found = [.. result.Differences];
                var (left, right) = _mark(result);
                var marked = left + right == 0
                    ? string.Empty
                    : $" Marked {left} on the left and {right} on the right — F5 here synchronises; Esc, then F5 in a panel, copies just the marked rows.";
                SetStatus(result.Summary() + marked, isError: false);
            }
            catch (OperationCanceledException)
            {
                SetStatus(Say("Folders.Status.Stopped", "Comparison stopped."), isError: false);
            }
            catch (Exception exception)
            {
                SetStatus(Say("Folders.Status.CouldNotCompare", "Could not compare: {0}", exception.Message), isError: true);
            }
            finally
            {
                _progress = string.Empty;
            }
        }, CancellationToken.None);
    }

    /// <summary>F5: the first shows the plan, the second carries it out.</summary>
    private void RequestSync()
    {
        if (_result is not { } result)
        {
            SetStatus(Say("Folders.Status.CompareFirst", "Compare first (Enter), then F5 synchronises what it found."), isError: true);
            return;
        }

        if (!_compare.IsCompleted)
        {
            return;
        }

        if (_pendingPlan is { } pending)
        {
            _pendingPlan = null;
            Close();
            _ = _synchronize(pending);
            return;
        }

        var plan = FolderSynchronizer.Plan(result, new SyncOptions(DirectionBox.SelectedItem, DeleteBox.IsChecked));
        if (plan.IsEmpty)
        {
            SetStatus(plan.Summary(), isError: false);
            return;
        }

        _pendingPlan = plan;
        var recycle = plan.Deletes > 0 ? " Deletions go to the recycle bin where there is one." : string.Empty;
        SetStatus(Say("Folders.Status.SyncAgain", "{0} F5 again to do it, any other key to cancel.", $"{plan.Summary()}{recycle}"), isError: plan.Deletes > 0);
    }

    private static string Say(string key, string english, params object[] args) => string.Format(UiText.Get(key, english), args);

    private void SetStatus(string status, bool isError)
    {
        _status = status;
        _statusIsError = isError;
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        Interlocked.Exchange(ref _cancellation, null)?.Cancel();
        base.Close();
    }

    private static string DescribeDirection(SyncDirection direction) => direction switch
    {
        SyncDirection.Both => Say("Folders.DirBoth", "Both ways — newer copy wins"),
        SyncDirection.LeftToRight => Say("Folders.DirLtr", "Left to right — left is the source"),
        SyncDirection.RightToLeft => Say("Folders.DirRtl", "Right to left — right is the source"),
        _ => direction.ToString(),
    };

    private static string DescribeMode(CompareMode mode) => mode switch
    {
        CompareMode.SizeAndDate => Say("Folders.ModeDate", "Name, size and date"),
        CompareMode.SizeOnly => Say("Folders.ModeSize", "Name and size (dates ignored)"),
        CompareMode.Content => Say("Folders.ModeContent", "Name and content (reads both files)"),
        _ => mode.ToString(),
    };

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("DialogHint.CompareTwoPanels", "Compare the two panels"));
        yield return ("F5", UiText.Get("DialogHint.SynchroniseShowsPlan", "Synchronise: shows the plan first, any key but Esc cancels it"));
        yield return ("Up/Down", UiText.Get("DialogHint.ScrollDifferences", "Scroll the differences"));
        yield return ("PageUp/PageDown", UiText.Get("DialogHint.ScrollDifferencesPage", "Scroll the differences a page at a time"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        var isSyncKey = keyEvent.ConsoleKey == ConsoleKey.F5 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift;
        if (isSyncKey)
        {
            RequestSync();
            return true;
        }

        if (_pendingPlan is not null && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            _pendingPlan = null;
            SetStatus(Say("Folders.Status.SyncCancelled", "Synchronisation cancelled — nothing was changed."), isError: false);
        }

        if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift && !ModeBox.IsOpen)
        {
            StartCompare();
            return true;
        }

        if (!keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            // The compare-mode list wants the arrows, Home and End while it has focus; it has no use
            // for the page keys, so those scroll the differences from anywhere.
            var step = keyEvent.ConsoleKey switch
            {
                ConsoleKey.UpArrow when !ModeBox.IsFocused => -1,
                ConsoleKey.DownArrow when !ModeBox.IsFocused => 1,
                ConsoleKey.PageUp => -Differences.PageSize,
                ConsoleKey.PageDown => Differences.PageSize,
                ConsoleKey.Home when !ModeBox.IsFocused => -int.MaxValue / 2,
                ConsoleKey.End when !ModeBox.IsFocused => int.MaxValue / 2,
                _ => 0,
            };
            if (step != 0)
            {
                Differences.Scroll(step);
                return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var rule = new ConxelString(Border.Horizontal.Repeat(Math.Max(0, width - 2)), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X + 1, AbsolutePosition.Y + 8), new Size(rule.Count, 1), rule);
        var hints = (" " + UiText.Get("Compare.Hints", "Enter:compare  F5:synchronise  ↑↓/wheel:scroll  Esc:close") + " ").FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, hints), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }
}

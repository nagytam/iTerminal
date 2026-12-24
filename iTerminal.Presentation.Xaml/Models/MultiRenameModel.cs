using iConsole.Localization;
using iConsole.Data;
using iTerminal.Application.Rename;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Multi-rename: a pattern (<c>[C]</c> the name, <c>[E]</c> the extension, <c>[N]</c> or <c>[N:3]</c> a counter), then Find and Replace,
/// over the marked rows or the one under the cursor, with a preview of every old name and its new one. The plan is worked out again on
/// every change from names alone (<see cref="MultiRenamePlanner"/>), so a key never waits for the disk.
/// </summary>
public sealed class MultiRenameModel : ObservableModel
{
    /// <summary>The most preview rows shown; the count line covers all of them.</summary>
    public const int PreviewLimit = 500;

    private readonly IReadOnlyList<FileEntry> _rows;
    private readonly IReadOnlyList<string> _folderNames;
    private string _pattern = MultiRenamePattern.DefaultPattern;
    private string _find = string.Empty;
    private string _replace = string.Empty;
    private string _error = string.Empty;

    public MultiRenameModel(IReadOnlyList<FileEntry> rows, IReadOnlyList<string> folderNames)
    {
        _rows = rows;
        _folderNames = folderNames;
        Recompute();
    }

    public string Pattern
    {
        get => _pattern;
        set => Change(ref _pattern, value);
    }

    public string Find
    {
        get => _find;
        set => Change(ref _find, value);
    }

    public string Replace
    {
        get => _replace;
        set => Change(ref _replace, value);
    }

    /// <summary>One row per entry, in batch order, as the planner decided.</summary>
    public IReadOnlyList<RenameRow> Plan { get; private set; } = [];

    public int OkCount { get; private set; }

    /// <summary>"old -> new", and why a row is not renamed.</summary>
    public IReadOnlyList<string> Preview { get; private set; } = [];

    public string PatternLabel => UiText.Get("Label.Pattern", "Pattern");

    public string FindLabel => UiText.Get("Label.Find", "Find");

    public string ReplaceLabel => UiText.Get("Label.Replace", "Replace");

    public string ActionText => UiText.Get("Menu.Rename", "Rename");

    public string CountLine => string.Format(UiText.Get("Multi.Count", "{0} to rename, {1} not renamed"), OkCount, Plan.Count - OkCount);

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    /// <summary>The renames to run, the rows that are Ok; null, with the reason in <see cref="Error"/>, when there is none.</summary>
    public IReadOnlyList<RenameRow>? Accept()
    {
        if (OkCount == 0)
        {
            Error = "Nothing to rename: change the pattern, or Find and Replace.";
            return null;
        }
        return [.. Plan.Where(row => row.Status == RenameStatus.Ok)];
    }

    private void Change(ref string field, string? value)
    {
        if (Set(ref field, value ?? string.Empty))
        {
            Error = string.Empty;
            Recompute();
        }
    }

    private void Recompute()
    {
        var entries = _rows.Select((row, index) => (row.Name, MultiRenamePattern.Expand(_pattern, row.Name, row.IsFolder, index + 1, _find, _replace))).ToList();
        Plan = MultiRenamePlanner.Plan(entries, _folderNames, OperatingSystem.IsWindows());
        OkCount = Plan.Count(row => row.Status == RenameStatus.Ok);
        List<string> preview = [.. Plan.Take(PreviewLimit).Select(Format)];
        // Past the cap the list says how many rows it does not show, so a skipped row is not hidden by the cut.
        if (Plan.Count > PreviewLimit)
        {
            preview.Add(string.Format(iConsole.Localization.UiText.Get("MultiRename.MoreRows", "… and {0} more rows"), Plan.Count - PreviewLimit));
        }
        Preview = preview;
        OnPropertyChanged(nameof(Plan));
        OnPropertyChanged(nameof(Preview));
        OnPropertyChanged(nameof(CountLine));
    }

    private static string Format(RenameRow row)
    {
        var status = row.Status switch
        {
            RenameStatus.Unchanged => UiText.Get("Multi.Status.Unchanged", "unchanged"),
            RenameStatus.CaseOnly => UiText.Get("Multi.Status.CaseOnly", "change of case only, not renamed"),
            RenameStatus.Empty => UiText.Get("Multi.Status.Empty", "empty"),
            RenameStatus.InvalidName => UiText.Get("Multi.Status.InvalidName", "invalid name"),
            RenameStatus.Blocked => UiText.Get("Multi.Status.Blocked", "blocked by another entry"),
            RenameStatus.Duplicate => UiText.Get("Multi.Status.Duplicate", "duplicate"),
            RenameStatus.Exists => UiText.Get("Multi.Status.Exists", "already exists"),
            _ => string.Empty,
        };
        var line = string.Format(UiText.Get("Multi.Row", "{0} -> {1}"), row.OldName, row.NewName);
        return status.Length == 0 ? line : line + "  " + status;
    }
}

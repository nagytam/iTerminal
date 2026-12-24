using iConsole.Data;
using iConsole.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Model;

/// <summary>
/// Completions for the folder selector's Path box: the paths typed there before, plus every folder
/// the panels have actually visited.
///
/// The two sources are kept apart rather than merged into one persisted list. The history belongs to
/// <see cref="FolderHistoryService"/> and changes while the dialog is open; copying it into the
/// settings key would both duplicate it on disk and freeze it at whatever it was the first time the
/// Path page was opened. Only what the user types here is persisted.
/// </summary>
public class FolderPathCompletionModel : ICompletionModel
{
    public const string SettingsKey = "FolderSelector-Paths";

    private readonly PersistedValuesCompletionModel _typedPaths;
    private readonly FolderHistoryService? _folderHistoryService;

    public FolderPathCompletionModel(ISettingsService settingsService, FolderHistoryService? folderHistoryService)
    {
        _typedPaths = new PersistedValuesCompletionModel(settingsService, SettingsKey);
        _folderHistoryService = folderHistoryService;
    }

    public ConcurrentObservableCollection<string> MatchingValues { get; } = [];

    public Task? UpdateTask { get; set; }

    /// <summary>
    /// Windows and macOS file systems ignore case by default, so "Docs" and "docs" are one folder there; Linux keeps them apart.
    /// </summary>
    private static StringComparison PathComparison => OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    public IEnumerable<string> Completions
    {
        get
        {
            var seen = new HashSet<string>(PathComparer);
            foreach (var typedPath in _typedPaths.Completions.Where(typedPath => !string.IsNullOrWhiteSpace(typedPath) && seen.Add(typedPath)))
            {
                yield return typedPath;
            }
            foreach (var visitedFolder in (_folderHistoryService?.History.AsSnapshot() ?? []).Where(visitedFolder => !string.IsNullOrWhiteSpace(visitedFolder) && seen.Add(visitedFolder)))
            {
                yield return visitedFolder;
            }
        }
    }

    private static StringComparer PathComparer => OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    public void InsertCompletion(string value) => _typedPaths.InsertCompletion(value);

    public void UpdateMatchingValues(string value)
    {
        MatchingValues.Clear();
        // Paths that start with the text go first (stable sort): the box greys the first match after the cursor, and a path
        // that merely contains the text cannot extend it.
        IEnumerable<string> matches = Completions
            .Where(c => c.Contains(value, PathComparison))
            .OrderBy(c => c.StartsWith(value, PathComparison) ? 0 : 1);
        foreach (var completion in matches)
        {
            MatchingValues.Add(completion);
        }
    }
}

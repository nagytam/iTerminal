using System.Globalization;
using iTerminal.Application.Services.Search;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A result row: the path below the searched folder, and for a content search the line that matched.</summary>
public sealed record HitRow(FileSearchHit Hit, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// Alt+F7: what to find (name patterns, text it contains, as a regular expression or not), where (a folder, with or without its subfolders),
/// and the hits as the search finds them. The search runs in <see cref="IFileSearchService"/>, off the key handler; the dialog's idle pass
/// reads the hits again when the service's version stamp moves.
/// </summary>
public sealed class FindFilesModel(IFileSearchService search, string folder) : ObservableModel
{
    private string _patterns = "*";
    private string _containing = string.Empty;
    private bool _isRegex;
    private string _folder = folder;
    private bool _subfolders = true;
    private string _larger = string.Empty;
    private string _older = string.Empty;
    private IReadOnlyList<HitRow> _hits = [];
    private HitRow? _current;
    private string _status = "Enter searches.";
    private int _version = -1;
    private bool _started;

    public string Patterns
    {
        get => _patterns;
        set => Set(ref _patterns, value ?? string.Empty);
    }

    public string Containing
    {
        get => _containing;
        set => Set(ref _containing, value ?? string.Empty);
    }

    public bool IsRegex
    {
        get => _isRegex;
        set => Set(ref _isRegex, value);
    }

    public string Folder
    {
        get => _folder;
        set => Set(ref _folder, value ?? string.Empty);
    }

    public bool IncludeSubfolders
    {
        get => _subfolders;
        set => Set(ref _subfolders, value);
    }

    /// <summary>Only files at least this many megabytes long; empty for any size.</summary>
    public string LargerMegabytes
    {
        get => _larger;
        set => Set(ref _larger, value ?? string.Empty);
    }

    /// <summary>Only files not changed for this many days; empty for any age.</summary>
    public string OlderDays
    {
        get => _older;
        set => Set(ref _older, value ?? string.Empty);
    }

    public IReadOnlyList<HitRow> Hits
    {
        get => _hits;
        private set => Set(ref _hits, value);
    }

    public HitRow? CurrentHit
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public static string Footer => "Enter search / go  Ctrl+P to panel  Ctrl+X stop  Esc close";

    /// <summary>Starts the search, replacing one that runs; false, with the reason in the status, when the fields cannot make one.</summary>
    public bool Start()
    {
        var start = _folder.Trim();
        if (!Directory.Exists(start))
        {
            Status = $"There is no folder {start}.";
            return false;
        }
        if (_isRegex && _containing.Length > 0)
        {
            try
            {
                _ = new System.Text.RegularExpressions.Regex(_containing, System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
            }
            catch (ArgumentException exception)
            {
                Status = "The regular expression is not valid: " + exception.Message;
                return false;
            }
        }
        if (!TryParseOptional(_larger, out var megabytes) || !TryParseOptional(_older, out var days))
        {
            Status = "Larger MB and Older days are numbers, or blank.";
            return false;
        }
        var patterns = string.IsNullOrWhiteSpace(_patterns) ? "*" : _patterns.Trim();
        _ = search.StartAsync(new FileSearchQuery(Path.GetFullPath(start), patterns, _containing, _subfolders,
            megabytes is { } size ? (long)(size * 1024 * 1024) : null,
            days is { } age ? DateTime.Now.AddDays(-age) : null,
            _isRegex));
        _started = true;
        _version = -1;
        Hits = [];
        Status = "Searching…";
        return true;
    }

    /// <summary>A blank is no limit; anything else must be a number that is not negative.</summary>
    private static bool TryParseOptional(string text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }
        if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || number is not (>= 0 and <= 1_000_000_000))
        {
            return false;
        }
        value = number;
        return true;
    }

    /// <summary>The idle pass: the hits and the progress, when the search moved on.</summary>
    public void OnIdle()
    {
        if (!_started || search.Version == _version)
        {
            return;
        }
        _version = search.Version;
        var root = search.Query?.StartFolder ?? _folder;
        var hits = search.Hits;
        if (hits.Count != _hits.Count)
        {
            Hits = [.. hits.Select(hit => new HitRow(hit, Describe(hit, root)))];
            CurrentHit ??= _hits.FirstOrDefault();
        }
        var progress = search.Progress;
        Status = search.IsRunning
            ? string.Format(CultureInfo.InvariantCulture, "Searching… {0} folders, {1} files, {2} found", progress.FoldersScanned, progress.FilesScanned, hits.Count)
            : (search.StatusMessage.Length > 0 ? search.StatusMessage : string.Format(CultureInfo.InvariantCulture, "{0} found.", hits.Count));
    }

    /// <summary>Whether there is a search whose results a panel could show.</summary>
    public bool HasSearch => _started;

    /// <summary>Stops a running search: one nobody can see the results of only spends the disk.</summary>
    public void Stop()
    {
        if (search.IsRunning)
        {
            search.Cancel();
        }
    }

    private static string Describe(FileSearchHit hit, string root)
    {
        var path = Path.GetRelativePath(root, hit.Path) + (hit.IsFolder ? "/" : string.Empty);
        return hit.LineNumber > 0 ? $"{path}:{hit.LineNumber}  {hit.LineText.Trim()}" : path;
    }
}

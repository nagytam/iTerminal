using iConsole.Localization;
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
    private string _patterns = string.Empty;
    private string _containing = string.Empty;
    private bool _isRegex;
    private bool _nameIsRegex;
    private string _folder = folder;
    private bool _subfolders = true;
    private string _larger = string.Empty;
    private string _older = string.Empty;
    private IReadOnlyList<HitRow> _hits = [];
    private HitRow? _current;
    private string _status = string.Empty;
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

    public bool NameIsRegex
    {
        get => _nameIsRegex;
        set => Set(ref _nameIsRegex, value);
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
        private set
        {
            if (Set(ref _hits, value))
            {
                OnPropertyChanged(nameof(Header));
            }
        }
    }

    /// <summary>The band over the results.</summary>
    public string Header => $" Results ({_hits.Count:N0})";

    public string FindLabel => UiText.Get("Field.Find", "Find");
    public string FindHint => UiText.Get("Field.NameOrPattern", "name or pattern, e.g. *.log");
    public string ContainingLabel => UiText.Get("Field.Containing", "Containing");
    public string ContainingHint => UiText.Get("Field.TextInsideFiles", "text inside the files (optional)");
    public string RegexLabel => UiText.Get("Field.RegularExpression", "Regular expression");
    public string FolderLabel => UiText.Get("Field.In", "In");
    public string SubfoldersLabel => UiText.Get("Field.IncludeSubfolders", "Include subfolders");
    public string LargerLabel => UiText.Get("Field.LargerMb", "Larger MB");
    public string OlderLabel => UiText.Get("Field.OlderDays", "Older days");
    public string BlankHint => UiText.Get("Field.BlankAny", "blank: any");

    /// <summary>What the empty list says: how to start, that it runs, or that nothing was found.</summary>
    public string Empty => IsRunning ? " Searching…" : _started ? " Nothing found." : UiText.Get("Empty.FindFiles", " Type a name pattern and press Enter.");

    /// <summary>True while the status is a complaint about the fields or a failed search.</summary>
    public bool IsError { get; private set; }

    /// <summary>Whether the search started here still runs.</summary>
    public bool IsRunning => _started && search.IsRunning;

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

    public string Footer
    {
        get
        {
            List<string> parts = IsRunning
                ? [UiText.Get("Hint.Part.GoTo", "Enter:go to"), UiText.Get("Hint.Part.ToPanel", "Ctrl+P:to panel"), UiText.Get("Hint.Part.Stop", "Ctrl+X:stop")]
                : [UiText.Get("Hint.Part.SearchGoTo", "Enter:search / go to"), UiText.Get("Hint.Part.ResultsToPanel", "Ctrl+P:results to panel")];
            // A kept search started earlier can be stopped from here too.
            if (!IsRunning && search.AnyRunning)
            {
                parts.Add(UiText.Get("Hint.Part.Stop", "Ctrl+X:stop"));
            }
            parts.AddRange([UiText.Get("Hint.Part.SaveSearch", "Ctrl+S:save"), UiText.Get("Hint.Part.SavedSearches", "Ctrl+L:saved"), UiText.Get("Hint.Part.NextField", "Tab:next field")]);
            if (!IsRunning)
            {
                parts.Add(UiText.Get("Hint.Part.Toggle", "Space:toggle"));
            }
            parts.Add(UiText.Get("Hint.Part.EscClose", "Esc:close"));
            return string.Join("  ", parts);
        }
    }

    /// <summary>Starts the search; false, with the reason in the status, when the fields cannot make one.</summary>
    public bool Start()
    {
        if (!SearchCriteria.TryBuild(Fields(string.Empty), out var query, out var error))
        {
            Complain(error);
            return false;
        }
        _ = search.StartAsync(query!);
        IsError = false;
        _started = true;
        _version = -1;
        Hits = [];
        Status = "Searching…";
        return true;
    }

    /// <summary>The fields as a saved search of this name, the folder in full.</summary>
    private SavedSearch Fields(string name)
    {
        var folder = _folder.Trim();
        return new SavedSearch(name, _nameIsRegex ? _patterns : _patterns.Trim(), _nameIsRegex, _containing, _isRegex,
            Directory.Exists(folder) ? Path.GetFullPath(folder) : folder, _subfolders, _larger.Trim(), _older.Trim());
    }

    /// <summary>Saves the fields under a name; false, with the reason in the status, when they cannot be saved.</summary>
    public bool Save(ISavedSearchService saved, string name)
    {
        if (!SearchCriteria.TryBuild(Fields(name), out _, out var error))
        {
            Complain(error);
            return false;
        }
        if (!saved.Save(Fields(name)))
        {
            Complain(UiText.Get("Msg.SearchNameNotUsable", "Give the search a name."));
            return false;
        }
        IsError = false;
        Status = string.Format(CultureInfo.CurrentCulture, UiText.Get("Msg.SearchSaved", "Saved as {0}."), name.Trim());
        return true;
    }

    /// <summary>Puts a saved search into the fields and clears the results of the search before it, so Enter runs it.</summary>
    public void Load(SavedSearch saved)
    {
        Patterns = saved.Patterns;
        NameIsRegex = saved.NameIsRegex;
        Containing = saved.Containing;
        IsRegex = saved.ContainingIsRegex;
        Folder = saved.Folder;
        IncludeSubfolders = saved.IncludeSubfolders;
        LargerMegabytes = saved.LargerMegabytes;
        OlderDays = saved.OlderDays;
        _started = false;
        CurrentHit = null;
        Hits = [];
        IsError = false;
        Status = string.Empty;
    }

    private void Complain(string message)
    {
        IsError = true;
        Status = message;
    }

    /// <summary>Keeps the search shown here and returns its id, for a panel of its own; null before a search.</summary>
    public string? Keep()
    {
        if (!_started || search.Latest is not { } run)
        {
            return null;
        }
        search.Keep(run.Id);
        return run.Id;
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

    /// <summary>Stops every running search, the kept ones too.</summary>
    public void Stop() => search.CancelAll();

    /// <summary>For closing: a running search nobody kept, whose results nobody can see, only spends the disk.</summary>
    public void StopUnkept()
    {
        if (search.Latest is { IsKept: false, IsRunning: true })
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

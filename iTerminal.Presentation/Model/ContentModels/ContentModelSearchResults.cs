using iTerminal.Domain.Model.ContentModels;
using iConsole.Localization;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Search;
using Serilog;

namespace iTerminal.Presentation.Model.ContentModels;

/// <summary>
/// The <c>search://</c> drive: the hits of a search as a panel listing. <c>search://</c> follows the search started last,
/// <c>search://&lt;id&gt;/</c> shows one kept run.
///
/// <para>Every row is the real <c>file://</c> URL of the file it stands for, named by its path
/// relative to where the search started. That is what makes the panel more than a list: F3 views a
/// hit, F4 edits it, F5 copies it to the other panel and F8 deletes it — each through the local
/// drive, chosen by the row's own URL — and Enter goes to the folder it is in with the cursor on
/// it. The <c>..</c> row goes back to the folder the search started in.</para>
///
/// <para>The panel follows a search that is still running: it relists whenever the service reports
/// new hits (throttled there to a few times a second). A listing also drops hits that no longer
/// exist, so a file deleted from here leaves the list without a new search.</para>
/// </summary>
public sealed class ContentModelSearchResults : ContentModelAsyncDrive, ITitledDrive, IDisposable
{
    private readonly IFileSearchService _searchService;
    private readonly IFileSystem _fileSystem;
    private bool _isDisposed;
    private (string? Id, int Version) _listed;

    public ContentModelSearchResults(
        string name,
        ISettingsService? settingsService,
        IFileSearchService searchService,
        IFileSystem fileSystem,
        FolderHistoryService? folderHistoryService,
        IFrequentExecutionGuardService frequentExecutionGuardService,
        ILogger? logger = null)
        : base(name, settingsService, folderHistoryService, frequentExecutionGuardService, logger)
    {
        _searchService = searchService;
        _fileSystem = fileSystem;
        _searchService.ResultsChanged += OnResultsChanged;
    }

    protected override string Scheme => Container.SEARCH_RESULTS;

    public override ContainerType ContainerType => ContainerType.SearchResults;

    public override IFileSystem FileSystem => _fileSystem;

    /// <summary>Nothing can be created in a list of results; the files themselves are on the disk.</summary>
    public override bool IsReadOnly => true;

    private void OnResultsChanged(object? sender, EventArgs e)
    {
        if (_isDisposed || Url is null)
        {
            return;
        }

        // Only this panel's own run: a search shown elsewhere must not make every panel check its files again.
        FileSearchRun? run = Run(Url);
        (string? Id, int Version) current = (run?.Id, run?.Version ?? 0);
        if (current != _listed)
        {
            _listed = current;
            Refresh();
        }
    }

    /// <summary>The run the address names; null before the first search, or for a run that was not kept.</summary>
    private FileSearchRun? Run(Url url)
    {
        string id = url.FullUrl.StartsWith(Container.SEARCH_RESULTS, StringComparison.Ordinal)
            ? url.FullUrl[Container.SEARCH_RESULTS.Length..].Trim('/')
            : string.Empty;
        return id.Length == 0 ? _searchService.Latest : _searchService.Find(id);
    }

    /// <summary>The list is flat, so ".." always leaves it: a run's id is not a folder inside the drive.</summary>
    protected override bool IsDriveRoot(Url url) => true;

    /// <summary>The folder the search shown here started in; null before the first search, or for a run that was not kept.</summary>
    public string? StartFolder => Url is null ? null : Run(Url)?.Query.StartFolder;

    public string Title => Url is null ? Container.SEARCH_RESULTS : DescribeLocation();

    protected override IEntry ParentEntry(Url url)
    {
        var start = Run(url)?.Query.StartFolder;
        return string.IsNullOrEmpty(start)
            ? base.ParentEntry(url)
            : new VirtualDriveEntry(new Url(start.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar), "..", "Up");
    }

    protected override Task<IReadOnlyList<IEntry>> ListAsync(Url url, CancellationToken cancellationToken)
    {
        FileSearchRun? run = Run(url);
        var start = run?.Query.StartFolder ?? string.Empty;
        List<IEntry> entries = [];
        foreach (var hit in run?.Hits ?? [])
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (hit.IsFolder ? !Directory.Exists(hit.Path) : !File.Exists(hit.Path))
            {
                continue;
            }

            var relative = start.Length > 0 ? Path.GetRelativePath(start, hit.Path) : hit.Path;
            var hitUrl = new Url(hit.IsFolder ? hit.Path.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar : hit.Path);
            entries.Add(new VirtualDriveEntry(hitUrl, relative, hit.IsFolder ? Url.Folder : hit.Size.ToFileSize(), hit.Modified)
            {
                Size = hit.Size,
                Detail = hit.LineNumber > 0 ? string.Format(UiText.Get("Search.Line", "Line {0}: {1}"), hit.LineNumber, hit.LineText) : string.Empty,
            });
        }

        return Task.FromResult<IReadOnlyList<IEntry>>(entries);
    }

    protected override string DescribeLocation()
    {
        FileSearchRun? run = Url is null ? _searchService.Latest : Run(Url);
        if (run is null)
        {
            return Url is null || Url.FullUrl == Container.SEARCH_RESULTS
                ? "search: nothing searched yet — F7"
                : "search: these results are no longer kept — F7";
        }

        FileSearchQuery query = run.Query;
        var what = query.NamePatterns.Trim().Length > 0 ? query.NamePatterns.Trim() : "*";
        var containing = query.SearchesContent ? $" containing \"{query.ContainingText}\"" : string.Empty;
        var running = run.IsRunning ? " — searching…" : string.Empty;
        return $"search: {what}{containing} in {query.StartFolder}{running}";
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _searchService.ResultsChanged -= OnResultsChanged;
    }
}

using iConsole.Helper;
using iTerminal.Application.Services.Documents;
using iTerminal.Domain.Data.Documents;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// A document of the list, with where it matched and the words around the match. The row reads as the original's: the kind's letter, the name,
/// the folder in brackets, and the snippet of a text match.
/// </summary>
public sealed record DocumentRow(DocumentEntry Entry, DocumentSearchMatch Match, string Snippet)
{
    public override string ToString()
    {
        var folder = Entry.RelativeFolder.Length > 0 ? $"  [{Entry.RelativeFolder}]" : string.Empty;
        var detail = (Match is DocumentSearchMatch.Content or DocumentSearchMatch.Semantic) && Snippet.Length > 0 ? $"  — {Snippet}" : string.Empty;
        return $" {KindGlyph(Entry.Kind)} {Entry.DisplayName}{folder}{detail}";
    }

    /// <summary>A single letter per kind, as the original draws it: a glyph the terminal draws double-wide would push the rows out of line.</summary>
    public static char KindGlyph(DocumentKind kind) => kind switch
    {
        DocumentKind.Pdf => 'P',
        DocumentKind.Image => 'I',
        DocumentKind.Office => 'O',
        DocumentKind.Markup => 'M',
        DocumentKind.Text => 'T',
        _ => '·',
    };
}

/// <summary>
/// Alt+F3: the documents of the library. Typing searches their text, by words or (Shift+Alt+F6) by meaning; the arrows choose a result and the
/// preview shows its text; Enter shows the file in the active panel; Ctrl+R scans the folder again and Ctrl+X stops that; Ctrl+T shows or hides the
/// preview. Every query and read runs on its own task.
/// </summary>
public sealed class DocumentsModel : ObservableModel, IDisposable
{
    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Enter", "Reveal"), ("Ctrl+T", "Preview"), ("Ctrl+R", "Rescan"), ("Tab", "Focus"), ("Esc", "Close"),
    ];

    /// <summary>The most results a search returns, as the original's.</summary>
    private const int Limit = 500;

    private readonly IDocumentLibraryService _library;
    private IReadOnlyList<DocumentRow> _rows = [];
    private DocumentRow? _current;
    private string _query = string.Empty;
    private string? _searched;
    private bool _semantic;
    private bool _previewing = true;
    private string _status = string.Empty;
    private string _footer = string.Empty;
    private string _columnHeading = string.Empty;
    private string _previewHeading = string.Empty;
    private string _previewText = string.Empty;
    private string _previewRaw = string.Empty;
    private int _previewWidth;
    private (int Documents, int Text) _counts = (-1, -1);
    private Task<SearchResult>? _search;
    private Task<string>? _text;
    private CancellationTokenSource? _scan;
    private Task<int>? _scanning;

    private sealed record SearchResult(string Query, IReadOnlyList<DocumentRow> Rows);

    public DocumentsModel(IDocumentLibraryService library)
    {
        _library = library;
        Scan();
    }

    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value))
            {
                RefreshComputed();
            }
        }
    }

    public IReadOnlyList<DocumentRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            RefreshComputed();
        }
    }

    public DocumentRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                RefreshComputed();
                ReadPreview();
            }
        }
    }

    /// <summary>The results' heading: how many there are.</summary>
    public string ColumnHeading => _columnHeading;

    /// <summary>The preview's heading: the page, word and size details of the document under the cursor.</summary>
    public string PreviewHeading => _previewHeading;

    /// <summary>The preview's text, wrapped to the pane's width; a line break starts a new row.</summary>
    public string PreviewText => _previewText;

    /// <summary>Whether the preview pane is shown; Ctrl+T toggles it, and the results take the whole width while it is hidden.</summary>
    public bool IsPreviewing => _previewing;

    /// <summary>The width the preview is wrapped to; the dialog sets it from the pane's width, and the text is wrapped again when it changes.</summary>
    public int PreviewWidth
    {
        get => _previewWidth;
        set
        {
            if (value > 0 && value != _previewWidth)
            {
                _previewWidth = value;
                WrapPreview();
            }
        }
    }

    /// <summary>The line under the search box: the scan's progress, the search, or what the last search found.</summary>
    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>The key hints under the lists, as the original's footer: the keys that apply now, then what the index can do.</summary>
    public string Footer => _footer;

    public void Scan()
    {
        if (_scanning is not null)
        {
            return;
        }
        _scan?.Dispose();
        _scan = new CancellationTokenSource();
        var token = _scan.Token;
        Status = "Scanning…";
        _scanning = Task.Run(() => _library.RefreshAsync(token));
        RefreshComputed();
    }

    public void StopScan() => _scan?.Cancel();

    public void ToggleSemantic()
    {
        if (!_semantic && !_library.SemanticSearchAvailable)
        {
            Status = _library.SemanticMessage;
            return;
        }
        _semantic = !_semantic;
        _searched = null;
    }

    public void TogglePreview()
    {
        _previewing = !_previewing;
        OnPropertyChanged(nameof(IsPreviewing));
        ReadPreview();
    }

    /// <summary>Moves the cursor by <paramref name="step"/> rows, keeping it on the list.</summary>
    public void Move(int step)
    {
        if (_rows.Count == 0)
        {
            return;
        }
        var at = _current is null ? 0 : Math.Clamp(_rows.ToList().IndexOf(_current) + step, 0, _rows.Count - 1);
        Current = _rows[at];
    }

    public void Clear() => Query = string.Empty;

    public void Tick()
    {
        if (_scanning is { IsCompleted: true } scanned)
        {
            _scanning = null;
            if (scanned.IsCanceled)
            {
                Status = "Scan cancelled.";
            }
            else if (scanned.IsFaulted)
            {
                Status = $"Scan failed: {scanned.Exception!.GetBaseException().Message}";
            }
            _searched = null;
            RefreshComputed();
        }

        // The listing follows the index: a scan publishes in batches, so the results are read again when the counts move.
        var counts = (_library.DocumentCount, _library.IndexedTextCount);
        if (counts != _counts)
        {
            _counts = counts;
            _searched = null;
        }

        if (_library.Progress is { IsRunning: true } progress)
        {
            Status = progress.Describe();
        }

        if (_search is { IsCompleted: true } found)
        {
            _search = null;
            if (found.IsCompletedSuccessfully)
            {
                var keep = _current?.Entry.Path;
                Rows = found.Result.Rows;
                _current = Rows.FirstOrDefault(row => row.Entry.Path == keep) ?? Rows.FirstOrDefault();
                OnPropertyChanged(nameof(Current));
                if (_library.Progress is not { IsRunning: true })
                {
                    Status = DescribeResults(found.Result.Query, Rows.Count);
                }
                ReadPreview();
            }
            else if (found.IsFaulted)
            {
                Status = $"Search failed: {found.Exception!.GetBaseException().Message}";
            }
            RefreshComputed();
        }
        if (_search is null && _searched != _query)
        {
            var (query, semantic) = (_query, _semantic);
            _searched = query;
            if (_library.Progress is not { IsRunning: true })
            {
                Status = "Searching…";
            }
            _search = Task.Run(async () => new SearchResult(query, await FindAsync(query, semantic)));
        }

        if (_text is { IsCompleted: true } read)
        {
            _text = null;
            _previewRaw = read.IsCompletedSuccessfully
                ? read.Result
                : $"Could not read the cached text: {read.Exception!.GetBaseException().Message}";
            WrapPreview();
            RefreshComputed();
        }
        RefreshComputed();
    }

    public void Dispose()
    {
        _scan?.Cancel();
        _scan?.Dispose();
        _scan = null;
    }

    private async Task<IReadOnlyList<DocumentRow>> FindAsync(string query, bool semantic)
    {
        if (query.Trim().Length == 0)
        {
            return [.. _library.Entries.Take(Limit).Select(entry => new DocumentRow(entry, DocumentSearchMatch.Name, string.Empty))];
        }
        IReadOnlyList<DocumentSearchHit> hits = semantic
            ? _library.SemanticSearchAvailable ? await _library.SearchSemanticAsync(query) : []
            : await _library.SearchAsync(query, Limit);
        return [.. hits.Select(hit => new DocumentRow(hit.Entry, hit.Match, hit.Snippet))];
    }

    /// <summary>The line under the search box once a search has run; in the empty search the index's own state is said, with the counts.</summary>
    private string DescribeResults(string query, int count)
    {
        if (query.Trim().Length == 0)
        {
            var total = _library.DocumentCount;
            return total == 0
                ? "Nothing indexed yet — Ctrl+R scans the documents folder."
                : $"{total} {(total == 1 ? "document indexed" : "documents indexed")}, {_library.IndexedTextCount} with searchable text.";
        }
        if (count == 0)
        {
            return $"No document matches \"{query.Trim()}\".";
        }
        return count == 1 ? "1 match." : $"{count}{(count >= Limit ? "+" : string.Empty)} matches.";
    }

    private void ReadPreview()
    {
        _previewRaw = string.Empty;
        _text = null;
        if (!_previewing || _current is not { } row)
        {
            WrapPreview();
            RefreshComputed();
            return;
        }
        if (row.Entry.TextLength == 0)
        {
            // Nothing was extracted, and the row knows why: saying so beats a blank pane the user would read as still loading.
            _previewRaw = DescribeMissingText(row.Entry);
            WrapPreview();
        }
        else
        {
            var path = row.Entry.Path;
            _text = Task.Run(() => _library.GetTextAsync(path));
        }
        RefreshComputed();
    }

    private void WrapPreview()
    {
        var wrapped = _previewWidth > 0 ? string.Join('\n', _previewRaw.WrapWords(_previewWidth)) : _previewRaw;
        if (wrapped != _previewText)
        {
            _previewText = wrapped;
            OnPropertyChanged(nameof(PreviewText));
        }
    }

    private static string DescribeMissingText(DocumentEntry entry)
    {
        var reason = entry.ExtractionNote.Length > 0
            ? entry.ExtractionNote
            : entry.ExtractionStatus switch
            {
                DocumentExtractionStatus.Unsupported => "no extractor handles this file type",
                DocumentExtractionStatus.TooLarge => "the file is over the extraction size limit",
                DocumentExtractionStatus.Failed => "text extraction failed",
                DocumentExtractionStatus.NotAttempted => "not extracted yet",
                _ => "no text was found",
            };
        return $"No preview: {reason}.";
    }

    /// <summary>The preview's heading: the details of the document under the cursor, as the original writes them.</summary>
    private string BuildPreviewHeading()
    {
        if (_current is not { } row)
        {
            return "Preview";
        }
        var entry = row.Entry;
        List<string> parts = [];
        if (entry.PageCount > 0)
        {
            parts.Add($"{entry.PageCount} page{(entry.PageCount == 1 ? string.Empty : "s")}");
        }
        if (entry.WordCount > 0)
        {
            parts.Add($"{entry.WordCount} words");
        }
        if (entry.Author.Length > 0)
        {
            parts.Add(entry.Author);
        }
        parts.Add(FormatSize(entry.Size));
        var detail = string.Join(" · ", parts);
        return _text is not null ? $"Preview — loading… ({detail})" : $"Preview — {detail}";
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.#} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):0.#} GB",
    };

    /// <summary>The footer: the keys that apply now, then the index's capability line when there is room for it after them.</summary>
    private string BuildFooter()
    {
        var scanKey = _scanning is not null && _scan is { IsCancellationRequested: false } ? "Ctrl+X:stop scan"
            : _library.IsIndexing ? "scanning…"
            : "Ctrl+R:rescan";
        var escKey = _query.Length > 0 ? "Esc:clear" : "Esc:close";
        var keys = $"Enter:reveal  Ctrl+T:preview  {scanKey}  Tab:focus  {escKey}";
        var capability = _library.CapabilityMessage ?? string.Empty;
        return capability.Length == 0 ? keys : $"{keys}   │ {capability}";
    }

    /// <summary>Recomputes the lines that are read from the state, and raises the ones that changed.</summary>
    private void RefreshComputed()
    {
        var columnHeading = $" Results ({Rows.Count})";
        if (columnHeading != _columnHeading)
        {
            _columnHeading = columnHeading;
            OnPropertyChanged(nameof(ColumnHeading));
        }
        var previewHeading = BuildPreviewHeading();
        if (previewHeading != _previewHeading)
        {
            _previewHeading = previewHeading;
            OnPropertyChanged(nameof(PreviewHeading));
        }
        var footer = BuildFooter();
        if (footer != _footer)
        {
            _footer = footer;
            OnPropertyChanged(nameof(Footer));
        }
    }
}

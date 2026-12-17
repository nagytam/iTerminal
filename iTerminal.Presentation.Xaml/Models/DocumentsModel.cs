using iTerminal.Application.Services.Documents;
using iTerminal.Domain.Data.Documents;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A document of the list, with the words around the match when it was searched for.</summary>
public sealed record DocumentRow(DocumentEntry Entry, string Snippet)
{
    public override string ToString() =>
        Snippet.Length > 0 ? $"{Entry.DisplayName,-30} {Snippet.ReplaceLineEndings(" ")}" : $"{Entry.DisplayName,-30} {Entry.RelativeFolder}";
}

/// <summary>
/// Alt+F3: the documents of the library. Typing searches their text, by words or (Shift+Alt+F6) by meaning; Enter shows the file in the
/// active panel; Ctrl+R scans the folder again and Ctrl+X stops that; Ctrl+T shows the highlighted document's text.
/// </summary>
public sealed class DocumentsModel : ObservableModel, IDisposable
{
    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Enter", "Reveal"), ("Ctrl+T", "Preview"), ("Ctrl+R", "Rescan"), ("Tab", "Focus"), ("Esc", "Close"),
    ];

    /// <summary>The column titles over the results and the preview, as the original's: the count of results, then the preview.</summary>
    public string ColumnHeading => $" Results ({Rows.Count})                                              Preview";

    private const int Limit = 200;

    private readonly IDocumentLibraryService _library;
    private IReadOnlyList<DocumentRow> _rows = [];
    private DocumentRow? _current;
    private IReadOnlyList<string> _preview = [];
    private string _query = string.Empty;
    private string? _searched;
    private bool _semantic;
    private bool _previewing;
    private string _status = string.Empty;
    private Task<IReadOnlyList<DocumentRow>>? _search;
    private Task<string>? _text;
    private CancellationTokenSource? _scan;
    private Task<int>? _scanning;

    public DocumentsModel(IDocumentLibraryService library)
    {
        _library = library;
        Scan();
    }

    public string Query { get => _query; set => Set(ref _query, value); }

    public IReadOnlyList<DocumentRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(ColumnHeading));
        }
    }

    public DocumentRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                ReadPreview();
            }
        }
    }

    public IReadOnlyList<string> Preview
    {
        get => _preview;
        private set
        {
            _preview = value;
            OnPropertyChanged(nameof(Preview));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public void Scan()
    {
        if (_scanning is not null)
        {
            return;
        }
        _scan?.Dispose();
        _scan = new CancellationTokenSource();
        var token = _scan.Token;
        Status = $"Scanning {_library.DocumentsFolder}…";
        _scanning = Task.Run(() => _library.RefreshAsync(token));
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
        Status = _semantic ? "Searching by meaning." : "Searching by words.";
    }

    public void TogglePreview()
    {
        _previewing = !_previewing;
        Preview = [];
        ReadPreview();
    }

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
            Status = scanned.IsCanceled ? "The scan was cancelled."
                : scanned.IsFaulted ? scanned.Exception!.GetBaseException().Message
                : $"{_library.DocumentCount} documents, {_library.IndexedTextCount} with text.";
            _searched = null;
        }
        if (_search is { IsCompleted: true } found)
        {
            _search = null;
            if (found.IsCompletedSuccessfully)
            {
                var keep = _current?.Entry.Path;
                Rows = found.Result;
                _current = Rows.FirstOrDefault(row => row.Entry.Path == keep) ?? Rows.FirstOrDefault();
                OnPropertyChanged(nameof(Current));
                ReadPreview();
            }
            else if (found.IsFaulted)
            {
                Status = found.Exception!.GetBaseException().Message;
            }
        }
        if (_search is null && _searched != _query)
        {
            var (query, semantic) = (_query, _semantic);
            _searched = query;
            _search = Task.Run<IReadOnlyList<DocumentRow>>(async () => query.Trim().Length == 0
                ? [.. _library.Entries.Take(Limit).Select(entry => new DocumentRow(entry, string.Empty))]
                : [.. (semantic ? await _library.SearchSemanticAsync(query) : await _library.SearchAsync(query, Limit))
                    .Select(hit => new DocumentRow(hit.Entry, hit.Snippet))]);
        }
        if (_text is { IsCompleted: true } read)
        {
            _text = null;
            if (read.IsCompletedSuccessfully && _previewing)
            {
                Preview = [.. read.Result.ReplaceLineEndings("\n").Split('\n').Take(100)];
            }
        }
    }

    public void Dispose()
    {
        _scan?.Cancel();
        _scan?.Dispose();
        _scan = null;
    }

    private void ReadPreview()
    {
        if (_previewing && _current?.Entry.Path is { } path)
        {
            _text = Task.Run(() => _library.GetTextAsync(path));
        }
    }
}

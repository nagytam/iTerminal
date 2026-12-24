using iConsole.Localization;
using iTerminal.Application.Services.Search;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A saved search as a row of its list: the name, then what it looks for and where.</summary>
public sealed record SavedSearchRow(SavedSearch Search)
{
    public override string ToString()
    {
        var what = Search.Patterns.Length > 0 ? Search.Patterns : "*";
        var containing = Search.Containing.Length > 0 ? $" \"{Search.Containing}\"" : string.Empty;
        return $"{Search.Name}  —  {what}{containing}  in {Search.Folder}";
    }
}

/// <summary>Ctrl+L in Find Files: the saved searches, one of which to load or delete.</summary>
public sealed class SavedSearchesModel : ObservableModel
{
    private readonly ISavedSearchService _saved;
    private IReadOnlyList<SavedSearchRow> _rows = [];
    private SavedSearchRow? _current;

    public SavedSearchesModel(ISavedSearchService saved)
    {
        _saved = saved;
        Read();
    }

    public IReadOnlyList<SavedSearchRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public SavedSearchRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Empty => UiText.Get("Empty.SavedSearches", " No saved searches. Ctrl+S in Find Files saves one.");

    public void Remove(SavedSearch search)
    {
        _saved.Remove(search.Name);
        Read();
    }

    private void Read()
    {
        Rows = [.. _saved.All.Select(search => new SavedSearchRow(search))];
        Current = _rows.FirstOrDefault();
    }
}

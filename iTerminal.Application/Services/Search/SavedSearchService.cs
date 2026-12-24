using System.Text.Json;
using iTerminal.Domain.Data;
using Serilog;

namespace iTerminal.Application.Services.Search;

/// <summary>The searches the user saved under a name, kept as JSON in the settings.</summary>
public interface ISavedSearchService
{
    /// <summary>The saved searches, by name.</summary>
    IReadOnlyList<SavedSearch> All { get; }

    /// <summary>Raised after a search is saved or removed.</summary>
    event EventHandler? Changed;

    /// <summary>Saves the search, replacing one of the same name; false for a name that cannot be a menu entry.</summary>
    bool Save(SavedSearch search);

    void Remove(string name);
}

/// <inheritdoc cref="ISavedSearchService"/>
public sealed class SavedSearchService(ISettingsService settingsService, ILogger? logger = null) : ISavedSearchService
{
    private readonly Lock _lock = new();

    public event EventHandler? Changed;

    public IReadOnlyList<SavedSearch> All
    {
        get
        {
            lock (_lock)
            {
                return Read();
            }
        }
    }

    public bool Save(SavedSearch search)
    {
        string name = (search.Name ?? string.Empty).Trim();
        // "-" is how a menu writes a separator, and a tab starts its shortcut column.
        if (name.Length == 0 || name == "-" || name.Any(char.IsControl))
        {
            return false;
        }

        lock (_lock)
        {
            List<SavedSearch> searches = [.. Read().Where(s => !Same(s.Name, name)), search with { Name = name }];
            Write(searches);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Remove(string name)
    {
        lock (_lock)
        {
            Write([.. Read().Where(s => !Same(s.Name, name))]);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.CurrentCultureIgnoreCase);

    private List<SavedSearch> Read()
    {
        string? json = settingsService.Get(Settings.SavedSearches);
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }

        try
        {
            List<SavedSearch> searches = JsonSerializer.Deserialize<List<SavedSearch>>(json) ?? [];
            return [.. searches.Where(s => s is not null && !string.IsNullOrWhiteSpace(s.Name)).OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)];
        }
        catch (JsonException exception)
        {
            logger?.Warning(exception, "The saved searches cannot be read");
            return [];
        }
    }

    private void Write(List<SavedSearch> searches) => settingsService.Set(Settings.SavedSearches, JsonSerializer.Serialize(searches));
}

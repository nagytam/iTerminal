using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Application.Services.CommandPalette;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A command of the palette: its title, its key and what it does.</summary>
public sealed record PaletteRow(PaletteEntry Entry)
{
    public override string ToString() => $"{Entry.Title,-28} {Entry.Key,-14} {Entry.Description}";
}

/// <summary>
/// Shift+F1: every command the screen can run now, by name (gathered by <see cref="CommandCatalog"/> while the panel still had the focus).
/// The query narrows the list, every word in any order; with no query the commands run last lead, kept in the settings.
/// </summary>
public sealed class CommandPaletteModel : ObservableModel
{
    /// <summary>The settings key of the titles run last, newest first; the original palette's, so both share it.</summary>
    public const string RecentKey = "CommandPalette.Recent";

    private const int MaxRecent = 8;
    private readonly IReadOnlyList<PaletteEntry> _all;
    private readonly ISettingsService? _settings;
    private IReadOnlyList<PaletteRow> _matches = [];
    private PaletteRow? _current;
    private string _query = string.Empty;

    public CommandPaletteModel(IReadOnlyList<PaletteEntry> entries, ISettingsService? settings)
    {
        _all = entries;
        _settings = settings;
        Refilter();
    }

    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value ?? string.Empty))
            {
                Refilter();
            }
        }
    }

    public IReadOnlyList<PaletteRow> Matches
    {
        get => _matches;
        private set => Set(ref _matches, value);
    }

    public PaletteRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string CountLine => $"{_matches.Count} of {_all.Count} commands";

    public static string Empty => " No command matches.";

    public static string Footer => "Type to filter  Up/Down choose  Enter run  Esc close";

    /// <summary>Up/Down from the query box: the cursor moves in the list while the query keeps the keyboard.</summary>
    public void Move(int delta)
    {
        if (_matches.Count == 0)
        {
            return;
        }
        var index = _current is null ? -1 : _matches.ToList().IndexOf(_current);
        Current = _matches[Math.Clamp(index + delta, 0, _matches.Count - 1)];
    }

    /// <summary>The command chosen, remembered as the newest of the ones run last.</summary>
    public PaletteEntry? Choose()
    {
        if (_current is not { } row)
        {
            return null;
        }
        if (_settings is not null)
        {
            _settings.Set(RecentKey, string.Join('\n', Recent().Where(name => name != row.Entry.Name).Prepend(row.Entry.Name).Take(MaxRecent)));
        }
        return row.Entry;
    }

    private IReadOnlyList<string> Recent() => (_settings?.Get(RecentKey) ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private void Refilter()
    {
        Matches = [.. CommandCatalog.Filter(_all, _query, Recent()).Select(entry => new PaletteRow(entry))];
        Current = _matches.FirstOrDefault();
        OnPropertyChanged(nameof(CountLine));
    }
}

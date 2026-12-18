using iConsole.Data;
using iConsole.Localization;
using iTerminal.Application.Services;
using iTerminal.Application.Services.CommandPalette;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A command of the palette: its title, its key and what it does.</summary>
public sealed record PaletteRow(PaletteEntry Entry)
{
    public override string ToString() => Entry.Title;
}

/// <summary>
/// Shift+F1: every command the screen can run now, by name (gathered by <see cref="CommandCatalog"/> while the panel still had the focus).
/// The query narrows the list, every word in any order; with no query the commands run last lead, kept in the settings.
/// </summary>
public sealed class CommandPaletteModel : ObservableModel
{
    /// <summary>The settings key of the titles run last, newest first; the settings key the palette has always used.</summary>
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
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(Description));
            }
        }
    }

    /// <summary>What the chosen command does, over the bottom edge.</summary>
    public string Description => " " + (_current?.Entry.Description ?? string.Empty);

    public string RunLabel => UiText.Get("Field.Run", "Run");

    public string RunHint => UiText.Get("Field.TypeToFilterCommands", "type to filter commands");

    /// <summary>The words in the bottom border: how much the query left, and the keys.</summary>
    public string Footer => string.Format(UiText.Get("Palette.Footer", " {0} of {1}  ↑↓:choose  Enter:run  Esc:close "), _matches.Count, _all.Count);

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
    }
}

using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A colour scheme of the list; the one in use is marked.</summary>
public sealed record ThemeRow(Theme Theme, bool InUse)
{
    public override string ToString() => (InUse ? "● " : "  ") + Theme;
}

/// <summary>
/// The theme manager: the colour schemes, the cursor starting on the one in use, and <see cref="Apply"/>, which switches to the one under
/// the cursor and keeps it for the next start-up. The dialog stays open after applying, so trying a theme is one key and going back another.
/// </summary>
public sealed class ThemeModel : ObservableModel
{
    private readonly IThemeService _themes;
    private readonly ISettingsService? _settings;
    private IReadOnlyList<ThemeRow> _rows = [];
    private ThemeRow? _current;
    private string _status = string.Empty;

    public ThemeModel(IThemeService themes, ISettingsService? settings)
    {
        _themes = themes;
        _settings = settings;
        Load(themes.CurrentColorScheme.Theme);
    }

    public IReadOnlyList<ThemeRow> Themes
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public ThemeRow? Current
    {
        get => _current;
        set
        {
            if (value is not null)
            {
                Set(ref _current, value);
            }
        }
    }

    public string Status
    {
        get => _status;
        private set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(Hint));
            }
        }
    }

    /// <summary>The row under the list: what the last Enter did, or before that the keys.</summary>
    public string Hint => " " + (_status.Length > 0 ? _status
        : iConsole.Localization.UiText.Get("Hint.Part.Apply", "Enter:apply") + "  " + iConsole.Localization.UiText.Get("Hint.Part.EscClose", "Esc:close"));

    /// <summary>Applies the theme under the cursor; false when this terminal cannot show it.</summary>
    public bool Apply()
    {
        if (_current is not { } row)
        {
            return false;
        }
        if (!_themes.TrySetTheme(row.Theme))
        {
            Status = string.Format(iConsole.Localization.UiText.Get("Theme.CannotApply", "The {0} theme cannot be applied here."), row.Theme);
            return false;
        }
        ThemePersistence.Save(_settings, row.Theme);
        Load(row.Theme);
        Status = string.Format(iConsole.Localization.UiText.Get("Theme.Applied", "{0} theme applied."), row.Theme);
        return true;
    }

    /// <summary>The rows again, the marker on the theme in use, and the cursor on <paramref name="cursor"/>.</summary>
    private void Load(Theme cursor)
    {
        var inUse = _themes.CurrentColorScheme.Theme;
        Themes = [.. _themes.ColorSchemes.Keys.Select(theme => new ThemeRow(theme, theme == inUse))];
        Current = _rows.FirstOrDefault(row => row.Theme == cursor) ?? _rows.FirstOrDefault();
    }
}

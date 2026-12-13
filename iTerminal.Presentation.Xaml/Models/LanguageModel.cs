using iConsole.Data;
using iConsole.Localization;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A language of the list, by its own name; the one in use is marked with a dot.</summary>
public sealed record LanguageRow(LanguageInfo Language, bool InUse)
{
    public override string ToString() => $"{Language.NativeName,-16}{(InUse ? "•" : " ")}";
}

/// <summary>
/// Ctrl+Shift+F3: the language of the interface, each listed by its own name (Deutsch, Français, ...) so it can be found whatever
/// language is on screen now. The cursor starts on the language in use; <see cref="Apply"/> switches to the one under it, which the
/// localizer saves, so the next run starts in it.
/// </summary>
public sealed class LanguageModel : ObservableModel
{
    private readonly ILocalizer _localizer;
    private LanguageRow _current;

    public LanguageModel(ILocalizer localizer)
    {
        _localizer = localizer;
        Languages = [.. localizer.Languages.Select(language => new LanguageRow(language,
            string.Equals(language.Code, localizer.LanguageCode, StringComparison.OrdinalIgnoreCase)))];
        _current = Languages.FirstOrDefault(row => row.InUse) ?? Languages[0];
    }

    public IReadOnlyList<LanguageRow> Languages { get; }

    public LanguageRow Current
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

    public static string Footer => "Up/Down choose  Enter use  Esc close";

    /// <summary>Switches the interface to the language under the cursor; true when it was another than the one in use.</summary>
    public bool Apply()
    {
        var changed = !string.Equals(_localizer.LanguageCode, _current.Language.Code, StringComparison.OrdinalIgnoreCase);
        _localizer.SetLanguage(_current.Language.Code);
        return changed;
    }
}

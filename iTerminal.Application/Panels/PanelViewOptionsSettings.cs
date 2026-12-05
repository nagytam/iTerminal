using iTerminal.Application.Services;
using iTerminal.Domain.Model;

namespace iTerminal.Application.Panels;

/// <summary>
/// Reads and writes the settings page's panel options (<see cref="PanelViewOptions"/>). The keys are
/// the ones the settings page has always used.
/// </summary>
public static class PanelViewOptionsSettings
{
    public const string ShowHiddenKey = "Panels.ShowHidden";
    public const string FoldersFirstKey = "Panels.FoldersFirst";
    public const string NaturalOrderKey = "Panels.NaturalOrder";

    public static PanelViewOptions Default { get; } = new(true, true, true);

    public static PanelViewOptions Load(ISettingsService? settings) => settings is null
        ? Default
        : new PanelViewOptions(
            settings.GetAsBool(ShowHiddenKey, true) ?? true,
            settings.GetAsBool(FoldersFirstKey, true) ?? true,
            settings.GetAsBool(NaturalOrderKey, true) ?? true);

    public static void Save(this PanelViewOptions options, ISettingsService settings)
    {
        settings.Set(ShowHiddenKey, options.ShowHidden.ToString());
        settings.Set(FoldersFirstKey, options.FoldersFirst.ToString());
        settings.Set(NaturalOrderKey, options.NaturalOrder.ToString());
    }
}

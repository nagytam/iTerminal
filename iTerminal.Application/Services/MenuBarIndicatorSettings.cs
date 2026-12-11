namespace iTerminal.Application.Services;

/// <summary>
/// Reads the on/off switch of one menu bar widget. A switch that was never written takes the first legacy key that was,
/// so a choice saved under an older name keeps applying; with none written, the widget's default is used.
/// </summary>
public static class MenuBarIndicatorSettings
{
    public static bool IsEnabled(ISettingsService settingsService, string key, bool defaultValue = true, params string[] legacyKeys)
    {
        bool? value = settingsService.GetAsBool(key, null);
        foreach (string legacyKey in legacyKeys)
        {
            if (value is not null)
            {
                break;
            }

            value = settingsService.GetAsBool(legacyKey, null);
        }

        return value ?? defaultValue;
    }
}

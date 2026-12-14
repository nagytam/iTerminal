using System.Text;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Screens;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Tools > Screens: the desktop's screens, the one on show marked. The desktop shows one screen at a time and has no way to switch,
/// so the list is for looking at, which the hint line says. A screen that has not joined a desktop has an empty list.
/// </summary>
public sealed class ScreensModel(IScreen shown) : ObservableModel
{
    public IReadOnlyList<string> Rows { get; } = shown.Desktop is not { } desktop
        ? []
        : [.. desktop.Screens.ToList().Select(screen => " " + DisplayName(screen.Name)
            + (ReferenceEquals(screen, shown) ? UiText.Get("ScreenManager.Current", "  (current)") : string.Empty))];

    public static string Hint => " The open screens (the desktop shows one at a time).  Esc:close";

    /// <summary>A screen's name as a person says it: without the namespace and the "Screen" suffix, the words spaced ("Main").</summary>
    public static string DisplayName(string? typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return "(unnamed)";
        }
        var name = typeName[(typeName.LastIndexOf('.') + 1)..];
        if (name.Length > "Screen".Length && name.EndsWith("Screen", StringComparison.Ordinal))
        {
            name = name[..^"Screen".Length];
        }
        var spaced = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && char.IsLower(name[i - 1]))
            {
                spaced.Append(' ');
            }
            spaced.Append(name[i]);
        }
        // The main screen is the one the original calls its terminal.
        return spaced.ToString() == "Main" ? "Terminal" : spaced.ToString();
    }
}

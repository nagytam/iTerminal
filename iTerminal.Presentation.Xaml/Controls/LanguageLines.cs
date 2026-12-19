using iConsole.Display;
using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The lines of the language dialog: the cursor, each language by its own name, and a dot on the one in use.</summary>
public sealed class LanguageLines(IThemeService themeService) : InfoLines(themeService)
{
    public void Show(LanguageModel model)
    {
        Lines = [.. model.Languages.Select(row => row == model.Current
            ? new Line("▶ " + row, Color.Yellow)
            : new Line("  " + row))];
        StateHasChanged();
    }
}

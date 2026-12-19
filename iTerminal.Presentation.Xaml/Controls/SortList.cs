using iConsole.Data;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The lines of the sort dialog: the keys with their letters, the cursor, the order now applied, and the Reversed box.</summary>
public sealed class SortList(IThemeService themeService) : InfoLines(themeService)
{
    public void Show(SortModel model)
    {
        var lines = new List<Line>();
        foreach (var choice in model.Choices)
        {
            var name = PanelOrder.NameOf(choice.Key);
            var at = choice == model.Current;
            lines.Add(new($"{(at ? "▶" : " ")} {name,-12}{(choice.Key == model.AppliedKey ? "•" : " ")}  {char.ToLowerInvariant(name[0])}", at ? Color.Yellow : null));
        }
        lines.Add(default);
        lines.Add(new($"  [{(model.Descending ? "x" : " ")}] " + UiText.Get("Sort.Reversed", "Reversed").PadRight(12) + "   r"));
        Lines = lines;
        StateHasChanged();
    }
}

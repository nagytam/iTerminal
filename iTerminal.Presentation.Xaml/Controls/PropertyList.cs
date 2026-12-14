using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The facts block of the properties dialog.</summary>
public sealed class PropertyList(IThemeService themeService) : InfoLines(themeService)
{
    public void Show(PropertiesModel model)
    {
        Lines = [.. model.Lines((int)ViewSize.Width).Select(line => new Line(line.Text, line.IsError ? ThemeService.CurrentColorScheme.Error : null))];
        StateHasChanged();
    }
}

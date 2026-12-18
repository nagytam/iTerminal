using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The rows of a context menu. The highlighted row is drawn in the focused selection colours whether or not the list has the keyboard:
/// the menu's pop-up takes the keys and the clicks, and the original's menu always draws its highlight that way.
/// </summary>
public sealed class ContextMenuListBox(IThemeService themeService) : ItemsListBox<ContextMenuRow>(themeService)
{
    public override void GetColor(ColorScheme colorScheme, VisualState visualState, out Color foreground, out Color background)
    {
        base.GetColor(colorScheme, visualState == VisualState.Selected ? VisualState.Focused : visualState, out foreground, out background);
    }
}

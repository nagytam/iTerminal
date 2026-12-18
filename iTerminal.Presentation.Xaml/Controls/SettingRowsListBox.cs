using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The System settings list. The original marks the row under the cursor with a yellow pointer and paints no bar behind it, so this list
/// never draws its cursor row as selected: every row is a normal row, and the one carrying the pointer is yellow. A note row is drawn dimmed,
/// as the original's restart note is.
/// </summary>
public sealed class SettingRowsListBox(IThemeService themeService) : ItemsListBox<SettingRow>(themeService)
{
    public override VisualState GetVisualState(int index) => VisualState.Normal;

    protected override Color? GetItemForegroundOverride(int index)
    {
        var items = ListModel.ListItems;
        if (index < 0 || index >= items.Count)
        {
            return null;
        }

        var row = items[index].Item;
        return row.Pointed ? Color.Yellow : row.IsNote ? ThemeService.CurrentColorScheme.DisabledForeground : null;
    }
}

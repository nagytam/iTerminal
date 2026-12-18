using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The package manager's list: an item with a newer version listed is drawn in yellow, as the original does.</summary>
public sealed class PackageRowsListBox(IThemeService themeService) : ItemsListBox<PackageRow>(themeService)
{
    protected override Color? GetItemForegroundOverride(int index)
    {
        var items = ListModel.ListItems;
        if (index < 0 || index >= items.Count)
        {
            return null;
        }

        return items[index].Item.IsUpgradable ? Color.Yellow : null;
    }
}

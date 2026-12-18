using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The documents' list: a document with no text is still a result (it matched on its name), but it has nothing for the preview to show, so it
/// is drawn dimmed, as the original does.
/// </summary>
public sealed class DocumentRowsListBox(IThemeService themeService) : ItemsListBox<DocumentRow>(themeService)
{
    protected override Color? GetItemForegroundOverride(int index)
    {
        var items = ListModel.ListItems;
        if (index < 0 || index >= items.Count)
        {
            return null;
        }

        return items[index].Item.Entry.TextLength > 0 ? null : Color.DarkGray;
    }
}

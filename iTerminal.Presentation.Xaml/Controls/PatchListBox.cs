using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The details pane of the git client: the patch, one line a row, coloured as the original colours a diff. It takes the focus, so the arrows,
/// Home and End scroll it, and it draws no highlighted row, as the original's pane draws none.
/// </summary>
public sealed class PatchListBox(IThemeService themeService) : ItemsListBox<string>(themeService)
{
    /// <summary>The rows one Page key moves the view by: a page less a row, as the original scrolls.</summary>
    public int PageRows => Math.Max(1, (int)ViewSize.Height - 1);

    /// <summary>Moves the cursor by <paramref name="rows"/> rows, and the view with it, so the Page keys work from any panel.</summary>
    public void MoveBy(int rows)
    {
        ScrollableModel.CursorPosition.Y = Math.Clamp((int)ScrollableModel.CursorPosition.Y + rows, 0, Math.Max(0, Count - 1));
        ScrollableModel.ScrollToVisibleVertical();
        Refresh();
    }

    public override VisualState GetVisualState(int index) => VisualState.Normal;

    protected override Color? GetItemForegroundOverride(int index)
    {
        var items = ListModel.ListItems;
        if (index < 0 || index >= items.Count)
        {
            return null;
        }

        var line = items[index].Item;
        if (line.StartsWith("@@", StringComparison.Ordinal)) return Color.Cyan;
        if (line.StartsWith("+++", StringComparison.Ordinal) || line.StartsWith("---", StringComparison.Ordinal)) return Color.DarkGray;
        if (line.StartsWith("diff ", StringComparison.Ordinal) || line.StartsWith("index ", StringComparison.Ordinal)) return Color.DarkGray;
        if (line.StartsWith('+')) return Color.Green;
        if (line.StartsWith('-')) return Color.Red;
        return null;
    }
}

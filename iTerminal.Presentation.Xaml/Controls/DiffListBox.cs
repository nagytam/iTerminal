using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The rows of Command > Compare files. The list paints a row past its last item as spaces, but the original draws the divider between the
/// two columns on every row of the box, so the rows below the content get the divider cell painted over them. The divider's column is the
/// one the rows themselves put it in, <see cref="FileDiffModel.DividerColumn"/>.
/// </summary>
public sealed class DiffListBox(IThemeService themeService) : ItemsListBox<DiffLine>(themeService)
{
    private readonly ConxelString _divider = new();

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var width = (int)ViewSize.Width;
        if (width <= 0)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        var column = FileDiffModel.DividerColumn(width);
        var count = ListModel.ListItems.Count;
        for (var y = 0; y < ViewSize.Height; y++)
        {
            if (y + ScrollableModel.ScrollPosition.Y < count)
            {
                continue;
            }

            _divider.Reset("│", 1, colorScheme.Foreground, colorScheme.Background);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X + column, AbsolutePosition.Y + y), new Size(1, 1), _divider);
        }
    }
}

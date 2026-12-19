using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Controls;

/// <summary>
/// The map drawn as text: every cell of the frame <see cref="MapPageModel.FrameFor"/> builds for its size, in the cell's colour. A click
/// centres the map on that spot and the wheel zooms at the pointer; the keys are the page's. It does no I/O: tiles still loading are drawn
/// as such, and the page repaints it when they land.
/// <code>&lt;c:MapCanvas Page="{Binding}" /&gt;</code>
/// </summary>
public sealed class MapCanvas : Control
{
    public MapCanvas(IThemeService themeService)
        : base(themeService)
    {
        CanFocus = true;
    }

    /// <summary>The page whose map is drawn.</summary>
    public MapPageModel? Page { get; set; }

    /// <summary>Draws the map again: its tiles changed.</summary>
    public void Redraw() => StateHasChanged();

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        if (Page is null || width <= 0 || height <= 0)
        {
            return;
        }
        var background = ThemeService.CurrentColorScheme.Background;
        var frame = Page.FrameFor(width, height);
        var line = new Conxel[width];
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var cell = frame[column, row];
                line[column] = new Conxel(cell.Char, cell.Foreground, background, cell.Bold);
            }
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1), new ConxelString(line));
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var column = (int)(mouseEvent.Position.X - AbsolutePosition.X);
        var row = (int)(mouseEvent.Position.Y - AbsolutePosition.Y);
        var inside = Page is not null && IsVisible && column >= 0 && column < ViewSize.Width && row >= 0 && row < ViewSize.Height;
        if (!inside)
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }
        if (mouseEvent.WheelDelta != 0)
        {
            Page!.ZoomAround(mouseEvent.WheelDelta > 0 ? 1 : -1, column, row);
            StateHasChanged();
            return true;
        }
        if (mouseEvent.LeftClicked && !mouseEvent.IsRelease)
        {
            Page!.CenterOnCell(column, row);
            StateHasChanged();
            return true;
        }
        return await base.HandleMouseEventAsync(mouseEvent);
    }
}

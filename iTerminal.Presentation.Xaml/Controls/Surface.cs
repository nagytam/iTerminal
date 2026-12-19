using iConsole.Controls;
using iConsole.Data;
using iConsole.Layouts;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// Children that the dialog places itself, for what a stack cannot lay out: controls that share a row or lie over each other. The
/// surface is the dialog inside its frame, so <see cref="Place"/> takes the dialog's own coordinates.
/// </summary>
public sealed class Surface(IThemeService themeService) : Control(themeService)
{
    public void Add(IControl child, SizeRule? rule = null)
    {
        _ = rule;
        AddControl(child);
    }

    public static void Place(IControl child, long x, long y, long width, long height)
    {
        child.Position = new Position(x - 1, y - 1);
        child.ViewSize = new Size(Math.Max(0, width), Math.Max(0, height));
    }
}

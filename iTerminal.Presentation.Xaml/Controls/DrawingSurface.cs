using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>Where a dialog that draws its own contents draws them: the whole of its page, over the frame's fill.</summary>
public sealed class DrawingSurface(IThemeService themeService) : Control(themeService)
{
    public Action<IBuffer>? Render { get; set; }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        Render?.Invoke(buffer);
    }
}

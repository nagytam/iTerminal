using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// One status indicator at the right of the menu bar: a short text, what hovering it tells and, where it has one, what a click does.
/// Features outside this assembly register their own.
/// </summary>
public sealed class XamlIndicator(IThemeService themeService) : Control(themeService), IHoverPanelSource
{
    /// <summary>The columns it takes.</summary>
    public required int Width { get; init; }

    /// <summary>Where it stands among the features' indicators: the highest gives way first when the bar is short.</summary>
    public int Order { get; init; }

    /// <summary>Whether it is wanted at all: its switch in the settings, and whether this machine has what it shows.</summary>
    public required Func<bool> IsWanted { get; init; }

    /// <summary>The text, and the colour behind it when it is not the screen's.</summary>
    public required Func<XamlIndicator, (string Text, Color? Band)> Describe { get; init; }

    /// <summary>What hovering it tells, a line at a time.</summary>
    public required Func<IReadOnlyList<string>> Hover { get; init; }

    /// <summary>What a left click does, given the column within the indicator.</summary>
    public Action<int>? Click { get; init; }

    /// <summary>The turning character shown while something is being fetched.</summary>
    public string Spinner => ProgressChar().ToString() ?? string.Empty;

    private (string Text, Color? Band) _drawn;

    public Control CreateHoverPanel() => new HoverInfoPanel(Hover(), ThemeService);

    public override void Draw(IBuffer buffer)
    {
        _drawn = Describe(this);
        var width = (int)ViewSize.Width;
        var colors = ThemeService.CurrentColorScheme;
        var text = _drawn.Text.Length > width ? _drawn.Text[..width] : _drawn.Text.PadRight(width);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, new ConxelString(text, colors.Foreground, _drawn.Band ?? colors.Background));
    }

    public override void OnIdle()
    {
        base.OnIdle();
        if (IsVisible && Describe(this) != _drawn)
        {
            StateHasChanged();
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (Click is null || !mouseEvent.LeftClicked || !IsVisible || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }
        Click((int)(mouseEvent.Position.X - AbsolutePosition.X));
        StateHasChanged();
        return true;
    }
}

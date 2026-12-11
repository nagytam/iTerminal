using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>Whether the machine can reach the internet, shown in the top-right toolbar.</summary>
public class OnlineIndicator(InternetConnectivityService connectivityService, IThemeService themeService) : iConsole.Controls.Control(themeService), IHoverPanelSource
{
    private InternetConnectivityService _connectivityService { get; set; } = connectivityService;

    /// <summary>What the connection state means, and what the widget does while it is not known.</summary>
    public iConsole.Controls.Control CreateHoverPanel()
    {
        string explanation = _connectivityService.IsOnline switch
        {
            true => UiText.Get("Hover.Online.Explain.Online", "The internet can be reached."),
            false => UiText.Get("Hover.Online.Explain.Offline", "No internet connection was found."),
            null => UiText.Get("Hover.Online.Explain.Checking", "Checking the connection."),
        };
        return new HoverInfoPanel([UiText.Get("Hover.Online.Header", "Internet connection"), explanation], ThemeService);
    }

    /// <summary>The text to draw, fitted to <paramref name="width"/>.</summary>
    internal string Describe(int width)
    {
        var text = _connectivityService.IsOnline switch
        {
            true => UiText.Get("Indicator.Online", "Online"),
            false => UiText.Get("Indicator.Offline", "Offline"),
            null => UiText.Get("Indicator.Checking", "Checking"),
        };

        return (text.Shrink(width) ?? string.Empty).ExpandRight(width);
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var text = new ConxelString(Describe((int)ViewSize.Width), colorScheme.Foreground, colorScheme.Background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, text);
    }
}

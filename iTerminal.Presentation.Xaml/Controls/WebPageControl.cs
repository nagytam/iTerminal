using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Presentation.Model.Web;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The laid-out page of a browser tab, from its scroll position, with the focused link or field highlighted.</summary>
public sealed class WebPageControl(IThemeService themeService) : Control(themeService)
{
    private WebTab? _tab;
    private int _version = -1;

    /// <summary>Called on every idle pass: repaints when the tab, or what it holds, has changed.</summary>
    internal void Show(WebTab tab)
    {
        if (ReferenceEquals(tab, _tab) && tab.Version == _version)
        {
            return;
        }
        _tab = tab;
        _version = tab.Version;
        StateHasChanged();
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var scheme = ThemeService.CurrentColorScheme;
        var (width, height) = ((int)ViewSize.Width, (int)ViewSize.Height);
        if (width <= 0 || height <= 0)
        {
            return;
        }
        WebPage? page = null;
        WebDocument? document = null;
        var (scroll, focused) = (0, -1);
        if (_tab is { } tab)
        {
            lock (tab.Sync)
            {
                page = tab.Current?.Page;
                document = tab.Current?.Document;
                scroll = tab.Scroll;
                focused = tab.FocusedItem;
            }
        }
        WebItem? focus = page is not null && focused >= 0 && focused < page.Items.Count ? page.Items[focused] : null;
        for (var row = 0; row < height; row++)
        {
            var cells = new Conxel[width];
            Array.Fill(cells, new Conxel(' ', scheme.Foreground, scheme.Background));
            if (page is not null && scroll + row < page.Lines.Count)
            {
                Compose(cells, page.Lines[scroll + row], document, focus, scheme);
            }
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1), new ConxelString(cells));
        }
    }

    private static void Compose(Conxel[] cells, WebLine line, WebDocument? document, WebItem? focus, ColorScheme scheme)
    {
        var column = 0;
        foreach (var span in line.Spans)
        {
            var text = span.Text;
            var foreground = scheme.Foreground;
            var background = scheme.Background;
            var style = span.Style;
            if (span.Field >= 0 && document is not null && span.Field < document.Fields.Count)
            {
                var field = document.Fields[span.Field];
                text = field.Render(span.Text.Length, false);
                background = field.IsButton ? Color.DarkBlue : scheme.ButtonBackground;
                foreground = field.Disabled ? scheme.DisabledForeground : field.IsButton ? Color.White : scheme.Foreground;
            }
            else if (style.HasFlag(WebStyle.Mark))
            {
                (foreground, background) = (Color.Black, Color.Yellow);
            }
            else
            {
                foreground = style.HasFlag(WebStyle.Link) ? Color.Cyan
                    : style.HasFlag(WebStyle.Dim) ? Color.DarkGray
                    : style.HasFlag(WebStyle.Quote) ? Color.Gray
                    : style.HasFlag(WebStyle.Code) ? Color.Green
                    : style.HasFlag(WebStyle.Heading) ? Color.Yellow
                    : foreground;
            }
            if (focus is { } item && (span.Field >= 0 ? item.IsField && item.Id == span.Field : span.Link >= 0 && !item.IsField && item.Id == span.Link))
            {
                (foreground, background) = (scheme.SelectedFocusedForeground, scheme.SelectedFocusedBackground);
            }
            for (var i = 0; i < text.Length && column < cells.Length; i++, column++)
            {
                cells[column] = new Conxel(text[i], foreground, background, style.HasFlag(WebStyle.Bold) || style.HasFlag(WebStyle.Heading),
                    style.HasFlag(WebStyle.Italic), style.HasFlag(WebStyle.Underline) || style.HasFlag(WebStyle.Link), style.HasFlag(WebStyle.Strike));
            }
        }
    }
}

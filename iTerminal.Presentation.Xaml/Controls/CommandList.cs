using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The command palette's rows: a command's title on the left, its key on the right, the chosen one highlighted. It never takes
/// the keyboard: the query box keeps it, and the dialog moves the choice.
/// </summary>
public sealed class CommandList(IThemeService themeService) : Control(themeService)
{
    private IReadOnlyList<PaletteRow> _items = [];
    private PaletteRow? _current;
    private int _top;

    public IReadOnlyList<PaletteRow> ItemsSource
    {
        get => _items;
        set
        {
            _items = value ?? [];
            _top = 0;
            StateHasChanged();
        }
    }

    public PaletteRow? CurrentItem
    {
        get => _current;
        set
        {
            _current = value;
            StateHasChanged();
        }
    }

    public int PageSize => Math.Max(1, (int)ViewSize.Height - 1);

    /// <summary>The row drawn under <paramref name="position"/>, if there is one.</summary>
    public PaletteRow? ItemAt(Position position)
    {
        long column = position.X - AbsolutePosition.X;
        long row = position.Y - AbsolutePosition.Y;
        if (column < 0 || column >= ViewSize.Width || row < 0 || row >= ViewSize.Height)
        {
            return null;
        }
        var index = _top + (int)row;
        return index < _items.Count ? _items[index] : null;
    }

    public override void Draw(IBuffer buffer)
    {
        var colors = ThemeService.CurrentColorScheme;
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        var selected = -1;
        for (var i = 0; _current is not null && i < _items.Count; i++)
        {
            if (ReferenceEquals(_items[i], _current))
            {
                selected = i;
                break;
            }
        }
        if (selected >= 0 && selected < _top)
        {
            _top = selected;
        }
        else if (selected >= 0 && height > 0 && selected >= _top + height)
        {
            _top = selected - height + 1;
        }
        for (var row = 0; row < height && width > 0; row++)
        {
            var index = _top + row;
            var text = string.Empty;
            var foreground = colors.Foreground;
            var background = colors.Background;
            if (index < _items.Count)
            {
                var entry = _items[index].Entry;
                var key = entry.Key.Length > 0 ? entry.Key + " " : string.Empty;
                var titleWidth = Math.Max(0, width - 1 - key.Length);
                text = " " + (entry.Title.Shrink(titleWidth - 1) ?? string.Empty).ExpandRight(titleWidth) + key;
                if (index == selected)
                {
                    foreground = colors.SelectedFocusedForeground;
                    background = colors.SelectedFocusedBackground;
                }
            }
            else if (index == 0)
            {
                text = " " + UiText.Get("Palette.NoMatch", "No command matches.");
            }
            // Every cell of the rectangle, every time: a shorter list must not leave old rows behind.
            var line = new ConxelString(text.ExpandRight(width)[..width], foreground, background);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1), line);
        }
    }
}

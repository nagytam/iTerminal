using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The differences between two folders, one per row in the colour of its side, scrolled by the dialog.</summary>
public sealed class DiffList(IThemeService themeService) : Control(themeService)
{
    private readonly Lock _lock = new();
    private IReadOnlyList<DiffItem> _items = [];
    private int _top;

    public int PageSize => Math.Max(1, (int)ViewSize.Height - 1);

    public void SetItems(IReadOnlyList<DiffItem> items)
    {
        lock (_lock)
        {
            _items = items;
            _top = 0;
        }
        StateHasChanged();
    }

    public void Scroll(int step)
    {
        lock (_lock)
        {
            _top = Math.Clamp(_top + step, 0, Math.Max(0, _items.Count - (int)ViewSize.Height));
        }
        StateHasChanged();
    }

    public override void Draw(IBuffer buffer)
    {
        IReadOnlyList<DiffItem> items;
        int top;
        lock (_lock)
        {
            items = _items;
            top = _top;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        var width = (int)ViewSize.Width;
        for (var row = 0; row < (int)ViewSize.Height; row++)
        {
            var index = top + row;
            var text = string.Empty;
            var color = colorScheme.Foreground;
            if (index < items.Count)
            {
                var item = items[index];
                text = $" {Describe(item.Kind),-14} {item.Path}{(item.IsFolder ? "/" : string.Empty)}";
                color = item.Kind switch
                {
                    DiffKind.LeftOnly or DiffKind.LeftNewer => Color.Cyan,
                    DiffKind.RightOnly or DiffKind.RightNewer => Color.Yellow,
                    DiffKind.Different => colorScheme.Error,
                    _ => colorScheme.Foreground,
                };
            }

            // Every cell of the rectangle, every time: a shorter list must not leave old rows behind.
            var line = new ConxelString(text.ExpandRight(width)[..width], color, colorScheme.Background);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1), line);
        }
    }

    private static string Describe(DiffKind kind) => kind switch
    {
        DiffKind.LeftOnly => "◀ only left",
        DiffKind.RightOnly => "only right ▶",
        DiffKind.LeftNewer => "◀ newer left",
        DiffKind.RightNewer => "newer right ▶",
        DiffKind.Different => "≠ different",
        _ => "= identical",
    };
}

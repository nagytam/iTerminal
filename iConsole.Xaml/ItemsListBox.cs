using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Model;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A list whose data comes from bindings, as a WPF <c>ListBox</c>'s does: <see cref="ItemsSource"/> is the items, <see cref="CurrentItem"/>
/// the one under the cursor (two-way: <see cref="CurrentItemChanged"/> reports a move), and <see cref="ItemCommand"/> what Enter does
/// on the row. A row shows its item's <see cref="object.ToString"/>. All the keys of <see cref="ListBox{T}"/> still work: the arrows,
/// Page Up and Down, Home, End, Insert to mark, and the mouse.
/// <code>&lt;x:ItemsListBox x:TypeArguments="m:FileEntry" ItemsSource="{Binding Entries}" CurrentItem="{Binding Current}" /&gt;</code>
/// </summary>
public class ItemsListBox<T> : ListBox<T>
{
    private IEnumerable<T>? _itemsSource;
    private T? _current;
    private bool _announced;

    public ItemsListBox(IThemeService themeService)
        : base(new ListBoxModel<T>(new ConcurrentObservableCollection<T>()), themeService)
    {
    }

    /// <summary>Raised when the cursor moves to another item, or the items change under it.</summary>
    public event EventHandler? CurrentItemChanged;

    /// <summary>
    /// The items. The cursor stays on an item equal to the one it was on, as a WPF list keeps its selection when the source is refreshed
    /// (a record row read again, a clock's row whose time moved on); otherwise new items put it back on the first row.
    /// </summary>
    public IEnumerable<T>? ItemsSource
    {
        get => _itemsSource;
        set
        {
            _itemsSource = value;
            ListModel.Items.ReplaceAll((value ?? []).ToList());
            UpdateModel();
            var rows = ListModel.ListItems;
            var kept = -1;
            if (_current is not null)
            {
                for (var index = 0; index < rows.Count && kept < 0; index++)
                {
                    if (EqualityComparer<T>.Default.Equals(rows[index].Item, _current))
                    {
                        kept = index;
                    }
                }
            }
            ScrollableModel.CursorPosition.Y = Math.Max(0, kept);
            ScrollableModel.ScrollPosition.Y = 0;
            if (kept >= 0)
            {
                ScrollableModel.ScrollToVisibleVertical();
            }
            ScrollableModel.Update();
            Refresh();
            NoteCurrent();
        }
    }

    /// <summary>The item under the cursor, or the default for an empty list. Setting it moves the cursor to that item.</summary>
    public T? CurrentItem
    {
        get => _current;
        set
        {
            var rows = ListModel.ListItems;
            for (var index = 0; index < rows.Count; index++)
            {
                if (EqualityComparer<T>.Default.Equals(rows[index].Item, value))
                {
                    ScrollableModel.CursorPosition.Y = index;
                    ScrollableModel.ScrollToVisibleVertical();
                    Refresh();
                    break;
                }
            }
            NoteCurrent();
            if (!EqualityComparer<T>.Default.Equals(value, _current))
            {
                // The value asked for is not a row (null, or an item not in the list): the row under the cursor is the current one, and
                // a two-way binding hears so, as a WPF list writes its actual selection back to the source.
                CurrentItemChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// What Enter does on a row; the item is its argument. Without one, Enter is left to the page's commands, so a screen's own Enter
    /// command (open the folder) still runs while the list has the focus.
    /// </summary>
    public ICommand? ItemCommand { get; set; }

    /// <summary>
    /// The foreground of a row, by its item: a status colour, say. It applies to the rows that are not selected, as
    /// <see cref="ListBox{T}.GetItemForegroundOverride"/> does; the cursor's row keeps the selection highlight.
    /// </summary>
    public Func<T, Color?>? ItemForeground { get; set; }

    protected override Color? GetItemForegroundOverride(int index) =>
        ItemForeground is { } foreground && index < ListModel.ListItems.Count ? foreground(ListModel.ListItems[index].Item) : null;

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            // Enter belongs to the list's ItemCommand while the list has the focus, and otherwise to the page: a list that
            // passed it on to the base list's select command took it even unfocused, and the screen's open command never ran.
            if (ItemCommand is null || !IsFocused)
            {
                return false;
            }
            await ItemCommand.RunAsync(_current);
            return true;
        }
        var handled = await base.HandleKeyEventAsync(keyEvent);
        NoteCurrent();
        return handled;
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        // Before the first layout the list is 0 rows high, and keeping the cursor in view then scrolls past the first row;
        // with the real height the first rows show again.
        ScrollableModel.ScrollToVisibleVertical();
        if (!_announced)
        {
            // The items and the row under the cursor were set while the page was being built, before a two-way binding listened:
            // after the first layout the source hears which row is current.
            _announced = true;
            NoteCurrent();
            CurrentItemChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        NoteCurrent();
        return handled;
    }

    /// <summary>Reads the item under the cursor, and raises <see cref="CurrentItemChanged"/> when it is another one.</summary>
    private void NoteCurrent()
    {
        var rows = ListModel.ListItems;
        var cursor = (int)ScrollableModel.CursorPosition.Y;
        var current = cursor >= 0 && cursor < rows.Count ? rows[cursor].Item : default;
        if (EqualityComparer<T>.Default.Equals(current, _current))
        {
            return;
        }
        _current = current;
        CurrentItemChanged?.Invoke(this, EventArgs.Empty);
    }
}

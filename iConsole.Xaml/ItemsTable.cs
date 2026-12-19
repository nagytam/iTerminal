using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Model;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A <see cref="Table{T}"/> whose rows come from a binding, as <see cref="ItemsListBox{T}"/> is for a list: <see cref="ItemsSource"/> is
/// the rows, <see cref="CurrentItem"/> the row under the cursor (two-way through <see cref="CurrentItemChanged"/>), and
/// <see cref="ItemCommand"/> runs on Enter or a second click on a row. New rows keep the cursor where it was, clamped to them, so a list
/// that refreshes under the user does not jump. The columns depend on the width, so the page's code sets them in its layout.
/// <code>&lt;x:ItemsTable x:TypeArguments="m:Row" ItemsSource="{Binding Rows}" CurrentItem="{Binding Current}" /&gt;</code>
/// </summary>
public class ItemsTable<T> : Table<T>
    where T : class
{
    private readonly ConcurrentObservableCollection<T> _rows;
    private IReadOnlyList<T> _source = [];
    private T? _current;

    public ItemsTable(IThemeService themeService)
        : this(new ConcurrentObservableCollection<T>(), themeService)
    {
    }

    private ItemsTable(ConcurrentObservableCollection<T> rows, IThemeService themeService)
        : base(rows, themeService)
    {
        _rows = rows;
        RowActivated += (_, _) =>
        {
            if (ItemCommand is { } command && command.CanExecute())
            {
                _ = command.RunAsync(CurrentItem);
            }
        };
    }

    /// <summary>Raised when the cursor moved to another row.</summary>
    public event EventHandler? CurrentItemChanged;

    /// <summary>Runs on Enter or a second click on a row, with the row.</summary>
    public ICommand? ItemCommand { get; set; }

    /// <summary>The rows.</summary>
    public IReadOnlyList<T> ItemsSource
    {
        get => _source;
        set
        {
            _source = value ?? [];
            _rows.ReplaceAll([.. _source]);
            var count = _source.Count;
            ScrollableModel.CursorPosition.Y = count == 0 ? 0 : Math.Clamp(ScrollableModel.CursorPosition.Y, 0, count - 1);
            ScrollableModel.ScrollPosition.Y = count == 0 ? 0 : Math.Clamp(ScrollableModel.ScrollPosition.Y, 0, count - 1);
            ScrollableModel.ScrollToVisible();
            StateHasChanged();
            NoteCurrent();
        }
    }

    /// <summary>The row under the cursor; setting it moves the cursor to that row.</summary>
    public T? CurrentItem
    {
        get => SelectedRow;
        set
        {
            var index = value is null ? -1 : IndexOf(value);
            if (index >= 0)
            {
                ScrollableModel.CursorPosition.Y = index;
                ScrollableModel.ScrollToVisible();
                StateHasChanged();
            }
            NoteCurrent();
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        var handled = await base.HandleKeyEventAsync(keyEvent);
        NoteCurrent();
        return handled;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        NoteCurrent();
        return handled;
    }

    private int IndexOf(T item)
    {
        for (var index = 0; index < _source.Count; index++)
        {
            if (Equals(_source[index], item))
            {
                return index;
            }
        }
        return -1;
    }

    /// <summary>Raises <see cref="CurrentItemChanged"/> when the row under the cursor is not the one last announced.</summary>
    private void NoteCurrent()
    {
        var now = SelectedRow;
        if (!Equals(now, _current))
        {
            _current = now;
            CurrentItemChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

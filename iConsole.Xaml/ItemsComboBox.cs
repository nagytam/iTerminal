using iConsole.Controls;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A drop-down whose data comes from bindings, as a WPF <c>ComboBox</c>'s does: <see cref="ItemsSource"/> is the choices and
/// <see cref="SelectedItem"/> the chosen one, two-way through <see cref="SelectedItemChanged"/>. A choice shows its item's
/// <see cref="object.ToString"/>. The keys and the drop-down are <see cref="ComboBox{T}"/>'s.
/// <code>&lt;x:ItemsComboBox x:TypeArguments="m:Currency" Label="From" ItemsSource="{Binding Currencies}" SelectedItem="{Binding From}" /&gt;</code>
/// </summary>
public class ItemsComboBox<T> : ComboBox<T>
{
    private IEnumerable<T>? _itemsSource;
    private T? _wanted;

    public ItemsComboBox(IThemeService themeService)
        : base(themeService)
    {
        ValueChanged += (_, _) =>
        {
            _wanted = base.SelectedItem;
            SelectedItemChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <summary>Raised when the user (or the model) chooses another item.</summary>
    public event EventHandler? SelectedItemChanged;

    /// <summary>The choices. The chosen item is kept when it is among the new ones.</summary>
    public IEnumerable<T>? ItemsSource
    {
        get => _itemsSource;
        set
        {
            _itemsSource = value;
            var wanted = _wanted;
            SetItems(value ?? []);
            Select(wanted);
        }
    }

    /// <summary>The chosen item, or the default when there are no choices. A value that is not among the choices yet is chosen when it comes.</summary>
    public new T? SelectedItem
    {
        get => base.SelectedItem;
        set
        {
            _wanted = value;
            Select(value);
        }
    }

    private void Select(T? value)
    {
        var index = -1;
        for (var i = 0; i < Items.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(Items[i], value))
            {
                index = i;
                break;
            }
        }
        if (index >= 0)
        {
            SelectedIndex = index;
        }
        _wanted = value;
    }
}

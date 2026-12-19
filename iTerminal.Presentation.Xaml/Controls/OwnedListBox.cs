using iConsole.Controls;
using iConsole.Data;
using iConsole.Model;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A list that markup can create: it owns the items it shows.</summary>
public sealed class OwnedListBox<T> : ListBox<T>
{
    public OwnedListBox(IThemeService themeService) : this(new ConcurrentObservableCollection<T>(), themeService)
    {
    }

    private OwnedListBox(ConcurrentObservableCollection<T> items, IThemeService themeService) : this(items, new ListBoxModel<T>(items), themeService)
    {
    }

    private OwnedListBox(ConcurrentObservableCollection<T> items, ListBoxModel<T> model, IThemeService themeService) : base(model, themeService)
    {
        Items = items;
        Model = model;
    }

    public ConcurrentObservableCollection<T> Items { get; }

    public ListBoxModel<T> Model { get; }
}

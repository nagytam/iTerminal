using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A table that markup can create: it owns the rows it shows.</summary>
public sealed class OwnedTable<T> : Table<T>
{
    public OwnedTable(IThemeService themeService) : this(new ConcurrentObservableCollection<T>(), themeService)
    {
    }

    private OwnedTable(ConcurrentObservableCollection<T> rows, IThemeService themeService) : base(rows, themeService) => Rows = rows;

    public ConcurrentObservableCollection<T> Rows { get; }
}

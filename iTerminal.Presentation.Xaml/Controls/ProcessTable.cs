using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>The process manager's table, which markup can create: it owns the rows it shows.</summary>
public sealed class ProcessTable : Table<ProcessSample>
{
    public ProcessTable(IThemeService themeService) : this(new ConcurrentObservableCollection<ProcessSample>(), themeService)
    {
    }

    private ProcessTable(ConcurrentObservableCollection<ProcessSample> items, IThemeService themeService) : base(items, themeService) => Items = items;

    public ConcurrentObservableCollection<ProcessSample> Items { get; }
}

using iConsole.Controls;
using iConsole.Data;
using iConsole.Model;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A list of lines that markup can create: it owns the lines it shows.</summary>
public sealed class LinesBox : ListBox<string>
{
    public LinesBox(IThemeService themeService) : this(new ConcurrentObservableCollection<string>(), themeService)
    {
    }

    private LinesBox(ConcurrentObservableCollection<string> lines, IThemeService themeService) : base(new ListBoxModel<string>(lines), themeService) => Lines = lines;

    public ConcurrentObservableCollection<string> Lines { get; }
}

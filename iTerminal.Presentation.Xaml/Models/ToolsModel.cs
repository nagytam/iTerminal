using iTerminal.Presentation.Xaml.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One row of the Tools dialog.</summary>
public sealed record ToolEntry(IXamlTool Tool)
{
    public override string ToString() => Tool.Title;
}

/// <summary>The Tools dialog: the registered tools by name, and the description of the one under the cursor.</summary>
public sealed class ToolsModel(IEnumerable<IXamlTool> tools) : ObservableModel
{
    private ToolEntry? _current;

    public IReadOnlyList<ToolEntry> Tools { get; } =
        [.. tools.OrderBy(tool => tool.Title, StringComparer.CurrentCultureIgnoreCase).Select(tool => new ToolEntry(tool))];

    public ToolEntry? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(Description));
            }
        }
    }

    public string Description => _current?.Tool.Description ?? "No tools are installed.";

    public string Footer => "Enter open   Esc close";
}

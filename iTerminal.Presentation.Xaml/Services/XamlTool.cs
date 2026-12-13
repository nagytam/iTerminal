using iConsole.Dialogs;

namespace iTerminal.Presentation.Xaml.Services;

/// <summary>A tool of the Tools dialog made from a title, a description and the dialog it opens.</summary>
public sealed class XamlTool(string title, string description, Func<IServiceProvider, Dialog> create) : IXamlTool
{
    public string Title { get; } = title;

    public string Description { get; } = description;

    public Dialog Create(IServiceProvider services) => create(services);
}

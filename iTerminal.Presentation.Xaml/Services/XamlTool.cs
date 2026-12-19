using iConsole.Dialogs;

namespace iTerminal.Presentation.Xaml.Services;

/// <summary>A tool of the Tools dialog made from a title, a description and the dialog it opens.</summary>
public sealed class XamlTool(string id, string title, string description, Func<IServiceProvider, Dialog> create, iConsole.Data.Key? key = null) : IXamlTool
{
    public string Id { get; } = id;

    public string Title { get; } = title;

    public iConsole.Data.Key? Key { get; } = key;

    public string Description { get; } = description;

    public Dialog Create(IServiceProvider services) => create(services);
}

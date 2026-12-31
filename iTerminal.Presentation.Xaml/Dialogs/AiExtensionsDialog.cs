using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>M in the AI manager: the MCP servers, skill folders, agents and tools. Its layout is in <c>AiExtensionsDialog.xaml</c>.</summary>
public sealed partial class AiExtensionsDialog : XamlDialog
{
    private readonly IServiceProvider _services;

    public AiExtensionsDialog(IThemeService themeService, IServiceProvider services, AiExtensionsModel model)
        : base(UiText.Get("AiExt.Title", "Tools & agents"), themeService)
    {
        ViewModel = model;
        _services = services;
        InitializeComponent(services, ViewModel);
        List.EmptyText = UiText.Get("AiExt.Empty", "Nothing yet. N server, F skill folder, A agent.");
        HintLine.Text = UiText.Get("AiExt.Keys", "N server  F skills  G agent folder  A agent  L tools");
        EditHintLine.Text = UiText.Get("AiExt.EditKeys", "E edit  Space on/off  T test  Del delete");
    }

    public AiExtensionsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => List;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("N", UiText.Get("AiExt.HintServer", "Add an MCP server"));
        yield return ("F", UiText.Get("AiExt.HintFolder", "Add a skill folder"));
        yield return ("G", UiText.Get("AiExt.HintAgentFolder", "Add an agent folder"));
        yield return ("A", UiText.Get("AiExt.HintAgent", "Add an agent"));
        yield return ("L", UiText.Get("AiExt.HintTools", "List the tools and turn them on or off"));
        yield return ("Enter / E", UiText.Get("AiExt.HintEdit", "Change the highlighted row"));
        yield return ("Space", UiText.Get("AiExt.HintToggle", "Turn it on or off"));
        yield return ("T", UiText.Get("AiExt.HintTest", "Test the server's connection"));
        yield return ("Del", UiText.Get("AiExt.HintDelete", "Delete (asks first)"));
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }

            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N:
                    await EditServerAsync(null);
                    return true;
                case ConsoleKey.F:
                    await EditFolderAsync(null);
                    return true;
                case ConsoleKey.G:
                    await EditAgentFolderAsync(null);
                    return true;
                case ConsoleKey.A:
                    await EditAgentAsync(null);
                    return true;
                case ConsoleKey.L:
                    await ShowToolsAsync();
                    return true;
                case ConsoleKey.E or ConsoleKey.Enter:
                    if (ViewModel.Current is { Server: { } server })
                    {
                        await EditServerAsync(server);
                    }
                    else if (ViewModel.Current is { Folder: { } folder })
                    {
                        await EditFolderAsync(folder);
                    }
                    else if (ViewModel.Current is { AgentFolder: { } agents })
                    {
                        await EditAgentFolderAsync(agents);
                    }
                    else if (ViewModel.Current is { Agent: { } agent })
                    {
                        await EditAgentAsync(agent);
                    }

                    return true;
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.T:
                    ViewModel.Test();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    private Task EditServerAsync(iTerminal.Application.AI.AiMcpServer? previous) =>
        ShowDialogAsync(new AiMcpServerDialog(ThemeService, _services, new AiMcpServerModel(previous, ViewModel.SaveServer)));

    private Task EditFolderAsync(iTerminal.Application.AI.AiSkillFolder? previous) =>
        ShowDialogAsync(new PromptDialog(ThemeService, _services, UiText.Get("Prompt.Title", "Prompt"),
            new PromptModel(UiText.Get("AiExt.FolderQuestion", "Folder that holds the skill folders"), previous?.Path ?? string.Empty),
            path => ViewModel.SaveFolder(path, previous)));

    private Task EditAgentFolderAsync(iTerminal.Application.AI.AiAgentFolder? previous) =>
        ShowDialogAsync(new PromptDialog(ThemeService, _services, UiText.Get("Prompt.Title", "Prompt"),
            new PromptModel(UiText.Get("AiExt.AgentFolderQuestion", "Folder that holds the agent files"), previous?.Path ?? string.Empty),
            path => ViewModel.SaveAgentFolder(path, previous)));

    private Task EditAgentAsync(iTerminal.Application.AI.AiAgentDefinition? previous) =>
        ShowDialogAsync(new AiAgentDialog(ThemeService, _services, new AiAgentModel(previous, ViewModel.SaveAgent)));

    private Task ShowToolsAsync() =>
        ShowDialogAsync(new AiToolsDialog(ThemeService, _services, new AiToolsModel(
            _services.GetRequiredService<iTerminal.Application.AI.IAiExtensionsStore>(),
            _services.GetRequiredService<iTerminal.Application.AI.IAiExtensions>(),
            _services.GetRequiredService<iTerminal.Application.AI.IAiChatService>().BuiltInTools,
            LocalWindow())));

    /// <summary>Ollama's context, which it keeps small on most machines and cuts a longer request to; null for other providers.</summary>
    private int? LocalWindow() =>
        _services.GetService<iTerminal.Application.AI.IAiModelSelection>()?.Active.Provider != iTerminal.Application.AI.AiProvider.Ollama
            ? null
            : int.TryParse(Environment.GetEnvironmentVariable("OLLAMA_CONTEXT_LENGTH"), out int set) ? set : 4096;
}

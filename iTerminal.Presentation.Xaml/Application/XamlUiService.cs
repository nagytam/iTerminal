using iTerminal.Presentation.Services;
using iConsole.Commands;
using iConsole.Desktops;
using iTerminal.Application.Services.CommandPalette;
using iTerminal.Domain.Model.Workspaces;
using iTerminal.Presentation.AI;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Screens;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// The assistant's actions on the XAML screen: the bar and the panel focus, the dialogs and commands it names, the shells of the bottom
/// bar and quitting. The assistant calls from its own worker, so every change to the screen is posted to the screen's idle pass, the
/// thread the control tree is changed on. The calls that answer wait for the pass only for a few seconds.
/// </summary>
public sealed class XamlUiService(IServiceProvider services) : IUiService
{
    private static readonly TimeSpan ReplyLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RunLimit = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The dialogs the screen opens by one of its commands, by the name the assistant is told, and with the aliases it also accepts.
    /// Each names the screen's command that shows the dialog, so a dialog opens exactly as the menu or the palette opens it.
    /// </summary>
    private static readonly (string Name, string[] Aliases, Func<MainScreen, ICommand> Command)[] BuiltInDialogs =
    [
        ("settings", [], screen => screen.Settings),
        ("help", [], screen => screen.Help),
        ("about", [], screen => screen.About),
        ("disk_manager", ["disk"], screen => screen.DiskManager),
        ("process_manager", ["processes"], screen => screen.Processes),
        ("network_manager", ["network"], screen => screen.Network),
        ("system_info", ["system"], screen => screen.SystemInfo),
        ("task_manager", ["tasks"], screen => screen.Tasks),
        ("theme_manager", ["theme"], screen => screen.Theme),
        ("screen_manager", ["screens"], screen => screen.Screens),
        ("ai_model", ["ai_info", "ai", "ai_manager", "ai_models"], screen => screen.AiModels),
        ("git", ["git_client", "source_control"], screen => screen.GitClient),
        ("torrent", ["torrents", "bittorrent"], screen => screen.Torrents),
        ("benchmark", ["performance", "performance_benchmark", "speed_test"], screen => screen.Benchmark),
        ("contacts", ["contact", "contact_manager", "address_book"], screen => screen.Contacts),
        ("environment", ["env", "environment_variables", "variables"], screen => screen.Environment),
        ("tictactoe", ["games", "game", "tic-tac-toe"], screen => screen.TicTacToeCommand),
        ("chess", [], screen => screen.ChessCommand),
        ("go", [], screen => screen.GoCommand),
        ("nine_mens_morris", ["morris"], screen => screen.MorrisCommand),
        ("snake", [], screen => screen.SnakeCommand),
        ("tetris", [], screen => screen.TetrisCommand),
        ("jass", ["swiss_jass", "schieber"], screen => screen.JassCommand),
        ("risk", [], screen => screen.RiskCommand),
    ];

    public IReadOnlyList<string> OpenableDialogNames =>
        [.. BuiltInDialogs.Select(entry => entry.Name), .. services.GetServices<IXamlTool>().Select(tool => SnakeCase(tool.Id))];

    public void ShowFilePanels() => OnScreen(screen => screen.RestoreBar(WorkspaceBar.Ai));

    public void ShowFullTerminal() => OnScreen(screen => screen.RestoreBar(WorkspaceBar.FullTerminal));

    public void ShowTerminalBar() => OnScreen(screen => screen.RestoreBar(WorkspaceBar.Terminal));

    public void ShowAiBar() => OnScreen(screen => screen.RestoreBar(WorkspaceBar.Ai));

    public void FocusLeftPanel() => OnScreen(screen => screen.FocusPanel(PanelNames.Left));

    public void FocusRightPanel() => OnScreen(screen => screen.FocusPanel(PanelNames.Right));

    public Task<bool> OpenDialogAsync(string name)
    {
        var wanted = (name ?? string.Empty).Trim();
        if (wanted.Length == 0 || MainScreenLocator.Find(services) is not { } screen)
        {
            return Task.FromResult(false);
        }
        return screen.RunOnIdleAsync(() => OpenDialogOnIdleAsync(screen, wanted), false, ReplyLimit);
    }

    public string OpenShell(string name)
    {
        if (MainScreenLocator.Find(services) is not { } screen)
        {
            return "Cannot start a shell: the window is not up.";
        }
        return screen.RunOnIdleAsync(() => Task.FromResult(screen.StartShellForAssistant(name)), "The shell did not start in time.", ReplyLimit)
            .GetAwaiter().GetResult();
    }

    public IReadOnlyList<PaletteEntry> CommandsOffered(string panel)
    {
        if (MainScreenLocator.Find(services) is not { } screen)
        {
            return [];
        }
        return screen.RunOnIdleAsync<IReadOnlyList<PaletteEntry>>(() => Task.FromResult(OfferedOnIdle(screen, panel)), [], ReplyLimit)
            .GetAwaiter().GetResult();
    }

    public Task<bool> RunCommandAsync(string panel, PaletteEntry entry)
    {
        if (MainScreenLocator.Find(services) is not { } screen)
        {
            return Task.FromResult(false);
        }
        // The key bar's own path: the command runs through RunAsync, which checks CanExecute first.
        return screen.RunOnIdleAsync(async () =>
        {
            screen.FocusPanel(panel);
            return await entry.Command.RunAsync(null);
        }, false, RunLimit);
    }

    // Cancelling the desktop token is the same shutdown as F10: the desktop stops its loop and jobs, and then the host exits.
    public void Quit() => services.GetRequiredService<IDesktop>().CancellationTokenSource.Cancel();

    private async Task<bool> OpenDialogOnIdleAsync(MainScreen screen, string wanted)
    {
        ICommand? command = DialogCommand(screen, wanted);
        return command is not null && await command.RunAsync(null);
    }

    private ICommand? DialogCommand(MainScreen screen, string wanted)
    {
        foreach (var (name, aliases, command) in BuiltInDialogs)
        {
            if (string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase) || aliases.Contains(wanted, StringComparer.OrdinalIgnoreCase))
            {
                return command(screen);
            }
        }
        var tool = services.GetServices<IXamlTool>().FirstOrDefault(candidate => string.Equals(SnakeCase(candidate.Id), wanted, StringComparison.OrdinalIgnoreCase));
        return tool is null ? null : screen.ToolCommand(tool.Id);
    }

    private static IReadOnlyList<PaletteEntry> OfferedOnIdle(MainScreen screen, string panel)
    {
        // Gathered with the panel focused first: a panel's commands answer CanExecute only while their panel has the focus.
        screen.FocusPanel(panel);
        return CommandCatalog.Collect(screen, command => command is CommandPaletteCommand);
    }

    private void OnScreen(Action<MainScreen> change)
    {
        if (MainScreenLocator.Find(services) is { } screen)
        {
            screen.PostToIdle(() => change(screen));
        }
    }

    /// <summary>A tool's id as the assistant names it: <c>UnitConverter</c> is <c>unit_converter</c>.</summary>
    private static string SnakeCase(string id)
    {
        var builder = new System.Text.StringBuilder();
        for (var index = 0; index < id.Length; index++)
        {
            var character = id[index];
            if (char.IsUpper(character) && index > 0 && char.IsLower(id[index - 1]))
            {
                builder.Append('_');
            }
            builder.Append(char.ToLowerInvariant(character));
        }
        return builder.ToString();
    }
}

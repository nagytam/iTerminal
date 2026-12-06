using iConsole.Controls;
using iConsole.Desktops;
using iConsole.Dialogs;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Extensions;
using iTerminal.Application.Services.CommandPalette;
using iTerminal.Application.Services.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.AI;

public class UiService : IUiService
{
    /// <summary>
    /// The names <see cref="OpenDialogAsync"/> resolves below, one per dialog: the name the assistant is told about. The aliases
    /// stay in the switch only, so a new dialog adds its name here and its case there.
    /// </summary>
    private static readonly string[] BuiltInDialogNames =
    [
        "settings", "help", "about", "disk_manager", "process_manager", "network_manager", "system_info", "task_manager",
        "theme_manager", "screen_manager", "ai_model", "git", "torrent", "benchmark", "contacts", "environment",
        "tictactoe", "chess", "go", "nine_mens_morris", "snake", "tetris", "jass", "risk",
    ];

    private readonly IServiceProvider _serviceProvider;

    // Resolved lazily to avoid circular dependency: Content → IBottomBarContribution (the AI bar) → IAiChatService → IUiService → Content
    private Content ContentWindow => _serviceProvider.GetRequiredService<Content>();
    private IContent ContentLayout => ContentWindow;

    public UiService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void ShowFilePanels() => ContentLayout.ShowFilePanels();
    public void ShowFullTerminal() => ContentLayout.ShowFullTerminal();
    public void ShowTerminalBar() => ContentLayout.ShowTerminalBar();
    public void ShowAiBar() => ContentLayout.ShowAiBar();
    public void FocusLeftPanel() => ContentLayout.FocusLeftPanel();
    public void FocusRightPanel() => ContentLayout.FocusRightPanel();

    public IReadOnlyList<string> OpenableDialogNames =>
        [.. BuiltInDialogNames, .. _serviceProvider.GetServices<IOpenableDialogContribution>().SelectMany(contribution => contribution.Names)];

    public async Task<bool> OpenDialogAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;

        Dialog? dialog = name.ToLowerInvariant() switch
        {
            "settings" => _serviceProvider.GetRequiredService<SettingsDialog>(),
            "help" => _serviceProvider.GetRequiredService<HelpDialog>(),
            "about" => _serviceProvider.GetRequiredService<AboutDialog>(),
            "disk_manager" or "disk" => _serviceProvider.GetRequiredService<DiskManagerDialog>(),
            "process_manager" or "processes" => _serviceProvider.GetRequiredService<ProcessManagerDialog>(),
            "network_manager" or "network" => _serviceProvider.GetRequiredService<NetworkManagerDialog>(),
            "system_info" or "system" => _serviceProvider.GetRequiredService<SystemInfoDialog>(),
            "task_manager" or "tasks" => _serviceProvider.GetRequiredService<TaskManagerDialog>(),
            "theme_manager" or "theme" => _serviceProvider.GetRequiredService<ThemeManagerDialog>(),
            "screen_manager" or "screens" => _serviceProvider.GetRequiredService<ScreenManagerDialog>(),
            "ai_model" or "ai_info" or "ai" => _serviceProvider.GetRequiredService<AiModelDialog>(),
            "ai_manager" or "ai_models" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.AiManagerDialog>(),
            "git" or "git_client" or "source_control" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Git.GitClientDialog>(),
            "torrent" or "torrents" or "bittorrent" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Torrents.TorrentManagerDialog>(),
            "benchmark" or "performance" or "performance_benchmark" or "speed_test" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Benchmark.PerformanceBenchmarkDialog>(),
            "contacts" or "contact" or "contact_manager" or "address_book" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Contacts.ContactManagerDialog>(),
            "environment" or "env" or "environment_variables" or "variables" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.EnvVars.EnvironmentVariablesDialog>(),
            "games" or "game" or "tictactoe" or "tic-tac-toe" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.TicTacToeDialog>(),
            "chess" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.ChessDialog>(),
            "go" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.GoDialog>(),
            "morris" or "nine_mens_morris" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.NineMensMorrisDialog>(),
            "snake" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.SnakeDialog>(),
            "tetris" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.TetrisDialog>(),
            "jass" or "swiss_jass" or "schieber" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.JassDialog>(),
            "risk" => _serviceProvider.GetRequiredService<iTerminal.Presentation.Dialogs.Games.RiskDialog>(),
            _ => null
        };

        dialog ??= ResolveContributedDialog(name);

        if (dialog is null) return false;

        await ContentWindow.ShowDialogAsync(dialog);
        return true;
    }

    public string OpenShell(string name)
    {
        string wanted = (name ?? string.Empty).Trim();
        Content content = ContentWindow;
        if (!content.HasShellPane)
        {
            return "Cannot start a shell: the bottom bar has no shell pane.";
        }

        if (wanted.Length == 0 || string.Equals(wanted, "default", StringComparison.OrdinalIgnoreCase))
        {
            content.NewShellSession(null);
            return "Started this place's own shell in the bottom bar.";
        }

        IReadOnlyList<ShellChoice> choices = content.ShellChoicesHere();
        if (choices.Count == 0)
        {
            return $"Cannot start {wanted} here: no local shell is offered for this place, which runs its own shell. Use default.";
        }

        ShellChoice? choice = ShellChoiceMatcher.Find(choices, wanted);
        if (choice is null)
        {
            return $"No installed shell is called '{wanted}'. Installed here: {string.Join(", ", choices.Select(candidate => candidate.Name))}.";
        }

        content.NewShellSession(choice);
        return $"Started {choice.Name} in the bottom bar.";
    }

    // Dialogs that features outside iTerminal.Presentation contribute (the online information widgets) are looked up by name here.
    private Dialog? ResolveContributedDialog(string name)
    {
        string key = name.ToLowerInvariant();
        var contribution = _serviceProvider.GetServices<IOpenableDialogContribution>().FirstOrDefault(candidate => candidate.Names.Contains(key));
        if (contribution is not null) return contribution.Resolve(_serviceProvider);

        return null;
    }

    public IReadOnlyList<PaletteEntry> CommandsOffered(string panel)
    {
        FocusPanel(panel);
        var root = ((IControl)ContentWindow).GetRootControl();
        return root is null ? [] : CommandCatalog.Collect(root, exclude: command => command is CommandPaletteDialogCommand);
    }

    public async Task<bool> RunCommandAsync(string panel, PaletteEntry entry)
    {
        FocusPanel(panel);
        return await entry.Command.RunAsync(null);
    }

    private void FocusPanel(string panel)
    {
        if (panel == Content.Left) FocusLeftPanel();
        else if (panel == Content.Right) FocusRightPanel();
    }

    // Cancelling the desktop token is the same shutdown path as F10 / QuitCommand: it stops the
    // desktop loop and its jobs, and the desktop then asks the host to exit the process.
    public void Quit() =>
        _serviceProvider.GetRequiredService<IDesktop>().CancellationTokenSource.Cancel();
}

using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Shell;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Services;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Where a new session of the embedded terminal starts: the active XAML panel, which the content models do not know about.</summary>
internal sealed class PanelShellCommand(MainScreen screen, IContentModelService contentModels, IInteractiveShellService shell)
    : InteractiveShellCommand(contentModels, shell)
{
    public override string Description => "Run a shell command in the panel's folder.";
    public override ShellLaunch ChooseLaunch() => screen.ChooseShellLaunch();
}

/// <summary>Ctrl+Shift+P: a shell in a pane under the panels; again with the pane focused hides it, its sessions still running.</summary>
public sealed class EmbeddedShellCommand(MainScreen screen) : iConsole.Commands.Command
{
    public override string Title => "Shell";
    public override string Description => "Open the embedded shell on the bottom bar.";

    public override Key? Key { get; init; } = new(ConsoleKey.P, true, false, true);

    public override Task ExecuteAsync(object? args)
    {
        screen.ToggleEmbeddedShell();
        return Task.CompletedTask;
    }
}

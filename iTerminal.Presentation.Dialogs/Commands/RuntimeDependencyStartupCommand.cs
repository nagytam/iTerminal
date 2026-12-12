using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// The runtime dependencies dialog as the start-up check opens it: only when a dependency is due to be offered, so the
/// dialog stays closed when there is nothing to do.
/// </summary>
[CommandKind(DialogCommandKind.RuntimeDependencyStartup)]
public class RuntimeDependencyStartupCommand(RuntimeDependencyDialog runtimeDependencyDialog) : ShowDialogCommand<RuntimeDependencyDialog>(runtimeDependencyDialog)
{
    public override string Title => "Runtime Dependencies";

    // Started by the screen after the splash, never from a menu or a hot key.
    public override Key? Key { get; init; } = null;

    public override bool CanExecute() => Dialog.ShouldOpenAtStartup;
}

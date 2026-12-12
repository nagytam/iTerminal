using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Services.DialogCommands;

namespace iTerminal.Presentation.Commands;

/// <summary>The update dialog, shown when a release is ready. Its installer callback is given when the command is built.</summary>
[CommandKind(DialogCommandKind.UpdateDialog)]
public class UpdateDialogCommand(UpdateDialog dialog, Action? onInstallerStarted = null) : ShowDialogCommand<UpdateDialog>(dialog)
{
    public override string Title => "Update";

    // Started by the update check, never from a menu or a hot key.
    public override Key? Key { get; init; } = null;

    protected override void OnBeforeShow(UpdateDialog dialog) => dialog.OnInstallerStarted = onInstallerStarted;
}

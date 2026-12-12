using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Localization;
using iTerminal.Presentation.Dialogs.SoftwareUpdates;

namespace iTerminal.Presentation.Commands;

/// <summary>Help > Software updates: opens <see cref="SoftwareUpdatesDialog"/> with the operating system's pending updates.</summary>
[CommandKind(DialogCommandKind.SoftwareUpdates)]
public class SoftwareUpdatesCommand(SoftwareUpdatesDialog softwareUpdatesDialog) : ShowDialogCommand<SoftwareUpdatesDialog>(softwareUpdatesDialog)
{
    public override string Title => "Software updates";
    public override string Description => UiText.Get("SoftwareUpdates.CommandDescription", "Show the pending Windows or Linux updates and install them.");
}

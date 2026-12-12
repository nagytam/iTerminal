using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs.UsersAndGroups;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.UserGroupManagerDialog)]
public sealed class UserGroupManagerDialogCommand(UserGroupManagerDialog userGroupManagerDialog)
    : ShowDialogCommand<UserGroupManagerDialog>(userGroupManagerDialog)
{
    public static bool IsSupported => OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

    public override string Title => iConsole.Localization.UiText.Title("User and group manager");
    public override string Description => iConsole.Localization.UiText.Describe("Manage local users, groups, passwords and group membership.");

    public override bool CanExecute() => IsSupported && base.CanExecute();
}

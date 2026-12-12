using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.RenameDialog)]
public class RenameDialogCommand(
    RenameDialog renameDialog,
    IContentModelService contentModelService,
    INotificationService? notificationService = null)
    : ShowDialogCommand<RenameDialog>(renameDialog)
{
    public override string Title => "Rename";
    public override string Description => "Rename the selected file or folder.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F6, false, false, false);

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool isHandled = await base.HandleKeyEventAsync(keyEvent);
        if (!isHandled && ActiveKey?.IsIdentical(keyEvent) == true)
        {
            FileKeyRefusal.Notify(notificationService);
        }
        return isHandled;
    }

    public override bool CanExecute()
    {
        return FocusedEntry.ActionableUrl(SourceModel, fromListing: true) is not null;
    }

    /// <summary>The panel F6 acts on: none while the AI chat or a terminal has the focus, the one the menu was opened over otherwise.</summary>
    private IContentModel? SourceModel =>
        contentModelService.FileOperationModel(Control);

    protected override void OnBeforeShow(RenameDialog dialog)
    {
        var model = SourceModel!;
        var url = model.GetFocusedEntry()!.Url;
        dialog.BaseUrl = model.Url;
        dialog.SourceUrl = url;

        // Just the name: that is what is being changed, and it is where the cursor should be.
        dialog.NewName = FocusedEntry.NameOf(url);
    }
}

using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.MoveDialog)]
public class MoveDialogCommand(
    MoveDialog moveDialog,
    IContentModelService contentModelService,
    INotificationService? notificationService = null)
    : ShowDialogCommand<MoveDialog>(moveDialog)
{
    public override string Title => "Move";
    public override string Description => "Move the marked files and folders, or the one under the cursor, to another location.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F6, true, false, false);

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
        return FocusedEntry.ActionableUrls(SourceModel).Count > 0;
    }

    /// <summary>The panel Shift+F6 acts on — the one the menu was opened over, when it runs from the menu.</summary>
    private IContentModel? SourceModel =>
        contentModelService.FileOperationModel(Control);

    protected override void OnBeforeShow(MoveDialog dialog)
    {
        // Handed over now, while the panel still has focus: the dialog takes it as it opens.
        dialog.SourceModel = SourceModel;
    }
}

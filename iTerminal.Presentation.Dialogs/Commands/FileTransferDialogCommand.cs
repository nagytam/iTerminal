using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Presentation.Dialogs.FileTransfer;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// Tools > File transfer: opens <see cref="FileTransferDialog"/> over the entries the focused panel would act on, and
/// starts the share. The selection is taken now, while the panel still has focus.
/// </summary>
[CommandKind(DialogCommandKind.FileTransferDialog)]
public class FileTransferDialogCommand(FileTransferDialog fileTransferDialog, IContentModelService contentModelService)
    : ShowDialogCommand<FileTransferDialog>(fileTransferDialog)
{
    public override string Title => "File transfer";
    public override string Description => "Share the selected files on this network: a QR code and a link open them in a phone's browser while this dialog is open.";

    private IContentModel? SourceModel =>
        contentModelService.FileOperationModel(Control);

    public override bool CanExecute() => true;

    protected override void OnBeforeShow(FileTransferDialog dialog)
    {
        dialog.Begin(FocusedEntry.ActionableUrls(SourceModel));
    }
}

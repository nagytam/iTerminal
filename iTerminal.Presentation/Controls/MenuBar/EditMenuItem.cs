using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Controls;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Commands.Marks;

namespace iTerminal.Presentation.Controls.MenuBar;

public class EditMenuItem : MenuItem
{
    public EditMenuItem(IDialogCommandScope dialogs, IContentModelService contentModelService, IThemeService themeService, iTerminal.Presentation.Services.Clipboard.FileClipboardOperations? clipboardOperations = null, iTerminal.Application.Services.RenameUndoService? renameUndoService = null, INotificationService? notificationService = null)
        : base("Edit", null, [], themeService)
    {
        HotKeyChar = 'E';

        if (clipboardOperations is not null)
        {
            // The system clipboard: what another program (Explorer, a mail client, an upload dialog)
            // can paste, and what it copied can be pasted here.
            AddMenuItem(new MenuItem("Copy to Clipboard\tCtrl+C",    new Commands.Clipboard.ClipboardCopyCommand(clipboardOperations, contentModelService), [], themeService));
            AddMenuItem(new MenuItem("Cut to Clipboard\tCtrl+X",     new Commands.Clipboard.ClipboardCutCommand(clipboardOperations, contentModelService), [], themeService));
            AddMenuItem(new MenuItem("Paste from Clipboard\tCtrl+V", new Commands.Clipboard.ClipboardPasteCommand(clipboardOperations, contentModelService), [], themeService));
            AddMenuItem(new MenuItem("-", null, [], themeService));
        }

        AddMenuItem(new MenuItem("Copy Path\tCtrl+Shift+Insert", new iTerminal.Presentation.Commands.CopyPathCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Copy Name\tCtrl+Shift+N", new iTerminal.Presentation.Commands.CopyNameCommand(contentModelService), [], themeService));
        // The panel has its own copy bound to the Menu key; this one is how to find it, and how to reach the menu on a
        // terminal that never sends that key. It acts on the focused panel, or the last one.
        AddMenuItem(new MenuItem("Context Menu\tMenu", new PanelContextMenuCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Copy Files\tF5",  dialogs.Command(DialogCommandKind.CopyDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Move\tShift+F6",  dialogs.Command(DialogCommandKind.MoveDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Rename\tF6",      dialogs.Command(DialogCommandKind.RenameDialog, contentModelService), [], themeService));
        // No chord: see MultiRenameDialogCommand. The menu is the way in.
        AddMenuItem(new MenuItem("Multi-rename",    dialogs.Command(DialogCommandKind.MultiRenameDialog, contentModelService), [], themeService));
        if (renameUndoService is not null)
        {
            // The panel has its own copy bound to Ctrl+Z; this one is how to find it, and how to run it with the mouse.
            AddMenuItem(new MenuItem("Undo rename or move\tCtrl+Z", new UndoRenameCommand(renameUndoService, notificationService, contentModelService), [], themeService));
        }
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Delete\tF8",     dialogs.Command(DialogCommandKind.DeleteDialog, contentModelService), [], themeService));

        // Marking: what F5, Shift+F6 and F8 act on when more than one row should go. Here as much
        // for the keyboards without a numeric keypad as for finding the keys at all.
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Mark\tInsert",           new ToggleMarkCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Mark by Pattern\tNum+",   dialogs.Command(DialogCommandKind.MarkByPatternDialog, contentModelService, true), [], themeService));
        AddMenuItem(new MenuItem("Unmark by Pattern\tNum-", dialogs.Command(DialogCommandKind.MarkByPatternDialog, contentModelService, false), [], themeService));
        AddMenuItem(new MenuItem("Invert Marks\tNum*",     new InvertMarksCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Mark All",               new MarkAllCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Unmark All",             new ClearMarksCommand(contentModelService), [], themeService));
        // Comparing ends in marks — what each side should copy across — so it lives with them.
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Compare Folders\tShift+F2", dialogs.Command(DialogCommandKind.CompareFoldersDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Synchronise Folders", dialogs.Command(DialogCommandKind.SynchronizeFoldersDialog), [], themeService));
        AddMenuItem(new MenuItem("Strip Metadata", dialogs.Command(DialogCommandKind.StripMetadataDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Colour Labels and Tags", dialogs.Command(DialogCommandKind.FileLabelsDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Filter by Label", dialogs.Command(DialogCommandKind.LabelFilterDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Compare Files\tCtrl+F10", dialogs.Command(DialogCommandKind.DiffFilesDialog, contentModelService), [], themeService));
    }
}

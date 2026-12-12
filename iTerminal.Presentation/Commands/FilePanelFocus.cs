using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Interfaces;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Application.Extensions;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// Binds the file-panel commands (copy, move, delete, rename, marks, sort, properties and the rest) to the focus of a
/// file panel. With the AI chat, a shell or the terminal panel focused, those commands are disabled: the hot key bar
/// greys them out and their keys do nothing, so the bar only offers what the focused area can do.
///
/// <para>A menu or a dialog opened over a panel takes the focus away from the panel, and its entries still act on that
/// panel (the one the menu was opened over), so there the command falls back to the last focused panel.</para>
/// </summary>
public static class FilePanelFocus
{
    /// <summary>
    /// True when the focus is on the bottom bar or a terminal (the AI chat, the shell, the terminal panel), so no file
    /// panel is the context of a command run now.
    /// </summary>
    public static bool IsOnNonPanelFocus(IControl? from)
    {
        if (from is null)
        {
            return false;
        }

        var control = from.GetRootControl().GetFocusedControl();
        for (; control is not null; control = control.Parent)
        {
            if (control is IBottomBar or TerminalPanel or EmbeddedTerminalPane)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The dialog that holds the focus, the innermost one when dialogs are nested; null when none does. The hot key
    /// bar uses it to name the dialog and offer its keys while it is open.
    /// </summary>
    public static iConsole.Dialogs.Dialog? FocusedDialog(IControl? from)
    {
        if (from is null)
        {
            return null;
        }

        var control = from.GetRootControl().GetFocusedControl();
        for (; control is not null; control = control.Parent)
        {
            if (control is iConsole.Dialogs.Dialog dialog)
            {
                return dialog;
            }
        }
        return null;
    }

    /// <summary>
    /// The kind of area that has the focus when it is not a file panel: the AI chat, the embedded shell or the terminal
    /// panel. Null when a file panel, a menu or a dialog has the focus.
    /// </summary>
    public static string? NonPanelFocusKind(IControl? from)
    {
        if (from is null)
        {
            return null;
        }

        var control = from.GetRootControl().GetFocusedControl();
        for (; control is not null; control = control.Parent)
        {
            switch (control)
            {
                case AiPromptBar:
                    return "AiChat";
                case EmbeddedTerminalPane:
                    return "Shell";
                case TerminalPanel:
                    return "Terminal";
                case IBottomBar:
                    return "AiChat";
            }
        }
        return null;
    }

    /// <summary>
    /// The commands that act on the focused file panel. The hot key bar hides their buttons while the AI chat or a
    /// terminal has the focus, and the commands would otherwise act on a panel the user is not in.
    /// </summary>
    public static bool IsFilePanelCommand(object? command) => command is
        EditTextFileDialogCommand or Drives.TogglePreviewCommand or Drives.GitDriveCommand or Drives.DockerDriveCommand or Drives.RecycleDriveCommand
        || CommandKindAttribute.KindOf(command) is { } kind && FilePanelKinds.Contains(kind);

    private static readonly HashSet<DialogCommandKind> FilePanelKinds =
    [
        DialogCommandKind.ViewFileDialog, DialogCommandKind.CopyDialog,
        DialogCommandKind.RenameDialog, DialogCommandKind.DeleteDialog, DialogCommandKind.FindFilesDialog,
        DialogCommandKind.CreateFileDialog, DialogCommandKind.CreateFolderDialog, DialogCommandKind.CompareFoldersDialog,
        DialogCommandKind.ExtractDialog, DialogCommandKind.CompressDialog, DialogCommandKind.GitSync,
    ];

    /// <summary>
    /// The panel a file command acts on, as seen from <paramref name="from"/> (the command's control): null while the
    /// focus is on a non-panel area, otherwise the focused file panel, or the last one when a menu or dialog has the focus.
    /// </summary>
    public static IContentModel? FileOperationModel(this IContentModelService contentModelService, IControl? from)
    {
        if (IsOnNonPanelFocus(from))
        {
            return null;
        }
        return contentModelService.GetFocusedModel() ?? contentModelService.GetLastContentModel();
    }
}

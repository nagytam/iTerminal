using iConsole.Controls;
using iConsole.Interfaces;
using iTerminal.Core.Controls.Terminals;
using iTerminal.Core.Extensions;

namespace iTerminal.Core.Commands;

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

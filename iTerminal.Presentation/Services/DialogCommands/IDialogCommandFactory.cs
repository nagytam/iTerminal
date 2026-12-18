using iConsole.Commands;

namespace iTerminal.Presentation.Services.DialogCommands;

/// <summary>
/// Builds the commands of the application's dialogs. The menus, the hot keys and the content browser ask for a command by
/// its <see cref="DialogCommandKind"/> and never name a dialog class: the XAML dialogs live in a project above this one.
/// </summary>
public interface IDialogCommandFactory
{
    /// <summary>
    /// A scope for one menu, bar or panel. Dialogs resolved within it are shared by every command it builds, as the dialog
    /// instances were when the hub received them as constructor arguments.
    /// </summary>
    IDialogCommandScope CreateScope();
}

public interface IDialogCommandScope
{
    /// <summary>
    /// The command of the given kind. <paramref name="args"/> are the constructor arguments the command takes besides its
    /// dialog, matched by type; the rest come from the container.
    /// </summary>
    ICommand Command(DialogCommandKind kind, params object[] args);

    /// <summary>False when the dialog is not offered on this system (a manager for an operating system that lacks it).</summary>
    bool Supports(DialogCommandKind kind);
}

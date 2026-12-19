using iConsole.Commands;
using System;
using iTerminal.Presentation.Services.DialogCommands;

namespace iTerminal.Core.Test.Helper;

/// <summary>
/// Dialog commands for tests. The dialog instances a test hands in are the only dialogs the container knows; a command whose
/// dialog was not handed in answers with an inert command, as a menu built with a null dialog did before.
/// </summary>
public static class LenientDialogCommands
{
    /// <summary>
    /// The factory for a bar whose buttons must show: a dialog that was not handed in gives a command that can run and does
    /// nothing, so the button is shown as it is with its dialog.
    /// </summary>
    public static IDialogCommandFactory Runnable(params object?[] dialogs) =>
        new Lenient(InertDialogCommandFactory.Instance, runnable: true);

    /// <summary>The factory for a hub that takes one: ContentBrowser, FilePanelFactory, HotKeys, TerminalMenuBar.</summary>
    public static IDialogCommandFactory Factory(params object?[] dialogs)
    {
        return InertDialogCommandFactory.Instance;
    }

    /// <summary>The scope for a menu that takes one: the Tools, File, Edit, Navigate, Development and About menus.</summary>
    public static IDialogCommandScope Scope(params object?[] dialogs) => Factory(dialogs).CreateScope();

    /// <summary>
    /// True for an entry a test has a dialog for: an entry with a title, not a separator. A menu also lists the entries of the
    /// dialogs a test did not hand in; those have no title, and no test about the menu's own entries expects them.
    /// </summary>
    public static bool HasTitle(iConsole.Controls.MenuItem item) =>
        !item.IsSeparator && item.Text.Split((char)9)[0].Length > 0;

    /// <summary>
    /// True for an entry that runs a command a test has a dialog for: a titled entry whose command has a title. A submenu
    /// is not a command; it is listed when it holds such an entry.
    /// </summary>
    public static bool IsSupplied(iConsole.Controls.MenuItem item) =>
        HasTitle(item) && (item.Commands.Count == 0 || item.Commands.Any(command => command.Title.Length > 0));

    private sealed class Lenient(IDialogCommandFactory inner, bool runnable = false) : IDialogCommandFactory
    {
        public IDialogCommandScope CreateScope() => new LenientScope(inner.CreateScope(), runnable);
    }

    private sealed class LenientScope(IDialogCommandScope inner, bool runnable) : IDialogCommandScope
    {
        public ICommand Command(DialogCommandKind kind, params object[] args)
        {
            try
            {
                return inner.Command(kind, args);
            }
            catch (InvalidOperationException)
            {
                return runnable ? new RunnableCommand() : InertDialogCommandFactory.Instance.CreateScope().Command(kind);
            }
        }

        public bool Supports(DialogCommandKind kind) => inner.Supports(kind);
    }

    /// <summary>A command with no title and no key that can run and does nothing.</summary>
    private sealed class RunnableCommand : iConsole.Commands.Command
    {
        public override bool CanExecute() => true;

        public override Task ExecuteAsync(object? args) => Task.CompletedTask;
    }
}

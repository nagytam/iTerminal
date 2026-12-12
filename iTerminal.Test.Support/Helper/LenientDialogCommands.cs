using iConsole.Commands;
using System;
using iTerminal.Presentation.Services.DialogCommands;
using Microsoft.Extensions.DependencyInjection;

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
        new Lenient(new DialogCommandFactory(new Fabricating(BuildProvider(dialogs))), runnable: true);

    /// <summary>
    /// Gives a dialog that was not registered as an uninitialised instance: the command for it is the real one, with its
    /// real key, and the dialog itself is never shown. Only the key and the title of such a command are read by a bar.
    /// </summary>
    private sealed class Fabricating(IServiceProvider inner) : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            object? service = inner.GetService(serviceType);
            if (service is null && serviceType.IsInterface)
            {
                // A loose mock: the command is built with a service it never calls while the bar is laid out.
                service = ((Moq.Mock)Activator.CreateInstance(typeof(Moq.Mock<>).MakeGenericType(serviceType))!).Object;
            }
            else if (service is null && typeof(iConsole.Dialogs.Dialog).IsAssignableFrom(serviceType) && !serviceType.IsAbstract)
            {
                service = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(serviceType);
            }

            return service;
        }
    }

    private static IServiceProvider BuildProvider(object?[] dialogs)
    {
        ServiceCollection services = new();
        foreach (object? dialog in dialogs)
        {
            // A mock is a subclass of the dialog, so the dialog is registered under every type it derives from as well.
            for (Type? type = dialog?.GetType(); type is not null && type != typeof(object); type = type.BaseType)
            {
                services.AddSingleton(type, dialog!);
            }
        }

        return services.BuildServiceProvider();
    }

    /// <summary>The factory for a hub that takes one: ContentBrowser, FilePanelFactory, HotKeys, TerminalMenuBar.</summary>
    public static IDialogCommandFactory Factory(params object?[] dialogs)
    {
        return new Lenient(new DialogCommandFactory(BuildProvider(dialogs)));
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

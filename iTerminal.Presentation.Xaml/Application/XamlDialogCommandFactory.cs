using iConsole.Commands;
using iConsole.Services;
using iTerminal.Presentation.Services.DialogCommands;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// A dialog the application's own jobs and services open by its <see cref="DialogCommandKind"/>, shown as a XAML page: the update offer
/// of the update check, and others as they are converted. It is given the kind's arguments as the original command was.
/// </summary>
/// <param name="Create">Builds the command from the services and the kind's arguments.</param>
public sealed record XamlDialogCommand(DialogCommandKind Kind, Func<IServiceProvider, object[], ICommand> Create);

/// <summary>
/// The dialog command factory of the XAML host: a kind with a <see cref="XamlDialogCommand"/> opens the XAML page, and every other kind
/// is left to the application's own factory, which is decorated.
/// </summary>
public sealed class XamlDialogCommandFactory(IDialogCommandFactory inner, IServiceProvider services, IEnumerable<XamlDialogCommand> commands) : IDialogCommandFactory
{
    private readonly Dictionary<DialogCommandKind, XamlDialogCommand> _commands = commands.ToDictionary(command => command.Kind);

    public IDialogCommandScope CreateScope() => new Scope(inner.CreateScope(), services, _commands);

    private sealed class Scope(IDialogCommandScope inner, IServiceProvider services, Dictionary<DialogCommandKind, XamlDialogCommand> commands) : IDialogCommandScope
    {
        public ICommand Command(DialogCommandKind kind, params object[] args) =>
            commands.TryGetValue(kind, out var command) ? command.Create(services, args) : inner.Command(kind, args);

        public bool Supports(DialogCommandKind kind) => commands.ContainsKey(kind) || inner.Supports(kind);
    }
}

/// <summary>Shows a XAML dialog over the command's control; <c>Control</c> is set by whoever runs it.</summary>
public sealed class ShowXamlDialogCommand(string title, Func<iConsole.Dialogs.Dialog> create) : Command
{
    public override string Title => title;

    public override Task ExecuteAsync(object? args) => Control is null ? Task.CompletedTask : Control.ShowDialogAsync(create());
}

/// <summary>Registers the XAML pages of the dialogs the application opens by kind, and the factory that finds them.</summary>
public static class XamlDialogsApplicationBuilderExtension
{
    /// <summary>Call after the application's own registration: it decorates the dialog command factory that registered.</summary>
    public static IServiceCollection AddXamlDialogs(this IServiceCollection services)
    {
        services.AddSingleton(new XamlDialogCommand(DialogCommandKind.UpdateDialog, (provider, args) =>
            new ShowXamlDialogCommand("Update", () => new Dialogs.UpdateDialog(provider.GetRequiredService<IThemeService>(), provider,
                new Models.UpdateModel(provider.GetRequiredService<iTerminal.Application.Services.Updates.IUpdateService>(), args.OfType<Action>().FirstOrDefault())))));

        foreach (var kind in new[] { DialogCommandKind.RuntimeDependencyDialog, DialogCommandKind.RuntimeDependencyStartup })
        {
            services.AddSingleton(new XamlDialogCommand(kind, (provider, _) =>
                new ShowXamlDialogCommand("Runtime dependencies", () => new Dialogs.DependenciesDialog(provider.GetRequiredService<IThemeService>(), provider,
                    new Models.DependenciesModel(provider.GetRequiredService<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService>())))));
        }

        // The disk manager lists the volumes the application's drive job finds.
        services.AddSingleton<Models.IDiskList, Models.DriveInfoDiskList>();

        // The network manager reads the interfaces the application's network job keeps.
        services.AddSingleton<Models.INetworkInterfaceSource, Models.NetworkInfoInterfaceSource>();

        // The key map (keymap.json) binds the XAML commands by name, so their assembly is one it scans.
        services.AddSingleton<iTerminal.Application.Extensions.ICommandAssemblyContribution>(new XamlCommandAssembly(typeof(XamlCommandAssembly).Assembly));

        // Workspaces are of the XAML screen's two panels, not of the original application's.
        services.AddSingleton<XamlWorkspaceLayoutService>();
        services.AddSingleton<iTerminal.Application.Services.Workspaces.IWorkspaceLayoutService>(provider => provider.GetRequiredService<XamlWorkspaceLayoutService>());

        // The AI's actions are approved in the XAML dialog.
        services.AddSingleton<iTerminal.Application.AI.IAiActionApprovalService, XamlApprovalService>();

        // A copy or move that finds a file at its target asks in the XAML overwrite dialog, not the iConsole one.
        services.AddSingleton<iConsole.Services.IConflictPromptService, XamlConflictPromptService>();

        var original = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(IDialogCommandFactory))
            ?? throw new InvalidOperationException("Register the application (AddiTerminal) before its XAML dialogs.");
        services.Remove(original);
        services.AddSingleton<IDialogCommandFactory>(provider => new XamlDialogCommandFactory(
            Inner(provider, original), provider, provider.GetServices<XamlDialogCommand>()));
        return services;
    }

    private static IDialogCommandFactory Inner(IServiceProvider provider, ServiceDescriptor original) =>
        original.ImplementationInstance as IDialogCommandFactory
        ?? (IDialogCommandFactory?)original.ImplementationFactory?.Invoke(provider)
        ?? (IDialogCommandFactory)ActivatorUtilities.CreateInstance(provider, original.ImplementationType!);
}

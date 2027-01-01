using iTerminal.Application.Extensions;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Lsp;
using iTerminal.Application.DevelopmentStudio.Contributions;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp;
using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace iTerminal.Application.DevelopmentStudio.Application;

/// <summary>
/// Registers the Development Studio: its scanner, process runner, toolchains and breakpoints, the dialog, the Development menu
/// entry and the solution dialog that F3 on a <c>.sln</c> or <c>.slnx</c> opens. The composition root calls this after
/// <c>AddiTerminal</c>, as it calls <c>AddWidgets</c>; iTerminal.Presentation cannot call it, since it does not reference this project.
/// </summary>
public static class DevelopmentStudioApplicationBuilderExtension
{
    public static IServiceCollection AddDevelopmentStudio(this IServiceCollection services)
    {
        services.AddSingleton<IDevelopmentWorkspaceScanner, DevelopmentWorkspaceScanner>();
        services.AddSingleton<IDevelopmentProcessRunner, DevelopmentProcessRunner>();
        services.AddSingleton(_ => new DevelopmentWorkloads());
        // The breakpoints are a singleton, so they survive closing the dialog.
        services.AddSingleton<BreakpointStore>();
        // The Startup project is a singleton too, so the choice survives closing the dialog.
        services.AddSingleton<StartupProjectStore>();
        // The C# language server is a singleton: one server per folder, shared by every studio dialog.
        services.TryAddSingleton<ILanguageServerLauncher, LanguageServerLauncher>();
        services.AddSingleton<CSharpLanguageServer>();
        // The NuGet packages of a solution or project: the studio dialog opens its manager with this service.
        services.AddSingleton<INuGetPackageService, NuGetPackageService>();
        // The Copilot component: one runtime (the SDK client per CLI path), one worktree service and one session manager shared by the dialogs.
        services.AddSingleton<ICopilotRuntime, SdkCopilotRuntime>();
        services.AddSingleton<IGitWorktreeService, GitWorktreeService>();
        services.AddSingleton<CopilotSessionManager>();
        // The SQL studio's query history: one list for the session, kept when the studio is closed and opened again.
        services.AddSingleton<SqlQueryHistory>();
        // The Math studio's session: its names and results, kept when the studio is closed and opened again.
        services.AddSingleton<MathSession>();

        return services;
    }
}

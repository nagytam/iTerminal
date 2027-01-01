using iConsole.Dialogs;
using iConsole.Services;
using iTerminal.Application.Extensions;
using iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Application;

public static class DevelopmentStudioXamlApplicationBuilderExtension
{
    /// <summary>Call after <c>AddDevelopmentStudio</c>, which registers the services the pages use.</summary>
    public static IServiceCollection AddXamlDevelopmentStudio(this IServiceCollection services)
    {
        services.AddSingleton<IXamlTool, StudioTool>();
        services.AddSingleton<IXamlTool, SqlStudioTool>();
        services.AddSingleton<IXamlTool, MathStudioTool>();
        services.AddSingleton<IDebugSessionStarter, ProcessDebugSessionStarter>();
        services.AddSingleton<ISolutionDialogFactory, StudioSolutionDialogFactory>();
        return services;
    }

    /// <summary>F3 on a <c>.sln</c> or <c>.slnx</c>: the studio, opened on that solution.</summary>
    private sealed class StudioSolutionDialogFactory(IServiceProvider services) : ISolutionDialogFactory
    {
        public Dialog Create(string solutionPath)
        {
            var model = StudioModel.Create(services);
            model.Open(solutionPath);
            return new StudioDialog(services.GetRequiredService<IThemeService>(), services, model);
        }
    }

    /// <summary>The SQL studio, a tool of the Tools menu: it opens with no connection, and the session's query history outlives it.</summary>
    private sealed class SqlStudioTool : IXamlTool
    {
        public string Id => "SqlStudio";

        public string Title => "SQL studio";

        public string Description => "SQL Server and SQLite: connect, browse the objects, run batches, plans, scripts and exports.";

        public Dialog Create(IServiceProvider services) => new SqlStudioDialog(
            services.GetRequiredService<IThemeService>(),
            services,
            new SqlStudioModel(services.GetRequiredService<ISettingsService>(), services.GetRequiredService<SqlQueryHistory>()));
    }

    /// <summary>The Math studio, a tool of the Tools menu: Wolfram Language or Octave syntax, and the session outlives the dialog.</summary>
    private sealed class MathStudioTool : IXamlTool
    {
        public string Id => "MathStudio";

        public string Title => "Math studio";

        public string Description => "Interactive math in Wolfram Language or Octave syntax: exact and numeric results, calculus, solving, matrices, plots.";

        public Dialog Create(IServiceProvider services) => new MathStudioDialog(
            services.GetRequiredService<IThemeService>(),
            services,
            new MathStudioModel(services.GetRequiredService<MathSession>()));
    }

    private sealed class StudioTool : IXamlTool
    {
        public string Id => "Studio";

        public string Title => "Development studio";

        public string Description => "Solutions and projects: edit, build, run, test, NuGet packages and SDKs.";

        public Dialog Create(IServiceProvider services) => new StudioDialog(services.GetRequiredService<IThemeService>(), services, StudioModel.Create(services));
    }
}

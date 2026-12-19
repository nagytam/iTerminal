using iConsole.Dialogs;
using iConsole.Services;
using iTerminal.Application.Extensions;
using iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Application;

public static class DevelopmentStudioXamlApplicationBuilderExtension
{
    /// <summary>Call after <c>AddDevelopmentStudio</c>, which registers the services the pages use.</summary>
    public static IServiceCollection AddXamlDevelopmentStudio(this IServiceCollection services)
    {
        services.AddSingleton<IXamlTool, StudioTool>();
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

    private sealed class StudioTool : IXamlTool
    {
        public string Id => "Studio";

        public string Title => "Development studio";

        public string Description => "Solutions and projects: edit, build, run, test, NuGet packages and SDKs.";

        public Dialog Create(IServiceProvider services) => new StudioDialog(services.GetRequiredService<IThemeService>(), services, StudioModel.Create(services));
    }
}

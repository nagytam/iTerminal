using iConsole.Dialogs;
using iConsole.Services;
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
        return services;
    }

    private sealed class StudioTool : IXamlTool
    {
        public string Id => "Studio";

        public string Title => "Development studio";

        public string Description => "Solutions and projects: edit, build, run, test, NuGet packages and SDKs.";

        public Dialog Create(IServiceProvider services) => new StudioDialog(services.GetRequiredService<IThemeService>(), services, StudioModel.Create(services));
    }
}

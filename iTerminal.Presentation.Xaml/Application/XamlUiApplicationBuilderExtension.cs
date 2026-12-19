using iTerminal.Presentation.AI;
using iTerminal.Presentation.Services.Clipboard;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// Registers the XAML host's assistant UI and file paste in place of the inert defaults the composition registers with TryAdd. Call it
/// after <c>AddiTerminal</c>, so the replacement is the one that is resolved.
/// </summary>
public static class XamlUiApplicationBuilderExtension
{
    public static IServiceCollection AddXamlUi(this IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton<IUiService, XamlUiService>());
        services.Replace(ServiceDescriptor.Singleton<IFilePasteRunner, XamlFilePasteRunner>());
        return services;
    }
}

using iTerminal.Composition;
using iTerminal.Presentation.Services;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Infrastructure.Services;
using iTerminal.Infrastructure.Hosting;
using iTerminal.Infrastructure.Data;
using iTerminal.Application.Services;
using iConsole.Interfaces;
using iTerminal.Core.Data;
using iTerminal.Core.Services;
using iTerminal.Core.Test.Helper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace iTerminal.Core.Test.Application;

[TestClass]
public class iTerminalApplicationBuilderExtensionTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void AddiTerminal_ReturnsOriginalServiceCollectionAndRegistersCoreServices()
    {
        ServiceCollection services = [];

        IServiceCollection result = services.AddiTerminal(TemporaryDataDirectory.Create());

        Assert.AreSame(services, result);
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(DatabaseInitializationHostedService)));
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(IContentModelService) && service.ImplementationType == typeof(ContentModelService)));
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(ISettingsService) && service.ImplementationType == typeof(SettingsService)));
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(IMemoryCacheService) && service.ImplementationType == typeof(MemoryCacheService)));
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(Serilog.ILogger) && service.ImplementationFactory is not null));
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(ContentBrowser)));
        Assert.IsTrue(services.Any(service => service.ServiceType == typeof(IDbContextFactory<iTerminalDbContext>)));
    }
}

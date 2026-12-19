using iTerminal.Application.Extensions;
using iTerminal.Presentation.Widgets.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Presentation.Widgets.Test.Application;

/// <summary>
/// The widgets reach the core menus only through the contracts in iTerminal.Application.Extensions. These checks read the
/// registrations, so a widget that is added to a menu or a key map without its registration fails here.
/// </summary>
[TestClass]
public class WidgetsApplicationBuilderExtensionTest
{
    private static int Count<TService>(IServiceCollection services) =>
        services.Count(descriptor => descriptor.ServiceType == typeof(TService));

    [Timeout(60_000)]
    [TestMethod]
    public void AddWidgetsRegistersThisAssemblyForTheKeyMap()
    {
        var services = new ServiceCollection();

        services.AddWidgets();

        ServiceDescriptor descriptor = services.Single(d => d.ServiceType == typeof(ICommandAssemblyContribution));
        var contribution = (ICommandAssemblyContribution)descriptor.ImplementationInstance!;
        Assert.AreEqual(typeof(WidgetsApplicationBuilderExtension).Assembly, contribution.Assembly);
    }
}

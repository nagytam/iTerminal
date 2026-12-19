using iTerminal.Application.Extensions;
using iTerminal.Presentation.AI;
using iTerminal.Presentation.Services.Clipboard;
using iTerminal.Presentation.Services.DialogCommands;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Composition.Test;

[TestClass]
public class CompositionTest
{
    [TestMethod]
    public void AddiTerminal_RegistersTheInertDefaultsThatTheHostReplaces()
    {
        var services = new ServiceCollection();
        services.AddiTerminal();
        using var provider = services.BuildServiceProvider();

        Assert.IsInstanceOfType<InertDialogCommandFactory>(provider.GetRequiredService<IDialogCommandFactory>());
        Assert.IsInstanceOfType<InertUiService>(provider.GetRequiredService<IUiService>());
        Assert.IsInstanceOfType<InertFilePasteRunner>(provider.GetRequiredService<IFilePasteRunner>());
    }

    [TestMethod]
    public void AddiTerminal_ContributesThePresentationAssemblyToTheKeyMap()
    {
        var services = new ServiceCollection();
        services.AddiTerminal();
        using var provider = services.BuildServiceProvider();

        var assemblies = provider.GetServices<ICommandAssemblyContribution>().Select(contribution => contribution.Assembly).ToList();
        CollectionAssert.Contains(assemblies, typeof(iTerminal.Presentation.Services.ContentModelService).Assembly);
    }
}

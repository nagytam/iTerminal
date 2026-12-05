using iTerminal.Presentation.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class UiServiceTest
{
    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenDialog_AnUnknownNameIsNotOpened()
    {
        // The name is checked before any dialog is resolved, so an empty container is enough.
        var service = new UiService(new ServiceCollection().BuildServiceProvider());

        Assert.IsFalse(await service.OpenDialogAsync("no_such_dialog"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenDialog_AMissingNameIsNotOpened()
    {
        var service = new UiService(new ServiceCollection().BuildServiceProvider());

        Assert.IsFalse(await service.OpenDialogAsync(null!));
        Assert.IsFalse(await service.OpenDialogAsync("   "));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OpenableDialogNames_ListsTheBuiltInDialogs()
    {
        var service = new UiService(new ServiceCollection().BuildServiceProvider());

        CollectionAssert.Contains(service.OpenableDialogNames.ToList(), "torrent");
        CollectionAssert.Contains(service.OpenableDialogNames.ToList(), "tetris");
        CollectionAssert.Contains(service.OpenableDialogNames.ToList(), "git");
    }
}

using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Controls.MenuBar;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Services.VirtualMachines;
using iConsole.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Controls.MenuBar.Test;

/// <summary>The Development menu: the studio first, then the Virtual machine manager after a separator.</summary>
[TestClass]
public class DevelopmentMenuItemTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void IsEmptyWithoutAnEntry()
    {
        var menu = new DevelopmentMenuItem(LenientDialogCommands.Scope(), TestTheme());

        // Every entry is listed, but none has its dialog: no entry has a title.
        Assert.IsFalse(menu.Controls.AsSnapshot().OfType<MenuItem>().Any(LenientDialogCommands.HasTitle));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListsTheContributionBeforeTheVirtualMachineManager()
    {
        var theme = TestTheme();
        var studio = Moq.Mock.Of<iConsole.Commands.ICommand>(c => c.Title == "Development studio");
        var menu = new DevelopmentMenuItem(LenientDialogCommands.Scope(new VirtualMachineManagerDialog(Moq.Mock.Of<IVirtualMachineService>(), theme)), theme, [new StudioEntry(studio)]);

        var entries = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Select(m => m.Text).ToList();

        Assert.IsTrue(menu.HasEntries);
        Assert.AreEqual("Development studio", entries[0]);
        if (VirtualMachineManagerDialogCommand.IsSupported)
        {
            // Two entries, a separator between them, and the manager with its key.
            CollectionAssert.AreEqual(new[] { "Development studio", "Virtual machine manager\tShift+Alt+F9" }, entries);
        }
        else
        {
            CollectionAssert.AreEqual(new[] { "Development studio" }, entries);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void HasTheVirtualMachineManagerAloneWhenNoStudioIsContributed()
    {
        if (!VirtualMachineManagerDialogCommand.IsSupported)
        {
            Assert.Inconclusive("The virtual machine manager has no hypervisor backend on this operating system.");
        }

        var theme = TestTheme();
        var menu = new DevelopmentMenuItem(LenientDialogCommands.Scope(new VirtualMachineManagerDialog(Moq.Mock.Of<IVirtualMachineService>(), theme)), theme);

        var entries = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Select(m => m.Text).ToList();

        Assert.IsTrue(menu.HasEntries);
        Assert.AreEqual(1, entries.Count, string.Join(" | ", entries));
        Assert.IsTrue(entries[0].StartsWith("Virtual machine manager", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListsTheDockerContainersWithItsKey()
    {
        var menu = new DevelopmentMenuItem(LenientDialogCommands.Scope(), TestTheme(), contentModelService: Moq.Mock.Of<iConsole.Interfaces.IContentModelService>());

        var entries = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Select(m => m.Text).ToList();

        Assert.IsTrue(menu.HasEntries);
        Assert.AreEqual(1, entries.Count, string.Join(" | ", entries));
        StringAssert.StartsWith(entries[0], "Docker containers", StringComparison.Ordinal);
        StringAssert.EndsWith(entries[0], "Ctrl+F9", StringComparison.Ordinal);
    }

    private sealed record StudioEntry(iConsole.Commands.ICommand Command) : iTerminal.Application.Extensions.IDevelopmentMenuContribution;
}

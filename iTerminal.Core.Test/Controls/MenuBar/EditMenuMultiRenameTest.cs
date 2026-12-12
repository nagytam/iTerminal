using iTerminal.Core.Test.Dialogs;
using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Controls.MenuBar;
using iConsole.Controls;
using iConsole.Interfaces;
using iConsole.Tasks;
using iTerminal.Core.Controls.MenuBar;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Controls.MenuBar;

/// <summary>The Edit menu's Multi-rename entry: there when its dialog is given, and named without a shortcut, as it has none.</summary>
[TestClass]
public class EditMenuMultiRenameTest
{
    private static IReadOnlyList<string> EntryTexts(EditMenuItem menu) =>
        [.. menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Select(item => item.Text)];

    [Timeout(60_000)]
    [TestMethod]
    public void TheEditMenuOffersMultiRenameWhenItsDialogIsGiven()
    {
        var service = Mock.Of<IContentModelService>();
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), service);

        var menu = new EditMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, dialog), service, TestTheme());

        CollectionAssert.Contains(EntryTexts(menu).ToList(), "Multi-rename");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheEntryFollowsRenameAndNamesNoShortcut()
    {
        var service = Mock.Of<IContentModelService>();
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), service);

        var texts = EntryTexts(new EditMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, dialog), service, TestTheme())).ToList();

        Assert.AreEqual("Multi-rename", texts[texts.IndexOf("Rename\tF6") + 1]);
        Assert.IsFalse(texts.Single(text => text == "Multi-rename").Contains('\t'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WithoutTheDialogTheEntryHasNoCommand()
    {
        var service = Mock.Of<IContentModelService>();

        var menu = new EditMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!), service, TestTheme());

        // The entry is listed, but its command is not runnable: no dialog was given for it.
        var multiRename = menu.Controls.AsSnapshot().OfType<MenuItem>().Single(item => item.Text == "Multi-rename");
        Assert.IsFalse(multiRename.Commands.Any(command => command.Title.Length > 0));
    }
}

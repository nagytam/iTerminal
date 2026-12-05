using iTerminal.Presentation.Model.Contacts;
using iTerminal.Presentation.Dialogs.Contacts;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Services;
using iConsole.Data;
using iTerminal.Core.Commands;
using iTerminal.Core.Services;
using Moq;

namespace iTerminal.Core.Test.Commands;

[TestClass]
public class ContactManagerDialogCommandTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ItIsBoundToCtrlShiftK()
    {
        var dialog = new ContactManagerDialog(new ContactStore(Mock.Of<ISettingsService>()), iTerminal.Core.Test.Helper.UiTestHelper.TestTheme());

        var command = new ContactManagerDialogCommand(dialog);

        Assert.AreEqual("Contacts", command.Title);
        Assert.AreEqual(new Key(ConsoleKey.K, true, false, true), command.Key);
    }
}

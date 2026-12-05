using iTerminal.Application.AI;
using iTerminal.Presentation.AI;
using iConsole.Interfaces;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiChatServiceUiToolsTest
{
    private static AIFunction Tool(AiChatService service, string name)
    {
        var tools = (List<AITool>)typeof(AiChatService)
            .GetField("_tools", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(service)!;
        return tools.OfType<AIFunction>().Single(f => f.Name == name);
    }

    private static AiChatService Service(Mock<IUiService> ui) =>
        new(new Mock<IChatClient>().Object, new Mock<IContentModelService>().Object, ui.Object, Options.Create(new AiOptions()));

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenShell_PassesTheNameToTheUiAndReturnsItsAnswer()
    {
        var ui = new Mock<IUiService>();
        ui.Setup(u => u.OpenShell("bash")).Returns("Started bash in the bottom bar.");
        var service = Service(ui);

        var result = await Tool(service, "open_shell").InvokeAsync(new AIFunctionArguments { ["shell"] = "bash" });

        Assert.AreEqual("Started bash in the bottom bar.", result?.ToString());
        ui.Verify(u => u.OpenShell("bash"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenDialog_ReportsAnUnknownNameAndTheNamesItAccepts()
    {
        var ui = new Mock<IUiService>();
        ui.SetupGet(u => u.OpenableDialogNames).Returns(["git", "torrent", "weather"]);
        ui.Setup(u => u.OpenDialogAsync("nope")).ReturnsAsync(false);
        var service = Service(ui);

        var result = (await Tool(service, "open_dialog").InvokeAsync(new AIFunctionArguments { ["dialog_name"] = "nope" }))?.ToString();

        StringAssert.Contains(result, "No dialog is called 'nope'");
        StringAssert.Contains(result, "git, torrent, weather");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenDialog_ReportsOpenedWhenTheUiOpensIt()
    {
        var ui = new Mock<IUiService>();
        ui.Setup(u => u.OpenDialogAsync("torrent")).ReturnsAsync(true);
        var service = Service(ui);

        var result = await Tool(service, "open_dialog").InvokeAsync(new AIFunctionArguments { ["dialog_name"] = "torrent" });

        Assert.AreEqual("Opened torrent.", result?.ToString());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheDialogToolDescriptionListsTheNamesTheUiOffers()
    {
        var ui = new Mock<IUiService>();
        ui.SetupGet(u => u.OpenableDialogNames).Returns(["torrent", "contacts", "encyclopedia"]);

        var description = Tool(Service(ui), "open_dialog").Description;

        StringAssert.Contains(description, "torrent, contacts, encyclopedia");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CommandTools_AreOfferedToTheModel()
    {
        var service = Service(new Mock<IUiService>());

        Assert.IsNotNull(Tool(service, "list_commands"));
        Assert.IsNotNull(Tool(service, "run_command"));
    }
}

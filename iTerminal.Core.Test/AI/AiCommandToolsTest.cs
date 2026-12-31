using iTerminal.Presentation.Services;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.AI;
using iTerminal.Application.Services.CommandPalette;
using iTerminal.Application.AI;
using iConsole.Commands;
using iConsole.Interfaces;
using iTerminal.Core.Model.ContentModels;
using iTerminal.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiCommandToolsTest
{
    private sealed class Fixture
    {
        public Mock<IContentModelService> Service { get; } = new();
        public Mock<IUiService> Ui { get; } = new();
        public Mock<IAiActionApprovalService> Approval { get; } = new();
        public AiCommandTools Tools { get; }

        public Fixture()
        {
            Mock<IContentModel> left = new();
            left.Setup(m => m.Name).Returns(PanelNames.Left);
            Mock<IContentModel> right = new();
            right.Setup(m => m.Name).Returns(PanelNames.Right);
            Service.Setup(s => s.ContentModels).Returns([left.Object, right.Object]);
            Service.Setup(s => s.GetFocusedModel()).Returns(left.Object);
            Approval.Setup(a => a.ConfirmAsync(It.IsAny<AiActionApprovalRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
            var panelTools = new AiPanelTools(Service.Object);
            Tools = new AiCommandTools(Ui.Object, panelTools, Approval.Object);
        }

        public static PaletteEntry Entry(string title, string key = "", string description = "", string english = "")
        {
            var command = new Mock<ICommand>();
            command.Setup(c => c.RunAsync(It.IsAny<object?>())).ReturnsAsync(true);
            return new PaletteEntry(command.Object, title, key, description, english);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListCommands_OffersTheNamedPanelsCommandsWithTheirKeys()
    {
        var f = new Fixture();
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([Fixture.Entry("Copy", "F5", "Copy the marked rows"), Fixture.Entry("Create link", "Ctrl+L")]);

        string result = f.Tools.ListCommands("left", null);

        StringAssert.Contains(result, "Copy [F5] - Copy the marked rows");
        StringAssert.Contains(result, "Create link [Ctrl+L]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListCommands_FiltersByQuery()
    {
        var f = new Fixture();
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([Fixture.Entry("Copy", "F5"), Fixture.Entry("Create link", "Ctrl+L")]);

        string result = f.Tools.ListCommands("left", "link");

        StringAssert.Contains(result, "Create link");
        Assert.IsFalse(result.Contains("Copy", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListCommands_WithNoPanelOffersTheFocusedPanelsCommands()
    {
        var f = new Fixture();
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([Fixture.Entry("Copy", "F5")]);

        string result = f.Tools.ListCommands(null, null);

        StringAssert.Contains(result, "Copy [F5]");
        f.Ui.Verify(u => u.CommandsOffered(PanelNames.Left), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RunCommand_WithoutConfirmation_PreviewsAndRunsNothing()
    {
        var f = new Fixture();
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([Fixture.Entry("Create link", "Ctrl+L")]);

        string result = await f.Tools.RunCommand("Create link", "left", confirmed: false);

        StringAssert.StartsWith(result, "Preview, nothing changed");
        f.Approval.Verify(a => a.ConfirmAsync(It.IsAny<AiActionApprovalRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        f.Ui.Verify(u => u.RunCommandAsync(It.IsAny<string>(), It.IsAny<PaletteEntry>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RunCommand_WhenTheUserRefuses_RunsNothing()
    {
        var f = new Fixture();
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([Fixture.Entry("Create link", "Ctrl+L")]);

        string result = await f.Tools.RunCommand("Create link", "left", confirmed: true);

        StringAssert.Contains(result, "did not approve");
        f.Ui.Verify(u => u.RunCommandAsync(It.IsAny<string>(), It.IsAny<PaletteEntry>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RunCommand_WhenApproved_RunsTheCommandInThatPanel()
    {
        var f = new Fixture();
        PaletteEntry entry = Fixture.Entry("Create link", "Ctrl+L", english: "CreateLink");
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([entry]);
        f.Approval.Setup(a => a.ConfirmAsync(It.IsAny<AiActionApprovalRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        f.Ui.Setup(u => u.RunCommandAsync(PanelNames.Left, entry)).ReturnsAsync(true);

        string result = await f.Tools.RunCommand("CreateLink", "left", confirmed: true);

        Assert.AreEqual("Ran 'Create link [Ctrl+L]'.", result);
        f.Ui.Verify(u => u.RunCommandAsync(PanelNames.Left, entry), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RunCommand_AcceptsTheListedLabel()
    {
        var f = new Fixture();
        PaletteEntry entry = Fixture.Entry("Copy", "F5");
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([entry]);

        string result = await f.Tools.RunCommand("Copy [F5]", "left", confirmed: false);

        StringAssert.Contains(result, "Copy [F5]");
        Assert.IsFalse(result.StartsWith("Error", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RunCommand_ReportsAnUnknownNameAndAmbiguousNames()
    {
        var f = new Fixture();
        f.Ui.Setup(u => u.CommandsOffered(PanelNames.Left)).Returns([Fixture.Entry("Copy", "F5"), Fixture.Entry("Copy", "Ctrl+C")]);

        string unknown = await f.Tools.RunCommand("Teleport", "left", confirmed: true);
        string ambiguous = await f.Tools.RunCommand("Copy", "left", confirmed: true);

        StringAssert.StartsWith(unknown, "Error: no command that can run now is called 'Teleport'");
        StringAssert.StartsWith(ambiguous, "Error: 'Copy' matches 2 commands");
        f.Ui.Verify(u => u.RunCommandAsync(It.IsAny<string>(), It.IsAny<PaletteEntry>()), Times.Never);
    }
}

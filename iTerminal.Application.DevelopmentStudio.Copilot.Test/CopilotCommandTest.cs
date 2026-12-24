using iTerminal.Application.DevelopmentStudio.Copilot.Commands;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class CopilotCommandTest
{
    [TestMethod]
    public void TextWithoutASlashIsAPromptWhateverItContains()
    {
        CopilotCommand command = CopilotCommand.Parse("  why does /usr/bin fail?  ");

        Assert.AreEqual(CopilotCommandKind.Prompt, command.Kind);
        Assert.AreEqual("why does /usr/bin fail?", command.Input);
    }

    [TestMethod]
    public void TheWorkflowCommandTakesItsNameThenTheRequest()
    {
        CopilotCommand command = CopilotCommand.Parse("/workflow test-first add a retry to the uploader");

        Assert.AreEqual(CopilotCommandKind.Workflow, command.Kind);
        Assert.AreEqual("test-first", command.Argument);
        Assert.AreEqual("add a retry to the uploader", command.Rest);
    }

    [TestMethod]
    public void TheAgentCommandTakesTheWholeRestAsTheName()
    {
        Assert.AreEqual("reviewer", CopilotCommand.Parse("/agent reviewer").Argument);
        Assert.AreEqual(string.Empty, CopilotCommand.Parse("/agent").Argument, "no name lists the agents");
        Assert.AreEqual("off", CopilotCommand.Parse("/agent off").Argument);
    }

    [TestMethod]
    public void SkillsAndAgentsBothOpenTheManagerAndTheNamesAreIgnoringCase()
    {
        Assert.AreEqual(CopilotCommandKind.Manage, CopilotCommand.Parse("/skills").Kind);
        Assert.AreEqual(CopilotCommandKind.Manage, CopilotCommand.Parse("/AGENTS").Kind);
        Assert.AreEqual(CopilotCommandKind.Help, CopilotCommand.Parse("/help").Kind);
        Assert.AreEqual(CopilotCommandKind.Workflows, CopilotCommand.Parse("/workflows").Kind);
        Assert.AreEqual(CopilotCommandKind.New, CopilotCommand.Parse("/new").Kind);
        Assert.AreEqual(CopilotCommandKind.Stop, CopilotCommand.Parse("/stop").Kind);
    }

    [TestMethod]
    public void AnUnknownSlashCommandKeepsItsNameSoTheChatCanSayWhatItWas()
    {
        CopilotCommand command = CopilotCommand.Parse("/deploy now");

        Assert.AreEqual(CopilotCommandKind.Unknown, command.Kind);
        Assert.AreEqual("deploy", command.Argument);
    }
}

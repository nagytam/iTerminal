using iTerminal.Application.DevelopmentStudio.Copilot.Catalog;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class CopilotAuthoringTest
{
    [TestMethod]
    public void ANameIsALetterOrDigitFirstThenLettersDigitsHyphensOrUnderscores()
    {
        Assert.IsTrue(CopilotAuthoring.IsValidName("code-review_2"));
        Assert.IsFalse(CopilotAuthoring.IsValidName(string.Empty));
        Assert.IsFalse(CopilotAuthoring.IsValidName("-leading"));
        Assert.IsFalse(CopilotAuthoring.IsValidName("../escape"), "a path step can never become a folder name");
        Assert.IsFalse(CopilotAuthoring.IsValidName("has space"));
        Assert.IsFalse(CopilotAuthoring.IsValidName(new string('a', CopilotAuthoring.MaxNameLength + 1)));
        Assert.IsTrue(CopilotAuthoring.IsValidName(new string('a', CopilotAuthoring.MaxNameLength)));
    }

    [TestMethod]
    public void TheTemplatesAreCompleteAndReadBackWithTheirName()
    {
        string skill = CopilotAuthoring.SkillTemplate("tidy");
        string agent = CopilotAuthoring.AgentTemplate("reviewer");

        CopilotDefinition parsedSkill = CopilotDefinitionParser.Parse(skill, "fallback", "x");
        CopilotDefinition parsedAgent = CopilotDefinitionParser.Parse(agent, "fallback", "y");

        Assert.AreEqual("tidy", parsedSkill.Name);
        Assert.AreEqual("reviewer", parsedAgent.Name);
        Assert.AreEqual(0, CopilotAuthoring.Check(skill, CopilotDefinitionKind.Skill).Count, "a new skill is complete as it is");
        Assert.AreEqual(0, CopilotAuthoring.Check(agent, CopilotDefinitionKind.Agent).Count, "a new agent is complete as it is");
    }

    [TestMethod]
    public void TheCheckNamesWhatAgentWouldNotReadAsWritten()
    {
        Assert.AreEqual(1, CopilotAuthoring.Check("# no front matter", CopilotDefinitionKind.Skill).Count);
        Assert.AreEqual(1, CopilotAuthoring.Check("---\nname: x\n", CopilotDefinitionKind.Agent).Count, "an unclosed front matter is one problem");
        Assert.AreEqual(1, CopilotAuthoring.Check("---\nname: x\n---\nBody", CopilotDefinitionKind.Agent).Count, "the description is missing");
        Assert.AreEqual(1, CopilotAuthoring.Check("---\nname: x\ndescription: d\n---\n", CopilotDefinitionKind.Skill).Count, "a skill with no body has no instructions");
        Assert.AreEqual(0, CopilotAuthoring.Check("---\nname: x\ndescription: d\n---\n", CopilotDefinitionKind.Agent).Count, "an agent body is not required by the check");
    }
}

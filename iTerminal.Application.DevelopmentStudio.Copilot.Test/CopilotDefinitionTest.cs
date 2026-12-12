using iTerminal.Application.DevelopmentStudio.Copilot.Catalog;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class CopilotDefinitionTest
{
    [TestMethod]
    public void TheFrontMatterGivesTheNameAndDescription()
    {
        CopilotDefinition definition = CopilotDefinitionParser.Parse("---\nname: \"reviewer\"\ndescription: Reviews the diff\n---\nBody text", "fallback", "x/reviewer.agent.md");

        Assert.AreEqual("reviewer", definition.Name);
        Assert.AreEqual("Reviews the diff", definition.Description);
        Assert.AreEqual("x/reviewer.agent.md", definition.Path);
    }

    [TestMethod]
    public void TextWithoutFrontMatterTakesTheFallbackNameAndNoDescription()
    {
        CopilotDefinition definition = CopilotDefinitionParser.Parse("# Just a heading", "fallback", "p");

        Assert.AreEqual("fallback", definition.Name);
        Assert.AreEqual(string.Empty, definition.Description);
    }

    [TestMethod]
    public void AnEmptyNameInTheFrontMatterTakesTheFallback()
    {
        CopilotDefinition definition = CopilotDefinitionParser.Parse("---\nname:   \ndescription: d\n---", "fallback", "p");

        Assert.AreEqual("fallback", definition.Name);
        Assert.AreEqual("d", definition.Description);
    }

    [TestMethod]
    public void TheCatalogFindsSkillFoldersAndAgentFilesAndSkipsMissingFolders()
    {
        string root = Path.Combine(Path.GetTempPath(), "copilot-catalog-" + Guid.NewGuid().ToString("N"));
        try
        {
            string skill = Path.Combine(root, "skills", "tidy");
            Directory.CreateDirectory(skill);
            File.WriteAllText(Path.Combine(skill, "SKILL.md"), "---\nname: tidy\ndescription: Tidies code\n---");
            Directory.CreateDirectory(Path.Combine(root, "skills", "not-a-skill"));
            string agents = Path.Combine(root, "agents");
            Directory.CreateDirectory(agents);
            File.WriteAllText(Path.Combine(agents, "planner.agent.md"), "---\ndescription: Plans\n---");
            File.WriteAllText(Path.Combine(agents, "notes.md"), "not an agent");

            var skills = CopilotCatalog.Skills([Path.Combine(root, "skills"), Path.Combine(root, "missing")]);
            var found = CopilotCatalog.Agents([agents, Path.Combine(root, "missing")]);

            CollectionAssert.AreEqual(new[] { "tidy" }, skills.Select(definition => definition.Name).ToArray());
            Assert.AreEqual("Tidies code", skills[0].Description);
            CollectionAssert.AreEqual(new[] { "planner" }, found.Select(definition => definition.Name).ToArray());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

using iTerminal.Application.DevelopmentStudio.Copilot.Catalog;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Application.Services;
using Moq;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Test;

/// <summary>A settings table in memory, for the manager's folders and its stored switches.</summary>
internal sealed class ManagerSettings : ISettingsService
{
    public Dictionary<string, string> Values { get; } = [];
    public bool IsDirty => false;
    public string? Get(string key) => Values.TryGetValue(key, out string? value) ? value : null;
    public bool? GetAsBool(string key, bool? defaultValue = false) => defaultValue;
    public void Set(string key, string value) => Values[key] = value;
    public void Write() { }
}

[TestClass]
public class CopilotManagerModelTest
{
    private static (CopilotManagerModel Model, ManagerSettings Settings, string Root) Create(Action<string, ManagerSettings>? arrange = null)
    {
        string root = Path.Combine(Path.GetTempPath(), "ixt-copilot-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "skills"));
        Directory.CreateDirectory(Path.Combine(root, "agents"));
        var settings = new ManagerSettings();
        CopilotSettings.WriteDisabledSkills(settings, []);
        settings.Set(CopilotSettings.SkillFoldersKey, StudioSettingsList(Path.Combine(root, "skills")));
        settings.Set(CopilotSettings.AgentFoldersKey, StudioSettingsList(Path.Combine(root, "agents")));
        arrange?.Invoke(root, settings);
        var sessions = new CopilotSessionManager(new Mock<ICopilotRuntime>().Object, new Mock<IGitWorktreeService>().Object, settings);
        return (new CopilotManagerModel(settings, sessions), settings, root);
    }

    private static string StudioSettingsList(string item) => System.Text.Json.JsonSerializer.Serialize(new[] { item });

    /// <summary>Ticks the model until its first read has landed, as the dialog's idle pass does.</summary>
    private static async Task WaitForRows(CopilotManagerModel model)
    {
        for (var i = 0; i < 500 && model.Status.StartsWith("Reading", StringComparison.Ordinal); i++)
        {
            await Task.Delay(10);
            model.Tick();
        }
    }

    private static async Task WaitForChange(CopilotManagerModel model)
    {
        for (var i = 0; i < 500; i++)
        {
            await Task.Delay(10);
            model.Tick();
            if (!model.Status.Contains("…", StringComparison.Ordinal)) return;
        }
    }

    [TestMethod]
    public async Task ListsTheSkillsAndAgentsWithTheirSwitchesAndTheirProblems()
    {
        var (model, _, root) = Create((folder, settings) =>
        {
            Directory.CreateDirectory(Path.Combine(folder, "skills", "tidy"));
            File.WriteAllText(Path.Combine(folder, "skills", "tidy", "SKILL.md"), "---\nname: tidy\ndescription: Tidies code\n---\nDo it.");
            Directory.CreateDirectory(Path.Combine(folder, "skills", "docs"));
            File.WriteAllText(Path.Combine(folder, "skills", "docs", "SKILL.md"), "---\nname: docs\n---\n");
            File.WriteAllText(Path.Combine(folder, "agents", "reviewer.agent.md"), "---\nname: reviewer\ndescription: Reviews\n---\nBody");
            CopilotSettings.WriteDisabledSkills(settings, ["docs"]);
            CopilotSettings.WriteDefaultAgent(settings, "reviewer");
        });
        try
        {
            await WaitForRows(model);

            CopilotManagerRow docs = model.Rows.Single(row => row.Name == "docs");
            CopilotManagerRow tidy = model.Rows.Single(row => row.Name == "tidy");
            CopilotManagerRow reviewer = model.Rows.Single(row => row.Name == "reviewer");
            Assert.IsFalse(docs.Enabled);
            Assert.IsTrue(tidy.Enabled);
            Assert.IsTrue(reviewer.IsDefaultAgent);
            Assert.IsTrue(docs.Problem.Length > 0, "a skill without a description says what is wrong");
            Assert.AreEqual(string.Empty, tidy.Problem);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task ANewSkillIsCreatedFromTheTemplateAndAnInvalidNameIsRefused()
    {
        var (model, _, root) = Create();
        try
        {
            await WaitForRows(model);

            CopilotCreation refused = await model.CreateAsync(CopilotDefinitionKind.Skill, "../escape");
            CopilotCreation created = await model.CreateAsync(CopilotDefinitionKind.Skill, "release-notes");

            Assert.IsNull(refused.Path, "a name that is a path step is never a folder");
            string expected = Path.Combine(root, "skills", "release-notes", "SKILL.md");
            Assert.AreEqual(expected, created.Path);
            StringAssert.Contains(File.ReadAllText(expected), "name: release-notes");
            Assert.AreEqual(0, CopilotAuthoring.Check(File.ReadAllText(expected), CopilotDefinitionKind.Skill).Count, "the template passes its own checks");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task ANewAgentWithoutAnAgentFolderSaysWhereToAddOne()
    {
        var (model, settings, root) = Create();
        try
        {
            settings.Set(CopilotSettings.AgentFoldersKey, "[]");
            await WaitForRows(model);

            CopilotCreation none = await model.CreateAsync(CopilotDefinitionKind.Agent, "planner");

            Assert.IsNull(none.Path);
            StringAssert.Contains(none.Message, "Copilot settings");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task ASpaceOnAnAgentMakesItTheDefaultAndDeleteRemovesOnlyTheSkillsOwnFolder()
    {
        var (model, settings, root) = Create((folder, _) =>
        {
            Directory.CreateDirectory(Path.Combine(folder, "skills", "tidy"));
            File.WriteAllText(Path.Combine(folder, "skills", "tidy", "SKILL.md"), "---\nname: tidy\ndescription: Tidies\n---\nDo it.");
            File.WriteAllText(Path.Combine(folder, "agents", "planner.agent.md"), "---\nname: planner\ndescription: Plans\n---\nBody");
        });
        try
        {
            await WaitForRows(model);

            model.Current = model.Rows.Single(row => row.Name == "planner");
            model.Toggle();
            // This change's status has no "…", so wait for the list read that follows it: a delete asked for earlier is refused.
            string toggled = model.Status;
            for (var i = 0; i < 500 && model.Status == toggled; i++)
            {
                await Task.Delay(10);
                model.Tick();
            }

            Assert.AreEqual("planner", CopilotSettings.Read(settings).DefaultAgent);

            model.Current = model.Rows.Single(row => row.Name == "tidy");
            model.AskDelete();
            Assert.IsTrue(model.IsAsking);
            model.Answer(yes: true);
            await WaitForChange(model);

            Assert.IsFalse(Directory.Exists(Path.Combine(root, "skills", "tidy")), "the skill's folder is removed");
            Assert.IsTrue(File.Exists(Path.Combine(root, "agents", "planner.agent.md")), "the agent is not touched by a skill's delete");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

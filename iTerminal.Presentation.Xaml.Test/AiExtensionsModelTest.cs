using iTerminal.Application.AI;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class AiExtensionsModelTest
{
    private AiExtensionsConfig _config = AiExtensionsConfig.Empty;
    private AiExtensionsConfig _file = AiExtensionsConfig.Empty;
    private bool _corrupt;

    private static readonly string Skills = Path.Combine(Path.GetTempPath(), "skills");

    private AiExtensionsModel Create()
    {
        var store = new Mock<IAiExtensionsStore>();
        store.Setup(s => s.Read()).Returns(() => AiExtensionsConfig.Merge(_file, Copy(_config)));
        store.Setup(s => s.ReadUser()).Returns(() => Copy(_config));
        store.SetupGet(s => s.IsCorrupt).Returns(() => _corrupt);
        store.Setup(s => s.Save(It.IsAny<AiExtensionsConfig>())).Callback<AiExtensionsConfig>(c =>
        {
            _config = c;
            _corrupt = false;
        });
        return new AiExtensionsModel(store.Object, Mock.Of<IAiExtensions>());
    }

    [TestMethod]
    public void Servers_and_folders_are_added_changed_toggled_and_deleted()
    {
        using AiExtensionsModel model = Create();

        Assert.IsNull(model.SaveServer(new AiMcpServer("files", Command: "a"), null));
        Assert.IsNotNull(model.SaveServer(new AiMcpServer("FILES", Command: "b"), null));
        model.SaveFolder($" {Skills} ", null);
        Assert.IsNull(model.SaveServer(new AiMcpServer("files", Command: "c"), _config.Servers[0]));

        Assert.AreEqual("c", _config.Servers.Single().Command);
        Assert.AreEqual(Skills, _config.SkillFolders.Single().Path);

        model.Current = model.Rows[0];
        model.Toggle();
        Assert.IsFalse(_config.Servers.Single().Enabled);

        model.AskDelete();
        model.Answer(false);
        Assert.AreEqual(1, _config.Servers.Count);
        model.AskDelete();
        model.Answer(true);
        Assert.AreEqual(0, _config.Servers.Count);
        Assert.AreEqual(1, model.Rows.Count);
    }

    /// <summary>New instances on every read, as the stored JSON gives.</summary>
    private static AiExtensionsConfig Copy(AiExtensionsConfig config) =>
        System.Text.Json.JsonSerializer.Deserialize<AiExtensionsConfig>(System.Text.Json.JsonSerializer.Serialize(config))!;

    [TestMethod]
    public void A_saved_agent_is_changed_turned_off_and_deleted_and_a_renamed_server_keeps_its_tools_off()
    {
        _config = AiExtensionsConfig.Empty with
        {
            Servers = [new AiMcpServer("files", Command: "a")],
            Agents = [new AiAgentDefinition("mine") { Subagents = ["other"] }],
            States = new Dictionary<string, bool> { [AiExtensionsConfig.ToolKey(AiExtensionsConfig.McpTool("files", "delete"))] = false },
        };
        using AiExtensionsModel model = Create();

        Assert.IsNull(model.SaveServer(model.Rows[0].Server! with { Name = "disk" }, model.Rows[0].Server));
        Assert.IsFalse(_config.IsToolEnabled(AiExtensionsConfig.McpTool("disk", "delete")));

        model.Current = model.Rows.Single(r => r.Agent is not null);
        model.Toggle();
        Assert.IsFalse(_config.Agents.Single().Enabled);
        Assert.IsNull(model.SaveAgent(new AiAgentDefinition("mine", "new"), model.Rows.Single(r => r.Agent is not null).Agent));
        Assert.AreEqual("new", _config.Agents.Single().Description);
        model.Current = model.Rows.Single(r => r.Agent is not null);
        model.AskDelete();
        model.Answer(true);
        Assert.AreEqual(0, _config.Agents.Count);
    }

    [TestMethod]
    public void Agents_are_added_and_entries_of_the_file_are_turned_off_not_deleted()
    {
        _file = AiExtensionsConfig.Empty with { Agents = [new AiAgentDefinition("given", Instructions: "one\ntwo")] };
        using AiExtensionsModel model = Create();

        model.Current = model.Rows.Single();
        model.AskDelete();
        Assert.IsFalse(model.IsAsking);
        model.Toggle();
        Assert.AreEqual(0, _config.Agents.Count);
        Assert.IsFalse(model.Rows.Single().IsEnabled);

        Assert.IsNotNull(model.SaveAgent(new AiAgentDefinition("not a name"), null));
        Assert.IsNull(model.SaveAgent(new AiAgentDefinition("mine"), null));
        model.SaveAgentFolder("relative", null);
        Assert.AreEqual(0, _config.AgentFolders.Count);
        Assert.AreEqual("mine", _config.Agents.Single().Name);

        // Saving a file's agent unchanged keeps its lines.
        var edit = new AiAgentModel(model.Rows.Single(r => r.Name == "given").Agent, model.SaveAgent);
        Assert.IsTrue(edit.Save());
        Assert.AreEqual("one\ntwo", _config.Agents.Single(a => a.Name == "given").Instructions);
    }

    [TestMethod]
    public void An_unreadable_configuration_is_replaced_only_after_a_yes()
    {
        _corrupt = true;
        using AiExtensionsModel model = Create();

        model.SaveFolder(Skills, null);
        Assert.IsTrue(model.IsAsking);
        model.Answer(false);
        Assert.AreEqual(0, _config.SkillFolders.Count);

        model.SaveFolder(Skills, null);
        model.Answer(true);
        Assert.AreEqual(1, _config.SkillFolders.Count);
    }
}

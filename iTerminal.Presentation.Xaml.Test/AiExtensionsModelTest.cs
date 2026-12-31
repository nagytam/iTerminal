using iTerminal.Application.AI;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class AiExtensionsModelTest
{
    private AiExtensionsConfig _config = AiExtensionsConfig.Empty;
    private bool _corrupt;

    private AiExtensionsModel Create()
    {
        var store = new Mock<IAiExtensionsStore>();
        store.Setup(s => s.Read()).Returns(() => _config);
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
        model.SaveFolder(" /skills ", null);
        Assert.IsNull(model.SaveServer(new AiMcpServer("files", Command: "c"), _config.Servers[0]));

        Assert.AreEqual("c", _config.Servers.Single().Command);
        Assert.AreEqual("/skills", _config.SkillFolders.Single().Path);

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

    [TestMethod]
    public void An_unreadable_configuration_is_replaced_only_after_a_yes()
    {
        _corrupt = true;
        using AiExtensionsModel model = Create();

        model.SaveFolder("/skills", null);
        Assert.IsTrue(model.IsAsking);
        model.Answer(false);
        Assert.AreEqual(0, _config.SkillFolders.Count);

        model.SaveFolder("/skills", null);
        model.Answer(true);
        Assert.AreEqual(1, _config.SkillFolders.Count);
    }
}

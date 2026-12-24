using iTerminal.Application.DevelopmentStudio.Copilot.Permissions;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class CopilotPolicyAndSettingsTest
{
    [TestMethod]
    public void ReadsAreApprovedInEveryModeAndTheRestAskOrAreRefused()
    {
        Assert.AreEqual(CopilotPermissionDecision.Approve, CopilotPermissionPolicy.Decide("read", CopilotApprovalMode.Ask));
        Assert.AreEqual(CopilotPermissionDecision.Approve, CopilotPermissionPolicy.Decide("read", CopilotApprovalMode.ReadOnly));
        Assert.AreEqual(CopilotPermissionDecision.Ask, CopilotPermissionPolicy.Decide("write", CopilotApprovalMode.Ask));
        Assert.AreEqual(CopilotPermissionDecision.Ask, CopilotPermissionPolicy.Decide("shell", CopilotApprovalMode.Ask));
        Assert.AreEqual(CopilotPermissionDecision.Deny, CopilotPermissionPolicy.Decide("shell", CopilotApprovalMode.ReadOnly));
        Assert.AreEqual(CopilotPermissionDecision.Deny, CopilotPermissionPolicy.Decide("url", CopilotApprovalMode.ReadOnly));
    }

    [TestMethod]
    public void AMissingSettingTakesItsDefault()
    {
        var settings = new MemorySettings();

        CopilotOptions options = CopilotSettings.Read(settings);

        Assert.AreEqual(string.Empty, options.Model);
        Assert.AreEqual(string.Empty, options.ReasoningEffort);
        Assert.AreEqual(CopilotApprovalMode.Ask, options.ApprovalMode);
        Assert.AreEqual(0, options.SkillFolders.Count);
    }

    [TestMethod]
    public void StoredValuesAreReadAndAnUnknownEffortOrModeFallsBack()
    {
        var settings = new MemorySettings();
        settings.Set(CopilotSettings.ModelKey, "gpt-x");
        settings.Set(CopilotSettings.ReasoningEffortKey, "turbo");
        settings.Set(CopilotSettings.ApprovalModeKey, "ReadOnly");
        settings.Set(CopilotSettings.SkillFoldersKey, "[\"C:\\\\skills\"]");
        settings.Set(CopilotSettings.AgentFoldersKey, "not json");

        CopilotOptions options = CopilotSettings.Read(settings);

        Assert.AreEqual("gpt-x", options.Model);
        Assert.AreEqual(string.Empty, options.ReasoningEffort, "an effort that is not offered is the default");
        Assert.AreEqual(CopilotApprovalMode.ReadOnly, options.ApprovalMode);
        CollectionAssert.AreEqual(new[] { "C:\\skills" }, options.SkillFolders.ToArray());
        Assert.AreEqual(0, options.AgentFolders.Count, "a damaged list is read as empty, as the studio does");
    }

    [TestMethod]
    public void TheModelProviderFollowsTheAiChatByDefaultAndReadsTheEndpointSettings()
    {
        var settings = new MemorySettings();
        Assert.AreEqual(CopilotProvider.FollowAiChat, CopilotSettings.Read(settings).Provider);

        settings.Set(CopilotSettings.ProviderKey, "OpenAiCompatible");
        settings.Set(CopilotSettings.BaseUrlKey, "http://localhost:11434/v1/");
        settings.Set(CopilotSettings.ApiKeyEnvVarKey, "OLLAMA_API_KEY");
        CopilotOptions options = CopilotSettings.Read(settings);

        Assert.AreEqual(CopilotProvider.OpenAiCompatible, options.Provider);
        Assert.AreEqual("http://localhost:11434/v1/", options.BaseUrl);
        Assert.AreEqual("OLLAMA_API_KEY", options.ApiKeyEnvVar);
    }

    [TestMethod]
    public void AnUnknownProviderFallsBackToFollowingTheAiChat()
    {
        var settings = new MemorySettings();
        settings.Set(CopilotSettings.ProviderKey, "Anthropic");

        Assert.AreEqual(CopilotProvider.FollowAiChat, CopilotSettings.Read(settings).Provider);
    }
}

[TestClass]
public class CopilotSkillAndAgentSettingsTest
{
    [TestMethod]
    public void DisabledSkillsAndTheDefaultAgentAreReadAndStored()
    {
        var settings = new MemorySettings();
        CopilotSettings.WriteDisabledSkills(settings, ["tidy", "Tidy", "docs"]);
        CopilotSettings.WriteDefaultAgent(settings, "  reviewer ");

        CopilotOptions options = CopilotSettings.Read(settings);

        CollectionAssert.AreEqual(new[] { "docs", "tidy" }, options.Disabled.ToArray(), "names are kept once, in order");
        Assert.AreEqual("reviewer", options.DefaultAgent);
        Assert.AreEqual(0, CopilotSettings.Read(new MemorySettings()).Disabled.Count, "a missing list is empty");
    }
}

using iTerminal.Application.Services;
using iTerminal.Application.DevelopmentStudio.Copilot.Permissions;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Settings;

/// <summary>Where the Copilot agent's model comes from: the AI chat's endpoint, the GitHub Copilot account, or an OpenAI-compatible endpoint.</summary>
public enum CopilotProvider
{
    /// <summary>
    /// The default: the AI chat's connection when the AI chat runs on Ollama (the same local model, with no setting to make), otherwise the
    /// GitHub Copilot account.
    /// </summary>
    FollowAiChat,

    /// <summary>The GitHub Copilot account the CLI is signed in to.</summary>
    GitHubAccount,

    /// <summary>An OpenAI-compatible endpoint (<c>/v1</c> chat completions), bring-your-own-key through the SDK's provider setting.</summary>
    OpenAiCompatible,
}

/// <summary>The Copilot settings of the studio, as one value. A session reads them when it starts; a change applies to the next session.</summary>
/// <param name="Model">The model name; empty for the runtime's default (with an OpenAI-compatible endpoint: the AI chat's model).</param>
/// <param name="ReasoningEffort">The reasoning effort (<c>low</c>, <c>medium</c>, <c>high</c>); empty for the model's default.</param>
/// <param name="CliPath">The path of the Copilot CLI; empty to start <c>copilot</c> from the PATH.</param>
/// <param name="SkillFolders">Folders holding skills: each sub-folder with a <c>SKILL.md</c> is a skill.</param>
/// <param name="AgentFolders">Folders holding custom agents: each <c>*.agent.md</c> file is an agent.</param>
/// <param name="ApprovalMode">How the agent's actions other than reads are approved.</param>
/// <param name="Provider">Where the model comes from.</param>
/// <param name="BaseUrl">The endpoint of the OpenAI-compatible provider; empty to use the AI chat's endpoint (<c>AI:ApiBaseUrl</c>).</param>
/// <param name="ApiKeyEnvVar">The environment variable holding the endpoint's key; empty to use the AI chat's when the endpoint is the AI chat's too.</param>
/// <param name="DisabledSkills">The names of the skills that are turned off; every other skill the folders hold is on.</param>
/// <param name="DefaultAgent">The custom agent new sessions work as; empty for the runtime's default agent.</param>
public sealed record CopilotOptions(
    string Model,
    string ReasoningEffort,
    string CliPath,
    IReadOnlyList<string> SkillFolders,
    IReadOnlyList<string> AgentFolders,
    CopilotApprovalMode ApprovalMode,
    CopilotProvider Provider = CopilotProvider.FollowAiChat,
    string BaseUrl = "",
    string ApiKeyEnvVar = "",
    IReadOnlyList<string>? DisabledSkills = null,
    string DefaultAgent = "")
{
    /// <summary>The options when nothing is set: the default model, the CLI on the PATH, no folders, and approval asked for each action.</summary>
    public static CopilotOptions Defaults { get; } = new(string.Empty, string.Empty, string.Empty, [], [], CopilotApprovalMode.Ask, CopilotProvider.FollowAiChat);

    /// <summary>The skills that are turned off, never null.</summary>
    public IReadOnlyList<string> Disabled => DisabledSkills ?? [];
}

/// <summary>The keys the Copilot settings are kept under, and how they are read. The keys are not reserved (they do not start with <c>__</c>).</summary>
public static class CopilotSettings
{
    public const string ModelKey = "DevelopmentStudio.Copilot.Model";
    public const string ReasoningEffortKey = "DevelopmentStudio.Copilot.ReasoningEffort";
    public const string CliPathKey = "DevelopmentStudio.Copilot.CliPath";
    public const string SkillFoldersKey = "DevelopmentStudio.Copilot.SkillFolders";
    public const string AgentFoldersKey = "DevelopmentStudio.Copilot.AgentFolders";
    public const string ApprovalModeKey = "DevelopmentStudio.Copilot.ApprovalMode";
    public const string ProviderKey = "DevelopmentStudio.Copilot.Provider";
    public const string BaseUrlKey = "DevelopmentStudio.Copilot.BaseUrl";
    public const string ApiKeyEnvVarKey = "DevelopmentStudio.Copilot.ApiKeyEnvVar";
    public const string DisabledSkillsKey = "DevelopmentStudio.Copilot.DisabledSkills";
    public const string DefaultAgentKey = "DevelopmentStudio.Copilot.DefaultAgent";

    /// <summary>The efforts the settings offer; an empty effort leaves the choice to the model.</summary>
    public static IReadOnlyList<string> ReasoningEfforts { get; } = ["", "low", "medium", "high"];

    /// <summary>Reads every Copilot setting; a missing or unknown value takes its default.</summary>
    public static CopilotOptions Read(ISettingsService settings) => new(
        Model: settings.Get(ModelKey) ?? string.Empty,
        ReasoningEffort: ReadEffort(settings.Get(ReasoningEffortKey)),
        CliPath: settings.Get(CliPathKey) ?? string.Empty,
        SkillFolders: StudioSettings.DecodeList(settings.Get(SkillFoldersKey)),
        AgentFolders: StudioSettings.DecodeList(settings.Get(AgentFoldersKey)),
        ApprovalMode: Enum.TryParse(settings.Get(ApprovalModeKey), out CopilotApprovalMode mode) && Enum.IsDefined(mode) ? mode : CopilotApprovalMode.Ask,
        Provider: Enum.TryParse(settings.Get(ProviderKey), out CopilotProvider provider) && Enum.IsDefined(provider) ? provider : CopilotProvider.FollowAiChat,
        BaseUrl: settings.Get(BaseUrlKey) ?? string.Empty,
        ApiKeyEnvVar: settings.Get(ApiKeyEnvVarKey) ?? string.Empty,
        DisabledSkills: StudioSettings.DecodeList(settings.Get(DisabledSkillsKey)),
        DefaultAgent: settings.Get(DefaultAgentKey) ?? string.Empty);

    /// <summary>Stores the skills that are turned off, as the next session reads them.</summary>
    public static void WriteDisabledSkills(ISettingsService settings, IEnumerable<string> names)
    {
        settings.Set(DisabledSkillsKey, StudioSettings.EncodeList(names.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name, StringComparer.OrdinalIgnoreCase)));
        settings.Write();
    }

    /// <summary>Stores the custom agent new sessions work as; an empty name keeps the runtime's default.</summary>
    public static void WriteDefaultAgent(ISettingsService settings, string name)
    {
        settings.Set(DefaultAgentKey, name.Trim());
        settings.Write();
    }

    /// <summary>The effort stored, when it is one of <see cref="ReasoningEfforts"/>; otherwise none.</summary>
    public static string ReadEffort(string? stored) => ReasoningEfforts.Contains(stored ?? string.Empty) ? stored ?? string.Empty : string.Empty;
}

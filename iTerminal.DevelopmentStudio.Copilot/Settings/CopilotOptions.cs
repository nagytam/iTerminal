using iTerminal.Core.Services;
using iTerminal.DevelopmentStudio.Copilot.Permissions;
using iTerminal.DevelopmentStudio.Services;

namespace iTerminal.DevelopmentStudio.Copilot.Settings;

/// <summary>The Copilot settings of the studio, as one value. A session reads them when it starts; a change applies to the next session.</summary>
/// <param name="Model">The model name; empty for the runtime's default.</param>
/// <param name="ReasoningEffort">The reasoning effort (<c>low</c>, <c>medium</c>, <c>high</c>); empty for the model's default.</param>
/// <param name="CliPath">The path of the Copilot CLI; empty to start <c>copilot</c> from the PATH.</param>
/// <param name="SkillFolders">Folders holding skills: each sub-folder with a <c>SKILL.md</c> is a skill.</param>
/// <param name="AgentFolders">Folders holding custom agents: each <c>*.agent.md</c> file is an agent.</param>
/// <param name="ApprovalMode">How the agent's actions other than reads are approved.</param>
public sealed record CopilotOptions(
    string Model,
    string ReasoningEffort,
    string CliPath,
    IReadOnlyList<string> SkillFolders,
    IReadOnlyList<string> AgentFolders,
    CopilotApprovalMode ApprovalMode)
{
    /// <summary>The options when nothing is set: the default model, the CLI on the PATH, no folders, and approval asked for each action.</summary>
    public static CopilotOptions Defaults { get; } = new(string.Empty, string.Empty, string.Empty, [], [], CopilotApprovalMode.Ask);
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

    /// <summary>The efforts the settings offer; an empty effort leaves the choice to the model.</summary>
    public static IReadOnlyList<string> ReasoningEfforts { get; } = ["", "low", "medium", "high"];

    /// <summary>Reads every Copilot setting; a missing or unknown value takes its default.</summary>
    public static CopilotOptions Read(ISettingsService settings) => new(
        Model: settings.Get(ModelKey) ?? string.Empty,
        ReasoningEffort: ReadEffort(settings.Get(ReasoningEffortKey)),
        CliPath: settings.Get(CliPathKey) ?? string.Empty,
        SkillFolders: StudioSettings.DecodeList(settings.Get(SkillFoldersKey)),
        AgentFolders: StudioSettings.DecodeList(settings.Get(AgentFoldersKey)),
        ApprovalMode: Enum.TryParse(settings.Get(ApprovalModeKey), out CopilotApprovalMode mode) && Enum.IsDefined(mode) ? mode : CopilotApprovalMode.Ask);

    /// <summary>The effort stored, when it is one of <see cref="ReasoningEfforts"/>; otherwise none.</summary>
    public static string ReadEffort(string? stored) => ReasoningEfforts.Contains(stored ?? string.Empty) ? stored ?? string.Empty : string.Empty;
}

using System.Text.Json;
using iTerminal.Application.AI;
using iTerminal.Application.Services;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Keeps the person's own AI configuration as one JSON value in the settings, over the defaults of <c>appSettings.json</c>.
/// </summary>
public sealed class AiExtensionsStore(ISettingsService settings, AiExtensionsFile? file = null) : IAiExtensionsStore
{
    public const string SettingsKey = "AI.Extensions";

    public bool IsCorrupt => Parse() is (_, true);

    public AiExtensionsConfig Read() => AiExtensionsConfig.Merge(Defaults, ReadUser());

    public AiExtensionsConfig ReadUser() => Parse().Config;

    public AiExtensionsConfig Defaults => file?.Config ?? AiExtensionsConfig.Empty;

    public IReadOnlyList<string> Problems => file?.Problems ?? [];

    public void Save(AiExtensionsConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        settings.Set(SettingsKey, JsonSerializer.Serialize(config));
        settings.Write();
    }

    private (AiExtensionsConfig Config, bool Corrupt) Parse()
    {
        string? stored = settings.Get(SettingsKey);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return (AiExtensionsConfig.Empty, false);
        }

        try
        {
            AiExtensionsConfig? config = JsonSerializer.Deserialize<AiExtensionsConfig>(stored);
            if (config?.Servers is null || config.SkillFolders is null
                || config.Servers.Any(server => server?.Name is null) || config.SkillFolders.Any(folder => folder?.Path is null)
                || config.AgentFolders is null || config.AgentFolders.Any(folder => folder?.Path is null)
                || config.Agents is null || config.Agents.Any(agent => agent?.Name is null || agent.Subagents is null) || config.States is null)
            {
                return (AiExtensionsConfig.Empty, true);
            }

            return (config, false);
        }
        catch (JsonException)
        {
            return (AiExtensionsConfig.Empty, true);
        }
    }
}

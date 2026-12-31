using System.Text.Json;
using iTerminal.Application.AI;
using iTerminal.Application.Services;

namespace iTerminal.Infrastructure.AI;

/// <summary>Keeps the MCP servers and skill folders as one JSON value in the settings.</summary>
public sealed class AiExtensionsStore(ISettingsService settings) : IAiExtensionsStore
{
    public const string SettingsKey = "AI.Extensions";

    public bool IsCorrupt => Parse() is (_, true);

    public AiExtensionsConfig Read() => Parse().Config;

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
                || config.Servers.Any(server => server?.Name is null) || config.SkillFolders.Any(folder => folder?.Path is null))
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

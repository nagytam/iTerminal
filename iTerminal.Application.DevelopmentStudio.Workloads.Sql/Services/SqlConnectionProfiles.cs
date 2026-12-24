using System.Text.Json;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>The saved connections as the settings table keeps them: one JSON list. A damaged value reads as no connections.</summary>
public static class SqlConnectionProfiles
{
    /// <summary>The settings key the connections are saved under.</summary>
    public const string SettingsKey = "DevelopmentStudio.SqlConnections";

    public static string Encode(IEnumerable<SqlConnectionProfile> profiles) => JsonSerializer.Serialize(profiles.ToList());

    public static IReadOnlyList<SqlConnectionProfile> Decode(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<SqlConnectionProfile>>(text) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}

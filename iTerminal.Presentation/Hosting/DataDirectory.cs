using iTerminal.Application.Hosting;
using Microsoft.Extensions.Configuration;

namespace iTerminal.Presentation.Hosting;

/// <summary>The data folder every AddXxx that stores files reads: the database, the vault keys and the playlists.</summary>
public static class DataDirectory
{
    /// <summary>
    /// Configuration key naming the folder that holds the database. Unset in production, where the
    /// database lives under <c>%APPDATA%/iTerminal</c>; the end-to-end tests point it at a temporary
    /// folder so a test run never reads or rewrites the user's own settings.
    /// </summary>
    public const string ConfigurationKey = "DataDirectory";

    /// <summary>The <see cref="ConfigurationKey"/> setting when it is set, otherwise the user's iTerminal folder.</summary>
    public static string Resolve(IConfiguration? configuration) =>
        configuration?[ConfigurationKey] is { Length: > 0 } configuredDirectory
            ? configuredDirectory
            : Path.Combine(ApplicationInfo.UserDataRoot(), "iTerminal");
}

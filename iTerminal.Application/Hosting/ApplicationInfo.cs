using System.Reflection;

namespace iTerminal.Application.Hosting;

/// <summary>The name and version the app shows: "iTerminal BETA 0.0.0.42".</summary>
public static class ApplicationInfo
{
    public static string Version { get; } = ReadVersion();

    public const string Name = "iTerminal BETA";

    /// <summary>
    /// The folder the app's own data folder goes under: <c>%APPDATA%</c> on Windows,
    /// <c>~/Library/Application Support</c> on macOS, <c>$XDG_CONFIG_HOME</c> or <c>~/.config</c> elsewhere — created if it is not
    /// there. Asked for without that, .NET answers with an <em>empty string</em> on a Linux account that has no
    /// <c>~/.config</c> yet, and "iTerminal" under an empty string is a folder in whatever
    /// directory the app was started from: the database, the vault keys and the playlists landed
    /// in the user's working directory, a new set in every folder the app was run in.
    /// The macOS folder is spelled out rather than asked for, so it does not depend on what the runtime maps the answer to.
    /// </summary>
    public static string UserDataRoot()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create);
        }

        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support");
        Directory.CreateDirectory(root);
        return root;
    }

    public static string Title => $"{Name} {Version}";

    private static string ReadVersion()
    {
        Assembly assembly = Assembly.GetEntryAssembly() ?? typeof(ApplicationInfo).Assembly;
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            // The SDK appends "+<commit hash>" to the informational version.
            int plus = informational.IndexOf('+');
            return plus >= 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString() ?? "0.0.0.0";
    }
}

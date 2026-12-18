using System.Reflection;
using System.Runtime.InteropServices;
using iConsole.Localization;
using iTerminal.Application.Services.Updates;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The About box: the product, its motto and what runs it.</summary>
public sealed class AboutModel
{
    public string Product => "iTerminal BETA";

    public string Motto => UiText.Get("Splash.Motto", "Swiss Army Terminal Knife");

    public string Copyright => "Copyright (C) Tamas Nagy, 2024-2026";

    public string Tagline => UiText.Get("About.Tagline", "A keyboard-driven file manager and terminal for the console.");

    public string Hint => UiText.Get("About.Hint", "F1 on a file panel lists its keys; the hot key bar shows the rest.");

    public string Close => UiText.Get("Hint.Part.EscClose", "Esc:close");

    public IReadOnlyList<(string Key, string Value)> Details =>
    [
        (UiText.Get("About.Version", "Version"), Version),
        // The user interface this build runs: the XAML app says so, so a build can be told from the original's at a glance.
        (UiText.Get("About.Interface", "Interface"), "XAML"),
        (UiText.Get("About.Runtime", "Runtime"), RuntimeInformation.FrameworkDescription),
        (UiText.Get("About.System", "System"), RuntimeInformation.OSDescription),
        (UiText.Get("About.Release", "Release"), PortableInstall.IsPortable(AppContext.BaseDirectory)
            ? UiText.Get("About.ReleasePortable", "Portable")
            : UiText.Get("About.ReleasePackage", "Package")),
    ];

    /// <summary>The version of the running app, as the build stamped it.</summary>
    private static string Version
    {
        get
        {
            var assembly = Assembly.GetEntryAssembly() ?? typeof(AboutModel).Assembly;
            var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informational))
            {
                // Without the "+<commit hash>" the SDK appends.
                var plus = informational.IndexOf('+');
                return plus > 0 ? informational[..plus] : informational;
            }
            return assembly.GetName().Version?.ToString() ?? "unknown";
        }
    }
}

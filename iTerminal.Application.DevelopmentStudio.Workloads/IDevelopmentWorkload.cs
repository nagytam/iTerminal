using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads;

/// <summary>
/// The choices a toolchain is made with: the .NET host of the item's SDK (null for the <c>dotnet</c> on the PATH), the build
/// configuration, and the JDK Java builds and runs use (null for the one on the PATH).
/// </summary>
public sealed record WorkloadSettings(string? DotNetHost = null, BuildConfiguration Configuration = BuildConfiguration.Debug, string? JavaHome = null)
{
    /// <summary>The settings a toolchain has when the studio makes none: the tools on the PATH, and a Debug build.</summary>
    public static WorkloadSettings Default { get; } = new();
}

/// <summary>
/// A language the Development studio works with, as one unit: its label in the explorer and the messages, and the toolchain
/// that builds, runs, tests, cleans, analyses, profiles and debugs its items. Each workload lives in its own namespace
/// (<c>Workloads.DotNet</c>, <c>Workloads.Python</c>, <c>Workloads.Java</c>, <c>Workloads.PowerShell</c>, <c>Workloads.Rust</c>), with the classes
/// that only that language needs.
/// </summary>
public interface IDevelopmentWorkload
{
    DevelopmentLanguage Language { get; }

    /// <summary>The name of the language as the explorer and the messages show it.</summary>
    string Label { get; }

    /// <summary>The toolchain of the language, made with the studio's choices.</summary>
    IDevelopmentToolchain CreateToolchain(WorkloadSettings settings);
}

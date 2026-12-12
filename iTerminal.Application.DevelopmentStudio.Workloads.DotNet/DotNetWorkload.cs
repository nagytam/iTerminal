using System.Text.Json.Nodes;
using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet;

/// <summary>.NET: the <c>dotnet</c> CLI for build, run, clean and test; netcoredbg for debugging.</summary>
public sealed class DotNetToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.DotNet;

    /// <summary>The <c>dotnet</c> host, or the <c>DOTNET</c> host the user chose; the Development Studio uses the one on the PATH.</summary>
    public string Host { get; init; } = "dotnet";

    /// <summary>The debugger that speaks DAP: netcoredbg, on the PATH.</summary>
    public string Debugger { get; init; } = "netcoredbg";

    /// <summary>The configuration every command passes to <c>dotnet</c> with <c>-c</c>. Release has no debugger (see <see cref="PlanDebug"/>).</summary>
    public BuildConfiguration Configuration { get; init; } = BuildConfiguration.Debug;

    /// <summary>
    /// The NuGet package restore of the item, the step the background run takes before its build. <c>dotnet restore</c> has no
    /// <c>-c</c> switch (MSBuild rejects it as an unknown switch), so the configuration goes in as the MSBuild property instead.
    /// </summary>
    public ProcessCommand Restore(DevelopmentProject project) =>
        new(Host, ["restore", project.Path, $"-p:Configuration={Configuration}"], project.Directory);

    public ProcessCommand Build(DevelopmentProject project) => Dotnet(project, "build", project.Path);

    /// <summary>
    /// The build after the background restore: <c>--no-restore</c>, so the solution is not restored a second time. <c>BuildsInstaller=false</c>
    /// keeps the installer project (<c>iTerminal.Installer.wixproj</c>) from running its self-contained Release publish on every
    /// background build; a project that does not read the property is not affected.
    /// </summary>
    public ProcessCommand BuildAfterRestore(DevelopmentProject project) => Dotnet(project, "build", project.Path, "--no-restore", "-p:BuildsInstaller=false");

    public ProcessCommand? Run(DevelopmentProject project) =>
        project.Kind == DevelopmentProjectKind.DotNetProject ? Dotnet(project, "run", "--project", project.Path) : null;

    /// <summary>
    /// The tests, with one line per test at normal verbosity, so the Test Explorer can colour each spec by its result. The summary
    /// lines are printed at every verbosity, so the totals are not affected.
    /// </summary>
    public ProcessCommand Test(DevelopmentProject project) => Dotnet(project, "test", project.Path, "--logger", "console;verbosity=normal");

    /// <summary>The VSTest names of the tests, from the build the background run has just made (<c>--no-build</c>).</summary>
    public ProcessCommand ListTests(DevelopmentProject project) => Dotnet(project, "test", project.Path, "--no-build", "--list-tests");

    /// <summary>The tests after the background build: <c>--no-build --no-restore</c>, so the solution is neither rebuilt nor restored again.</summary>
    public ProcessCommand TestAfterBuild(DevelopmentProject project) =>
        Dotnet(project, "test", project.Path, "--no-build", "--no-restore", "--logger", "console;verbosity=normal");

    public ProcessCommand Clean(DevelopmentProject project) => Dotnet(project, "clean", project.Path);

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project) => [];

    /// <summary>
    /// A build with the IDE and the CA analyzers on (<c>EnforceCodeStyleInBuild</c>, the recommended CA set). <c>--no-incremental</c>
    /// makes the compiler run the analyzers again, since an up-to-date build prints none of their findings.
    /// </summary>
    public ProcessCommand? Analyze(DevelopmentProject project) =>
        Dotnet(project, "build", project.Path, "--no-incremental", "-p:EnforceCodeStyleInBuild=true", "-p:AnalysisLevel=latest-recommended");

    /// <summary>The tests under coverlet's collector (<c>XPlat Code Coverage</c>), which writes a Cobertura report under the results folder.</summary>
    public IReadOnlyList<ProcessCommand> Coverage(DevelopmentProject project, string resultsFolder) =>
        [Dotnet(project, "test", project.Path, "--collect:XPlat Code Coverage", "--results-directory", resultsFolder)];

    /// <summary>
    /// The plan to debug the program. The Release configuration has none: debugging is disabled there, so only a Run (Ctrl+F5) starts it.
    /// </summary>
    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests)
    {
        if (Configuration == BuildConfiguration.Release) return null;
        if (project.Kind != DevelopmentProjectKind.DotNetProject || builtAssembly is null || debugTests) return null;
        return new DebugPlan(Debugger, ["--interpreter=vscode"], new JsonObject
        {
            ["type"] = "coreclr",
            ["request"] = "launch",
            ["program"] = builtAssembly,
            ["cwd"] = project.Directory,
            ["args"] = new JsonArray(),
            ["stopAtEntry"] = false,
            ["console"] = "internalConsole",
        });
    }

    public string? FindBuiltAssembly(DevelopmentProject project)
    {
        if (project.Kind != DevelopmentProjectKind.DotNetProject) return null;
        string debugFolder = Path.Combine(project.Directory, "bin", Configuration.ToString());
        if (!Directory.Exists(debugFolder)) return null;
        string assemblyName = project.Name + ".dll";
        try
        {
            return Directory.EnumerateFiles(debugFolder, assemblyName, SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>A <c>dotnet</c> command in the chosen configuration (<c>-c Debug</c> or <c>-c Release</c>).</summary>
    private ProcessCommand Dotnet(DevelopmentProject project, params string[] arguments) =>
        new(Host, [.. arguments, "-c", Configuration.ToString()], project.Directory);
}

/// <summary>The .NET workload: the <c>dotnet</c> CLI, and netcoredbg for debugging.</summary>
public sealed class DotNetWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.DotNet;

    public string Label => "C#";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) =>
        new DotNetToolchain { Host = settings.DotNetHost ?? "dotnet", Configuration = settings.Configuration };
}

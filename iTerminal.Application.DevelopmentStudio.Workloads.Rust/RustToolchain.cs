using System.Text.Json.Nodes;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Rust;

/// <summary>
/// Rust. A Cargo package (its <c>Cargo.toml</c>) is built, run, tested and cleaned with cargo; its analysis is
/// <c>cargo clippy</c>, its coverage <c>cargo llvm-cov</c> (a Cobertura report), and its debugger <c>lldb-dap</c> on the binary
/// of the last debug build. A single <c>.rs</c> file is compiled with <c>rustc</c> into <see cref="ScriptFolderName"/> beside it,
/// and that folder is its cache. rustc has no one command that compiles and runs a file, so a single file's run starts the binary
/// the last build left: build the file first. A single file has no test run and no coverage here.
/// </summary>
public sealed class RustToolchain : IDevelopmentToolchain
{
    /// <summary>The folder beside a single file that holds its compiled binary.</summary>
    public const string ScriptFolderName = ".iterminal-rust";

    /// <summary>The edition a single file is compiled with (rustc's own default is 2015, which a current program is not written in).</summary>
    public const string ScriptEdition = "2024";

    /// <summary>Cargo's short diagnostics: one <c>file:line:column: error[code]: message</c> line each, which the build's Error List reads.</summary>
    private const string MessageFormat = "--message-format=short";

    public DevelopmentLanguage Language => DevelopmentLanguage.Rust;

    /// <summary>The cargo on the PATH.</summary>
    public string Cargo { get; init; } = "cargo";

    /// <summary>The rustc on the PATH, for a single file.</summary>
    public string Rustc { get; init; } = "rustc";

    /// <summary>The debug adapter (LLVM's <c>lldb-dap</c>, which speaks the Debug Adapter Protocol on its standard input and output).</summary>
    public string DebugAdapter { get; init; } = "lldb-dap";

    /// <summary>Whether the commands build with <c>--release</c> (and <c>-O</c> for a single file). The debugger has no release build.</summary>
    public bool Release { get; init; }

    public ProcessCommand Build(DevelopmentProject project)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return CargoCommand(project, ["build", .. ProfileArguments(), MessageFormat]);

        // rustc does not create the folder its output goes to, so it is made here, when the command is made.
        Directory.CreateDirectory(ScriptFolder(project));
        return new ProcessCommand(Rustc, ["--edition", ScriptEdition, Release ? "-O" : "-g", "-o", ScriptBinary(project), project.Path], project.Directory);
    }

    public ProcessCommand? Run(DevelopmentProject project) => project.Kind == DevelopmentProjectKind.Script
        ? new ProcessCommand(ScriptBinary(project), [], project.Directory)
        : CargoCommand(project, ["run", .. ProfileArguments(), MessageFormat]);

    public ProcessCommand? Test(DevelopmentProject project) =>
        project.Kind == DevelopmentProjectKind.Script ? null : CargoCommand(project, ["test", .. ProfileArguments(), MessageFormat]);

    /// <summary>The tests by name, without running them (<c>cargo test -- --list</c>), after a build.</summary>
    public ProcessCommand? ListTests(DevelopmentProject project) =>
        project.Kind == DevelopmentProjectKind.Script ? null : CargoCommand(project, ["test", .. ProfileArguments(), "--", "--list"]);

    public ProcessCommand? Clean(DevelopmentProject project) =>
        project.Kind == DevelopmentProjectKind.Script ? null : CargoCommand(project, ["clean"]);

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return [];
        string folder = ScriptFolder(project);
        return Directory.Exists(folder) ? [folder] : [];
    }

    /// <summary>The package's coverage with <c>cargo llvm-cov</c>, which runs the tests and writes a Cobertura report to the results folder.</summary>
    public IReadOnlyList<ProcessCommand> Coverage(DevelopmentProject project, string resultsFolder)
    {
        if (project.Kind == DevelopmentProjectKind.Script) return [];
        return [CargoCommand(project, ["llvm-cov", "--cobertura", "--output-path", Path.Combine(resultsFolder, "coverage.cobertura.xml")])];
    }

    /// <summary>The package's lints with <c>cargo clippy</c>. A single file has no analysis here.</summary>
    public ProcessCommand? Analyze(DevelopmentProject project) =>
        project.Kind == DevelopmentProjectKind.Script ? null : CargoCommand(project, ["clippy", .. ProfileArguments(), MessageFormat]);

    /// <summary>
    /// The debugger starts the binary of the build (see <see cref="FindBuiltAssembly"/>) under lldb-dap. A test run has no debugger
    /// here: its binary is built with a hash in its name, which a plain build does not say.
    /// </summary>
    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests)
    {
        if (debugTests || builtAssembly is null) return null;
        var launch = new JsonObject
        {
            ["name"] = project.Name,
            ["type"] = "lldb",
            ["request"] = "launch",
            ["program"] = builtAssembly,
            ["args"] = new JsonArray(),
            ["cwd"] = project.Directory,
            ["stopOnEntry"] = false,
        };
        return new DebugPlan(DebugAdapter, [], launch);
    }

    /// <summary>
    /// The binary of the last build, or null when there is none: the single file's binary, or the package's first binary target
    /// (or the package name) in the <c>target</c> folder. A package in a workspace has the workspace's <c>target</c> folder, so the
    /// nearest ancestor with the binary is taken.
    /// </summary>
    public string? FindBuiltAssembly(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script)
        {
            string binary = ScriptBinary(project);
            return File.Exists(binary) ? binary : null;
        }

        CargoManifest manifest = CargoManifest.Parse(ReadText(project.Path));
        string? name = manifest.BinaryNames.FirstOrDefault() ?? manifest.PackageName;
        if (name is not { Length: > 0 }) return null;
        string file = name + ExecutableSuffix;
        string profile = Release ? "release" : "debug";
        for (string? folder = project.Directory; !string.IsNullOrEmpty(folder); folder = Path.GetDirectoryName(folder))
        {
            string candidate = Path.Combine(folder, "target", profile, file);
            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    private IReadOnlyList<string> ProfileArguments() => Release ? ["--release"] : [];

    /// <summary>The folder beside the file that holds its binary (<see cref="ScriptFolderName"/>).</summary>
    private static string ScriptFolder(DevelopmentProject project) => Path.Combine(project.Directory, ScriptFolderName);

    private static string ScriptBinary(DevelopmentProject project) =>
        Path.Combine(ScriptFolder(project), Path.GetFileNameWithoutExtension(project.Path) + ExecutableSuffix);

    /// <summary>The suffix of an executable on this system: <c>.exe</c> on Windows, none elsewhere.</summary>
    private static string ExecutableSuffix => OperatingSystem.IsWindows() ? ".exe" : string.Empty;

    private ProcessCommand CargoCommand(DevelopmentProject project, IReadOnlyList<string> arguments) => new(Cargo, arguments, project.Directory);

    private static string ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }
}

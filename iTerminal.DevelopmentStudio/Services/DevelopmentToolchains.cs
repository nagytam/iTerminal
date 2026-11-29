using System.Text.RegularExpressions;
using System.Text.Json.Nodes;
using iTerminal.DevelopmentStudio.Model;

namespace iTerminal.DevelopmentStudio.Services;

/// <summary>The toolchain of each language, looked up by the item's language.</summary>
public sealed class DevelopmentToolchains
{
    private readonly Dictionary<DevelopmentLanguage, IDevelopmentToolchain> _byLanguage;

    public DevelopmentToolchains()
        : this([new DotNetToolchain(), new PythonToolchain(), new PowerShellToolchain(), new JavaToolchain()])
    {
    }

    public DevelopmentToolchains(IEnumerable<IDevelopmentToolchain> toolchains)
    {
        _byLanguage = toolchains.ToDictionary(t => t.Language);
    }

    public IDevelopmentToolchain For(DevelopmentLanguage language) => _byLanguage[language];

    public IDevelopmentToolchain For(DevelopmentProject project) => For(project.Language);
}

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

    public ProcessCommand Build(DevelopmentProject project) => Dotnet(project, "build", project.Path);

    public ProcessCommand? Run(DevelopmentProject project) =>
        project.Kind == DevelopmentProjectKind.DotNetProject ? Dotnet(project, "run", "--project", project.Path) : null;

    /// <summary>
    /// The tests, with one line per test at normal verbosity, so the Test Explorer can colour each spec by its result. The summary
    /// lines are printed at every verbosity, so the totals are not affected.
    /// </summary>
    public ProcessCommand Test(DevelopmentProject project) => Dotnet(project, "test", project.Path, "--logger", "console;verbosity=normal");

    /// <summary>The VSTest names of the tests, from the build the background run has just made (<c>--no-build</c>).</summary>
    public ProcessCommand ListTests(DevelopmentProject project) => Dotnet(project, "test", project.Path, "--no-build", "--list-tests");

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

/// <summary>Python: <c>python</c> runs scripts, <c>py_compile</c> is the build, <c>pytest</c> runs tests, debugpy debugs.</summary>
public sealed class PythonToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Python;

    /// <summary>The interpreter: <c>python</c> on Windows, <c>python3</c> elsewhere.</summary>
    public string Interpreter { get; init; } = OperatingSystem.IsWindows() ? "python" : "python3";

    public ProcessCommand Build(DevelopmentProject project) => Python(project, "-m", "py_compile", project.Path);

    public ProcessCommand Run(DevelopmentProject project) => Python(project, project.Path);

    public ProcessCommand Test(DevelopmentProject project) => Python(project, "-m", "pytest", "-q", project.Path);

    public ProcessCommand? Clean(DevelopmentProject project) => null;

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project)
    {
        var folders = new List<string>();
        foreach (string name in new[] { "__pycache__", ".pytest_cache" })
        {
            string top = Path.Combine(project.Directory, name);
            if (Directory.Exists(top)) folders.Add(top);
            foreach (string sub in SafeSubfolders(project.Directory))
            {
                string nested = Path.Combine(sub, name);
                if (Directory.Exists(nested)) folders.Add(nested);
            }
        }

        return folders;
    }

    /// <summary>coverage.py runs the test file (or the script) and <c>coverage xml</c> writes the Cobertura report.</summary>
    public IReadOnlyList<ProcessCommand> Coverage(DevelopmentProject project, string resultsFolder)
    {
        string data = Path.Combine(resultsFolder, ".coverage");
        string report = Path.Combine(resultsFolder, "coverage.xml");
        string[] target = project.IsTest ? ["-m", "pytest", "-q", project.Path] : [project.Path];
        return
        [
            Python(project, ["-m", "coverage", "run", "--data-file=" + data, .. target]),
            Python(project, ["-m", "coverage", "xml", "--data-file=" + data, "-o", report]),
        ];
    }

    /// <summary>cProfile writes the stats of the script to <paramref name="profilePath"/>.</summary>
    public ProcessCommand Profile(DevelopmentProject project, string profilePath) =>
        Python(project, ["-m", "cProfile", "-o", profilePath, project.Path]);

    public ProcessCommand ProfileSummary(DevelopmentProject project, string profilePath) =>
        Python(project, ["-c", iTerminal.DevelopmentStudio.Services.Analysis.PythonProfileParser.SummaryScript, profilePath]);

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests)
    {
        if (project.Kind != DevelopmentProjectKind.Script || project.Language != DevelopmentLanguage.Python) return null;
        // debugpy runs a module as well as a file: a test file goes through pytest, so its asserts stop the debugger too.
        var launch = new JsonObject
        {
            ["name"] = project.Name,
            ["type"] = "python",
            ["request"] = "launch",
            ["cwd"] = project.Directory,
            ["console"] = "internalConsole",
            ["justMyCode"] = false,
            ["stopOnEntry"] = false,
        };
        if (debugTests)
        {
            launch["module"] = "pytest";
            launch["args"] = new JsonArray("-q", project.Path);
        }
        else
        {
            launch["program"] = project.Path;
            launch["args"] = new JsonArray();
        }

        return new DebugPlan(Interpreter, ["-m", "debugpy.adapter"], launch);
    }

    private ProcessCommand Python(DevelopmentProject project, params string[] arguments) =>
        new(Interpreter, arguments, project.Directory);

    private static IEnumerable<string> SafeSubfolders(string folder)
    {
        try
        {
            return Directory.EnumerateDirectories(folder)
                .Where(sub => !Path.GetFileName(sub).StartsWith('.') && Path.GetFileName(sub) is not ("venv" or "env" or "node_modules" or "bin" or "obj"))
                .ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}

/// <summary>PowerShell: <c>pwsh</c> runs scripts, the Parser checks the syntax, Pester runs the tests. No debugger is offered.</summary>
public sealed class PowerShellToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.PowerShell;

    public string Shell { get; init; } = "pwsh";

    public ProcessCommand Build(DevelopmentProject project)
    {
        string path = QuoteForPowerShell(project.Path);
        string script = "$t=$null;$e=$null;" +
            $"[System.Management.Automation.Language.Parser]::ParseFile('{path}',[ref]$t,[ref]$e)|Out-Null;" +
            "if($e){$e|ForEach-Object{$_.Message};exit 1}else{'Syntax check passed.'}";
        return Pwsh(project, "-Command", script);
    }

    public ProcessCommand Run(DevelopmentProject project) => Pwsh(project, "-File", project.Path);

    public ProcessCommand Test(DevelopmentProject project) =>
        Pwsh(project, "-Command", $"Invoke-Pester -Path '{QuoteForPowerShell(project.Path)}'");

    public ProcessCommand? Clean(DevelopmentProject project) => null;

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project) => [];

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests) => null;

    private ProcessCommand Pwsh(DevelopmentProject project, params string[] arguments) =>
        new(Shell, ["-NoProfile", .. arguments], project.Directory);

    /// <summary>Doubles the single quotes of a path, so it can sit inside a quoted PowerShell string.</summary>
    public static string QuoteForPowerShell(string path) => path.Replace("'", "''");
}

/// <summary>
/// Java: Maven or Gradle for project folders (<c>pom.xml</c>, <c>build.gradle</c>). A single file is compiled with
/// <c>javac</c> and the source root of its package on the source path, so a file that uses its package's other classes
/// compiles; the classes go to <see cref="JavaSourceLayout.ClassesFolderName"/> under that root. A run starts the compiled
/// class when there is one, and otherwise hands a single-file program to the source launcher (<c>java File.java</c>). No
/// debugger is offered: the Eclipse java-debug adapter needs a jar the Development Studio does not ship, so debugging Java
/// says so rather than failing silently.
/// </summary>
public sealed class JavaToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Java;

    public string Maven { get; init; } = "mvn";

    public string Gradle { get; init; } = "gradle";

    public string Javac { get; init; } = "javac";

    public string JavaRuntime { get; init; } = "java";

    /// <summary>
    /// The JDK the commands run with: its <c>bin</c> holds <c>javac</c>, <c>java</c>, and it becomes <c>JAVA_HOME</c> for Maven and
    /// Gradle. Null runs the tools on the PATH.
    /// </summary>
    public string? JavaHome { get; init; }

    public ProcessCommand Build(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script)
        {
            string root = JavaSourceLayout.RootOf(project.Path);
            return Command(ToolPath(Javac), ["-d", JavaSourceLayout.ClassesFolder(root), "-sourcepath", root, project.Path], project.Directory);
        }

        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "-q", "compile"], project.Directory)
            : Command(GradleHost(project), ["build", "-x", "test"], project.Directory);
    }

    public ProcessCommand? Run(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script)
        {
            string root = JavaSourceLayout.RootOf(project.Path);
            string classes = JavaSourceLayout.ClassesFolder(root);
            string name = JavaSourceLayout.QualifiedName(project.Path);
            return File.Exists(Path.Combine(classes, name.Replace('.', Path.DirectorySeparatorChar) + ".class"))
                ? Command(ToolPath(JavaRuntime), ["-cp", classes, name], project.Directory)
                : Command(ToolPath(JavaRuntime), [project.Path], project.Directory);
        }

        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "-q", "exec:java"], project.Directory)
            : Command(GradleHost(project), ["run"], project.Directory);
    }

    public ProcessCommand? Test(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script) return null;
        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "test"], project.Directory)
            : Command(GradleHost(project), ["test"], project.Directory);
    }

    /// <summary>A project is cleaned by its build tool; a single file's classes are removed as its cache folder.</summary>
    public ProcessCommand? Clean(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script) return null;
        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "clean"], project.Directory)
            : Command(GradleHost(project), ["clean"], project.Directory);
    }

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return [];
        string classes = JavaSourceLayout.ClassesFolder(JavaSourceLayout.RootOf(project.Path));
        return Directory.Exists(classes) ? [classes] : [];
    }

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests) => null;

    /// <summary>The project's Gradle wrapper when it has one (the usual setup), otherwise the <c>gradle</c> on the PATH.</summary>
    private string GradleHost(DevelopmentProject project)
    {
        string wrapper = Path.Combine(project.Directory, OperatingSystem.IsWindows() ? "gradlew.bat" : "gradlew");
        return File.Exists(wrapper) ? wrapper : Gradle;
    }

    /// <summary>A tool of the chosen JDK (<c>bin/javac</c>), or the tool name itself on the PATH.</summary>
    private string ToolPath(string tool)
    {
        if (JavaHome is null) return tool;
        string executable = OperatingSystem.IsWindows() && !tool.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? tool + ".exe" : tool;
        return Path.Combine(JavaHome, "bin", executable);
    }

    private ProcessCommand Command(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        new(fileName, arguments, workingDirectory, JavaHome is null ? null : new Dictionary<string, string> { ["JAVA_HOME"] = JavaHome });
}

/// <summary>
/// Where a Java file's source tree starts and where its compiled classes go. The tree's root is the folder above the file's
/// package folders (a file in <c>src/app/util</c> declaring <c>package app.util;</c> has <c>src</c> as its root), or the
/// file's own folder for the default package or when the file is not in the folders its package names.
/// </summary>
public static partial class JavaSourceLayout
{
    /// <summary>The folder under the source root that holds the compiled classes of the single-file builds.</summary>
    public const string ClassesFolderName = ".iterminal-classes";

    [GeneratedRegex(@"^\s*package\s+([A-Za-z_][\w.]*)\s*;", RegexOptions.Multiline)]
    private static partial Regex PackageRegex();

    /// <summary>The package the file declares, read from the start of the file (empty for the default package).</summary>
    public static string PackageOf(string sourcePath)
    {
        try
        {
            using var reader = new StreamReader(sourcePath);
            char[] head = new char[16384];
            int read = reader.ReadBlock(head, 0, head.Length);
            return PackageRegex().Match(new string(head, 0, read)) is { Success: true } match ? match.Groups[1].Value : string.Empty;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    /// <summary>The source root of the file (see the class summary).</summary>
    public static string RootOf(string sourcePath)
    {
        string folder = Path.GetDirectoryName(sourcePath) ?? string.Empty;
        string package = PackageOf(sourcePath);
        if (package.Length == 0) return folder;

        string[] segments = package.Split('.');
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string full = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
        if (!full.EndsWith(Path.DirectorySeparatorChar + string.Join(Path.DirectorySeparatorChar, segments), comparison)) return folder;

        string root = full;
        foreach (string _ in segments)
        {
            root = Path.GetDirectoryName(root) ?? root;
        }

        return root;
    }

    /// <summary>The folder the compiled classes of a source root go to.</summary>
    public static string ClassesFolder(string root) => Path.Combine(root, ClassesFolderName);

    /// <summary>The class name the file declares: its package and its file name (<c>app.util.Util</c>), or the file name alone.</summary>
    public static string QualifiedName(string sourcePath)
    {
        string simple = Path.GetFileNameWithoutExtension(sourcePath);
        string package = PackageOf(sourcePath);
        return package.Length == 0 ? simple : package + "." + simple;
    }
}

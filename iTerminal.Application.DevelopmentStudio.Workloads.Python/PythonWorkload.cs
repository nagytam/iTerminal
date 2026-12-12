using System.Text.Json.Nodes;
using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Python;

/// <summary>
/// Python: <c>python</c> runs scripts, <c>py_compile</c> is the build, <c>pytest</c> runs tests, <c>ruff</c> analyses the code,
/// debugpy debugs. Every command runs with the interpreter of the project's virtual environment (see <see cref="PythonEnvironment"/>).
/// </summary>
public sealed class PythonToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Python;

    /// <summary>The base interpreter, used when a project is in no virtual environment: <c>python</c> on Windows, <c>python3</c> elsewhere.</summary>
    public string Interpreter { get; init; } = OperatingSystem.IsWindows() ? "python" : "python3";

    /// <summary>The interpreter the commands of <paramref name="project"/> run with: its virtual environment's, or <see cref="Interpreter"/>.</summary>
    public PythonInterpreter InterpreterFor(DevelopmentProject project) =>
        PythonEnvironment.Resolve(project.Directory, Interpreter, Environment.GetEnvironmentVariable("VIRTUAL_ENV"));

    public ProcessCommand Build(DevelopmentProject project) => Python(project, "-m", "py_compile", project.Path);

    public ProcessCommand Run(DevelopmentProject project) => Python(project, project.Path);

    public ProcessCommand Test(DevelopmentProject project) => Python(project, "-m", "pytest", "-q", project.Path);

    /// <summary>
    /// ruff checks the item's file and prints one line per finding (<c>file:line:col: CODE message</c>), which the Analysis tab reads
    /// as warnings. <c>--no-cache</c> keeps ruff from writing a <c>.ruff_cache</c> folder into the project.
    /// </summary>
    public ProcessCommand Analyze(DevelopmentProject project) =>
        Python(project, "-m", "ruff", "check", "--no-cache", "--output-format", "concise", project.Path);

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
        ProcessCommand run = project.IsTest
            ? Python(project, "-m", "coverage", "run", "--data-file=" + data, "-m", "pytest", "-q", project.Path)
            : Python(project, "-m", "coverage", "run", "--data-file=" + data, project.Path);
        return [run, Python(project, "-m", "coverage", "xml", "--data-file=" + data, "-o", report)];
    }

    /// <summary>cProfile writes the stats of the script to <paramref name="profilePath"/>.</summary>
    public ProcessCommand Profile(DevelopmentProject project, string profilePath) =>
        Python(project, "-m", "cProfile", "-o", profilePath, project.Path);

    public ProcessCommand ProfileSummary(DevelopmentProject project, string profilePath) =>
        Python(project, "-c", PythonProfileParser.SummaryScript, profilePath);

    public IReadOnlyList<ProfileEntry> ParseProfile(IEnumerable<string> summaryLines) => PythonProfileParser.Parse(summaryLines);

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

        // The adapter runs under the project's interpreter, so debugpy and the program it starts see the same packages.
        return new DebugPlan(InterpreterFor(project).FileName, ["-m", "debugpy.adapter"], launch);
    }

    private ProcessCommand Python(DevelopmentProject project, params string[] arguments)
    {
        PythonInterpreter interpreter = InterpreterFor(project);
        return new ProcessCommand(interpreter.FileName, arguments, project.Directory, interpreter.Variables);
    }

    /// <summary>The subfolders a cache search goes into: not hidden, not a dependency or build folder, and not a virtual environment whatever it is called.</summary>
    private static IEnumerable<string> SafeSubfolders(string folder)
    {
        try
        {
            return Directory.EnumerateDirectories(folder)
                .Where(sub => !Path.GetFileName(sub).StartsWith('.')
                    && Path.GetFileName(sub) is not ("venv" or "env" or "node_modules" or "bin" or "obj")
                    && !PythonEnvironment.IsVirtualEnvironment(sub))
                .ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}

/// <summary>The Python workload: <c>python</c>, <c>py_compile</c>, <c>pytest</c>, and debugpy.</summary>
public sealed class PythonWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Python;

    public string Label => "Python";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new PythonToolchain();
}

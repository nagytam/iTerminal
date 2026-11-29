using System.Text.Json.Nodes;
using iTerminal.DevelopmentStudio.Model;
using iTerminal.DevelopmentStudio.Services;
using iTerminal.DevelopmentStudio.Workloads;

namespace iTerminal.DevelopmentStudio.Workloads.Python;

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
        Python(project, ["-c", PythonProfileParser.SummaryScript, profilePath]);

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

/// <summary>The Python workload: <c>python</c>, <c>py_compile</c>, <c>pytest</c>, and debugpy.</summary>
public sealed class PythonWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Python;

    public string Label => "Python";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new PythonToolchain();
}

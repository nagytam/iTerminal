namespace iTerminal.Application.DevelopmentStudio.Workloads.Python;

/// <summary>
/// The interpreter a Python command runs with, and the variables the command adds to its environment: a virtual environment
/// sets <c>VIRTUAL_ENV</c> and puts its own folder of programs first on the <c>PATH</c>, as activating it does.
/// </summary>
/// <param name="FileName">The interpreter executable.</param>
/// <param name="Variables">The variables added to the environment; null when none are added.</param>
public sealed record PythonInterpreter(string FileName, IReadOnlyDictionary<string, string>? Variables = null);

/// <summary>
/// Finds the Python interpreter a project uses. A virtual environment is recognised by the <c>pyvenv.cfg</c> file that
/// <c>python -m venv</c> writes into its root, and it is looked for under the common folder names (<c>.venv</c>, <c>venv</c>,
/// <c>env</c>) in the project's folder and in the folders above it, so a project inside a shared environment's tree uses it.
/// Without one, the environment the studio was started from (<c>VIRTUAL_ENV</c>) is used, and then the base interpreter.
/// </summary>
public static class PythonEnvironment
{
    /// <summary>The file a virtual environment has in its root.</summary>
    public const string ConfigFileName = "pyvenv.cfg";

    /// <summary>How many folders above the project's folder are searched for an environment.</summary>
    public const int MaxAncestors = 3;

    /// <summary>The folder names an environment is looked for under. A folder of another name is found only when it is named by <c>VIRTUAL_ENV</c>.</summary>
    public static readonly IReadOnlyList<string> CommonFolderNames = [".venv", "venv", "env"];

    /// <summary>Whether <paramref name="folder"/> is the root of a virtual environment: it holds a <c>pyvenv.cfg</c> file.</summary>
    public static bool IsVirtualEnvironment(string folder) => File.Exists(Path.Combine(folder, ConfigFileName));

    /// <summary>The interpreter of a virtual environment: <c>Scripts\python.exe</c> on Windows, <c>bin/python</c> elsewhere.</summary>
    public static string InterpreterOf(string environmentFolder) =>
        OperatingSystem.IsWindows()
            ? Path.Combine(environmentFolder, "Scripts", "python.exe")
            : Path.Combine(environmentFolder, "bin", "python");

    /// <summary>
    /// The interpreter for a project in <paramref name="projectFolder"/>: the virtual environment it is found in, else the one
    /// named by <paramref name="virtualEnvironment"/>, else <paramref name="baseInterpreter"/>.
    /// </summary>
    public static PythonInterpreter Resolve(string projectFolder, string baseInterpreter, string? virtualEnvironment = null)
    {
        string? environment = FindEnvironment(projectFolder);
        if (environment is null && !string.IsNullOrWhiteSpace(virtualEnvironment))
        {
            string fromVariable = Path.GetFullPath(virtualEnvironment);
            if (File.Exists(InterpreterOf(fromVariable))) environment = fromVariable;
        }

        return environment is null ? new PythonInterpreter(baseInterpreter) : new PythonInterpreter(InterpreterOf(environment), VariablesOf(environment));
    }

    /// <summary>The root of the nearest virtual environment under the project's folder or above it, or null when there is none.</summary>
    public static string? FindEnvironment(string projectFolder)
    {
        if (string.IsNullOrEmpty(projectFolder)) return null;

        string? folder = Path.GetFullPath(projectFolder);
        for (int depth = 0; folder is not null && depth <= MaxAncestors; depth++)
        {
            foreach (string name in CommonFolderNames)
            {
                string candidate = Path.Combine(folder, name);
                if (IsVirtualEnvironment(candidate) && File.Exists(InterpreterOf(candidate))) return candidate;
            }

            folder = Path.GetDirectoryName(folder);
        }

        return null;
    }

    /// <summary>What activating the environment adds: <c>VIRTUAL_ENV</c>, and its program folder in front of the <c>PATH</c>.</summary>
    private static IReadOnlyDictionary<string, string> VariablesOf(string environment)
    {
        string programs = Path.GetDirectoryName(InterpreterOf(environment)) ?? environment;
        string path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        return new Dictionary<string, string>
        {
            ["VIRTUAL_ENV"] = environment,
            ["PATH"] = string.IsNullOrEmpty(path) ? programs : programs + Path.PathSeparator + path,
        };
    }
}

namespace iTerminal.DevelopmentStudio.Workloads.DotNet;

/// <summary>
/// Whether the packages of a set of projects are restored already: each project has its <c>obj/project.assets.json</c>, and nothing
/// the restore reads is newer than it (the solution, the project file, the props and targets above it, the central package versions
/// and the NuGet configuration). The background run skips the restore when they are, since a restore of an unchanged solution still
/// costs a full MSBuild evaluation of every project.
/// </summary>
public static class DotNetRestoreFreshness
{
    /// <summary>The files, named above a project, that a restore reads.</summary>
    private static readonly string[] InputNames = ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "nuget.config", "NuGet.Config", "global.json"];

    /// <summary>
    /// True when every project has restore output no older than its inputs. False for an empty set, a project with no assets, or any
    /// input newer than the assets; an unreadable file counts as stale, so the restore runs and reports the problem.
    /// </summary>
    public static bool IsCurrent(string? solutionPath, IReadOnlyList<string> projectPaths)
    {
        if (projectPaths.Count == 0) return false;
        try
        {
            foreach (string projectPath in projectPaths)
            {
                string directory = Path.GetDirectoryName(projectPath) ?? string.Empty;
                string assets = Path.Combine(directory, "obj", "project.assets.json");
                if (!File.Exists(assets)) return false;

                DateTime assetsTime = File.GetLastWriteTimeUtc(assets);
                if (File.GetLastWriteTimeUtc(projectPath) > assetsTime) return false;
                if (solutionPath is not null && File.Exists(solutionPath) && File.GetLastWriteTimeUtc(solutionPath) > assetsTime) return false;
                foreach (string input in InputsAbove(directory))
                {
                    if (File.GetLastWriteTimeUtc(input) > assetsTime) return false;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        return true;
    }

    /// <summary>The shared inputs in the folder and each folder above it, up to the root.</summary>
    private static IEnumerable<string> InputsAbove(string directory)
    {
        for (DirectoryInfo? current = new(directory); current is not null; current = current.Parent)
        {
            foreach (string name in InputNames)
            {
                string path = Path.Combine(current.FullName, name);
                if (File.Exists(path)) yield return path;
            }
        }
    }
}

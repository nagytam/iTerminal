using iTerminal.Application.DevelopmentStudio.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

/// <summary>
/// Finds the Reqnroll feature files under a folder and reads them with the step definitions of the C# files beside them. The
/// walk skips the folders the File Explorer skips, is bounded by <see cref="MaxEntries"/>, and reads no file over
/// <see cref="MaxFileBytes"/>. It runs off the UI thread.
/// </summary>
public static class SpecWorkspaceScanner
{
    /// <summary>The files and folders the walk visits at most, so a scan of a very large tree stops.</summary>
    public const int MaxEntries = 20_000;

    /// <summary>A file larger than this is not read: a feature file or a source file that big is not a hand-written one.</summary>
    public const long MaxFileBytes = 1024 * 1024;

    /// <summary>
    /// The features under <paramref name="folder"/>, by relative path. <paramref name="skippedFolders"/> names the folders to leave
    /// out, by name; a file that is not a feature file is ignored.
    /// </summary>
    public static IReadOnlyList<SpecFeature> Scan(string folder, IReadOnlySet<string> skippedFolders, CancellationToken cancellationToken)
    {
        var featureFiles = new List<string>();
        var sourceFiles = new List<string>();
        Walk(folder, skippedFolders, featureFiles, sourceFiles, cancellationToken);
        featureFiles.Sort(StringComparer.OrdinalIgnoreCase);
        sourceFiles.Sort(StringComparer.OrdinalIgnoreCase);

        var bindings = new List<SpecBinding>();
        foreach (string source in sourceFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ReadText(source) is { } text) bindings.AddRange(StepBindingScanner.Scan(source, text));
        }

        var matcher = new StepBindingMatcher(bindings);
        var features = new List<SpecFeature>();
        foreach (string file in featureFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ReadText(file) is not { } text) continue;
            string relative = Path.GetRelativePath(folder, file);
            if (GherkinParser.Parse(file, relative, text.Split('\n'), matcher) is { } feature) features.Add(feature);
        }

        return features;
    }

    private static void Walk(string folder, IReadOnlySet<string> skippedFolders, List<string> featureFiles, List<string> sourceFiles, CancellationToken cancellationToken)
    {
        var pending = new Stack<string>();
        pending.Push(folder);
        int budget = MaxEntries;
        while (pending.Count > 0 && budget > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string directory = pending.Pop();
            IEnumerable<string> subfolders;
            IEnumerable<string> files;
            try
            {
                subfolders = Directory.EnumerateDirectories(directory).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToList();
                files = Directory.EnumerateFiles(directory).ToList();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (string subfolder in subfolders)
            {
                if (budget-- <= 0) return;
                if (!skippedFolders.Contains(Path.GetFileName(subfolder))) pending.Push(subfolder);
            }

            foreach (string file in files)
            {
                if (budget-- <= 0) return;
                string extension = Path.GetExtension(file);
                if (extension.Equals(".feature", StringComparison.OrdinalIgnoreCase)) featureFiles.Add(file);
                else if (extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)) sourceFiles.Add(file);
            }
        }
    }

    /// <summary>The text of a file, or null when it cannot be read or is over <see cref="MaxFileBytes"/>.</summary>
    private static string? ReadText(string path)
    {
        try
        {
            if (new FileInfo(path).Length > MaxFileBytes) return null;
            return File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

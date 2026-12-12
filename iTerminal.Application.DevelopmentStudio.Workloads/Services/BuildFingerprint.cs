using System.Security.Cryptography;
using System.Text;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>
/// A fingerprint of what a build reads: every file under the folders it covers, with its size and write time, the files named
/// beside them (such as a restore's output), and the command it runs. A build whose fingerprint equals the one of its last successful
/// build would find nothing to do, so the background run skips it. The output folders (<c>bin</c>, <c>obj</c>) and the folders of
/// version control and dependencies are left out, because the build writes them.
/// </summary>
public static class BuildFingerprint
{
    /// <summary>The folder names a build writes or that hold no source, skipped wherever they are.</summary>
    private static readonly HashSet<string> SkippedFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", ".git", ".vs", ".vscode", ".idea", "node_modules", "TestResults", "__pycache__", ".venv", "venv",
    };

    /// <summary>
    /// The fingerprint of the folders, the extra files and the command. Folders are walked recursively; a folder inside another
    /// one is walked once. A named file that does not exist counts as absent, so its later appearance changes the fingerprint.
    /// </summary>
    public static string Compute(IEnumerable<string> folders, IEnumerable<string> extraFiles, string command)
    {
        var entries = new SortedSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in folders)
        {
            WalkFolder(folder, entries, visited);
        }

        foreach (string file in extraFiles.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(file => file, StringComparer.OrdinalIgnoreCase))
        {
            entries.Add("file " + file + "|" + StampOf(file));
        }

        var text = new StringBuilder(command).Append('\n');
        foreach (string entry in entries) text.Append(entry).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    /// <summary>Adds each file of a folder tree, with its stamp, and walks the sub-folders that are not skipped.</summary>
    private static void WalkFolder(string folder, SortedSet<string> entries, HashSet<string> visited)
    {
        var stack = new Stack<string>();
        stack.Push(folder);
        var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = false, AttributesToSkip = FileAttributes.ReparsePoint };
        while (stack.Count > 0)
        {
            string current = stack.Pop();
            if (!Directory.Exists(current) || !visited.Add(Path.GetFullPath(current))) continue;

            foreach (string entry in Directory.EnumerateFileSystemEntries(current, "*", options))
            {
                if (Directory.Exists(entry))
                {
                    if (!SkippedFolders.Contains(Path.GetFileName(entry))) stack.Push(entry);
                }
                else
                {
                    entries.Add("src " + entry + "|" + StampOf(entry));
                }
            }
        }
    }

    /// <summary>The size and write time of a file, or <c>absent</c> when there is none.</summary>
    private static string StampOf(string file)
    {
        var info = new FileInfo(file);
        return info.Exists ? info.Length + "|" + info.LastWriteTimeUtc.Ticks : "absent";
    }
}

namespace iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

/// <summary>One working tree of a repository, as <c>git worktree list</c> reports it.</summary>
/// <param name="WorktreePath">The folder of the working tree.</param>
/// <param name="Branch">The branch checked out there (without <c>refs/heads/</c>); null when detached or bare.</param>
/// <param name="Head">The commit the working tree is on.</param>
public sealed record GitWorktree(string WorktreePath, string? Branch, string Head, bool IsDetached, bool IsBare, bool IsLocked, bool IsPrunable);

/// <summary>Reads the porcelain output of <c>git worktree list --porcelain</c>: blocks of <c>key value</c> lines, one block per working tree.</summary>
public static class GitWorktreeParser
{
    private const string BranchPrefix = "refs/heads/";

    public static IReadOnlyList<GitWorktree> Parse(IEnumerable<string> lines)
    {
        var result = new List<GitWorktree>();
        string? path = null, branch = null, head = string.Empty;
        bool detached = false, bare = false, locked = false, prunable = false;

        void Flush()
        {
            if (path is not null) result.Add(new GitWorktree(path, branch, head, detached, bare, locked, prunable));
            path = branch = null;
            head = string.Empty;
            detached = bare = locked = prunable = false;
        }

        foreach (string raw in lines)
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0)
            {
                Flush();
                continue;
            }

            int space = line.IndexOf(' ');
            string key = space < 0 ? line : line[..space];
            string value = space < 0 ? string.Empty : line[(space + 1)..];
            switch (key)
            {
                case "worktree":
                    // A new block without the blank line between them still starts a new working tree.
                    if (path is not null) Flush();
                    path = value;
                    break;
                case "HEAD": head = value; break;
                case "branch": branch = value.StartsWith(BranchPrefix, StringComparison.Ordinal) ? value[BranchPrefix.Length..] : value; break;
                case "detached": detached = true; break;
                case "bare": bare = true; break;
                case "locked": locked = true; break;
                case "prunable": prunable = true; break;
            }
        }

        Flush();
        return result;
    }
}

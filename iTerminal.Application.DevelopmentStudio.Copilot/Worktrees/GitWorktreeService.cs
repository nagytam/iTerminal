using System.Collections.Concurrent;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

/// <summary>A git worktree command that failed, with the output git printed.</summary>
public sealed class GitWorktreeException(string message) : Exception(message);

/// <summary>The git worktrees of the studio's repositories. Every call runs git off the UI thread and is cancellable.</summary>
public interface IGitWorktreeService
{
    /// <summary>The root of the repository the folder is in; null when the folder is not in a git repository.</summary>
    Task<string?> FindRepositoryRootAsync(string folder, CancellationToken cancellationToken = default);

    /// <summary>The working trees of the repository, the main one first.</summary>
    Task<IReadOnlyList<GitWorktree>> ListAsync(string repositoryRoot, CancellationToken cancellationToken = default);

    /// <summary>Creates a worktree on a new branch <c>copilot/<paramref name="name"/></c>, beside the repository, from its current commit.</summary>
    Task<GitWorktree> AddAsync(string repositoryRoot, string name, CancellationToken cancellationToken = default);

    /// <summary>Removes a worktree. Git refuses when it holds changes, and that refusal is raised as <see cref="GitWorktreeException"/>.</summary>
    Task RemoveAsync(string repositoryRoot, string worktreePath, CancellationToken cancellationToken = default);
}

public sealed class GitWorktreeService(IDevelopmentProcessRunner runner) : IGitWorktreeService
{
    /// <summary>The branch prefix of the worktrees the studio creates for chat sessions.</summary>
    public const string BranchPrefix = "copilot/";

    public async Task<string?> FindRepositoryRootAsync(string folder, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(folder)) return null;
        var result = await RunGitAsync(folder, ["rev-parse", "--show-toplevel"], cancellationToken);
        return result.ExitCode == 0 && result.Lines.Count > 0 ? result.Lines[0].Trim() : null;
    }

    public async Task<IReadOnlyList<GitWorktree>> ListAsync(string repositoryRoot, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repositoryRoot, ["worktree", "list", "--porcelain"], cancellationToken);
        if (result.ExitCode != 0) throw new GitWorktreeException(result.Text);
        return GitWorktreeParser.Parse(result.Lines);
    }

    public async Task<GitWorktree> AddAsync(string repositoryRoot, string name, CancellationToken cancellationToken = default)
    {
        string path = WorktreeFolderFor(repositoryRoot, name);
        var result = await RunGitAsync(repositoryRoot, ["worktree", "add", "-b", BranchPrefix + name, path, "HEAD"], cancellationToken);
        if (result.ExitCode != 0) throw new GitWorktreeException(result.Text);
        return new GitWorktree(path, BranchPrefix + name, string.Empty, IsDetached: false, IsBare: false, IsLocked: false, IsPrunable: false);
    }

    public async Task RemoveAsync(string repositoryRoot, string worktreePath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repositoryRoot, ["worktree", "remove", worktreePath], cancellationToken);
        if (result.ExitCode != 0) throw new GitWorktreeException(result.Text);
    }

    /// <summary>
    /// The folder a repository's worktrees are created in: a sibling folder named after the repository with <c>.worktrees</c> added,
    /// so they stay out of the repository's own tree.
    /// </summary>
    public static string WorktreeFolderFor(string repositoryRoot, string name)
    {
        string trimmed = repositoryRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string parent = Path.GetDirectoryName(trimmed) ?? trimmed;
        return Path.Combine(parent, Path.GetFileName(trimmed) + ".worktrees", name);
    }

    private async Task<GitResult> RunGitAsync(string folder, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var lines = new ConcurrentQueue<string>();
        int exitCode = await runner.RunAsync(new ProcessCommand("git", arguments, folder), lines.Enqueue, cancellationToken);
        var ordered = lines.ToList();
        return new GitResult(exitCode, ordered);
    }

    private sealed record GitResult(int ExitCode, IReadOnlyList<string> Lines)
    {
        public string Text => string.Join(Environment.NewLine, Lines);
    }
}

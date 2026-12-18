using iTerminal.Application.Services.Git;
using iTerminal.Domain.Model.Git;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Ctrl+Shift+G: keeps the repository of the active folder in step with its remote. Enter pulls, then pushes; M changes how it pulls and
/// P whether it pushes; F6 switches to the main branch; C deletes, after a y, the local branches already merged into it; F5 reads again.
/// Every git call runs on its own task.
/// </summary>
public sealed class GitSyncModel : ObservableModel
{
    public const string Footer = "Enter sync  M pull mode  P push  F6 main  C cleanup  F5 reload";

    private readonly IGitService _git;
    private readonly string _folder;
    private GitPullMode _mode = GitPullMode.Rebase;
    private bool _push = true;
    private IReadOnlyList<string> _rows = [];
    private string _status = "Reading the repository…";
    private string? _root;
    private string? _main;
    private IReadOnlyList<string> _merged = [];
    private IReadOnlyList<string>? _asking;
    private Task<Outcome>? _work;

    public GitSyncModel(IGitService git, string folder)
    {
        _git = git;
        _folder = folder;
        Reload();
    }

    private sealed record Outcome(string? Status, IReadOnlyList<string> Rows, string? Root, string? Main, IReadOnlyList<string> Merged, string BranchLine);

    private string _repositoryLine = string.Empty;
    private string _branchLine = string.Empty;

    /// <summary>The repository the sync acts on: the root, or the folder when it is not in one.</summary>
    public string RepositoryLine { get => _repositoryLine; private set => Set(ref _repositoryLine, value); }

    /// <summary>The branch, and its upstream with how far it is ahead and behind.</summary>
    public string BranchLine { get => _branchLine; private set => Set(ref _branchLine, value); }

    /// <summary>The pull mode, as the original's box names it. M changes it.</summary>
    public string PullLine => "Pull: [" + (_mode == GitPullMode.Rebase ? "Rebase the local commits onto the upstream" : "Merge the upstream into the local branch") + "]  (M changes it)";

    /// <summary>The push option, ticked or not. P changes it.</summary>
    public string PushLine => (_push ? "▣" : "□") + " Push after the pull";

    public static string CleanupLine => "[ Clean up merged (C) ]";

    /// <summary>The rows of the list: the conflicts, the local branches with the merged ones marked, then the remote branches.</summary>

    public IReadOnlyList<string> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _asking is not null;

    public void NextMode()
    {
        _mode = _mode == GitPullMode.Rebase ? GitPullMode.Merge : GitPullMode.Rebase;
        OnPropertyChanged(nameof(PullLine));
    }

    public void TogglePush()
    {
        _push = !_push;
        OnPropertyChanged(nameof(PushLine));
    }

    public void Reload() => Run("Reading the repository…", _ => Task.FromResult<string?>(null));

    public void Sync()
    {
        var (mode, push) = (_mode, _push);
        Run("Syncing with the remote…", async root =>
        {
            // The status is read now: the sync acts on the repository as it is, not as the last reload left it.
            var status = await _git.GetStatusAsync(root);
            if (status.Upstream is null)
            {
                return "The branch has no upstream branch to sync with.";
            }
            var pull = await _git.PullAsync(root, mode);
            if (!pull.Success)
            {
                return $"Pull failed, nothing was pushed: {FirstLine(pull.Output)}";
            }
            if (push)
            {
                var pushed = await _git.PushAsync(root);
                if (!pushed.Success)
                {
                    return $"Push failed: {FirstLine(pushed.Output)}";
                }
            }
            return "Synced with the remote.";
        });
    }

    public void SwitchToMain()
    {
        if (_work is not null)
        {
            return;
        }
        if (_main is not { } main)
        {
            Status = "This repository has no local main or master branch.";
            return;
        }
        Run("Switching…", async root =>
        {
            var checkout = await _git.CheckoutBranchAsync(root, main);
            return checkout.Success ? $"On {main}." : $"Switch failed: {FirstLine(checkout.Output)}";
        });
    }

    public void AskCleanup()
    {
        if (_work is not null)
        {
            return;
        }
        if (_merged.Count == 0)
        {
            Status = "No local branch is merged into the main branch.";
            return;
        }
        _asking = _merged;
        Status = $"Delete {_merged.Count} merged branch(es): {string.Join(", ", _merged)}? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (_asking is not { } names || _main is not { } main)
        {
            return;
        }
        _asking = null;
        if (!yes)
        {
            Status = "Nothing was deleted.";
            return;
        }
        Run("Deleting the merged branches…", async root =>
        {
            var status = await _git.GetStatusAsync(root);
            var merged = await _git.GetMergedRefsAsync(root, main);
            var deleted = 0;
            foreach (var name in names.Where(name => name != status.Branch && merged?.Contains("refs/heads/" + name) == true))
            {
                // Forced: the tip was just checked to be contained in the main branch, so no commit is lost.
                var result = await _git.DeleteBranchAsync(root, name, force: true);
                if (!result.Success)
                {
                    return $"Deleted {deleted}; {name} could not be deleted: {FirstLine(result.Output)}";
                }
                deleted++;
            }
            return $"Deleted {deleted} merged branch(es).";
        });
    }

    public void Tick()
    {
        if (_work is not { IsCompleted: true } done)
        {
            return;
        }
        _work = null;
        if (done.IsFaulted)
        {
            Status = done.Exception!.GetBaseException().Message;
            return;
        }
        var outcome = done.Result;
        (_root, _main, _merged) = (outcome.Root, outcome.Main, outcome.Merged);
        RepositoryLine = "Repository: " + (outcome.Root ?? _folder);
        BranchLine = outcome.BranchLine;
        Rows = outcome.Rows;
        Status = outcome.Status ?? (outcome.Root is null ? "This folder is not in a git repository." : "Ready.");
    }

    private void Run(string running, Func<string, Task<string?>> action)
    {
        if (_work is not null)
        {
            return;
        }
        Status = running;
        var (known, folder) = (_root, _folder);
        _work = Task.Run(async () =>
        {
            var root = known ?? await _git.GetRepositoryRootAsync(folder);
            if (root is null)
            {
                return new Outcome(null, [], null, null, [], "Branch: —");
            }
            var said = await action(root);
            var status = await _git.GetStatusAsync(root);
            var branches = await _git.GetBranchesAsync(root, includeRemotes: true);
            var main = await _git.GetMainBranchAsync(root);
            var refs = main is null ? null : await _git.GetMergedRefsAsync(root, main);
            IReadOnlyList<string> merged =
            [
                .. branches.Where(branch => !branch.IsRemote && !branch.IsCurrent && branch.Name != main && branch.Name != status.Branch
                    && refs?.Contains("refs/heads/" + branch.Name) == true).Select(branch => branch.Name),
            ];
            var conflicts = status.Unstaged.Where(file => file.IsConflicted).Select(file => file.Path).ToList();
            var rows = new List<string> { "Conflicts (resolve, stage, then sync again)" };
            rows.AddRange(conflicts.Count == 0 ? [" No conflicts."] : conflicts.Select(path => $" ! {path}"));
            rows.Add(string.Empty);
            rows.Add(main is null ? "Local branches" : $"Local branches  (merged = already in {main})");
            rows.AddRange(branches.Where(branch => !branch.IsRemote).Select(branch =>
                $" {(branch.IsCurrent ? "*" : " ")} {branch.Name}{(branch.Upstream is null ? string.Empty : "  → " + branch.Upstream)}{MergedTag(refs, "refs/heads/" + branch.Name)}"));
            rows.Add(string.Empty);
            rows.Add("Remote branches");
            rows.AddRange(branches.Where(branch => branch.IsRemote).Select(branch => $"   {branch.Name}{MergedTag(refs, "refs/remotes/" + branch.Name)}"));
            var branchName = status.Branch.Length == 0 ? "—" : status.Branch;
            var upstream = status.Upstream is null ? "no upstream" : $"{status.Upstream}  ↑{status.Ahead} ↓{status.Behind}";
            return new Outcome(said, rows, root, main, merged, $"Branch: {branchName}  ({upstream})");
        });
    }

    /// <summary>"  (merged)" when the branch's tip is already in the main branch.</summary>
    private static string MergedTag(IReadOnlyCollection<string>? refs, string fullName) => refs?.Contains(fullName) == true ? "  (merged)" : string.Empty;

    private static string FirstLine(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? string.Empty;
}

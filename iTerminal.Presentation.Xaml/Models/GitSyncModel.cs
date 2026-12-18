using iConsole.Localization;
using iTerminal.Application.Services.Git;
using iTerminal.Domain.Model.Git;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Ctrl+Shift+G: keeps the repository of the active folder in step with its remote, with the original's texts and keys. Enter pulls, then
/// pushes when that is ticked; the dialog moves the focus with Tab and changes the pull mode and the push tick; Alt+C deletes, after a y,
/// the local branches already merged into the main branch; F6 switches to the main branch; F5 reads again. Every git call runs on its own
/// task.
/// </summary>
public sealed class GitSyncModel : ObservableModel
{
    private static readonly GitPullMode[] Modes = [GitPullMode.Rebase, GitPullMode.Merge, GitPullMode.FastForwardOnly];

    private readonly IGitService _git;
    private readonly string _folder;
    private GitPullMode _mode = GitPullMode.Rebase;
    private bool _push = true;
    private IReadOnlyList<string> _rows = [];
    private string _status;
    private string _statusDetail = string.Empty;
    private int _width;
    private string? _root;
    private string? _main;
    private IReadOnlyList<string> _merged = [];
    private IReadOnlyList<string>? _asking;
    private Task<Outcome>? _work;
    private string _repositoryLine;
    private string _branchLine;

    public GitSyncModel(IGitService git, string folder)
    {
        _git = git;
        _folder = folder;
        _status = Say("Sync.Status.Enter", "Enter syncs: pull, then push when it is ticked.");
        _repositoryLine = " " + Say("Sync.RepositoryLine", "Repository: {0}", folder);
        _branchLine = " " + Say("Sync.BranchLine", "Branch: {0}  ({1})", "—", Say("Sync.NoUpstreamShort", "no upstream"));
        Reload();
    }

    /// <summary>What a git run leaves for the dialog: the status line and its guidance line, and the rows when a repository was read.</summary>
    private sealed record Outcome(string Status, string Detail, string? Root, string? Main, IReadOnlyList<string> Merged, IReadOnlyList<string>? Rows, string BranchLine);

    /// <summary>The repository the sync acts on: the root, or the folder when it is not in one.</summary>
    public string RepositoryLine { get => _repositoryLine; private set => Set(ref _repositoryLine, value); }

    /// <summary>The branch, and its upstream with how far it is ahead and behind.</summary>
    public string BranchLine { get => _branchLine; private set => Set(ref _branchLine, value); }

    /// <summary>The width of the dialog, which the pull mode's box fills. The dialog sets it when it lays out.</summary>
    public int Width
    {
        get => _width;
        set
        {
            if (Set(ref _width, value))
            {
                OnPropertyChanged(nameof(PullLine));
            }
        }
    }

    /// <summary>The pull mode's box, filled to the dialog's width as the original's combo box is.</summary>
    public string PullLine
    {
        get
        {
            var room = Math.Max(0, _width - 13);
            var mode = DescribeMode(_mode);
            var text = mode.Length >= room ? mode[..room] : mode.PadRight(room);
            return " " + Say("Sync.FieldPull", "Pull") + ": [" + text + "]▾";
        }
    }

    /// <summary>The push option, ticked or not. The dialog's Space changes it.</summary>
    public string PushLine => " " + (_push ? "▣" : "□") + " " + Say("Sync.FieldPush", "Push after the pull");

    /// <summary>The Clean up button, as its label.</summary>
    public static string CleanupLine => " [ " + Say("Sync.Cleanup.Button", "Clean up merged (Alt+C)") + " ]";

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

    /// <summary>The status line, under the list.</summary>
    public string Status => _status;

    /// <summary>The status line as the dialog draws it: one column in from the frame.</summary>
    public string StatusLine => " " + _status;

    /// <summary>The second status line: guidance under a failed step, empty otherwise.</summary>
    public string DetailLine => " " + _statusDetail;

    public bool IsAsking => _asking is not null;

    /// <summary>The pull mode moves one step: the step is 1 for the next mode and -1 for the previous one.</summary>
    public void NextMode(int step)
    {
        _mode = Modes[(Array.IndexOf(Modes, _mode) + step + Modes.Length) % Modes.Length];
        OnPropertyChanged(nameof(PullLine));
    }

    public void TogglePush()
    {
        _push = !_push;
        OnPropertyChanged(nameof(PushLine));
    }

    public void Reload() => Run(null, _ => Task.FromResult<(string? Status, string Detail)>((null, string.Empty)));

    public void Sync()
    {
        if (Busy())
        {
            return;
        }
        var (mode, push) = (_mode, _push);
        Run(Say("Sync.Status.Syncing", "Syncing with the remote…"), async root =>
        {
            // The status is read now: the sync acts on the repository as it is, not as the last reload left it.
            var status = await _git.GetStatusAsync(root);
            if (status.Upstream is null)
            {
                return (Say("Sync.Status.NoUpstream", "The branch has no upstream branch to sync with."), string.Empty);
            }
            var pull = await _git.PullAsync(root, mode);
            if (!pull.Success)
            {
                return (Say("Sync.Status.PullFailed", "Pull failed: {0}", FirstLine(pull.Output)),
                    Say("Sync.Status.PullFailedDetail", "Nothing was pushed. If git started a rebase or merge, it is left unfinished."));
            }
            if (push)
            {
                var pushed = await _git.PushAsync(root);
                if (!pushed.Success)
                {
                    return (Say("Sync.Status.PushFailed", "Push failed: {0}", FirstLine(pushed.Output)), string.Empty);
                }
            }
            return (Say("Sync.Status.Synced", "Synced with the remote."), string.Empty);
        });
    }

    public void SwitchToMain()
    {
        if (Busy())
        {
            return;
        }
        if (_main is not { } main)
        {
            SetStatus(Say("Sync.Status.NoMain", "This repository has no local main or master branch."));
            return;
        }
        Run(Say("Sync.Status.SwitchingToMain", "Switching to the main branch…"), async root =>
        {
            var checkout = await _git.CheckoutBranchAsync(root, main);
            return (checkout.Success
                ? Say("Sync.Status.OnMain", "On {0}.", main)
                : Say("Sync.Status.SwitchFailed", "Switch failed: {0}", FirstLine(checkout.Output)), string.Empty);
        });
    }

    /// <summary>Alt+C: asks, with the names, which merged branches to delete. Nothing is deleted until the answer is y.</summary>
    public void AskCleanup()
    {
        if (Busy())
        {
            return;
        }
        if (_main is not { } main)
        {
            SetStatus(Say("Sync.Status.NoMain", "This repository has no local main or master branch."));
            return;
        }
        if (_merged.Count == 0)
        {
            SetStatus(Say("Sync.Cleanup.None", "No local branch is merged into {0}, so there is nothing to clean up.", main));
            return;
        }
        _asking = _merged;
        SetStatus(Say("Sync.Cleanup.Confirm", "Delete {0} local branch(es) merged into {1}? (y/n)", _merged.Count, main), string.Join(", ", _merged));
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
            SetStatus(Say("Msg.Cancelled", "Cancelled."));
            return;
        }
        Run(Say("Sync.Cleanup.Deleting", "Deleting the merged branches…"), async root =>
        {
            var status = await _git.GetStatusAsync(root);
            var merged = await _git.GetMergedRefsAsync(root, main);
            var deleted = 0;
            var failed = new List<string>();
            var firstError = string.Empty;
            foreach (var name in names.Where(name => name != status.Branch && name != main && merged?.Contains("refs/heads/" + name) == true))
            {
                // Forced: the tip was just checked to be contained in the main branch, so no commit is lost.
                var result = await _git.DeleteBranchAsync(root, name, force: true);
                if (result.Success)
                {
                    deleted++;
                }
                else
                {
                    failed.Add(name);
                    firstError = string.IsNullOrEmpty(firstError) ? FirstLine(result.Output) : firstError;
                }
            }
            if (failed.Count == 0)
            {
                return (Say("Sync.Cleanup.Done", "Deleted {0} merged branch(es).", deleted), string.Empty);
            }
            return (Say("Sync.Cleanup.Failed", "Deleted {0}; {1} could not be deleted: {2}", deleted, failed.Count, firstError), string.Join(", ", failed));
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
            SetStatus(done.Exception!.GetBaseException().Message);
            return;
        }
        var outcome = done.Result;
        if (outcome.Root is not null)
        {
            (_root, _main, _merged) = (outcome.Root, outcome.Main, outcome.Merged);
        }
        RepositoryLine = " " + Say("Sync.RepositoryLine", "Repository: {0}", _root ?? _folder);
        BranchLine = outcome.BranchLine;
        if (outcome.Rows is not null)
        {
            Rows = outcome.Rows;
        }
        SetStatus(outcome.Status, outcome.Detail);
    }

    private bool Busy()
    {
        if (_work is null)
        {
            return false;
        }
        SetStatus(Say("Sync.Status.Busy", "A sync or branch switch is still running."));
        return true;
    }

    private void SetStatus(string status, string detail = "")
    {
        _status = status;
        _statusDetail = detail;
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(StatusLine));
        OnPropertyChanged(nameof(DetailLine));
    }

    private void Run(string? running, Func<string, Task<(string? Status, string Detail)>> action)
    {
        if (_work is not null)
        {
            return;
        }
        if (running is not null)
        {
            SetStatus(running);
        }
        var (known, folder) = (_root, _folder);
        _work = Task.Run(async () =>
        {
            var root = known ?? await _git.GetRepositoryRootAsync(folder);
            if (root is null)
            {
                return new Outcome(Say("Sync.Status.NotRepo", "This folder is not in a git repository."), string.Empty, null, null, [], null,
                    " " + Say("Sync.BranchLine", "Branch: {0}  ({1})", "—", Say("Sync.NoUpstreamShort", "no upstream")));
            }
            var (said, detail) = await action(root);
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
            var rows = new List<string> { Say("Sync.HeaderConflicts", "Conflicts (resolve, stage, then sync again)") };
            rows.AddRange(conflicts.Count == 0 ? [" " + Say("Sync.NoConflicts", "No conflicts.")] : conflicts.Select(path => $" ! {path}"));
            rows.Add(string.Empty);
            rows.Add(main is null
                ? Say("Sync.HeaderLocal", "Local branches")
                : Say("Sync.HeaderLocalMerged", "Local branches  (merged = already in {0})", main));
            rows.AddRange(branches.Where(branch => !branch.IsRemote).Select(branch =>
                $" {(branch.IsCurrent ? "*" : " ")} {branch.Name}{(branch.Upstream is null ? string.Empty : "  → " + branch.Upstream)}{MergedTag(refs, "refs/heads/" + branch.Name)}"));
            rows.Add(string.Empty);
            rows.Add(Say("Sync.HeaderRemote", "Remote branches"));
            rows.AddRange(branches.Where(branch => branch.IsRemote).Select(branch => $"   {branch.Name}{MergedTag(refs, "refs/remotes/" + branch.Name)}"));
            var branchName = status.Branch.Length == 0 ? "—" : status.Branch;
            var upstream = status.Upstream is null
                ? Say("Sync.NoUpstreamShort", "no upstream")
                : $"{status.Upstream}  ↑{status.Ahead} ↓{status.Behind}";
            var computed = status.Upstream is null
                ? Say("Sync.Status.NoUpstream", "The branch has no upstream branch to sync with.")
                : Say("Sync.Status.Enter", "Enter syncs: pull, then push when it is ticked.");
            return new Outcome(said ?? computed, detail, root, main, merged, rows, " " + Say("Sync.BranchLine", "Branch: {0}  ({1})", branchName, upstream));
        });
    }

    /// <summary>The pull mode's text, as the original's combo box lists it.</summary>
    private static string DescribeMode(GitPullMode mode) => mode switch
    {
        GitPullMode.Rebase => Say("Sync.Mode.Rebase", "Rebase the local commits onto the upstream"),
        GitPullMode.Merge => Say("Sync.Mode.Merge", "Merge the upstream in (a merge commit when needed)"),
        _ => Say("Sync.Mode.FastForward", "Fast-forward only (fails when the branches diverged)"),
    };

    /// <summary>"  (merged)" when the branch's tip is already in the main branch.</summary>
    private static string MergedTag(IReadOnlyCollection<string>? refs, string fullName) =>
        refs?.Contains(fullName) == true ? "  " + Say("Sync.Merged", "(merged)") : string.Empty;

    /// <summary>A text in the chosen language, with its arguments filled in.</summary>
    private static string Say(string key, string english, params object[] args) => string.Format(UiText.Get(key, english), args);

    private static string FirstLine(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? string.Empty;
}

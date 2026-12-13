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

    private sealed record Outcome(string? Status, IReadOnlyList<string> Rows, string? Root, string? Main, IReadOnlyList<string> Merged);

    public string Options => $"Pull: {_mode}   Push after the pull: {(_push ? "yes" : "no")}";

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
        OnPropertyChanged(nameof(Options));
    }

    public void TogglePush()
    {
        _push = !_push;
        OnPropertyChanged(nameof(Options));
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
                return new Outcome(null, [], null, null, []);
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
            var rows = new List<string> { $"{status.Branch} → {status.Upstream ?? "(no upstream)"}   ahead {status.Ahead}, behind {status.Behind}" };
            rows.AddRange(branches.Select(branch => $"{(branch.IsCurrent ? "*" : " ")} {branch.Name}{(merged.Contains(branch.Name) ? "   (merged)" : string.Empty)}"));
            return new Outcome(said, rows, root, main, merged);
        });
    }

    private static string FirstLine(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? string.Empty;
}

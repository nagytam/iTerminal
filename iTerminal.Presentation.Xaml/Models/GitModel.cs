using iTerminal.Application.Services.Git;
using iTerminal.Domain.Model.Git;

namespace iTerminal.Presentation.Xaml.Models;

public enum GitSection
{
    Changes,
    Branches,
    Log,
    Stashes,
}

/// <summary>A line of the list: a changed file, a branch, a commit or a stash.</summary>
public sealed record GitRow(object Item, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// The git client over the repository of the active folder. Git runs on background tasks, one action at a time; discarding, deleting a
/// branch, dropping a stash and pushing ask first.
/// </summary>
public sealed class GitModel : ObservableModel
{
    public const string Keys = "Tab section  Enter stage/checkout/show  c commit  C amend  n branch  m merge";

    public const string MoreKeys = "a all  d discard  D delete  f fetch  p/P pull/push  S stash  x drop  r refresh";

    private const int LogLimit = 100;

    private sealed record Snapshot(string? Root, GitRepositoryStatus Status, IReadOnlyList<GitBranch> Branches, IReadOnlyList<GitCommit> Commits,
        IReadOnlyList<GitStash> Stashes, bool Merging);

    private readonly IGitService _git;
    private readonly string _folder;
    private Snapshot _snapshot = new(null, GitRepositoryStatus.Empty, [], [], [], false);
    private IReadOnlyList<GitRow> _rows = [];
    private GitRow? _current;
    private IReadOnlyList<string> _diff = [];
    private IReadOnlyList<string> _patch = [];
    private int _scroll;
    private GitSection _section;
    private string _heading = string.Empty;
    private string _status = "Reading the repository…";
    private Task<Snapshot>? _read;
    private Task<GitResult>? _action;
    private Task<string>? _patchRead;
    private bool _patchStale;
    private bool _readAgain;
    private Func<string, Task<GitResult>>? _asked;
    private string _done = string.Empty;

    public GitModel(IGitService git, string folder)
    {
        _git = git;
        _folder = folder;
        Refresh();
    }

    public string Heading { get => _heading; private set => Set(ref _heading, value); }

    /// <summary>Whether the folder is in a repository: outside one, the list is hidden and the reason fills the body.</summary>
    public bool InRepository => _snapshot.Root is not null;

    public string Status { get => _status; private set => Set(ref _status, value); }

    public IReadOnlyList<GitRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public GitRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                _patchStale = true;
            }
        }
    }

    public IReadOnlyList<string> Diff
    {
        get => _diff;
        private set
        {
            _diff = value;
            OnPropertyChanged(nameof(Diff));
        }
    }

    public GitSection Section => _section;

    public bool IsAsking => _asked is not null;

    /// <summary>Whether an action is running. Reading the repository again does not count: an action may start meanwhile.</summary>
    public bool IsBusy => _action is not null;

    public void NextSection()
    {
        _section = (GitSection)(((int)_section + 1) % 4);
        _current = null;
        Show();
    }

    public void Refresh()
    {
        if (_read is not null)
        {
            // What is being read may be older than what has just happened.
            _readAgain = true;
            return;
        }
        _read = Task.Run(async () =>
        {
            var root = await _git.GetRepositoryRootAsync(_folder);
            return root is null
                ? new Snapshot(null, GitRepositoryStatus.Empty, [], [], [], false)
                : new Snapshot(root, await _git.GetStatusAsync(root), await _git.GetBranchesAsync(root, includeRemotes: true),
                    await _git.GetLogAsync(root, LogLimit), await _git.GetStashesAsync(root), await _git.IsMergeInProgressAsync(root));
        });
    }

    /// <summary>Enter or Space on the highlighted line.</summary>
    public void Activate()
    {
        switch (_current?.Item)
        {
            case (GitFileStatus, bool):
                ToggleStage();
                break;
            case GitBranch { IsCurrent: false } branch:
                Run($"Checking out {branch.Name}…", $"On {branch.Name}.", root => branch.IsRemote
                    ? _git.CheckoutRemoteBranchAsync(root, branch.Name)
                    : _git.CheckoutBranchAsync(root, branch.Name));
                break;
            case GitCommit:
                _patchStale = true;
                break;
            case GitStash stash:
                Run("Applying the stash…", "Applied.", root => _git.StashApplyAsync(root, stash.Index));
                break;
        }
    }

    public void ToggleStage()
    {
        if (_current?.Item is (GitFileStatus file, bool staged))
        {
            Run(staged ? $"Unstaging {file.Path}…" : $"Staging {file.Path}…", staged ? $"Unstaged {file.Path}." : $"Staged {file.Path}.",
                root => staged ? _git.UnstageAsync(root, file.Path) : _git.StageAsync(root, file.Path));
        }
    }

    public void All()
    {
        if (_section == GitSection.Stashes)
        {
            Activate();
        }
        else if (_snapshot.Status.Unstaged.Count > 0)
        {
            Run("Staging everything…", "Staged everything.", root => _git.StageAllAsync(root));
        }
        else
        {
            Run("Unstaging everything…", "Unstaged everything.", root => _git.UnstageAllAsync(root));
        }
    }

    public void Discard()
    {
        if (_current?.Item is (GitFileStatus file, false))
        {
            Ask($"Discard the changes of {file.Path}? (y/n)", $"Discarded {file.Path}.", root => _git.DiscardAsync(root, file.Path, file.IsUntracked));
        }
    }

    public void Commit(string message, bool amend) =>
        Run("Committing…", amend ? "Amended the last commit." : "Committed.", root => _git.CommitAsync(root, message, amend));

    /// <summary>The message of the last commit, for the amend prompt.</summary>
    public Task<string> LastMessageAsync() =>
        _snapshot.Root is { } root ? Task.Run(() => _git.GetLastCommitMessageAsync(root)) : Task.FromResult(string.Empty);

    public void NewBranch(string name) => Run($"Creating {name}…", $"Created and checked out {name}.", root => _git.CreateBranchAsync(root, name));

    public void Merge()
    {
        if (_current?.Item is GitBranch { IsCurrent: false } branch)
        {
            Run($"Merging {branch.Name}…", $"Merged {branch.Name}.", root => _git.MergeBranchAsync(root, branch.Name));
        }
    }

    public void DeleteBranch()
    {
        if (_current?.Item is GitBranch { IsCurrent: false, IsRemote: false } branch)
        {
            Ask($"Delete the branch {branch.Name}? (y/n)", $"Deleted {branch.Name}.", root => _git.DeleteBranchAsync(root, branch.Name, force: false));
        }
    }

    public void AbortMerge()
    {
        if (_snapshot.Merging)
        {
            Ask("Abort the merge? (y/n)", "Merge aborted.", root => _git.AbortMergeAsync(root));
        }
    }

    public void Fetch() => Run("Fetching…", "Fetched.", root => _git.FetchAsync(root));

    public void Pull() => Run("Pulling…", "Pulled.", root => _git.PullAsync(root));

    public void Push()
    {
        var upstream = _snapshot.Status.Upstream is null;
        Ask($"Push {_snapshot.Status.Branch}? (y/n)", "Pushed.", root => _git.PushAsync(root, setUpstream: upstream));
    }

    public void Stash(string message) => Run("Stashing…", "Stashed.", root => _git.StashPushAsync(root, message.Length == 0 ? null : message));

    public void Drop()
    {
        if (_current?.Item is GitStash stash)
        {
            Ask($"Drop stash@{{{stash.Index}}}? (y/n)", "Dropped.", root => _git.StashDropAsync(root, stash.Index));
        }
    }

    public void Answer(bool yes)
    {
        var asked = _asked;
        _asked = null;
        if (yes && asked is not null)
        {
            Status = "Working…";
            _action = Task.Run(() => asked(_snapshot.Root!));
        }
        else
        {
            Status = "Cancelled.";
        }
    }

    public void Scroll(int lines)
    {
        _scroll = Math.Clamp(_scroll + lines, 0, Math.Max(0, _patch.Count - 1));
        Diff = [.. _patch.Skip(_scroll).Take(200)];
    }

    public void Tick()
    {
        if (_action is { IsCompleted: true } acted)
        {
            _action = null;
            Status = acted.IsCompletedSuccessfully
                ? acted.Result.Success ? _done : acted.Result.Output.Trim().ReplaceLineEndings(" ")
                : acted.Exception?.GetBaseException().Message ?? "Cancelled.";
            Refresh();
        }
        if (_read is { IsCompleted: true } read)
        {
            _read = null;
            if (read.IsCompletedSuccessfully)
            {
                _snapshot = read.Result;
                if (Status == "Reading the repository…")
                {
                    Status = _snapshot.Root is null ? $"Not a git repository: {_folder}" : string.Empty;
                }
                Show();
            }
            else
            {
                Status = read.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_read is null && _readAgain)
        {
            _readAgain = false;
            Refresh();
        }
        if (_patchRead is { IsCompleted: true } patched)
        {
            _patchRead = null;
            _patch = patched.IsCompletedSuccessfully ? patched.Result.ReplaceLineEndings("\n").Split('\n') : [];
            _scroll = 0;
            Scroll(0);
        }
        if (_patchStale && _patchRead is null && _snapshot.Root is not null)
        {
            _patchStale = false;
            var root = _snapshot.Root;
            _patchRead = (root, _current?.Item) switch
            {
                ({ } at, (GitFileStatus file, bool staged)) => Task.Run(() => _git.GetDiffAsync(at, file.Path, staged, file.IsUntracked)),
                ({ } at, GitCommit commit) => Task.Run(() => _git.GetCommitDiffAsync(at, commit.ShortHash)),
                _ => Task.FromResult(string.Empty),
            };
        }
    }

    private void Ask(string question, string done, Func<string, Task<GitResult>> action)
    {
        if (_snapshot.Root is null || IsBusy)
        {
            Status = IsBusy ? "Git is still working; try again." : Status;
            return;
        }
        _done = done;
        _asked = action;
        Status = question;
    }

    private void Run(string running, string done, Func<string, Task<GitResult>> action)
    {
        if (_snapshot.Root is not { } root || IsBusy)
        {
            Status = IsBusy ? "Git is still working; try again." : Status;
            return;
        }
        _done = done;
        Status = running;
        _action = Task.Run(() => action(root));
    }

    private void Show()
    {
        if (_snapshot.Root is null)
        {
            // What the original shows for a folder outside a repository: the reason, and how to get the view.
            Heading = "No repository";
            Rows = [];
            OnPropertyChanged(nameof(InRepository));
            _patch = [$"Not a git repository: {_folder}", string.Empty, "  Open a folder inside a repository in the panel, then press Ctrl+G again."];
            Diff = [.. _patch];
            Status = $"Not a git repository: {_folder}";
            return;
        }
        var status = _snapshot.Status;
        OnPropertyChanged(nameof(InRepository));
        Heading = _snapshot.Root is null
            ? "No repository"
            : $"{status.Branch}{(status.Upstream is null ? string.Empty : $" → {status.Upstream} +{status.Ahead} -{status.Behind}")}" +
              $"{(_snapshot.Merging ? "  MERGING (A aborts)" : string.Empty)}   [{_section}]";
        var keep = _current?.Text;
        var at = _current is null ? 0 : Math.Max(0, _rows.ToList().IndexOf(_current));
        IEnumerable<GitRow> rows = _section switch
        {
            GitSection.Changes => status.Staged.Select(file => new GitRow((file, true), $"staged    {file.IndexStatus} {file.Path}"))
                .Concat(status.Unstaged.Select(file => new GitRow((file, false), $"unstaged  {(file.IsUntracked ? '?' : file.WorkTreeStatus)} {file.Path}"))),
            GitSection.Branches => _snapshot.Branches.Select(branch => new GitRow(branch, $"{(branch.IsCurrent ? '*' : ' ')} {branch.Name}")),
            GitSection.Log => _snapshot.Commits.Select(commit => new GitRow(commit, $"{commit.ShortHash} {commit.Subject}  — {commit.Author}, {commit.RelativeDate}")),
            _ => _snapshot.Stashes.Select(stash => new GitRow(stash, $"stash@{{{stash.Index}}} {stash.Message}")),
        };
        Rows = [.. rows];
        _current = Rows.FirstOrDefault(row => row.Text == keep) ?? (Rows.Count == 0 ? null : Rows[Math.Min(at, Rows.Count - 1)]);
        OnPropertyChanged(nameof(Current));
        _patchStale = true;
    }
}

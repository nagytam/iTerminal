using iTerminal.Application.Services.Git;
using iTerminal.Domain.Model.Git;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The five lists of the git client, in the order shown: the unstaged and staged changes, branches, commits and stashes.</summary>
public enum GitSection
{
    Unstaged,
    Staged,
    Branches,
    Commits,
    Stashes,
}

/// <summary>A line of a list: a changed file, a branch, a commit or a stash.</summary>
public sealed record GitRow(object Item, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// One of the git client's lists: its heading with the count, its rows and the row that is highlighted. The highlighted row is what
/// the keys act on while this list has the focus.
/// </summary>
public sealed class GitList(GitSection section, Action<GitSection> highlighted) : ObservableModel
{
    private string _title = string.Empty;
    private IReadOnlyList<GitRow> _rows = [];
    private GitRow? _current;

    public GitSection Section { get; } = section;

    public string Title { get => _title; set => Set(ref _title, value); }

    public IReadOnlyList<GitRow> Rows
    {
        get => _rows;
        set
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
                highlighted(Section);
            }
        }
    }
}

/// <summary>
/// The git client over the repository of the active folder. Git runs on background tasks, one action at a time; discarding, deleting a
/// branch, dropping a stash and pushing ask first.
/// </summary>
public sealed class GitModel : ObservableModel
{
    private const int LogLimit = 100;

    private sealed record Snapshot(string? Root, GitRepositoryStatus Status, IReadOnlyList<GitBranch> Branches, IReadOnlyList<GitCommit> Commits,
        IReadOnlyList<GitStash> Stashes, bool Merging);

    private readonly IGitService _git;
    private readonly string _folder;
    private readonly GitList[] _lists;
    private Snapshot _snapshot = new(null, GitRepositoryStatus.Empty, [], [], [], false);
    private IReadOnlyList<string> _diff = [];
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
        Unstaged = new GitList(GitSection.Unstaged, OnHighlighted);
        Staged = new GitList(GitSection.Staged, OnHighlighted);
        Branches = new GitList(GitSection.Branches, OnHighlighted);
        Commits = new GitList(GitSection.Commits, OnHighlighted);
        Stashes = new GitList(GitSection.Stashes, OnHighlighted);
        _lists = [Unstaged, Staged, Branches, Commits, Stashes];
        Forward(Unstaged, nameof(Unstaged));
        Forward(Staged, nameof(Staged));
        Forward(Branches, nameof(Branches));
        Forward(Commits, nameof(Commits));
        Forward(Stashes, nameof(Stashes));
        Refresh();
    }

    private GitList Unstaged { get; }

    private GitList Staged { get; }

    private GitList Branches { get; }

    private GitList Commits { get; }

    private GitList Stashes { get; }

    // The bindings name one property each, so every list's heading, rows and highlight are flat properties here.
    public string UnstagedTitle => Unstaged.Title;

    public IReadOnlyList<GitRow> UnstagedRows => Unstaged.Rows;

    public GitRow? UnstagedCurrent { get => Unstaged.Current; set => Unstaged.Current = value; }

    public string StagedTitle => Staged.Title;

    public IReadOnlyList<GitRow> StagedRows => Staged.Rows;

    public GitRow? StagedCurrent { get => Staged.Current; set => Staged.Current = value; }

    public string BranchesTitle => Branches.Title;

    public IReadOnlyList<GitRow> BranchesRows => Branches.Rows;

    public GitRow? BranchesCurrent { get => Branches.Current; set => Branches.Current = value; }

    public string CommitsTitle => Commits.Title;

    public IReadOnlyList<GitRow> CommitsRows => Commits.Rows;

    public GitRow? CommitsCurrent { get => Commits.Current; set => Commits.Current = value; }

    public string StashesTitle => Stashes.Title;

    public IReadOnlyList<GitRow> StashesRows => Stashes.Rows;

    public GitRow? StashesCurrent { get => Stashes.Current; set => Stashes.Current = value; }

    public string Heading { get => _heading; private set => Set(ref _heading, value); }

    /// <summary>Whether the folder is in a repository: outside one, the list is hidden and the reason fills the body.</summary>
    public bool InRepository => _snapshot.Root is not null;

    public string Status
    {
        get => _status;
        private set
        {
            Set(ref _status, value);
            OnPropertyChanged(nameof(Footer));
        }
    }

    /// <summary>
    /// The one row under the lists, as the footer: what the focused list's keys do, or the status while there is one. The
    /// merge abort is named while a merge is in progress.
    /// </summary>
    public string Footer
    {
        get
        {
            if (Status.Length > 0)
            {
                return Status;
            }
            if (DetailFocused)
            {
                return DetailFooter;
            }
            var panel = _section switch
            {
                GitSection.Unstaged => "Space:stage  a:stage-all  d:discard  c:commit",
                GitSection.Staged => "Space:unstage  a:unstage-all  c:commit",
                GitSection.Branches => "Space:checkout  n:new  m:merge  D:delete",
                GitSection.Commits => "Up/Dn:show patch",
                _ => "Space:pop  a:apply  x:drop",
            };
            var merge = _snapshot.Merging ? "  A:abort-merge" : string.Empty;
            return panel + "   Tab:panel  p/P:pull/push  ?:keys  Esc:close" + merge;
        }
    }

    /// <summary>The footer while the details pane has the focus: the keys that scroll the patch, and the common keys.</summary>
    private const string DetailFooter = "Up/Dn:scroll  Home/End:top/bottom   Tab:panel  r:refresh  ?:keys  Esc:close";

    /// <summary>
    /// Whether the details pane has the focus. Its keys scroll the patch; the section that was worked in stays the one the keys act on,
    /// and it does not change while the detail pane has the focus.
    /// </summary>
    public bool DetailFocused { get; private set; }

    /// <summary>Records whether the details pane has the focus; the footer changes with it.</summary>
    public void FocusDetail(bool focused)
    {
        if (DetailFocused != focused)
        {
            DetailFocused = focused;
            OnPropertyChanged(nameof(Footer));
        }
    }

    /// <summary>
    /// The heading of the details pane: what it shows for the highlighted row. The dialog adds the reader's
    /// position in a long patch to it.
    /// </summary>
    public string DetailTitle => Highlighted?.Item switch
    {
        (GitFileStatus file, bool staged) => $"{(staged ? "Staged" : "Working tree")}: {file.Path}",
        GitBranch => "Branch",
        GitCommit commit => $"Commit {commit.ShortHash}",
        GitStash => "Stash",
        _ => "Details",
    };

    public IReadOnlyList<string> Diff
    {
        get => _diff;
        private set
        {
            _diff = value;
            OnPropertyChanged(nameof(Diff));
        }
    }

    /// <summary>The section whose list has the focus. The keys act on its highlighted row, and the details pane shows it.</summary>
    public GitSection Section => _section;

    /// <summary>The rows each list holds, in the order of <see cref="GitSection"/>: the dialog sizes the lists from them.</summary>
    public IReadOnlyList<int> SectionRowCounts => [Unstaged.Rows.Count, Staged.Rows.Count, Branches.Rows.Count, Commits.Rows.Count, Stashes.Rows.Count];

    /// <summary>Records which list has the focus, as the dialog's focus moves.</summary>
    public void Focus(GitSection section)
    {
        if (_section != section)
        {
            _section = section;
            OnPropertyChanged(nameof(DetailTitle));
            OnPropertyChanged(nameof(Footer));
            _patchStale = true;
        }
    }

    /// <summary>The highlighted row of the focused list, or null when that list is empty.</summary>
    private GitRow? Highlighted => _lists[(int)_section].Current;

    /// <summary>A list's own change reaches the bindings of this model, under the list's name.</summary>
    private void Forward(GitList list, string name) => list.PropertyChanged += (_, e) => OnPropertyChanged(name + e.PropertyName);

    /// <summary>A list's highlight moved: the details pane follows it.</summary>
    private void OnHighlighted(GitSection section)
    {
        _patchStale = true;
        OnPropertyChanged(nameof(DetailTitle));
    }

    public bool IsAsking => _asked is not null;

    /// <summary>Whether an action is running. Reading the repository again does not count: an action may start meanwhile.</summary>
    public bool IsBusy => _action is not null;

    /// <summary>Says why a key was not acted on while an action runs; the status line keeps it until the next change.</summary>
    public void SayStillWorking()
    {
        if (IsBusy)
        {
            Status = "Git is still working; try again.";
        }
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
        switch (Highlighted?.Item)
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
        if (Highlighted?.Item is (GitFileStatus file, bool staged))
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
        if (Highlighted?.Item is (GitFileStatus file, false))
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
        if (Highlighted?.Item is GitBranch { IsCurrent: false } branch)
        {
            Run($"Merging {branch.Name}…", $"Merged {branch.Name}.", root => _git.MergeBranchAsync(root, branch.Name));
        }
    }

    public void DeleteBranch()
    {
        if (Highlighted?.Item is GitBranch { IsCurrent: false, IsRemote: false } branch)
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
        if (Highlighted?.Item is GitStash stash)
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
            Diff = patched.IsCompletedSuccessfully ? patched.Result.ReplaceLineEndings("\n").Split('\n') : [];
        }
        if (_patchStale && _patchRead is null && _snapshot.Root is not null)
        {
            _patchStale = false;
            var root = _snapshot.Root;
            if (Highlighted?.Item is GitStash stash)
            {
                // A stash has no patch to read: the pane names it, gives its message and the keys that act on it.
                Diff = [$"stash@{{{stash.Index}}}", stash.Message, string.Empty, "Space/Enter pop   a apply   x drop"];
                return;
            }
            if (_section == GitSection.Stashes && Highlighted is null)
            {
                Diff = ["(no stashes)", string.Empty, "S stashes every change, untracked files included."];
                return;
            }
            if (_section == GitSection.Branches)
            {
                // A branch has no patch to read: the pane gives its name, its upstream and the keys that act on it.
                Diff = Highlighted?.Item is GitBranch branch ? BranchDetail(branch) : [];
                return;
            }
            _patchRead = (root, Highlighted?.Item) switch
            {
                ({ } at, (GitFileStatus file, bool staged)) => Task.Run(() => _git.GetDiffAsync(at, file.Path, staged, file.IsUntracked)),
                ({ } at, GitCommit commit) => Task.Run(() => _git.GetCommitDiffAsync(at, commit.ShortHash)),
                _ => Task.FromResult(string.Empty),
            };
        }
    }

    /// <summary>The lines the pane shows for a branch: what it is, its upstream, and the keys that act on it.</summary>
    private static IReadOnlyList<string> BranchDetail(GitBranch branch)
    {
        if (branch.IsRemote)
        {
            return [$"remote branch {branch.Name}", string.Empty, "Space/Enter creates a local branch tracking it."];
        }

        return
        [
            $"branch {branch.Name}" + (branch.IsCurrent ? "  (current)" : string.Empty),
            branch.Upstream is null ? "upstream: (none)" : $"upstream: {branch.Upstream}",
            string.Empty,
            "Space/Enter checkout   m merge   D delete   n new",
        ];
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
            // What is shown for a folder outside a repository: the reason, and how to get the view.
            Heading = "No repository";
            foreach (GitList list in _lists)
            {
                Fill(list, [], list.Section.ToString());
            }
            OnPropertyChanged(nameof(InRepository));
            Diff = [$"Not a git repository: {_folder}", string.Empty, "  Open a folder inside a repository in the panel, then press Ctrl+G again."];
            Status = $"Not a git repository: {_folder}";
            return;
        }

        var status = _snapshot.Status;
        OnPropertyChanged(nameof(InRepository));
        // The branch line: [branch], the upstream or "(no upstream)", the ahead and behind counts, then the folder's root.
        var parts = new List<string> { $"[{status.Branch}]" };
        if (status.Upstream is null)
        {
            parts.Add("(no upstream)");
        }
        else
        {
            parts.Add($"-> {status.Upstream}");
            if (status.Ahead > 0) parts.Add($"ahead {status.Ahead}");
            if (status.Behind > 0) parts.Add($"behind {status.Behind}");
        }
        if (_snapshot.Merging)
        {
            parts.Add("[MERGING]");
        }
        Heading = $"{string.Join("  ", parts)}   {_snapshot.Root}";
        Fill(Unstaged, status.Unstaged.Select(file => new GitRow((file, false), $" {(file.IsUntracked ? '?' : file.WorkTreeStatus)} {file.Path}")).ToList(),
            $" Unstaged ({status.Unstaged.Count})");
        Fill(Staged, status.Staged.Select(file => new GitRow((file, true), $" {file.IndexStatus} {file.Path}")).ToList(),
            $" Staged ({status.Staged.Count})");
        Fill(Branches, _snapshot.Branches.Select(branch => new GitRow(branch, $" {(branch.IsCurrent ? '*' : ' ')} {branch.Name}")).ToList(),
            $" Branches ({_snapshot.Branches.Count(branch => !branch.IsRemote)})");
        Fill(Commits, _snapshot.Commits.Select(commit => new GitRow(commit, $" {commit.ShortHash} {commit.Subject}")).ToList(),
            $" Commits ({_snapshot.Commits.Count})");
        Fill(Stashes, _snapshot.Stashes.Select(stash => new GitRow(stash, $" {{{stash.Index}}} {stash.Message}")).ToList(),
            $" Stashes ({_snapshot.Stashes.Count})");
        _patchStale = true;
    }

    /// <summary>
    /// Sets a list's heading and rows. The highlight stays on the same row when it is still there, and otherwise moves to the row at the
    /// same position, as the single list did.
    /// </summary>
    private static void Fill(GitList list, IReadOnlyList<GitRow> rows, string title)
    {
        var keep = list.Current?.Text;
        var at = list.Current is null ? 0 : Math.Max(0, list.Rows.ToList().IndexOf(list.Current));
        list.Title = title;
        list.Rows = rows;
        list.Current = rows.FirstOrDefault(row => row.Text == keep) ?? (rows.Count == 0 ? null : rows[Math.Min(at, rows.Count - 1)]);
    }
}

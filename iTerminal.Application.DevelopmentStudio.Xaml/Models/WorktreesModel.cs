using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

public sealed record WorktreeRow(GitWorktree Worktree)
{
    public override string ToString() => $"{Worktree.Branch ?? "(detached)",-24} {Worktree.WorktreePath}";
}

/// <summary>The git worktrees of the repository: open one, add one, remove one after a y. The first is the repository itself.</summary>
public sealed class WorktreesModel : ObservableModel
{
    public const string Footer = "Enter open  a add  d remove  Esc close";

    private readonly IGitWorktreeService _worktrees;
    private readonly string _folder;
    private IReadOnlyList<WorktreeRow> _rows = [];
    private WorktreeRow? _current;
    private WorktreeRow? _removing;
    private string _status = "Reading the worktrees…";
    private string? _root;
    private Task<IReadOnlyList<WorktreeRow>>? _list;
    private Task? _change;

    public WorktreesModel(IGitWorktreeService worktrees, string folder)
    {
        _worktrees = worktrees;
        _folder = folder;
        Refresh();
    }

    public IReadOnlyList<WorktreeRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public WorktreeRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _removing is not null;

    public void Add(string name)
    {
        if (_root is { } root && !string.IsNullOrWhiteSpace(name) && _change is null)
        {
            Status = $"Adding {name.Trim()}…";
            _change = Task.Run(() => _worktrees.AddAsync(root, name.Trim()));
        }
    }

    public void AskRemove()
    {
        if (Current is not { } row)
        {
            return;
        }
        if (Rows.Count > 0 && row == Rows[0])
        {
            Status = "The repository's own folder cannot be removed.";
            return;
        }
        _removing = row;
        Status = $"Remove the worktree {row.Worktree.Branch}? (y/n)";
    }

    public void Answer(bool yes)
    {
        var row = _removing;
        _removing = null;
        if (!yes || row is null || _root is not { } root || _change is not null)
        {
            Status = "Nothing was removed.";
            return;
        }
        Status = "Removing…";
        _change = Task.Run(() => _worktrees.RemoveAsync(root, row.Worktree.WorktreePath));
    }

    public void Tick()
    {
        if (_change is { IsCompleted: true } changed)
        {
            _change = null;
            if (changed.IsCompletedSuccessfully)
            {
                Refresh();
            }
            else
            {
                Status = changed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            if (listed.IsCompletedSuccessfully)
            {
                Rows = listed.Result;
                _current = Rows.Count > 0 ? Rows[0] : null;
                OnPropertyChanged(nameof(Current));
                Status = Rows.Count == 0 ? "This folder is not in a git repository." : $"{Rows.Count} worktrees.";
            }
            else
            {
                Status = listed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
    }

    private void Refresh() => _list = Task.Run<IReadOnlyList<WorktreeRow>>(async () =>
    {
        _root = await _worktrees.FindRepositoryRootAsync(_folder);
        return _root is null ? [] : [.. (await _worktrees.ListAsync(_root)).Select(tree => new WorktreeRow(tree))];
    });
}

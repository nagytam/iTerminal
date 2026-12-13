using iTerminal.Application.Services.Workspaces;
using iTerminal.Domain.Model.Workspaces;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// One workspace: its number key, a mark (● it is what is on screen, ○ it was the last one used but the screen has moved on), its name and
/// the two places it opens.
/// </summary>
public sealed record WorkspaceRow(int Index, Workspace Workspace, string Mark)
{
    public override string ToString() =>
        $"{(Index < 9 ? (Index + 1).ToString() : " ")} {Mark} {Workspace.Name,-20} {Workspace.Layout.LeftUrl}  |  {Workspace.Layout.RightUrl}";
}

/// <summary>
/// Ctrl+Shift+F2: the workspaces. Enter or 1-9 puts one back, S saves the screen as a new one (a name in use is replaced after a y),
/// U overwrites the highlighted one with the screen as it is, R renames it and D deletes it, each asking first.
/// </summary>
public sealed class WorkspacesModel(IWorkspaceService workspaces) : ObservableModel
{
    public const string Footer = "Enter/1-9 open  S save  U update  R rename  D delete  Esc close";

    private IReadOnlyList<WorkspaceRow> _rows = [];
    private WorkspaceRow? _current;
    private string _name = string.Empty;
    private string _status = string.Empty;
    private string? _renaming;
    private bool _naming;
    private Func<string>? _pending;

    public IReadOnlyList<WorkspaceRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public WorkspaceRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string NameLabel => !_naming ? "Name" : _renaming is null ? "Save as" : "Rename to";

    public string Status
    {
        get => _status;
        set => Set(ref _status, value);
    }

    public bool IsAsking => _pending is not null;

    public void Load(string? select = null)
    {
        var keep = select ?? _current?.Workspace.Name;
        var active = workspaces.ActiveName;
        Rows = [.. workspaces.GetAll().Select((workspace, index) => new WorkspaceRow(index, workspace,
            workspaces.IsCurrent(workspace) ? "●" : workspace.Name == active ? "○" : " "))];
        _current = Rows.FirstOrDefault(row => row.Workspace.Name == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        if (Status.Length == 0)
        {
            Status = Rows.Count == 0 ? "No workspaces yet; S saves this screen as one." : $"{Rows.Count} workspaces.";
        }
    }

    /// <summary>The workspace a number key names, or null.</summary>
    public string? NameAt(int index) => index < _rows.Count ? _rows[index].Workspace.Name : null;

    public void BeginSave()
    {
        _renaming = null;
        Begin(workspaces.SuggestName(), "Type a name; Enter saves this screen, Esc cancels.");
    }

    public bool BeginRename()
    {
        if (_current?.Workspace.Name is not { } name)
        {
            return false;
        }
        _renaming = name;
        Begin(name, "Type the new name; Enter renames, Esc cancels.");
        return true;
    }

    /// <summary>The name box's Enter. False, with the reason, when the name is refused.</summary>
    public bool Commit()
    {
        var name = _name.Trim();
        if (workspaces.ValidateName(name, _renaming) is { } problem)
        {
            Status = problem;
            return false;
        }
        var renaming = _renaming;
        CancelNaming();
        if (renaming is not null)
        {
            workspaces.Rename(renaming, name);
            Status = $"Renamed to {name}.";
            Load(name);
            return true;
        }
        if (_rows.Any(row => string.Equals(row.Workspace.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            Ask($"Replace the workspace {name}? (y/n)", () => Store(name, "Saved"));
            return true;
        }
        Status = Store(name, "Saved");
        Load(name);
        return true;
    }

    public void CancelNaming()
    {
        _naming = false;
        _renaming = null;
        Name = string.Empty;
        OnPropertyChanged(nameof(NameLabel));
    }

    public void AskUpdate()
    {
        if (_current?.Workspace.Name is { } name)
        {
            Ask($"Overwrite {name} with the screen as it is now? (y/n)", () => Store(name, "Updated"));
        }
    }

    public void AskDelete()
    {
        if (_current?.Workspace.Name is { } name)
        {
            Ask($"Delete the workspace {name}? (y/n)", () =>
            {
                workspaces.Delete(name);
                return $"Deleted {name}.";
            });
        }
    }

    public void Answer(bool yes)
    {
        if (_pending is not { } work)
        {
            return;
        }
        _pending = null;
        Status = yes ? work() : "Kept.";
        Load();
    }

    private string Store(string name, string done)
    {
        workspaces.Save(name);
        return $"{done} {name}.";
    }

    private void Ask(string question, Func<string> work)
    {
        _pending = work;
        Status = question;
    }

    private void Begin(string text, string hint)
    {
        _naming = true;
        Name = text;
        OnPropertyChanged(nameof(NameLabel));
        Status = hint;
    }
}

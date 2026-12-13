using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the direction box.</summary>
public sealed record DirectionChoice(SyncDirection Direction)
{
    public override string ToString() => Direction switch
    {
        SyncDirection.Both => "both ways, newer wins",
        SyncDirection.LeftToRight => "left to right",
        _ => "right to left",
    };
}

/// <summary>
/// Synchronises the two panels' folders: it compares them (<see cref="FolderComparer"/>), plans what it would do
/// (<see cref="FolderSynchronizer"/>) and lists the plan before any of it runs. The options are the direction, the subfolders, and, one
/// way only, whether what only the target has is deleted. A change to an option throws the preview away; a plan with deletions asks
/// for a second Enter.
/// </summary>
public sealed class SyncModel(IFileSystem files, string left, string right) : ObservableModel
{
    private DirectionChoice _direction = Directions[0];
    private bool _subfolders = true;
    private bool _deleteExtras;
    private SyncPlan? _plan;
    private string _rows = string.Empty;
    private string _status = "Enter compares the folders and lists the plan; nothing is changed yet.";
    private bool _confirming;
    private Task? _work;

    public static IReadOnlyList<DirectionChoice> Directions { get; } = [.. Enum.GetValues<SyncDirection>().Select(direction => new DirectionChoice(direction))];

    public string Heading => $"{left}  <->  {right}";

    public DirectionChoice Direction
    {
        get => _direction;
        set
        {
            if (value is not null && Set(ref _direction, value))
            {
                Discard();
            }
        }
    }

    public bool Subfolders
    {
        get => _subfolders;
        set
        {
            if (Set(ref _subfolders, value))
            {
                Discard();
            }
        }
    }

    /// <summary>One way only: what the target has and the source does not is deleted.</summary>
    public bool DeleteExtras
    {
        get => _deleteExtras;
        set
        {
            if (Set(ref _deleteExtras, value))
            {
                Discard();
            }
        }
    }

    /// <summary>The planned actions, one per line.</summary>
    public string Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public SyncPlan? Plan => _plan;

    public bool IsBusy => _work is { IsCompleted: false };

    public static string Footer => "Enter preview, then run  Tab next  Space tick  Esc close";

    /// <summary>Compares the folders on a background task; <see cref="Tick"/> shows the plan when it lands.</summary>
    public void StartPreview()
    {
        if (IsBusy)
        {
            return;
        }
        Discard();
        if (Nested(left, right) || Nested(right, left))
        {
            Status = "A folder cannot be synchronised with one of its own subfolders.";
            return;
        }
        Status = "Comparing…";
        var options = new CompareOptions(CompareMode.SizeAndDate, _subfolders);
        var sync = new SyncOptions(_direction.Direction, _deleteExtras);
        _work = Task.Run(async () =>
        {
            var result = await FolderComparer.CompareAsync(left, files, right, files, options, null, CancellationToken.None);
            return FolderSynchronizer.Plan(result, sync);
        });
    }

    /// <summary>On the idle passes: the plan, once the comparison is done.</summary>
    public void Tick()
    {
        if (_work is not Task<SyncPlan> work || !work.IsCompleted || _plan is not null)
        {
            return;
        }
        _work = null;
        if (work.IsFaulted)
        {
            Status = $"Could not compare: {work.Exception?.GetBaseException().Message}";
            return;
        }
        _plan = work.Result;
        Rows = string.Join('\n', _plan.Actions.Select(action => action.Describe()));
        Status = _plan.Summary() + (_plan.IsEmpty ? string.Empty : "  Enter runs it.");
    }

    /// <summary>
    /// Enter: the plan to run, or null while there is none yet (a preview starts), it is empty, or it deletes and this is the first Enter.
    /// </summary>
    public SyncPlan? Confirm()
    {
        if (_plan is null)
        {
            StartPreview();
            return null;
        }
        if (_plan.IsEmpty)
        {
            Status = "Nothing to synchronise: the folders match.";
            return null;
        }
        if (_plan.Deletes > 0 && !_confirming)
        {
            _confirming = true;
            Status = $"{_plan.Summary()} Deletions go to the recycle bin where there is one. Enter again to run.";
            return null;
        }
        return _plan;
    }

    /// <summary>Whether <paramref name="inner"/> is <paramref name="outer"/> or inside it.</summary>
    private static bool Nested(string outer, string inner)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var o = Path.TrimEndingDirectorySeparator(Path.GetFullPath(outer));
        var i = Path.TrimEndingDirectorySeparator(Path.GetFullPath(inner));
        return string.Equals(o, i, comparison) || i.StartsWith(o + Path.DirectorySeparatorChar, comparison);
    }

    private void Discard()
    {
        _plan = null;
        _confirming = false;
        Rows = string.Empty;
        Status = "Enter compares the folders and lists the plan; nothing is changed yet.";
    }
}

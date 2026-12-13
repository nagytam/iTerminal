using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the compare-by box.</summary>
public sealed record CompareModeChoice(CompareMode Mode)
{
    public override string ToString() => Mode switch
    {
        CompareMode.SizeAndDate => "size and date",
        CompareMode.SizeOnly => "size only",
        _ => "content (reads both files)",
    };
}

/// <summary>
/// Shift+F2: compares the two panels' folders (<see cref="FolderComparer"/>) and lists every difference. Accepted, it marks in each panel
/// what that side has and the other lacks or holds an older copy of, so F5 from either panel copies exactly those across; what differs
/// with no newer side is listed but marked on neither, since which copy should win is the user's call.
/// </summary>
public sealed class CompareModel(IFileSystem files, string left, string right) : ObservableModel
{
    private CompareModeChoice _mode = Modes[0];
    private bool _subfolders;
    private CompareResult? _result;
    private string _rows = string.Empty;
    private string _status = "Enter compares; nothing is marked until the next Enter.";
    private Task<CompareResult>? _work;

    public static IReadOnlyList<CompareModeChoice> Modes { get; } = [.. Enum.GetValues<CompareMode>().Select(mode => new CompareModeChoice(mode))];

    public string Heading => $"{left}  <->  {right}";

    public CompareModeChoice Mode
    {
        get => _mode;
        set
        {
            if (value is not null && Set(ref _mode, value))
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

    public bool IsBusy => _work is { IsCompleted: false };

    public static string Footer => "Enter compare, then mark the newer side  Tab next  Esc close";

    /// <summary>Enter: compares when there is no result yet (null), or hands over the result to mark.</summary>
    public CompareResult? Confirm()
    {
        if (_result is not null)
        {
            return _result;
        }
        if (!IsBusy)
        {
            Status = "Comparing…";
            var options = new CompareOptions(_mode.Mode, _subfolders);
            _work = Task.Run(() => FolderComparer.CompareAsync(left, files, right, files, options, null, CancellationToken.None));
        }
        return null;
    }

    /// <summary>On the idle passes: the differences, once the comparison is done.</summary>
    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        if (work.IsFaulted)
        {
            Status = $"Could not compare: {work.Exception?.GetBaseException().Message}";
            return;
        }
        _result = work.Result;
        var differences = _result.Differences.ToList();
        Rows = string.Join('\n', differences.Select(item => $"{Symbol(item.Kind)}  {item.Path}{(item.IsFolder ? "/" : string.Empty)}"));
        Status = differences.Count == 0
            ? "The folders match."
            : $"{differences.Count} differences: {_result.Count(DiffKind.LeftOnly)} only left, {_result.Count(DiffKind.RightOnly)} only right, "
              + $"{_result.Count(DiffKind.LeftNewer) + _result.Count(DiffKind.RightNewer)} newer, {_result.Count(DiffKind.Different)} different. Enter marks.";
    }

    /// <summary>Which rows of a panel are marked: the top-level names this side has and the other lacks or holds older.</summary>
    public static IReadOnlySet<string> NewerOn(CompareResult result, bool leftSide) =>
        result.Items.Where(item => item.IsTopLevel && (leftSide
                ? item.Kind is DiffKind.LeftOnly or DiffKind.LeftNewer
                : item.Kind is DiffKind.RightOnly or DiffKind.RightNewer))
            .Select(item => item.Name).ToHashSet(StringComparer.Ordinal);

    private static string Symbol(DiffKind kind) => kind switch
    {
        DiffKind.LeftOnly => "<  only left ",
        DiffKind.RightOnly => " > only right",
        DiffKind.LeftNewer => "<  newer left",
        DiffKind.RightNewer => " > newer right",
        _ => "<> different ",
    };

    private void Discard()
    {
        _result = null;
        Rows = string.Empty;
        Status = "Enter compares; nothing is marked until the next Enter.";
    }
}

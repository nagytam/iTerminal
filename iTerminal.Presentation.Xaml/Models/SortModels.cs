namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What a panel is ordered by. Folders stay before files, and ".." first, in every order but <see cref="AsListed"/>'s files.</summary>
public enum SortKey
{
    Name,
    Extension,
    Size,
    Date,
    AsListed,
}

/// <summary>A panel's order: the key, and whether it is reversed.</summary>
public sealed record PanelOrder(SortKey Key, bool Descending)
{
    public static readonly PanelOrder Default = new(SortKey.Name, false);

    /// <summary>The order a saved setting names; "as listed" and the keys share their names with the application's modes.</summary>
    public static PanelOrder From(iTerminal.Domain.Model.PanelSort sort) => new(Enum.Parse<SortKey>(sort.Mode.ToString()), sort.Descending);

    public string ToSetting() => new iTerminal.Domain.Model.PanelSort(Enum.Parse<iTerminal.Domain.Model.PanelSortMode>(Key.ToString()), Descending).Serialize();

    public static string NameOf(SortKey key) => key switch
    {
        SortKey.Name => "Name",
        SortKey.Extension => "Extension",
        SortKey.Size => "Size",
        SortKey.Date => "Date",
        _ => "As listed",
    };

    /// <summary>Orders the rows: ".." first, then the folders, then the files, each by the key, reversed when asked.</summary>
    public IReadOnlyList<FileEntry> Apply(IEnumerable<FileEntry> entries)
    {
        var rows = entries.ToList();
        var parent = rows.Where(row => row.Name == "..").ToList();
        var folders = Order(rows.Where(row => row.IsFolder && row.Name != ".."));
        var files = Order(rows.Where(row => !row.IsFolder));
        return [.. parent, .. folders, .. files];
    }

    private IEnumerable<FileEntry> Order(IEnumerable<FileEntry> rows)
    {
        var comparer = StringComparer.CurrentCultureIgnoreCase;
        IEnumerable<FileEntry> ordered = Key switch
        {
            SortKey.Extension => rows.OrderBy(row => Path.GetExtension(row.Name), comparer).ThenBy(row => row.Name, comparer),
            SortKey.Size => rows.OrderBy(row => row.Size).ThenBy(row => row.Name, comparer),
            SortKey.Date => rows.OrderBy(row => row.Modified).ThenBy(row => row.Name, comparer),
            SortKey.AsListed => rows,
            _ => rows.OrderBy(row => row.Name, comparer),
        };
        return Descending ? ordered.Reverse() : ordered;
    }
}

/// <summary>A row of the Sort dialog: the key, marked when it is the panel's order now.</summary>
public sealed record SortChoice(SortKey Key, string Text)
{
    public override string ToString() => Text;
}

/// <summary>Shift+F11: the keys, the one under the cursor, and whether the order is reversed.</summary>
public sealed class SortModel : ObservableModel
{
    private readonly PanelOrder _applied;
    private SortChoice? _current;
    private bool _descending;

    public SortModel(PanelOrder applied)
    {
        _applied = applied;
        _descending = applied.Descending;
        Choices = [.. Enum.GetValues<SortKey>().Select(key => new SortChoice(key,
            (key == applied.Key ? "• " : "  ") + PanelOrder.NameOf(key)))];
        _current = Choices.First(choice => choice.Key == applied.Key);
    }

    public IReadOnlyList<SortChoice> Choices { get; }

    /// <summary>The key the panel is sorted by now, marked with a dot.</summary>
    public SortKey AppliedKey => _applied.Key;

    public SortChoice? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public bool Descending
    {
        get => _descending;
        private set
        {
            if (Set(ref _descending, value))
            {
                OnPropertyChanged(nameof(Direction));
            }
        }
    }

    public string Direction => Descending ? "Order: descending" : "Order: ascending";

    public static string Footer => "Enter apply  N E S D A choose  R reverse  Esc cancel";

    public void Reverse() => Descending = !Descending;

    /// <summary>The key whose first letter was typed, or null.</summary>
    public SortChoice? ChoiceFor(char letter) =>
        Choices.FirstOrDefault(choice => char.ToLowerInvariant(PanelOrder.NameOf(choice.Key)[0]) == char.ToLowerInvariant(letter));

    /// <summary>The order Enter applies.</summary>
    public PanelOrder Chosen => new((_current ?? Choices[0]).Key, _descending);

    public PanelOrder Applied => _applied;
}

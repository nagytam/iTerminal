namespace iConsole.Emulation;

/// <summary>A row of cells, for the scrollback and for snapshots. Two rows are equal when every cell is equal.</summary>
public sealed class EmulatorRow : IEquatable<EmulatorRow>
{
    public EmulatorRow(EmulatorCell[] cells)
    {
        Cells = cells ?? throw new ArgumentNullException(nameof(cells));
    }

    public EmulatorCell[] Cells { get; }

    public int Count => Cells.Length;

    public bool Equals(EmulatorRow? other) =>
        other is not null && Cells.AsSpan().SequenceEqual(other.Cells);

    public override bool Equals(object? obj) => obj is EmulatorRow other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var cell in Cells)
        {
            hash.Add(cell);
        }
        return hash.ToHashCode();
    }
}

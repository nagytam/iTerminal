namespace iConsole.Controls.Diff;

/// <summary>What a row of a side-by-side diff holds.</summary>
public enum DiffRowKind
{
    /// <summary>The same line on both sides.</summary>
    Same,

    /// <summary>A line on the left that the right does not have.</summary>
    LeftOnly,

    /// <summary>A line on the right that the left does not have.</summary>
    RightOnly,

    /// <summary>A line on each side, standing in the same place, that differ.</summary>
    Changed,
}

/// <summary>
/// One row of a side-by-side diff. Line numbers are 1-based, and null on the side with no line. The text is shown as it is,
/// with its tabs drawn as spaces.
/// </summary>
public sealed record DiffRow(DiffRowKind Kind, int? LeftNumber, string? Left, int? RightNumber, string? Right);

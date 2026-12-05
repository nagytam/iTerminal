using iConsole.Interfaces;

namespace iTerminal.Domain.Model;

/// <summary>The <c>..</c> row that leads back to the parent folder: a row of the listing, not an entry in it.</summary>
public static class ParentEntry
{
    public const string Name = "..";

    /// <summary>Whether <paramref name="entry"/> is the row that leads to the parent folder.</summary>
    public static bool IsParentEntry(IEntry? entry) =>
        entry is not null && string.Equals(entry.DisplayName?.Trim(), Name, StringComparison.Ordinal);
}

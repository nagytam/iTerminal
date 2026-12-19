using System.Globalization;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One row of a panel: a name, whether it is a folder, and the size and time the listing read with it.</summary>
/// <param name="Url">On a drive (an archive, the memory drive, a phone), where the row is; null in a local folder, where the name is enough.</param>
/// <param name="SizeText">On a drive, the size as the drive gives it.</param>
public sealed record FileEntry(string Name, bool IsFolder, long Size = 0, DateTime Modified = default, bool IsMarked = false,
    iConsole.Data.Url? Url = null, string? SizeText = null, bool IsLong = false, string Attributes = "")
{
    /// <summary>The row as the panel's list shows it: a folder ends in a slash, except the parent row; a marked row starts with a star.</summary>
    public override string ToString()
    {
        var name = (IsMarked ? "* " : string.Empty) + (IsFolder && Name != ".." ? Name + "/" : Name);
        if (!IsLong || Name == "..")
        {
            return name;
        }
        // The long listing: name, size and time in columns that fit half of an 80-column screen.
        var size = SizeText ?? (IsFolder ? "<DIR>" : Size.ToString(CultureInfo.InvariantCulture));
        var when = Modified == default ? string.Empty : Modified.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
        return $"{name.PadRight(17)[..17]} {size,8} {when}";
    }

    /// <summary>The panel's info line for this row: the name, then the size (or the kind), then the time.</summary>
    public string Info
    {
        get
        {
            var what = Name == ".." ? "Up" : SizeText ?? (IsFolder ? "Folder" : Size.ToString("N0", CultureInfo.InvariantCulture) + " B");
            var when = Modified == default ? string.Empty : Modified.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            return $"{Name}  {what}  {when}".TrimEnd();
        }
    }
}

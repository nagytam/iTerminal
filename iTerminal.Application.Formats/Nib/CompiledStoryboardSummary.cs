using iTerminal.Application.Formats.Plist;

namespace iTerminal.Application.Formats.Nib;

/// <summary>
/// Reads a file that a compiled storyboard (<c>.storyboardc</c>) holds. A compiled storyboard is a folder: an
/// <c>Info.plist</c> property list and one nib per scene. F3 opens the files inside it, so a storyboard's scene nib reads
/// as a nib and its property list as an outline. A <c>.storyboardc</c> that is a single file is read the same way: as a
/// nib, or as a binary property list. Any other content gives <see cref="FormatException"/> and is shown as text.
/// </summary>
public static class CompiledStoryboardSummary
{
    /// <summary>The lines for a file inside a compiled storyboard, or for a storyboard file that is one of those formats.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        if (NibArchiveSummary.IsNibArchive(bytes))
        {
            return NibArchiveSummary.Summarize(bytes);
        }

        if (BinaryPropertyList.IsBinaryPropertyList(bytes))
        {
            var lines = new List<string> { "Compiled storyboard property list (Info.plist)", string.Empty };
            lines.AddRange(BinaryPropertyList.Lines(BinaryPropertyList.Read(bytes)));
            return lines;
        }

        throw new FormatException("the file is neither a nib nor a binary property list");
    }
}

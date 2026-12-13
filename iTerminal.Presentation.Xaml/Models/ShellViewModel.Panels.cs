namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the panel keys do beyond the function keys: pasting files from the clipboard and undoing the last rename.</summary>
public sealed partial class ShellViewModel
{
    private (string Folder, string Old, string New)? _renamed;

    /// <summary>
    /// Copies, or after a cut moves, the files on the clipboard into the panel's folder. One that is already there, is gone, or would
    /// go into itself is left, and counted in the status line.
    /// </summary>
    public async Task PasteAsync(PanelSide side, IReadOnlyList<string> paths, bool move)
    {
        var folder = FolderOf(side);
        var done = 0;
        try
        {
            foreach (var path in paths)
            {
                var source = Path.TrimEndingDirectorySeparator(path);
                var target = Path.Combine(folder, Path.GetFileName(source));
                if (!Exists(source) || Exists(target) || (target + Path.DirectorySeparatorChar).StartsWith(source + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                {
                    continue;
                }
                await (move ? _files.MoveAsync(source, target, false) : _files.CopyAsync(source, target, false));
                done++;
            }
        }
        finally
        {
            Reload($"Pasted {done} of {paths.Count}.");
        }
    }

    /// <summary>Gives the last renamed item its old name back; one step only, and never over something else.</summary>
    public async Task UndoRenameAsync()
    {
        if (_renamed is not { } renamed)
        {
            Status = "Nothing to undo.";
            return;
        }
        var from = Path.Combine(renamed.Folder, renamed.New);
        var to = Path.Combine(renamed.Folder, renamed.Old);
        if (!Exists(from) || Exists(to))
        {
            Status = $"{renamed.New} can no longer be renamed back to {renamed.Old}.";
            return;
        }
        await _files.MoveAsync(from, to, false);
        _renamed = null;
        Reload($"Renamed {renamed.New} back to {renamed.Old}.");
    }
}

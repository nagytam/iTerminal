using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the panel keys do beyond the function keys: pasting files from the clipboard and undoing the last rename.</summary>
public sealed partial class ShellViewModel
{
    private (string Folder, string Old, string New)? _renamed;

    /// <summary>One file or folder of a paste: where it comes from, and the path it is copied or moved to.</summary>
    public sealed record PastePair(string Source, string Target);

    /// <summary>
    /// What a paste into the panel's folder will copy or move. One that is gone, or a folder that would go into itself, is left out and
    /// named in <paramref name="skipped"/>; a cut into its own folder is left too. A copy into its own folder takes Explorer's
    /// "name - Copy" name. An item already at its target is kept in the plan: the transfer asks about it, as copy does. This reads the
    /// disk, so it runs off the key handler.
    /// </summary>
    public IReadOnlyList<PastePair> PlanPaste(PanelSide side, IReadOnlyList<string> paths, bool move, List<string> skipped)
    {
        var folder = Path.TrimEndingDirectorySeparator(FolderOf(side));
        var pairs = new List<PastePair>();
        foreach (var path in paths)
        {
            var source = Path.TrimEndingDirectorySeparator(path);
            var name = Path.GetFileName(source);
            if (!Exists(source))
            {
                skipped.Add($"{name} no longer exists");
                continue;
            }
            var isFolder = Directory.Exists(source);
            if (isFolder && (folder + Path.DirectorySeparatorChar).StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                skipped.Add($"{name} cannot go into itself");
                continue;
            }
            var sameFolder = string.Equals(Path.GetDirectoryName(source), folder, StringComparison.OrdinalIgnoreCase);
            if (move && sameFolder)
            {
                skipped.Add($"{name} is already in this folder");
                continue;
            }
            var target = Path.Combine(folder, name);
            if (!move && sameFolder)
            {
                var number = 1;
                do
                {
                    target = Path.Combine(folder, CopyName(name, isFolder, number++));
                }
                while (Exists(target));
            }
            pairs.Add(new PastePair(source, target));
        }
        return pairs;
    }

    /// <summary>
    /// Copies, or after a cut moves, the planned files. An item already at its target is asked about as a copy asks, and the answer
    /// lasts for this paste only. The status line says how many were pasted, then <paramref name="note"/> (what the plan left out), then
    /// how many were already there and skipped.
    /// </summary>
    public async Task PasteTransferAsync(IReadOnlyList<PastePair> pairs, bool move, TransferProgressModel? progress = null, string note = "",
        bool verify = false, iConsole.Tasks.PauseGate? gate = null)
    {
        // The window's totals come from measuring the files first; without a window nothing is measured.
        var sizes = pairs.Select(pair => progress is null ? (Files: 0L, Bytes: 0L) : Measure(pair.Source)).ToList();
        progress?.SetTotals(sizes.Sum(size => size.Files), sizes.Sum(size => size.Bytes));
        var token = progress?.Token ?? CancellationToken.None;
        var resolver = _conflicts is null ? null : new FileConflictResolver(FileConflictMode.Ask, _conflicts);
        var done = 0;
        var skipped = 0;
        var cancelled = false;
        try
        {
            for (var index = 0; index < pairs.Count; index++)
            {
                var (source, target) = pairs[index];
                var (files, bytes) = sizes[index];
                token.ThrowIfCancellationRequested();
                if (gate is not null)
                {
                    await gate.WaitWhilePausedAsync(token);
                }
                progress?.StartRow(Path.GetFileName(source));
                var replace = false;
                if (Exists(target))
                {
                    if (resolver is null)
                    {
                        skipped++;
                        progress?.RowDone(files, bytes);
                        continue;
                    }
                    var decision = await resolver.DecideAsync(new iConsole.Data.Url(source), new iConsole.Data.Url(target),
                        (url, _) => Task.FromResult(Exists(url.FullName)), token);
                    if (decision.Skip)
                    {
                        skipped++;
                        progress?.RowDone(files, bytes);
                        continue;
                    }
                    target = decision.Target.FullName;
                    replace = decision.Replace;
                }
                await EnsureRoomAsync(_files, new iConsole.Data.Url(source), _files, new iConsole.Data.Url(target), bytes, move, token);
                await PlaceAsync(source, target, replace, move, verify, token);
                done++;
                progress?.RowDone(files, bytes);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancel at a conflict ends the paste; the files already done stay done.
            cancelled = true;
        }
        finally
        {
            var notes = (skipped > 0 ? $" {skipped} already there, skipped." : string.Empty) + (cancelled ? " Cancelled." : string.Empty);
            Reload($"Pasted {done} of {pairs.Count}.{note}{notes}");
        }
    }

    /// <summary>Explorer's name for a copy beside its original: "a - Copy.txt", then "a - Copy (2).txt".</summary>
    private static string CopyName(string name, bool isFolder, int number)
    {
        var stem = isFolder ? name : Path.GetFileNameWithoutExtension(name);
        var extension = isFolder ? string.Empty : Path.GetExtension(name);
        return number <= 1 ? $"{stem} - Copy{extension}" : $"{stem} - Copy ({number}){extension}";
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

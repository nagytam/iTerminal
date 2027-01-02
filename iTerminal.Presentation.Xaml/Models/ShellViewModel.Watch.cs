namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Keeps a local panel's listing in step with its folder when another program changes it. A watcher runs on a worker thread, so it
/// only marks its panel as changed; <see cref="TakeLocalChanges"/>, which the screen calls on its idle pass, re-reads the marked
/// panels on the UI thread.
/// </summary>
public sealed partial class ShellViewModel
{
    private FileSystemWatcher? _leftWatcher;
    private FileSystemWatcher? _rightWatcher;
    private int _leftChanged;
    private int _rightChanged;

    /// <summary>
    /// Watches the folder a local panel shows. A drive or a folder that does not exist is not watched; the drive lists itself, and a
    /// missing folder has nothing to report.
    /// </summary>
    private void WatchLocal(PanelSide side, string folder)
    {
        UnwatchLocal(side);
        if (IsOnDrive(side) || !Directory.Exists(folder))
        {
            return;
        }
        FileSystemWatcher watcher;
        try
        {
            watcher = new FileSystemWatcher(folder)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.Attributes,
                IncludeSubdirectories = false,
            };
        }
        catch (IOException)
        {
            // The folder went away between the check and the watch, or the system is out of watch handles: the panel lists as before.
            return;
        }
        watcher.Created += (_, _) => MarkLocalChanged(side);
        watcher.Changed += (_, _) => MarkLocalChanged(side);
        watcher.Deleted += (_, _) => MarkLocalChanged(side);
        watcher.Renamed += (_, _) => MarkLocalChanged(side);
        // A buffer overflow means events were lost: re-read the folder rather than trust the listing.
        watcher.Error += (_, _) => MarkLocalChanged(side);
        watcher.EnableRaisingEvents = true;
        if (side == PanelSide.Left)
        {
            _leftWatcher = watcher;
        }
        else
        {
            _rightWatcher = watcher;
        }
    }

    private void UnwatchLocal(PanelSide side)
    {
        if (side == PanelSide.Left)
        {
            _leftWatcher?.Dispose();
            _leftWatcher = null;
        }
        else
        {
            _rightWatcher?.Dispose();
            _rightWatcher = null;
        }
    }

    /// <summary>Called from the watcher's thread: marks the panel's listing as out of date. Nothing on screen changes here.</summary>
    private void MarkLocalChanged(PanelSide side)
    {
        if (side == PanelSide.Left)
        {
            Volatile.Write(ref _leftChanged, 1);
        }
        else
        {
            Volatile.Write(ref _rightChanged, 1);
        }
    }

    /// <summary>
    /// Re-reads each local panel that another program has changed since the last call, and reports whether any panel's listing
    /// changed. A panel on a drive is left alone: the drive lists itself. A re-read that finds the same listing changes nothing, so
    /// the panel keeps its cursor: the watcher also fires for the program's own writes and for changes that touch no entry. Call it
    /// on the UI thread only.
    /// </summary>
    public bool TakeLocalChanges()
    {
        var changed = false;
        if (Interlocked.Exchange(ref _leftChanged, 0) == 1 && !IsOnDrive(PanelSide.Left))
        {
            var fresh = Read(_leftFolder, _leftOrder, _leftFilter);
            if (!SameListing(_leftEntries, fresh))
            {
                _leftEntries = fresh;
                OnPropertyChanged(nameof(LeftEntries));
                changed = true;
            }
        }
        if (Interlocked.Exchange(ref _rightChanged, 0) == 1 && !IsOnDrive(PanelSide.Right))
        {
            var fresh = Read(_rightFolder, _rightOrder, _rightFilter);
            if (!SameListing(_rightEntries, fresh))
            {
                _rightEntries = fresh;
                OnPropertyChanged(nameof(RightEntries));
                changed = true;
            }
        }
        return changed;
    }

    /// <summary>Whether two listings show the same entries in the same order, with the same name, kind, size and date.</summary>
    private static bool SameListing(IReadOnlyList<FileEntry> shown, IReadOnlyList<FileEntry> fresh)
    {
        if (shown.Count != fresh.Count)
        {
            return false;
        }
        for (var i = 0; i < shown.Count; i++)
        {
            var a = shown[i];
            var b = fresh[i];
            if (a.Name != b.Name || a.IsFolder != b.IsFolder || a.Size != b.Size || a.Modified != b.Modified)
            {
                return false;
            }
        }
        return true;
    }
}

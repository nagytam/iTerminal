using iTerminal.Application.Services.Mac;

namespace iTerminal.Application.Services.Clipboard;

/// <summary>
/// Files on the macOS pasteboard, as file URLs: what Finder reads when a file is pasted with Cmd+V, and what Finder puts there on a
/// copy. The pasteboard has no "cut" flag Finder uses, so a cut is remembered here: a paste of the same files that this process
/// put on the pasteboard moves them, and anything else copied from Finder is a copy.
/// </summary>
public sealed class MacFileClipboardService : IFileClipboardService
{
    private readonly Lock _lock = new();
    private IReadOnlyList<string> _lastPaths = [];
    private bool _lastWasCut;

    public Task SetFilesAsync(IReadOnlyList<string> paths, bool isCut, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (paths.Count == 0)
            {
                return;
            }

            if (!MacObjectiveC.Available)
            {
                throw new IOException("The macOS pasteboard is not available.");
            }

            bool written = MacObjectiveC.WithPool(() =>
            {
                IntPtr pasteboard = MacObjectiveC.Send(MacObjectiveC.Class("NSPasteboard"), MacObjectiveC.Selector("generalPasteboard"));
                MacObjectiveC.SendInteger(pasteboard, MacObjectiveC.Selector("clearContents"));
                IntPtr[] urls = paths.Select(MacObjectiveC.FileUrl).ToArray();
                IntPtr array = MacObjectiveC.SendArray(MacObjectiveC.Class("NSArray"), MacObjectiveC.Selector("arrayWithObjects:count:"), urls, urls.Length);
                return MacObjectiveC.SendWriteObjects(pasteboard, MacObjectiveC.Selector("writeObjects:"), array) != 0;
            });

            if (!written)
            {
                throw new IOException("The files could not be put on the pasteboard.");
            }

            lock (_lock)
            {
                _lastPaths = [.. paths];
                _lastWasCut = isCut;
            }
        }, cancellationToken);

    public Task<FileClipboardContent?> GetFilesAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => Get(cancellationToken), cancellationToken);

    private FileClipboardContent? Get(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!MacObjectiveC.Available)
        {
            return null;
        }

        List<string> paths = MacObjectiveC.WithPool(() =>
        {
            IntPtr pasteboard = MacObjectiveC.Send(MacObjectiveC.Class("NSPasteboard"), MacObjectiveC.Selector("generalPasteboard"));
            IntPtr classes = MacObjectiveC.SendArray(MacObjectiveC.Class("NSArray"), MacObjectiveC.Selector("arrayWithObjects:count:"), [MacObjectiveC.Class("NSURL")], 1);
            IntPtr objects = MacObjectiveC.SendReadObjects(pasteboard, MacObjectiveC.Selector("readObjectsForClasses:options:"), classes, IntPtr.Zero);
            List<string> found = [];
            if (objects == IntPtr.Zero)
            {
                return found;
            }

            nint count = MacObjectiveC.SendCount(objects, MacObjectiveC.Selector("count"));
            for (nint i = 0; i < count; i++)
            {
                if (MacObjectiveC.PathOf(MacObjectiveC.SendIndex(objects, MacObjectiveC.Selector("objectAtIndex:"), i)) is { Length: > 0 } path)
                {
                    found.Add(path);
                }
            }

            return found;
        });

        if (paths.Count == 0)
        {
            return null;
        }

        lock (_lock)
        {
            bool isCut = _lastWasCut && paths.SequenceEqual(_lastPaths);
            return new FileClipboardContent(paths, isCut);
        }
    }
}

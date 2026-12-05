using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Helper;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Application.Services.Recycle;
using Microsoft.VisualBasic.FileIO;
using iTerminal.Application.Services;

namespace iTerminal.Infrastructure.Services;

public class FileSystemService : IFileSystemService, IFreeSpaceFileSystem
{
    private ITrashService? _trash;

    public FileSystemService()
    {
    }

    /// <param name="trash">
    /// Where a delete with "move to the bin" ticked goes on Linux. Unused on Windows, where the
    /// shell's Recycle Bin is asked.
    /// </param>
    public FileSystemService(ITrashService trash)
    {
        _trash = trash;
    }

    /// <summary>The current user's freedesktop Trash unless one was given.</summary>
    private ITrashService Trash => _trash ??= new FreedesktopTrash();

    public bool IsReadOnly => false;

    public bool DeleteFile(Url url, bool moveToRecycleBin)
    {
        if (DeleteLink(url.FullName))
        {
            return true;
        }

        if (!File.Exists(url.FullName))
            return false;

        if (moveToRecycleBin && OperatingSystem.IsWindows())
        {
            FileSystem.DeleteFile(url.FullName, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
        else if (moveToRecycleBin && OperatingSystem.IsLinux() && Trash.TryMoveToTrash(url.FullName))
        {
            // In the Trash; false means it was already in one, and is deleted for good below.
        }
        else
        {
            File.Delete(url.FullName);
        }
        return true;
    }
    /// <summary>
    /// Removes the link at <paramref name="path"/> — the link, never what it points to — and says
    /// whether there was one. Ahead of everything else a delete does: a link to a folder is a
    /// folder to <see cref="Directory.Exists"/>, and a recursive delete or a trip to the recycle
    /// bin must not be given the chance to treat it as the folder it leads to. A link whose target
    /// is gone exists to neither <see cref="File.Exists"/> nor <see cref="Directory.Exists"/> on
    /// Linux, and is still there to be removed.
    /// </summary>
    private static bool DeleteLink(string path)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(path);
        if (!iConsole.Helper.FileLinkHelper.IsLink(trimmed))
        {
            return false;
        }

        if ((File.GetAttributes(trimmed) & FileAttributes.Directory) != 0)
        {
            Directory.Delete(trimmed, recursive: false);
        }
        else
        {
            File.Delete(trimmed);
        }

        return true;
    }

    public bool DeleteFolder(Url url, bool recursive, bool moveToRecycleBin)
    {
        if (DeleteLink(url.FullName))
        {
            return true;
        }

        if (!Directory.Exists(url.FullName))
            return false;

        if (moveToRecycleBin && OperatingSystem.IsWindows())
        {
            FileSystem.DeleteDirectory(url.FullName, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
        else if (moveToRecycleBin && OperatingSystem.IsLinux() && Trash.TryMoveToTrash(url.FullName))
        {
            // As for a file, above: the whole folder is one entry in the Trash.
        }
        else
        {
            Directory.Delete(url.FullName, recursive);
        }
        return true;
    }

    public string GetAvailableDiskSpace()
    {
        throw new NotImplementedException();
    }

    public virtual long? GetFreeBytes(Url url) => VolumeOf(url)?.AvailableFreeSpace;

    public virtual string? GetVolumeId(Url url) => VolumeOf(url)?.Name;

    private static DriveInfo? VolumeOf(Url url)
    {
        try
        {
            var path = url.FullName;
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // The target usually does not exist yet: ask the nearest folder that does.
            var folder = Path.GetFullPath(path);
            while (!Directory.Exists(folder))
            {
                folder = Path.GetDirectoryName(folder) ?? string.Empty;
                if (folder.Length == 0)
                {
                    return null;
                }
            }

            var root = OperatingSystem.IsWindows() ? Path.GetPathRoot(folder) ?? folder : folder;
            return new DriveInfo(root);
        }
        catch
        {
            return null;
        }
    }

    public Task<IMemoryFile?> ReadFileAsync(Url url)
    {
        var buffer = File.ReadAllBytes(url.FullName);
        var memoryFile = new MemoryFile(url, buffer);
        return Task.FromResult<IMemoryFile?>(memoryFile);
    }

    public Task WriteFileAsync(Url url, MemoryStream inputStream)
    {
        var buffer = inputStream.ToArray();
        File.WriteAllBytes(url.FullName, buffer);
        return Task.CompletedTask;
    }

    public Task MoveAsync(Url sourceUrl, Url targetUrl, bool overwrite)
    {
        switch (sourceUrl.PathType)
        {
            case PathType.File:
                {
                    File.Move(sourceUrl.FullName, targetUrl.FullName, overwrite);
                    break;
                }
            case PathType.Folder:
                {
                    // Replacing the target means deleting it first. When the target is the folder being moved, or a folder it is
                    // inside, that deletes the source too, and with a parent everything else in it: a move of a onto a with
                    // Overwrite ticked removed the whole of a.
                    if (IsSameOrInside(targetUrl.FullName, sourceUrl.FullName))
                    {
                        throw new IOException(iConsole.Localization.UiText.Get("Transfer.FolderReplaceAncestor", "A folder cannot replace itself or a folder it is inside."));
                    }

                    if (Directory.Exists(targetUrl.FullName))
                    {
                        if (!overwrite)
                        {
                            throw new IOException($"The folder '{targetUrl.FullName}' already exists.");
                        }
                        Directory.Delete(targetUrl.FullName, recursive: true);
                    }
                    Directory.Move(sourceUrl.FullName, targetUrl.FullName);
                    break;
                }
            default:
                {
                    throw new NotImplementedException();
                }
        }
        return Task.CompletedTask;
    }

    /// <summary>True when <paramref name="inner"/> is <paramref name="outer"/> or lies inside it (case-insensitive on Windows and macOS, exact elsewhere).</summary>
    internal static bool IsSameOrInside(string outer, string inner)
    {
        string outerPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(outer));
        string innerPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(inner));
        var comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return string.Equals(outerPath, innerPath, comparison) || innerPath.StartsWith(outerPath + Path.DirectorySeparatorChar, comparison);
    }

    public Task CopyAsync(Url sourceUrl, Url targetUrl, bool overwrite)
    {
        switch (sourceUrl.PathType)
        {
            case PathType.File:
                {
                    File.Copy(sourceUrl.FullName, targetUrl.FullName, overwrite);
                    break;
                }
            case PathType.Folder:
                {
                    CopyFolderRecursive(sourceUrl.FullName, targetUrl.FullName, overwrite);
                    break;
                }
            default:
                {
                    throw new NotImplementedException();
                }
        }
        return Task.CompletedTask;
    }

    private static void CopyFolderRecursive(string sourceDir, string targetDir, bool overwrite)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.EnumerateFiles(sourceDir))
        {
            var destFile = Path.Combine(targetDir, Path.GetFileName(file));
            File.Copy(file, destFile, overwrite);
        }
        foreach (var subDir in Directory.EnumerateDirectories(sourceDir))
        {
            // A link back to a folder this one is inside: copying through it never ends.
            if (iConsole.Helper.FileLinkHelper.IsLink(subDir) && iConsole.Helper.FileLinkHelper.LeadsToAnAncestor(subDir))
            {
                continue;
            }

            var destSubDir = Path.Combine(targetDir, Path.GetFileName(subDir));
            CopyFolderRecursive(subDir, destSubDir, overwrite);
        }
    }

    public bool ExistsFile(Url url)
    {
        return File.Exists(url.Path);
    }

    public bool ExistsFolder(Url url)
    {
        return Directory.Exists(url.Path);
    }

    public Task CreateFolderAsync(Url url)
    {
        Directory.CreateDirectory(url.Path);
        return Task.CompletedTask;
    }

    public async Task StreamToAsync(Url url, Stream destination, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        using var sourceStream = new FileStream(url.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, StreamCopyHelper.DefaultBufferSize, useAsync: true);
        await StreamCopyHelper.CopyWithProgressAsync(sourceStream, destination, progress, cancellationToken);
    }

    public async Task StreamFromAsync(Url url, Stream source, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        using var targetStream = new FileStream(url.FullName, FileMode.Create, FileAccess.Write, FileShare.None, StreamCopyHelper.DefaultBufferSize, useAsync: true);
        await StreamCopyHelper.CopyWithProgressAsync(source, targetStream, progress, cancellationToken);
    }
}

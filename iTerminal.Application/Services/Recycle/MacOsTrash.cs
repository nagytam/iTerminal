using System.Runtime.InteropServices;
using iTerminal.Application.Services.Mac;

namespace iTerminal.Application.Services.Recycle;

/// <summary>
/// Puts local files in the macOS Trash, the one Finder shows. The default constructor hands the move to the system
/// (<c>-[NSFileManager trashItemAtURL:resultingItemURL:error:]</c>), which puts the file where Finder expects it and records where it
/// came from, so Finder's "Put Back" restores it. Where that API cannot be reached, and in the tests, the file is moved by hand: to
/// <c>~/.Trash</c> for a file on the boot volume, or <c>/Volumes/&lt;name&gt;/.Trashes/&lt;uid&gt;</c> for a file on a disk mounted under
/// <c>/Volumes</c>. A hand move is a rename, so it stays on one volume, and a name already in the Trash gets a number, as Finder
/// gives it (<c>report 2.pdf</c>). A hand move records nothing, so Put Back does not work for it.
/// </summary>
public sealed class MacOsTrash : ITrashService
{
    private const string VolumesPrefix = "/Volumes/";

    private readonly string _homeTrash;
    private readonly uint _uid;
    private readonly bool _useSystemTrash;

    /// <summary>The current user's Trash on this Mac, through the system's own move to the Trash.</summary>
    public MacOsTrash()
        : this(DefaultHomeTrash(), CurrentUid(), useSystemTrash: true)
    {
    }

    /// <param name="homeTrash">The Trash of the boot volume (<c>~/.Trash</c>); replaced in tests.</param>
    /// <param name="uid">The user id the Trash of a mounted volume is named for.</param>
    /// <param name="useSystemTrash">Whether the move goes through NSFileManager; false moves the file by hand, as the tests need.</param>
    public MacOsTrash(string homeTrash, uint uid, bool useSystemTrash = false)
    {
        _homeTrash = homeTrash;
        _uid = uid;
        _useSystemTrash = useSystemTrash;
    }

    public static string DefaultHomeTrash() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".Trash");

    /// <summary>The root of the disk mounted under <c>/Volumes</c> that holds <paramref name="fullPath"/>, or null for the boot volume.</summary>
    public static string? VolumeRootOf(string fullPath)
    {
        if (!fullPath.StartsWith(VolumesPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var rest = fullPath[VolumesPrefix.Length..];
        int slash = rest.IndexOf('/');
        var name = slash < 0 ? rest : rest[..slash];
        return name.Length == 0 ? null : VolumesPrefix + name;
    }

    public bool TryMoveToTrash(string path)
    {
        var full = Path.GetFullPath(path);
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(full));
        if (name.Length == 0)
        {
            throw new IOException("The root of a volume cannot be moved to the Trash.");
        }

        if (IsInTrash(full))
        {
            return false;
        }

        var volume = VolumeRootOf(full);
        if (volume is not null && Path.GetFullPath(full) == volume)
        {
            throw new IOException("A mounted volume cannot be moved to the Trash.");
        }

        if (_useSystemTrash && MacObjectiveC.Available)
        {
            MoveWithFinder(full);
            return true;
        }

        var trash = volume is null ? _homeTrash : Path.Combine(volume, ".Trashes", _uid.ToString());
        Directory.CreateDirectory(trash);
        var target = FreeName(trash, name);
        if (Directory.Exists(full))
        {
            Directory.Move(full, target);
        }
        else
        {
            File.Move(full, target);
        }

        return true;
    }

    /// <summary>Moves <paramref name="full"/> to the Trash through NSFileManager; the system names the Trash item and records its origin.</summary>
    private static void MoveWithFinder(string full)
    {
        MacObjectiveC.WithPool(() =>
        {
            IntPtr manager = MacObjectiveC.Send(MacObjectiveC.Class("NSFileManager"), MacObjectiveC.Selector("defaultManager"));
            IntPtr resulting = IntPtr.Zero;
            IntPtr error = IntPtr.Zero;
            byte moved = MacObjectiveC.SendTrash(
                manager,
                MacObjectiveC.Selector("trashItemAtURL:resultingItemURL:error:"),
                MacObjectiveC.FileUrl(full),
                ref resulting,
                ref error);
            if (moved == 0)
            {
                throw new IOException($"{Path.GetFileName(full)} could not be moved to the Trash: {MacObjectiveC.Describe(error)}.");
            }

            return 0;
        });
    }

    /// <summary>Whether <paramref name="full"/> is already in a Trash: the boot volume's, or a mounted volume's own.</summary>
    private bool IsInTrash(string full)
    {
        if (IsInside(full, _homeTrash))
        {
            return true;
        }

        var volume = VolumeRootOf(full);
        return volume is not null && IsInside(full, Path.Combine(volume, ".Trashes"));
    }

    private static bool IsInside(string path, string folder) =>
        path.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    /// <summary>The first name in <paramref name="folder"/> that is not taken: <paramref name="name"/>, then <c>stem 2.ext</c>, <c>stem 3.ext</c>…</summary>
    private static string FreeName(string folder, string name)
    {
        var candidate = Path.Combine(folder, name);
        if (!Taken(candidate))
        {
            return candidate;
        }

        // A name that starts with a dot (".config") has no stem, so the number goes after the whole name.
        var stem = Path.GetFileNameWithoutExtension(name);
        var extension = Path.GetExtension(name);
        if (stem.Length == 0)
        {
            stem = name;
            extension = string.Empty;
        }

        for (var number = 2; number < int.MaxValue; number++)
        {
            candidate = Path.Combine(folder, $"{stem} {number}{extension}");
            if (!Taken(candidate))
            {
                return candidate;
            }
        }

        throw new IOException($"No free name for {name} in {folder}.");
    }

    /// <summary>A file, a folder or a symbolic link (which may point nowhere) is there.</summary>
    private static bool Taken(string path) =>
        File.Exists(path) || Directory.Exists(path) || new FileInfo(path).LinkTarget is not null;

    [DllImport("libc", EntryPoint = "geteuid")]
    private static extern uint GetEffectiveUserId();

    private static uint CurrentUid()
    {
        try
        {
            return GetEffectiveUserId();
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return 0;
        }
    }
}

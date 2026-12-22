using System.Runtime.InteropServices;

namespace iTerminal.Application.Services.Recycle;

/// <summary>
/// Puts local files in the macOS Trash, the one Finder shows: <c>~/.Trash</c> for a file on the boot volume, and
/// <c>/Volumes/&lt;name&gt;/.Trashes/&lt;uid&gt;</c> for a file on a disk mounted under <c>/Volumes</c>, which is where macOS keeps that
/// disk's Trash. A move is a rename, so it stays on one volume. A name already in the Trash gets a number, as Finder gives it
/// (<c>report 2.pdf</c>). Finder keeps no record of where a file came from, so none is written: a freedesktop <c>info</c> record
/// would be a stray folder that nothing reads.
/// </summary>
public sealed class MacOsTrash : ITrashService
{
    private const string VolumesPrefix = "/Volumes/";

    private readonly string _homeTrash;
    private readonly uint _uid;

    /// <summary>The current user's Trash on this Mac.</summary>
    public MacOsTrash()
        : this(DefaultHomeTrash(), CurrentUid())
    {
    }

    /// <param name="homeTrash">The Trash of the boot volume (<c>~/.Trash</c>); replaced in tests.</param>
    /// <param name="uid">The user id the Trash of a mounted volume is named for.</param>
    public MacOsTrash(string homeTrash, uint uid)
    {
        _homeTrash = homeTrash;
        _uid = uid;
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

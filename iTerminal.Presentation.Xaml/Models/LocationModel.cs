using iConsole.Data;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Go > Location: a folder or a drive's URL to show in the active panel. A local path is a folder; a URL with a scheme (<c>memdrive://</c>,
/// <c>archive://…</c>, <c>sftp://</c>) is opened on its drive.
/// </summary>
public sealed class LocationModel(string current) : ObservableModel
{
    private string _location = string.Empty;
    private string _error = string.Empty;

    public const string Footer = "Enter go  Esc cancel   e.g. memdrive://  /home/me  archive://…";

    public string Heading => $"Now {current}; type a folder or a drive's URL";

    public string Location
    {
        get => _location;
        set
        {
            if (Set(ref _location, value))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    private string _matches = string.Empty;

    /// <summary>The folders a Tab could complete to, when more than one starts the same way; empty otherwise.</summary>
    public string Matches
    {
        get => _matches;
        private set => Set(ref _matches, value);
    }

    /// <summary>How many folder names a Matches line lists before it says "and more".</summary>
    private const int MatchesShown = 8;

    /// <summary>
    /// Tab on a local path: completes the folder name being typed. One match completes it and adds the separator; several complete to
    /// their common start and list the rest in <see cref="Matches"/>. A URL is not completed here, and neither is a folder that does not
    /// exist. Returns false when Tab has nothing to do, so the dialog can pass it on.
    /// </summary>
    public bool Complete()
    {
        var text = Location;
        if (text.Length == 0 || text.Contains("://", StringComparison.Ordinal))
        {
            return false;
        }
        var separator = text.LastIndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]);
        var typedFolder = text[..(separator + 1)];
        var prefix = text[(separator + 1)..];
        var folder = Path.GetFullPath(Environment.ExpandEnvironmentVariables(typedFolder.Length == 0 ? "." : typedFolder));
        if (!Directory.Exists(folder))
        {
            return false;
        }
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var names = Directory.EnumerateDirectories(folder)
            .Select(Path.GetFileName)
            .Where(name => name is not null && name.StartsWith(prefix, comparison))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (names.Count == 0)
        {
            Matches = string.Empty;
            Error = $"No folder in {folder} starts with {prefix}.";
            return false;
        }
        if (names.Count == 1)
        {
            Location = typedFolder + names[0] + Path.DirectorySeparatorChar;
            Matches = string.Empty;
            Error = string.Empty;
            return true;
        }
        var common = CommonStart(names, comparison);
        if (common.Length > prefix.Length)
        {
            Location = typedFolder + common;
        }
        var shown = string.Join("  ", names.Take(MatchesShown));
        Matches = names.Count > MatchesShown ? $"{shown}  and {names.Count - MatchesShown} more" : shown;
        Error = string.Empty;
        return true;
    }

    /// <summary>The longest start that every name has, compared the way the file system compares names.</summary>
    private static string CommonStart(IReadOnlyList<string> names, StringComparison comparison)
    {
        var length = names[0].Length;
        foreach (var name in names.Skip(1))
        {
            var shared = 0;
            while (shared < length && shared < name.Length && string.Compare(names[0], shared, name, shared, 1, comparison) == 0)
            {
                shared++;
            }
            length = shared;
        }
        return names[0][..length];
    }

    /// <summary>The URL to show, or null with the reason in <see cref="Error"/>.</summary>
    public Url? Validate()
    {
        var text = Location.Trim();
        if (text.Length == 0)
        {
            Error = "Type a folder or a URL.";
            return null;
        }
        if (!text.Contains("://", StringComparison.Ordinal))
        {
            var folder = Path.GetFullPath(Environment.ExpandEnvironmentVariables(text));
            if (!Directory.Exists(folder))
            {
                Error = $"There is no folder {folder}.";
                return null;
            }
            return new Url(folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar);
        }
        var url = new Url(text.EndsWith('/') ? text : text + "/");
        // A scheme the application does not know parses as a local path.
        if (url.ContainerType == ContainerType.FileSystem && !text.StartsWith(Container.FILE, StringComparison.OrdinalIgnoreCase))
        {
            Error = $"No drive serves {text}.";
            return null;
        }
        return url;
    }
}

using System.Globalization;
using System.Text;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the other panel's place shows about the entry under the cursor.</summary>
public enum SideViewMode
{
    None,
    QuickView,
    Info,
}

/// <summary>The lines of the quick view and of the info listing, read off the UI thread.</summary>
public static class SideView
{
    private const int MaxBytes = 64 * 1024;
    private const int MaxLines = 200;

    public static IReadOnlyList<string> Read(SideViewMode mode, string path, bool isFolder)
    {
        var name = Path.GetFileName(path);
        try
        {
            return mode == SideViewMode.Info ? Info(name, path, isFolder) : [$"Quick view: {name}", .. isFolder ? Folder(path) : Text(path)];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [name, exception.Message];
        }
    }

    private static List<string> Info(string name, string path, bool isFolder)
    {
        FileSystemInfo item = isFolder ? new DirectoryInfo(path) : new FileInfo(path);
        var lines = new List<string> { $"Info: {name}", $"Kind: {(isFolder ? "folder" : "file")}" };
        if (item is FileInfo file)
        {
            lines.Add($"Size: {file.Length.ToString("N0", CultureInfo.InvariantCulture)} B");
        }
        lines.Add($"Modified: {Time(item.LastWriteTime)}");
        lines.Add($"Created: {Time(item.CreationTime)}");
        lines.Add($"Accessed: {Time(item.LastAccessTime)}");
        lines.Add($"Attributes: {item.Attributes}");
        if (!OperatingSystem.IsWindows())
        {
            lines.Add($"Mode: {item.UnixFileMode}");
        }
        if (item.LinkTarget is { } target)
        {
            lines.Add($"Link to: {target}");
        }
        return lines;

        static string Time(DateTime time) => time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static IEnumerable<string> Folder(string path) =>
        new DirectoryInfo(path).EnumerateFileSystemInfos().Take(MaxLines)
            .Select(item => item is DirectoryInfo ? item.Name + "/" : item.Name).Order(StringComparer.CurrentCultureIgnoreCase).ToList();

    private static IEnumerable<string> Text(string path)
    {
        // A pipe or a device would never end; only a regular file is read.
        var file = new FileInfo(path);
        if (file.Attributes.HasFlag(FileAttributes.Device) || (!OperatingSystem.IsWindows() && file.Length == 0))
        {
            return ["Empty file."];
        }
        using var stream = File.OpenRead(path);
        var buffer = new byte[MaxBytes];
        var read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        if (Array.IndexOf(buffer, (byte)0, 0, read) >= 0)
        {
            return [$"Binary file, {file.Length.ToString("N0", CultureInfo.InvariantCulture)} B. F3 views it."];
        }
        return Encoding.UTF8.GetString(buffer, 0, read).Split('\n').Take(MaxLines)
            .Select(line => new string([.. line.TrimEnd('\r').Replace("\t", "    ").Where(character => !char.IsControl(character))]));
    }
}

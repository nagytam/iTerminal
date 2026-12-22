namespace iConsole.Helper;

/// <summary>
/// How file and folder names and paths compare. Windows and macOS are case-insensitive by default (NTFS, and APFS on the boot
/// volume), so <c>Report.txt</c> and <c>report.txt</c> are one file there; Linux file systems are case-sensitive, and so is a
/// comparison of anything else (environment variables, command names, the text of a setting).
/// </summary>
public static class FileNameComparison
{
    /// <summary>Whether the usual file system of this platform ignores case.</summary>
    public static bool IgnoresCase => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

    public static StringComparison Comparison => IgnoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public static StringComparer Comparer => IgnoresCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
}

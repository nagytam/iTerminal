using iConsole.Localization;

namespace iTerminal.Application.AI;

/// <summary>
/// The paths of the AI configuration. A relative one would be read against the folder the person happens to be in, so that
/// a downloaded folder could put its own program or instructions there.
/// </summary>
public static class AiPaths
{
    public static string UseFullPath => UiText.Get("AiExt.FullPath", "Use a full path.");

    /// <summary>A leading <c>~</c> is the user's home folder, as in a shell; no shell reads these paths.</summary>
    public static string ExpandHome(string path) =>
        path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal)
            ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + path[1..]
            : path;

    public static bool IsFull(string path) => Path.IsPathFullyQualified(ExpandHome(path));

    /// <summary>A bare program name is found on PATH; one with a folder in it must be a full path.</summary>
    public static bool IsRelativeCommand(string command) => command.AsSpan().IndexOfAny('/', '\\') >= 0 && !IsFull(command);

    public static bool HasRelativePath(AiMcpServer server) =>
        server.Transport == AiMcpTransport.Stdio
        && (IsRelativeCommand(server.Command) || (!string.IsNullOrWhiteSpace(server.WorkingDirectory) && !IsFull(server.WorkingDirectory)));
}

namespace iTerminal.Application.Services.Shell;

/// <summary>
/// Finds the installed shell a person or the AI assistant names: <c>bash</c>, <c>cmd</c>, <c>powershell</c>, <c>pwsh</c>,
/// <c>windows powershell</c>, <c>wsl</c>. Case, spaces and underscores are not significant, and a trailing <c>.exe</c> is ignored.
/// </summary>
public static class ShellChoiceMatcher
{
    /// <summary>
    /// The choice whose listed name matches first ("PowerShell" for <c>powershell</c>, so PowerShell 7 wins over Windows PowerShell),
    /// then the choice whose program's file name matches ("pwsh", or "powershell" for Windows PowerShell). Null when none matches.
    /// </summary>
    public static ShellChoice? Find(IEnumerable<ShellChoice> choices, string? name)
    {
        ArgumentNullException.ThrowIfNull(choices);

        string wanted = Normalize(name);
        if (wanted.Length == 0)
        {
            return null;
        }

        var candidates = choices.ToList();
        return candidates.FirstOrDefault(choice => Normalize(choice.Name) == wanted)
            ?? candidates.FirstOrDefault(choice => Normalize(ProgramName(choice.FileName)) == wanted);
    }

    private static string Normalize(string? text)
    {
        string spaced = (text ?? string.Empty).Trim().ToLowerInvariant().Replace('_', ' ');
        return spaced.EndsWith(".exe", StringComparison.Ordinal) ? spaced[..^4].Trim() : spaced;
    }

    /// <summary>The program's file name without its folder or extension, in lower case, for a Windows or a Unix path alike.</summary>
    private static string ProgramName(string path)
    {
        var file = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        return Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
    }
}

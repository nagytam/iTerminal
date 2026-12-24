namespace iTerminal.Application.Formats.Qif;

/// <summary>The extensions F3 opens in the QIF viewer. The contents are checked when the file is parsed, not here.</summary>
public static class QifFileTypes
{
    public static readonly IReadOnlySet<string> Extensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".qif" };

    public static bool IsQifFile(string path) =>
        !string.IsNullOrEmpty(path) && Extensions.Contains(Path.GetExtension(path));
}

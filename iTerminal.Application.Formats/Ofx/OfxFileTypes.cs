namespace iTerminal.Application.Formats.Ofx;

/// <summary>The extensions F3 opens in the OFX viewer: OFX itself and Quicken's QFX, which is OFX with a Quicken sign-on. The contents are checked when the file is parsed, not here.</summary>
public static class OfxFileTypes
{
    public static readonly IReadOnlySet<string> Extensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".ofx", ".qfx" };

    public static bool IsOfxFile(string path) =>
        !string.IsNullOrEmpty(path) && Extensions.Contains(Path.GetExtension(path));
}

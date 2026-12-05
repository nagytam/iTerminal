using System.IO;

namespace iTerminal.Application.Services.Updates;

/// <summary>Recognises an unzipped portable copy of the app.</summary>
public static class PortableInstall
{
    /// <summary>The file a portable copy carries next to its program.</summary>
    public const string Marker = "iTerminal.portable";

    /// <summary>Whether the folder holds the portable marker, so the copy is the unzipped portable archive.</summary>
    public static bool IsPortable(string baseDirectory) => File.Exists(Path.Combine(baseDirectory, Marker));
}

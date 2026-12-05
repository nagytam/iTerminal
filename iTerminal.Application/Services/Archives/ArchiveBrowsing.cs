namespace iTerminal.Application.Services.Archives;

/// <summary>Which archive names the archive drive opens, by their endings, without reading them.</summary>
public static class ArchiveBrowsing
{

    // Comic-book archives are the same containers under other names: .cbz is ZIP, .cbt is TAR, .cbr and .cb7 are RAR and 7z.
    // JAR, APK, NUPKG, VSIX, WAR, MSIX, APPX and EPUB are ZIP files with their own names: a Java archive, an Android package,
    // a NuGet package, a Visual Studio extension, a Java web application, a Windows app package and an e-book.
    public static readonly string[] ZipEndings = [".zip", ".cbz", ".jar", ".apk", ".nupkg", ".vsix", ".war", ".msix", ".appx", ".epub"];

    public static readonly string[] TarEndings = [".tar.gz", ".tar.bz2", ".tar.zst", ".tgz", ".tbz2", ".tbz", ".tzst", ".tar", ".cbt"];

    // A lone .bz2 or .zst holds one file, named after the archive.
    public static readonly string[] SingleFileEndings = [".bz2", ".gz", ".zst"];

    // Debian and RPM packages are 7-Zip's ar and rpm handlers, CHM is a Windows help file, ARJ an old DOS archive and LZMA a single compressed file.
    // A lone .xz holds one file, named after the archive (see ReadSevenZipIndexAsync). A .tar.xz would match this too, so it is excluded by IsTarXz.
    public static readonly string[] SevenZipEndings = [".7z", ".rar", ".iso", ".cab", ".img", ".vmdk", ".wim", ".dmg", ".cbr", ".cb7", ".deb", ".rpm", ".chm", ".arj", ".lzma", ".xz"];

    public static string? EndingOf(string fileName, IEnumerable<string> endings) =>
        endings.FirstOrDefault(e => fileName.EndsWith(e, StringComparison.OrdinalIgnoreCase));

    public static bool IsSevenZipBrowsable(string fileName) =>
        EndingOf(fileName, SevenZipEndings) is not null && !IsTarXz(fileName);

    /// <summary>A TAR.XZ is two layers, and listing it would show one file, its tar. It is not browsed (it is unpacked with Shift+F5).</summary>
    public static bool IsTarXz(string fileName) => fileName.EndsWith(".tar.xz", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether the name is one this drive opens, 7-Zip's formats included whether or not it is
    /// installed — Enter on a .7z without it opens the drive, and its footer says what is missing,
    /// which tells the user more than a key that silently does nothing.
    /// </summary>
    public static bool LooksBrowsable(string fileName) =>
        EndingOf(fileName, ZipEndings) is not null
        || EndingOf(fileName, TarEndings) is not null
        || EndingOf(fileName, SingleFileEndings) is not null
        || IsSevenZipBrowsable(fileName);
}

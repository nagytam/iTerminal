namespace iTerminal.Application.Services.Archives;

/// <summary>One file or folder in an archive's listing.</summary>
/// <param name="Path">'/'-separated, no leading or trailing slash.</param>
/// <param name="RawPath">The name as the archive (or 7-Zip) spells it, which is what reading it back needs.</param>
public sealed record ArchiveIndexEntry(string Path, string RawPath, bool IsFolder, long Size, DateTime Modified);

/// <summary>What the Extract dialog asked for.</summary>
/// <param name="Password">Null or empty when the archive is not encrypted (or the user does not know yet).</param>
/// <param name="Overwrite">Whether a file already in the target folder is replaced (true) or kept, the archive's copy skipped (false).</param>
public sealed record ExtractionOptions(string? Password = null, bool Overwrite = false)
{
    public bool HasPassword => !string.IsNullOrEmpty(Password);
}

/// <summary>What an extraction did.</summary>
/// <param name="Skipped">Files left out because the target already had them and overwriting was off.</param>
/// <param name="Unsafe">Entries refused because their path led outside the target folder (<c>../../x</c>).</param>
public sealed record ExtractionResult(int Extracted, int Skipped, int Unsafe = 0);

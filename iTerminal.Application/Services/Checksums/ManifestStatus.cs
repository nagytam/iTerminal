using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Application.Services.Checksums;

/// <summary>What verifying one manifest row found.</summary>
public enum ManifestStatus
{
    /// <summary>The file is there and hashes to what the manifest says.</summary>
    Ok,

    /// <summary>The file is there and hashes to something else.</summary>
    Changed,

    /// <summary>The manifest lists it, the folder does not have it.</summary>
    Missing,

    /// <summary>The folder has it, the manifest does not list it.</summary>
    Extra,

    /// <summary>It could not be read, or the manifest names a path outside the folder.</summary>
    Unreadable,
}

using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Application.Services.Checksums;

/// <summary>One verified row: the path as the manifest writes it, what was found, and why when that needs saying.</summary>
public sealed record ManifestItem(string Path, ManifestStatus Status, string? Detail = null);

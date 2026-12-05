using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Application.Services.Checksums;

/// <summary>A manifest that was built and is ready to be written.</summary>
public sealed record ManifestCreated(string FileName, string Text, int Files, IReadOnlyList<ManifestItem> Failures);

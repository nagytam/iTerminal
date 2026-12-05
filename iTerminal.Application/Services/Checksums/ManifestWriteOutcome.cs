using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Application.Services.Checksums;

/// <summary>What writing the manifest did.</summary>
public enum ManifestWriteOutcome
{
    Saved,
    AlreadySaysSo,
    SaysSomethingElse,
    NotLocal,
    Failed,
}

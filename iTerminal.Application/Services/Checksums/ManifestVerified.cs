using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Application.Services.Checksums;

public sealed record ManifestVerified(IReadOnlyList<ManifestItem> Items)
{
    public int Count(ManifestStatus status) => Items.Count(item => item.Status == status);

    public bool IsClean => Items.All(item => item.Status == ManifestStatus.Ok);

}

using iConsole.Services;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

/// <summary>The <c>Cloud:AzureBlob</c> configuration.</summary>
public class AzureBlobOptions
{
    /// <summary>A blob endpoint used for every account (path-style, as the Azure storage emulator needs). Empty means the public one.</summary>
    public string? Endpoint { get; set; }
}

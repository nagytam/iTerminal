using iConsole.Localization;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using iConsole.Services;
using Serilog;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Cloud;

namespace iTerminal.Application.Services.Cloud;

/// <summary>
/// Settings for the cloud drives, bound from the <c>Cloud</c> section of <c>appSettings.json</c> (or
/// <c>Cloud__OneDrive__ClientId</c>-style environment variables). OneDrive and Google Drive need an
/// app registration of the user's own — iTerminal ships none, since a client id is the identity of
/// whoever registered it — so these start empty and the drives say how to fill them in.
/// </summary>
public class CloudOptions
{
    public OAuthClientOptions OneDrive { get; set; } = new();

    public OAuthClientOptions GoogleDrive { get; set; } = new();

    public S3Options S3 { get; set; } = new();

    /// <summary>Dropbox: only the app key (<see cref="OAuthClientOptions.ClientId"/>) is used; the refresh token is in the password manager.</summary>
    public OAuthClientOptions Dropbox { get; set; } = new();

    public AzureBlobOptions AzureBlob { get; set; } = new();
}

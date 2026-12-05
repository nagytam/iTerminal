using iConsole.Localization;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using iConsole.Services;
using Serilog;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

public class OAuthClientOptions
{
    /// <summary>The application (client) id of the registration.</summary>
    public string? ClientId { get; set; }

    /// <summary>Google's installed-app client also has a secret; Microsoft's public client has none.</summary>
    public string? ClientSecret { get; set; }

    /// <summary>OneDrive only: <c>common</c> (default), <c>consumers</c>, <c>organizations</c> or a tenant id.</summary>
    public string? Tenant { get; set; }
}

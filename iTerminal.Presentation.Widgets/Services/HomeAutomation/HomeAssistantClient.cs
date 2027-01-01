using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using iTerminal.Application.Services;
#pragma warning disable S2068 // The password manager identifier below is a name, not a secret.

namespace iTerminal.Presentation.Widgets.Services.HomeAutomation;

/// <summary>An entity of a Home Assistant instance: its id (<c>light.kitchen</c>), its name, and its state (<c>on</c>, <c>off</c>, ...).</summary>
public sealed class HomeEntity : IEquatable<HomeEntity>
{
    /// <summary>The domains the dialog switches. Locks, covers and alarm panels are shown but never switched here.</summary>
    private static readonly HashSet<string> SwitchableDomains = ["light", "switch", "input_boolean", "fan"];

    public HomeEntity(string id, string name, string state)
    {
        Id = id;
        Name = name;
        State = state;
        var dot = id.IndexOf('.', StringComparison.Ordinal);
        Domain = dot > 0 ? id[..dot] : string.Empty;
    }

    public string Id { get; }

    public string Domain { get; }

    public string Name { get; }

    public string State { get; }

    public bool IsOn => State == "on";

    /// <summary>True for the domains the dialog may switch.</summary>
    public bool CanSwitch => SwitchableDomains.Contains(Domain);

    public bool Equals(HomeEntity? other) => other is not null && other.Id == Id;

    public override bool Equals(object? obj) => Equals(obj as HomeEntity);

    public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);

    /// <summary>One row of the list: the name, the domain and the state.</summary>
    public override string ToString() => $"{Name,-34} {Domain,-14} {State}";
}

/// <summary>
/// Home Assistant's REST API: the states of every entity, and a switch (the <c>homeassistant.toggle</c> service) for the
/// entities of the domains in <see cref="HomeEntity.CanSwitch"/>. The access token goes in the authorization header only.
/// </summary>
public sealed class HomeAssistantClient(HttpClient client, Uri address, string token)
{
    private readonly Uri _base = WithTrailingSlash(address);

    /// <summary>Reads the address the user set: https, or http to this machine only, and no user name or password in it.</summary>
    public static Uri? ParseAddress(string? text)
    {
        if (!Uri.TryCreate(text?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }
        var loopback = uri.Host is "localhost" or "127.0.0.1" or "[::1]" or "::1";
        return uri.Scheme == "https" || loopback ? uri : null;
    }

    /// <summary>The entities the instance reports, read from the JSON array of <c>GET /api/states</c>. Entries without an id are skipped.</summary>
    public static IReadOnlyList<HomeEntity> ParseStates(string json)
    {
        using var document = JsonDocument.Parse(json);
        var entities = new List<HomeEntity>();
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return entities;
        }
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object
                || !item.TryGetProperty("entity_id", out var idElement)
                || idElement.GetString() is not { Length: > 0 } id
                || !id.Contains('.', StringComparison.Ordinal))
            {
                continue;
            }
            var state = item.TryGetProperty("state", out var stateElement) ? stateElement.GetString() ?? string.Empty : string.Empty;
            var name = id;
            if (item.TryGetProperty("attributes", out var attributes)
                && attributes.ValueKind == JsonValueKind.Object
                && attributes.TryGetProperty("friendly_name", out var friendly)
                && friendly.GetString() is { Length: > 0 } friendlyName)
            {
                name = friendlyName;
            }
            entities.Add(new HomeEntity(id, name, state));
        }
        return entities;
    }

    public async Task<IReadOnlyList<HomeEntity>> StatesAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_base, "api/states"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return ParseStates(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    /// <summary>Switches an entity: <c>homeassistant.toggle</c> turns it on when it is off, and off when it is on.</summary>
    public async Task ToggleAsync(HomeEntity entity, CancellationToken cancellationToken = default)
    {
        if (!entity.CanSwitch)
        {
            throw new InvalidOperationException($"{entity.Id} is not switched from here.");
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_base, "api/services/homeassistant/toggle"))
        {
            Content = new StringContent(JsonSerializer.Serialize(new { entity_id = entity.Id }), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static Uri WithTrailingSlash(Uri address) =>
        new(address.AbsoluteUri.EndsWith('/') ? address.AbsoluteUri : address.AbsoluteUri + "/", UriKind.Absolute);
}

/// <summary>
/// Where the Home Assistant instance is and how to reach it: the address is the setting <see cref="UrlKey"/>, and the long-lived
/// access token is the password manager entry <see cref="TokenPasswordId"/>, never a part of the address.
/// </summary>
public static class HomeAssistantConnection
{
    /// <summary>The setting that holds the instance's address, for example <c>https://home.example:8123</c>.</summary>
    public const string UrlKey = "HomeAutomation.Url";

    /// <summary>The password manager entry that holds the access token.</summary>
    public const string TokenPasswordId = "HomeAutomation.Token";

    private static readonly HttpClient SharedClient = CreateClient();

    /// <summary>The client for the saved address and token, or null with <paramref name="problem"/> saying what is missing.</summary>
    public static HomeAssistantClient? Connect(ISettingsService settings, IPasswordManager passwords, out string? problem)
    {
        problem = null;
        var address = HomeAssistantClient.ParseAddress(settings.Get(UrlKey));
        if (address is null)
        {
            problem = $"Set {UrlKey} to the instance's https address (for example https://home.example:8123).";
            return null;
        }
        var token = passwords.GetSecret(TokenPasswordId);
        if (string.IsNullOrEmpty(token))
        {
            problem = $"Save the access token as the password manager entry {TokenPasswordId}, and unlock the password manager.";
            return null;
        }
        return new HomeAssistantClient(SharedClient, address, token);
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("iTerminal");
        return client;
    }
}

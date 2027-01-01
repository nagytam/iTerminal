using System.Globalization;
using System.Text.Json;
using iTerminal.Presentation.Widgets.Services.Geo;

namespace iTerminal.Presentation.Widgets.Services.Quakes;

/// <summary>One earthquake from the USGS feed.</summary>
public sealed record Earthquake(string Id, double Magnitude, string Place, DateTimeOffset Time, GeoPoint Location, double DepthKm);

/// <summary>Where the earthquakes come from. Async: each call is a network round trip.</summary>
public interface IEarthquakeProvider
{
    /// <summary>Every earthquake the USGS reports in the last 24 hours, newest first.</summary>
    Task<IReadOnlyList<Earthquake>> FetchDayAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The USGS earthquake feed: the last day of events, as GeoJSON. It needs no key and is public-domain data. A feed entry
/// without a magnitude or a location is left out, since it cannot be placed on a map or compared with a threshold.
/// </summary>
public sealed class UsgsEarthquakeProvider : IEarthquakeProvider
{
    public const string DayUrl = "https://earthquake.usgs.gov/earthquakes/feed/v1.0/summary/all_day.geojson";

    private static readonly HttpClient SharedClient = CreateClient();

    private readonly HttpClient _client;

    public UsgsEarthquakeProvider()
        : this(SharedClient)
    {
    }

    internal UsgsEarthquakeProvider(HttpClient client)
    {
        _client = client;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("iTerminal");
        return client;
    }

    public async Task<IReadOnlyList<Earthquake>> FetchDayAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _client.GetAsync(DayUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseFeed(json);
    }

    /// <summary>The events of a USGS GeoJSON feed, newest first.</summary>
    internal static IReadOnlyList<Earthquake> ParseFeed(string json)
    {
        using var document = JsonDocument.Parse(json);
        var events = new List<Earthquake>();
        if (!document.RootElement.TryGetProperty("features", out var features))
        {
            return events;
        }

        foreach (var feature in features.EnumerateArray())
        {
            if (!feature.TryGetProperty("properties", out var properties)
                || !feature.TryGetProperty("geometry", out var geometry)
                || !feature.TryGetProperty("id", out var idElement)
                || properties.GetProperty("mag").ValueKind != JsonValueKind.Number
                || properties.GetProperty("time").ValueKind != JsonValueKind.Number
                || geometry.GetProperty("coordinates").GetArrayLength() < 2)
            {
                continue;
            }

            var coordinates = geometry.GetProperty("coordinates");
            var longitude = coordinates[0].GetDouble();
            var latitude = coordinates[1].GetDouble();
            var depth = coordinates.GetArrayLength() > 2 && coordinates[2].ValueKind == JsonValueKind.Number ? coordinates[2].GetDouble() : 0;
            var place = properties.TryGetProperty("place", out var placeElement) && placeElement.ValueKind == JsonValueKind.String
                ? placeElement.GetString() ?? string.Empty
                : string.Empty;
            events.Add(new Earthquake(
                idElement.GetString() ?? string.Empty,
                properties.GetProperty("mag").GetDouble(),
                place,
                DateTimeOffset.FromUnixTimeMilliseconds(properties.GetProperty("time").GetInt64()),
                new GeoPoint(latitude, longitude),
                depth));
        }

        return events.OrderByDescending(quake => quake.Time).ToList();
    }

    /// <summary>The events within <paramref name="radiusKm"/> of <paramref name="home"/> and at least <paramref name="minMagnitude"/>, newest first.</summary>
    public static IReadOnlyList<Earthquake> Near(IEnumerable<Earthquake> events, GeoPoint home, double radiusKm, double minMagnitude) =>
        events.Where(quake => quake.Magnitude >= minMagnitude && GeoMath.DistanceKm(home, quake.Location) <= radiusKm)
            .OrderByDescending(quake => quake.Time)
            .ToList();
}

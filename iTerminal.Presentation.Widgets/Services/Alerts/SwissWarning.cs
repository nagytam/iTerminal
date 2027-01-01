using System.Globalization;
using System.Xml.Linq;
using iTerminal.Presentation.Widgets.Services.Geo;

namespace iTerminal.Presentation.Widgets.Services.Alerts;

/// <summary>
/// One official warning for an area of Switzerland, in the CAP form. The areas are polygons; a warning covers a place when the place is
/// inside one of them.
/// </summary>
public sealed record SwissWarning(
    string Id,
    string Title,
    string Event,
    string Severity,
    string Area,
    DateTimeOffset? Onset,
    DateTimeOffset? Expires,
    IReadOnlyList<IReadOnlyList<GeoPoint>> Polygons)
{
    /// <summary>True when the place lies inside one of the warning's areas.</summary>
    public bool Covers(GeoPoint point) => Polygons.Any(polygon => GeoMath.Contains(polygon, point));

    /// <summary>True when the warning has not yet expired at <paramref name="now"/>.</summary>
    public bool IsActive(DateTimeOffset now) => Expires is null || Expires > now;

    /// <summary>The severities the alarm speaks up for: severe and extreme warnings.</summary>
    public bool IsSevere => string.Equals(Severity, "Severe", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Severity, "Extreme", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Where the Swiss warnings come from. Async: each call is a network round trip.</summary>
public interface ISwissWarningProvider
{
    /// <summary>Every warning in the feed, with its areas; the caller filters them by place and time.</summary>
    Task<IReadOnlyList<SwissWarning>> FetchAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The Swiss warnings as MeteoAlarm publishes them: MeteoSwiss's warnings in CAP 1.2 inside an Atom feed for Switzerland. The feed
/// is a public one and needs no key. It is not the Alertswiss app's own interface, which is not open.
/// </summary>
public sealed class MeteoAlarmSwissProvider : ISwissWarningProvider
{
    #pragma warning disable S1075 // The feed's address is fixed by MeteoAlarm; it is not a choice the app makes.
    public const string SwitzerlandUrl = "https://feeds.meteoalarm.org/feeds/meteoalarm-legacy-atom-switzerland";
    #pragma warning restore S1075

    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace Cap = "urn:oasis:names:tc:emergency:cap:1.2";
    private static readonly HttpClient SharedClient = CreateClient();

    private readonly HttpClient _client;

    public MeteoAlarmSwissProvider()
        : this(SharedClient)
    {
    }

    internal MeteoAlarmSwissProvider(HttpClient client)
    {
        _client = client;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("iTerminal");
        return client;
    }

    public async Task<IReadOnlyList<SwissWarning>> FetchAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _client.GetAsync(SwitzerlandUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        var xml = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseFeed(xml);
    }

    /// <summary>The warnings of a MeteoAlarm Atom feed. An entry that lacks an identifier or an area is left out.</summary>
    internal static IReadOnlyList<SwissWarning> ParseFeed(string xml)
    {
        var feed = XDocument.Parse(xml);
        var warnings = new List<SwissWarning>();
        foreach (var entry in feed.Root?.Elements(Atom + "entry") ?? [])
        {
            var id = entry.Element(Cap + "identifier")?.Value.Trim();
            var polygons = entry.Elements(Cap + "polygon")
                .Select(element => ParsePolygon(element.Value))
                .Where(polygon => polygon.Count >= 3)
                .ToList();
            if (string.IsNullOrEmpty(id) || polygons.Count == 0)
            {
                continue;
            }

            warnings.Add(new SwissWarning(
                id,
                entry.Element(Atom + "title")?.Value.Trim() ?? string.Empty,
                entry.Element(Cap + "event")?.Value.Trim() ?? string.Empty,
                entry.Element(Cap + "severity")?.Value.Trim() ?? string.Empty,
                entry.Element(Cap + "areaDesc")?.Value.Trim() ?? string.Empty,
                ParseTime(entry.Element(Cap + "onset")?.Value),
                ParseTime(entry.Element(Cap + "expires")?.Value),
                polygons));
        }

        return warnings;
    }

    /// <summary>A CAP polygon: "lat,lon" pairs separated by spaces.</summary>
    internal static IReadOnlyList<GeoPoint> ParsePolygon(string text)
    {
        var points = new List<GeoPoint>();
        foreach (var pair in text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = pair.Split(',');
            if (parts.Length == 2
                && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
                && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
            {
                points.Add(new GeoPoint(latitude, longitude));
            }
        }

        return points;
    }

    private static DateTimeOffset? ParseTime(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time : null;
}

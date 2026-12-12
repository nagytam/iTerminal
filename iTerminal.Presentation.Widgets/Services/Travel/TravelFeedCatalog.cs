using System.Text.Json;
using System.Text.RegularExpressions;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Widgets.Services.Travel;

/// <summary>
/// The timetables the Travel dialog knows: the built-in ones, then the ones the user adds in the <c>Travel.Feeds</c> setting.
/// The setting is a JSON array of <c>{ "id", "country", "name", "source" }</c>. A user feed with a built-in id replaces the
/// built-in one; an entry without a usable id or source is skipped.
/// </summary>
public static partial class TravelFeedCatalog
{
    public const string FeedsKey = "Travel.Feeds";

    /// <summary>
    /// Switzerland: the national timetable of opentransportdata.swiss, as GTFS. The source is the dataset page, which links to
    /// the dated zip; the downloader follows that link.
    /// Hungary: the Budapest timetable of BKK, the only open national-scale GTFS the catalogue of Mobility Database lists with
    /// a direct zip link. Intercity buses (Volánbusz) and rail (MÁV) publish no open feed at a stable address, so they are not
    /// built in; a user feed can add one through the <c>Travel.Feeds</c> setting.
    /// </summary>
    public static readonly IReadOnlyList<TravelFeed> BuiltIn =
    [
        new("ch", "CH", "Switzerland (opentransportdata.swiss)", "https://opendata.swiss/en/dataset/fahrplan-2026-gtfs2020"),
        new("hu", "HU", "Hungary, Budapest (BKK)", "https://go.bkk.hu/api/static/v1/public-gtfs/budapest_gtfs.zip"),
    ];

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The feeds in effect: the built-in ones, with the user's feeds added or replacing them by id.</summary>
    public static IReadOnlyList<TravelFeed> Load(ISettingsService settings) => Merge(BuiltIn, Parse(settings.Get(FeedsKey)));

    /// <summary>Merges user feeds over the built-in ones by id, keeping the built-in order first.</summary>
    internal static IReadOnlyList<TravelFeed> Merge(IEnumerable<TravelFeed> builtIn, IEnumerable<TravelFeed> user)
    {
        var byId = new Dictionary<string, TravelFeed>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (TravelFeed feed in builtIn.Concat(user))
        {
            if (!byId.ContainsKey(feed.Id))
            {
                order.Add(feed.Id);
            }

            byId[feed.Id] = feed;
        }

        return [.. order.Select(id => byId[id])];
    }

    /// <summary>Reads the setting. A malformed value is ignored rather than failing the dialog.</summary>
    internal static IReadOnlyList<TravelFeed> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        List<FeedSetting>? entries;
        try
        {
            entries = JsonSerializer.Deserialize<List<FeedSetting>>(json, Json);
        }
        catch (JsonException)
        {
            return [];
        }

        return [.. (entries ?? [])
            .Where(entry => IsValidId(entry.Id) && !string.IsNullOrWhiteSpace(entry.Source))
            .Select(entry => new TravelFeed(entry.Id!, (entry.Country ?? string.Empty).Trim().ToUpperInvariant(), entry.Name ?? entry.Id!, entry.Source!.Trim()))];
    }

    /// <summary>An id names a file, so it is short and lower-case letters, digits and dashes only.</summary>
    public static bool IsValidId(string? id) => id is not null && IdPattern().IsMatch(id);

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,39}$")]
    private static partial Regex IdPattern();

    /// <summary>One entry of the setting. A record, so the JSON reader binds it through its constructor.</summary>
    private sealed record FeedSetting(string? Id, string? Country, string? Name, string? Source);
}

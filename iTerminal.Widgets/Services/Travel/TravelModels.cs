namespace iTerminal.Widgets.Services.Travel;

/// <summary>
/// A GTFS timetable the Travel dialog can read: the country it covers and where to get it. <paramref name="Source"/> is a
/// zip file on disk, a direct address of a zip, or the address of a dataset page that links to one.
/// </summary>
public sealed record TravelFeed(string Id, string Country, string Name, string Source);

/// <summary>A stop of an imported timetable. <paramref name="DistanceMeters"/> is set only for the stops near a place.</summary>
public sealed record TravelStop(string FeedId, string Id, string Name, double Latitude, double Longitude, double? DistanceMeters = null);

/// <summary>
/// One departure from a stop: its time on the timetable's clock (<paramref name="Time"/>, what the board shows), the same
/// moment as an absolute instant (<paramref name="Instant"/>, what the wait is counted from), the line (short or long name),
/// the destination and the trip.
/// </summary>
public sealed record Departure(DateTime Time, DateTimeOffset Instant, string Line, string Headsign, string TripId);

/// <summary>Great-circle distance between two coordinates, in metres.</summary>
public static class GeoDistance
{
    private const double EarthRadiusMeters = 6_371_000;

    public static double Meters(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        double dLat = double.DegreesToRadians(latitude2 - latitude1);
        double dLon = double.DegreesToRadians(longitude2 - longitude1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(double.DegreesToRadians(latitude1)) * Math.Cos(double.DegreesToRadians(latitude2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusMeters * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}

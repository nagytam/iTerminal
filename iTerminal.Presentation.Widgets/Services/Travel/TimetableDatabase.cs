using System.Globalization;
using Microsoft.Data.Sqlite;

namespace iTerminal.Presentation.Widgets.Services.Travel;

/// <summary>
/// The read side of one imported timetable: the stops, and the departures from a stop. Each call opens its own read-only
/// connection, so a re-import that replaces the file is picked up by the next call and never blocks on an open one.
/// </summary>
public sealed class TimetableDatabase(string databasePath, string feedId)
{
    private const int DaySeconds = 86_400;

    /// <summary>
    /// How many stop times of one service day are read before the calendar filter runs. A busy stop has more trips than the
    /// dialog shows, so a window this size is enough to find the next few departures of the services that run today.
    /// </summary>
    private const int ScanLimit = 2000;

    public string FeedId => feedId;

    public IReadOnlyList<TravelStop> AllStops()
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, latitude, longitude FROM stops";
        return ReadStops(command);
    }

    /// <summary>Stops whose name contains <paramref name="text"/>, shortest names first; the characters LIKE treats as wildcards are matched literally.</summary>
    public IReadOnlyList<TravelStop> FindStops(string text, int limit)
    {
        string pattern = "%" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal) + "%";
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, latitude, longitude FROM stops WHERE name LIKE $pattern ESCAPE '\\' COLLATE NOCASE ORDER BY length(name), name LIMIT $limit";
        command.Parameters.AddWithValue("$pattern", pattern);
        command.Parameters.AddWithValue("$limit", limit);
        return ReadStops(command);
    }

    /// <summary>
    /// The next departures from a stop at or after <paramref name="now"/>, earliest first. The day is the timetable's own: the
    /// clock is the agency's zone, not the machine's. Yesterday's service is read as well, for trips that run past midnight.
    /// </summary>
    public IReadOnlyList<Departure> Departures(string stopId, DateTimeOffset now, int count)
    {
        using SqliteConnection connection = Open();
        TimeZoneInfo zone = ReadZone(connection);
        DateTime localNow = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        var found = new List<Departure>();
        for (int daysBack = 0; daysBack <= 1; daysBack++)
        {
            DateTime serviceDay = localNow.Date.AddDays(-daysBack);
            string day = serviceDay.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            HashSet<string> services = ActiveServices(connection, serviceDay, day);
            if (services.Count == 0)
            {
                continue;
            }

            double fromSeconds = (localNow - serviceDay).TotalSeconds;
            found.AddRange(DeparturesOfDay(connection, stopId, serviceDay, zone, services, fromSeconds, fromSeconds + DaySeconds, count));
        }

        return [.. found.OrderBy(departure => departure.Instant).Take(count)];
    }

    /// <summary>The zone the timetable is written in. A missing or unknown zone falls back to the machine's, as before the zone was read.</summary>
    internal static TimeZoneInfo ReadZone(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM info WHERE key = 'timezone'";
        string? id = command.ExecuteScalar() as string;
        if (string.IsNullOrWhiteSpace(id))
        {
            return TimeZoneInfo.Local;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Local;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Local;
        }
    }

    /// <summary>Services that run on the day: the calendar's weekday and date range, plus the added days, less the removed ones.</summary>
    internal static HashSet<string> ActiveServices(SqliteConnection connection, DateTime serviceDay, string day)
    {
        // Monday = 1 … Sunday = 64, the bits the calendar's days column is written with.
        int weekday = ((int)serviceDay.DayOfWeek + 6) % 7;
        int weekdayBit = 1 << weekday;
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT service_id FROM calendar WHERE start_date <= $day AND end_date >= $day AND (days & $bit) <> 0
            UNION
            SELECT service_id FROM calendar_dates WHERE date = $day AND exception = 1
            EXCEPT
            SELECT service_id FROM calendar_dates WHERE date = $day AND exception = 2
            """;
        command.Parameters.AddWithValue("$day", day);
        command.Parameters.AddWithValue("$bit", weekdayBit);
        var services = new HashSet<string>(StringComparer.Ordinal);
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            services.Add(reader.GetString(0));
        }

        return services;
    }

    private static List<Departure> DeparturesOfDay(SqliteConnection connection, string stopId, DateTime serviceDay, TimeZoneInfo zone, HashSet<string> services, double fromSeconds, double toSeconds, int count)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT st.departure, st.trip_id, t.service_id, t.headsign, r.short_name, r.long_name
            FROM stop_times st
            JOIN trips t ON t.id = st.trip_id
            LEFT JOIN routes r ON r.id = t.route_id
            WHERE st.stop_id = $stop AND st.departure >= $from AND st.departure < $to
            ORDER BY st.departure
            LIMIT $limit
            """;
        command.Parameters.AddWithValue("$stop", stopId);
        command.Parameters.AddWithValue("$from", (long)Math.Floor(fromSeconds));
        command.Parameters.AddWithValue("$to", (long)Math.Ceiling(toSeconds));
        command.Parameters.AddWithValue("$limit", ScanLimit);

        var result = new List<Departure>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read() && result.Count < count)
        {
            if (!services.Contains(reader.GetString(2)))
            {
                continue;
            }

            string shortName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4).Trim();
            string longName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5).Trim();
            DateTime time = serviceDay.AddSeconds(reader.GetInt64(0));
            result.Add(new Departure(
                time,
                new DateTimeOffset(time, zone.GetUtcOffset(time)),
                shortName.Length > 0 ? shortName : longName,
                reader.GetString(3),
                reader.GetString(1)));
        }

        return result;
    }

    private List<TravelStop> ReadStops(SqliteCommand command)
    {
        var stops = new List<TravelStop>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            stops.Add(new TravelStop(feedId, reader.GetString(0), reader.GetString(1), reader.GetDouble(2), reader.GetDouble(3)));
        }

        return stops;
    }

    private SqliteConnection Open()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        };
        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }
}

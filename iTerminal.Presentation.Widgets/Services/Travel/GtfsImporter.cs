using System.Globalization;
using System.IO.Compression;
using System.Text;
using Microsoft.Data.Sqlite;

namespace iTerminal.Presentation.Widgets.Services.Travel;

/// <summary>What an import read, and when it was made.</summary>
public sealed record GtfsImportSummary(int Stops, int Routes, int Trips, int StopTimes, DateTimeOffset ImportedAt);

/// <summary>
/// Reads a GTFS zip into one SQLite file, keeping what a departure board needs: stops, routes, trips, stop times and the
/// service calendar. The file is built beside its final name and moved over it only when complete, so a failed import
/// leaves the last good timetable in place.
/// <para>Times are stored as seconds after midnight of the service day, so a trip that runs past midnight (25:10:00) needs no
/// special case.</para>
/// </summary>
public static class GtfsImporter
{
    /// <summary>The GTFS tables the import reads; their sizes are the total the reading progress is measured against.</summary>
    private static readonly string[] ReadTables = ["agency.txt", "stops.txt", "routes.txt", "trips.txt", "stop_times.txt", "calendar.txt", "calendar_dates.txt"];

    /// <summary>Imports the zip into the database. <paramref name="progress"/> gets the reading and indexing steps as they happen.</summary>
    public static GtfsImportSummary Import(string zipPath, string databasePath, DateTimeOffset importedAt, IProgress<GtfsImportProgress>? progress = null)
    {
        string partial = databasePath + ".partial";
        File.Delete(partial);
        try
        {
            GtfsImportSummary summary;
            using (ZipArchive zip = ZipFile.OpenRead(zipPath))
            using (SqliteConnection connection = Open(partial, readOnly: false))
            {
                CreateSchema(connection);
                var reading = new ReadProgress(progress, ReadTables.Sum(name => FindEntry(zip, name)?.Length ?? 0));
                using SqliteTransaction transaction = connection.BeginTransaction();
                int stops = ReadStops(zip, connection, transaction, reading);
                int routes = ReadRoutes(zip, connection, transaction, reading);
                int trips = ReadTrips(zip, connection, transaction, reading);
                int stopTimes = ReadStopTimes(zip, connection, transaction, reading);
                ReadCalendar(zip, connection, transaction, reading);
                ReadCalendarDates(zip, connection, transaction, reading);
                ReadAgencyTimeZone(zip, connection, transaction, reading);
                transaction.Commit();

                progress?.Report(new GtfsImportProgress(TravelImportPhase.Indexing, string.Empty, 0, 0));
                using SqliteCommand indexes = connection.CreateCommand();
                indexes.CommandText = """
                    CREATE INDEX stop_times_by_stop ON stop_times(stop_id, departure);
                    CREATE INDEX calendar_dates_by_date ON calendar_dates(date);
                    """;
                indexes.ExecuteNonQuery();
                summary = new GtfsImportSummary(stops, routes, trips, stopTimes, importedAt);
            }

            // Pooled connections keep the old file open, which would block the move on Windows.
            SqliteConnection.ClearAllPools();
            File.Move(partial, databasePath, overwrite: true);
            return summary;
        }
        catch
        {
            TryDelete(partial);
            throw;
        }
    }

    /// <summary>Parses a GTFS time (<c>HH:MM:SS</c>, hours may pass 24) into seconds after midnight; null when it is not one.</summary>
    internal static int? ParseTime(string value)
    {
        string[] parts = value.Trim().Split(':');
        if (parts.Length != 3
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hours)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minutes)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int seconds)
            || minutes is < 0 or > 59 || seconds is < 0 or > 59 || hours < 0)
        {
            return null;
        }

        return hours * 3600 + minutes * 60 + seconds;
    }

    private static SqliteConnection Open(string path, bool readOnly)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = readOnly ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        };
        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    private static void CreateSchema(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE stops(id TEXT PRIMARY KEY, name TEXT NOT NULL, latitude REAL NOT NULL, longitude REAL NOT NULL);
            CREATE TABLE routes(id TEXT PRIMARY KEY, short_name TEXT NOT NULL, long_name TEXT NOT NULL);
            CREATE TABLE trips(id TEXT PRIMARY KEY, route_id TEXT NOT NULL, service_id TEXT NOT NULL, headsign TEXT NOT NULL);
            CREATE TABLE stop_times(trip_id TEXT NOT NULL, stop_id TEXT NOT NULL, sequence INTEGER NOT NULL, departure INTEGER NOT NULL);
            CREATE TABLE calendar(service_id TEXT PRIMARY KEY, days INTEGER NOT NULL, start_date TEXT NOT NULL, end_date TEXT NOT NULL);
            CREATE TABLE calendar_dates(service_id TEXT NOT NULL, date TEXT NOT NULL, exception INTEGER NOT NULL);
            CREATE TABLE info(key TEXT PRIMARY KEY, value TEXT NOT NULL);
            """;
        command.ExecuteNonQuery();
    }

    private static int ReadStops(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT OR REPLACE INTO stops(id, name, latitude, longitude) VALUES ($id, $name, $lat, $lon)";
        SqliteParameter id = insert.Parameters.Add("$id", SqliteType.Text);
        SqliteParameter name = insert.Parameters.Add("$name", SqliteType.Text);
        SqliteParameter latitude = insert.Parameters.Add("$lat", SqliteType.Real);
        SqliteParameter longitude = insert.Parameters.Add("$lon", SqliteType.Real);

        int count = 0;
        ReadTable(zip, reading, "stops.txt", required: true, row =>
        {
            if (!double.TryParse(row["stop_lat"], NumberStyles.Float, CultureInfo.InvariantCulture, out double lat)
                || !double.TryParse(row["stop_lon"], NumberStyles.Float, CultureInfo.InvariantCulture, out double lon))
            {
                return; // a stop without a place cannot be listed near one
            }

            id.Value = row["stop_id"];
            name.Value = row["stop_name"];
            latitude.Value = lat;
            longitude.Value = lon;
            insert.ExecuteNonQuery();
            count++;
        });
        return count;
    }

    private static int ReadRoutes(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT OR REPLACE INTO routes(id, short_name, long_name) VALUES ($id, $short, $long)";
        SqliteParameter id = insert.Parameters.Add("$id", SqliteType.Text);
        SqliteParameter shortName = insert.Parameters.Add("$short", SqliteType.Text);
        SqliteParameter longName = insert.Parameters.Add("$long", SqliteType.Text);

        int count = 0;
        ReadTable(zip, reading, "routes.txt", required: false, row =>
        {
            id.Value = row["route_id"];
            shortName.Value = row["route_short_name"];
            longName.Value = row["route_long_name"];
            insert.ExecuteNonQuery();
            count++;
        });
        return count;
    }

    private static int ReadTrips(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT OR REPLACE INTO trips(id, route_id, service_id, headsign) VALUES ($id, $route, $service, $headsign)";
        SqliteParameter id = insert.Parameters.Add("$id", SqliteType.Text);
        SqliteParameter route = insert.Parameters.Add("$route", SqliteType.Text);
        SqliteParameter service = insert.Parameters.Add("$service", SqliteType.Text);
        SqliteParameter headsign = insert.Parameters.Add("$headsign", SqliteType.Text);

        int count = 0;
        ReadTable(zip, reading, "trips.txt", required: true, row =>
        {
            id.Value = row["trip_id"];
            route.Value = row["route_id"];
            service.Value = row["service_id"];
            headsign.Value = row["trip_headsign"];
            insert.ExecuteNonQuery();
            count++;
        });
        return count;
    }

    private static int ReadStopTimes(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT INTO stop_times(trip_id, stop_id, sequence, departure) VALUES ($trip, $stop, $seq, $dep)";
        SqliteParameter trip = insert.Parameters.Add("$trip", SqliteType.Text);
        SqliteParameter stop = insert.Parameters.Add("$stop", SqliteType.Text);
        SqliteParameter sequence = insert.Parameters.Add("$seq", SqliteType.Integer);
        SqliteParameter departure = insert.Parameters.Add("$dep", SqliteType.Integer);

        int count = 0;
        ReadTable(zip, reading, "stop_times.txt", required: true, row =>
        {
            // A stop the trip only passes through has no departure time of its own; the timetable does not list it.
            int? seconds = ParseTime(row["departure_time"]);
            if (seconds is null || !int.TryParse(row["stop_sequence"], NumberStyles.None, CultureInfo.InvariantCulture, out int seq))
            {
                return;
            }

            trip.Value = row["trip_id"];
            stop.Value = row["stop_id"];
            sequence.Value = seq;
            departure.Value = seconds.Value;
            insert.ExecuteNonQuery();
            count++;
        });
        return count;
    }

    private static void ReadCalendar(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT OR REPLACE INTO calendar(service_id, days, start_date, end_date) VALUES ($service, $days, $start, $end)";
        SqliteParameter service = insert.Parameters.Add("$service", SqliteType.Text);
        SqliteParameter days = insert.Parameters.Add("$days", SqliteType.Integer);
        SqliteParameter start = insert.Parameters.Add("$start", SqliteType.Text);
        SqliteParameter end = insert.Parameters.Add("$end", SqliteType.Text);

        ReadTable(zip, reading, "calendar.txt", required: false, row =>
        {
            // One bit per weekday, Monday = 1 … Sunday = 64, the same bits SQL tests against the day of the week.
            int mask = 0;
            for (int day = 0; day < 7; day++)
            {
                if (row[GtfsDays[day]] == "1")
                {
                    mask |= 1 << day;
                }
            }

            service.Value = row["service_id"];
            days.Value = mask;
            start.Value = row["start_date"];
            end.Value = row["end_date"];
            insert.ExecuteNonQuery();
        });
    }

    private static void ReadCalendarDates(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT INTO calendar_dates(service_id, date, exception) VALUES ($service, $date, $exception)";
        SqliteParameter service = insert.Parameters.Add("$service", SqliteType.Text);
        SqliteParameter date = insert.Parameters.Add("$date", SqliteType.Text);
        SqliteParameter exception = insert.Parameters.Add("$exception", SqliteType.Integer);

        ReadTable(zip, reading, "calendar_dates.txt", required: false, row =>
        {
            if (!int.TryParse(row["exception_type"], NumberStyles.None, CultureInfo.InvariantCulture, out int type) || type is not (1 or 2))
            {
                return;
            }

            service.Value = row["service_id"];
            date.Value = row["date"];
            exception.Value = type;
            insert.ExecuteNonQuery();
        });
    }

    /// <summary>
    /// The agency's time zone (agency.txt). Stop times are on that clock, so a Swiss timetable read on a machine set to another
    /// zone must still be read on the Swiss clock. An absent or unknown zone is stored empty, and the reader uses the machine's.
    /// </summary>
    private static void ReadAgencyTimeZone(ZipArchive zip, SqliteConnection connection, SqliteTransaction transaction, ReadProgress reading)
    {
        string zone = string.Empty;
        ReadTable(zip, reading, "agency.txt", required: false, row =>
        {
            if (zone.Length == 0)
            {
                zone = row["agency_timezone"].Trim();
            }
        });

        using SqliteCommand insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT INTO info(key, value) VALUES ('timezone', $zone)";
        insert.Parameters.AddWithValue("$zone", zone);
        insert.ExecuteNonQuery();
    }

    private static readonly string[] GtfsDays = ["monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday"];

    /// <summary>Calls <paramref name="onRow"/> for every record of a table in the zip; a missing required table is an error.</summary>
    private static void ReadTable(ZipArchive zip, ReadProgress reading, string fileName, bool required, Action<GtfsRow> onRow)
    {
        ZipArchiveEntry? entry = FindEntry(zip, fileName);
        if (entry is null)
        {
            if (required)
            {
                throw new InvalidDataException($"The GTFS feed has no {fileName}.");
            }

            return;
        }

        using Stream stream = reading.Open(entry, fileName);
        foreach (GtfsRow row in GtfsCsv.Read(stream))
        {
            onRow(row);
        }
    }

    private static ZipArchiveEntry? FindEntry(ZipArchive zip, string fileName) =>
        zip.Entries.FirstOrDefault(candidate => string.Equals(Path.GetFileName(candidate.FullName), fileName, StringComparison.OrdinalIgnoreCase));

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Left behind; the next import deletes it before writing.
        }
    }
}

/// <summary>
/// Counts the bytes of the GTFS tables read, against the size of all of them, and reports them. A report is made every megabyte
/// and when a table ends, so a 4 GB table does not flood the callback.
/// </summary>
internal sealed class ReadProgress(IProgress<GtfsImportProgress>? progress, long total)
{
    private const long ReportEvery = 1 << 20;
    private long _finished;
    private long _reported = -1;

    public Stream Open(ZipArchiveEntry entry, string table)
    {
        long read = 0;
        return new CountingStream(entry.Open(), count =>
        {
            read = count;
            if (_finished + read - Math.Max(_reported, 0) >= ReportEvery)
            {
                Report(table, _finished + read);
            }
        }, () =>
        {
            _finished += entry.Length;
            Report(table, _finished);
        });
    }

    private void Report(string table, long done)
    {
        _reported = done;
        progress?.Report(new GtfsImportProgress(TravelImportPhase.Reading, table, done, total));
    }

    /// <summary>Passes reads through and tells the number of bytes read so far; <paramref name="onEnd"/> runs when the stream is disposed.</summary>
    private sealed class CountingStream(Stream inner, Action<long> onRead, Action onEnd) : Stream
    {
        private long _count;
        private bool _ended;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = inner.Read(buffer, offset, count);
            _count += read;
            onRead(_count);
            return read;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            // The reader disposes the stream and the table reader disposes it again: the end is reported once.
            if (disposing && !_ended)
            {
                _ended = true;
                inner.Dispose();
                onEnd();
            }

            base.Dispose(disposing);
        }
    }
}

/// <summary>One record of a GTFS table, read by column name. A column the table does not have reads as empty.</summary>
internal sealed class GtfsRow(IReadOnlyDictionary<string, int> columns, string[] values)
{
    public string this[string column] => columns.TryGetValue(column, out int index) && index < values.Length ? values[index] : string.Empty;
}

/// <summary>A small CSV reader for GTFS: quoted fields, doubled quotes inside them, and a quoted field that spans lines.</summary>
internal static class GtfsCsv
{
    public static IEnumerable<GtfsRow> Read(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        string? headerLine = ReadRecord(reader);
        if (headerLine is null)
        {
            yield break;
        }

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        string[] header = Split(headerLine);
        for (int index = 0; index < header.Length; index++)
        {
            columns.TryAdd(header[index].Trim(), index);
        }

        string? line;
        while ((line = ReadRecord(reader)) is not null)
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            yield return new GtfsRow(columns, Split(line));
        }
    }

    /// <summary>Reads one record, joining physical lines while a quoted field is still open.</summary>
    private static string? ReadRecord(TextReader reader)
    {
        string? line = reader.ReadLine();
        if (line is null || line.Count(c => c == '"') % 2 == 0)
        {
            return line;
        }

        var record = new StringBuilder(line);
        while (record.ToString().Count(c => c == '"') % 2 == 1 && reader.ReadLine() is { } next)
        {
            record.Append('\n').Append(next);
        }

        return record.ToString();
    }

    internal static string[] Split(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool quoted = false;
        int index = 0;
        while (index < line.Length)
        {
            char c = line[index++];
            if (quoted)
            {
                if (c == '"')
                {
                    if (index < line.Length && line[index] == '"')
                    {
                        current.Append('"');
                        index++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return [.. fields];
    }
}

using System.IO.Compression;
using System.Text;
using iTerminal.Presentation.Widgets.Services.Travel;
using Microsoft.Data.Sqlite;

namespace iTerminal.Presentation.Widgets.Test.Services.Travel;

/// <summary>GTFS import and the departure board read from it: the calendar, the exceptions, trips past midnight and the stop search.</summary>
[TestClass]
public class GtfsImporterTest
{
    private string _directory = string.Empty;

    [TestInitialize]
    public void Prepare() => _directory = Path.Combine(Path.GetTempPath(), "itravel-" + Guid.NewGuid().ToString("N"));

    [TestCleanup]
    public void Clean()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    /// <summary>
    /// A feed with a weekday service (Mon–Fri; removed on Tue 8 Dec 2026), a Sunday-only service (added on Wed 9 Dec 2026),
    /// a trip after midnight, a quoted headsign with a comma, and a route without a short name.
    /// </summary>
    internal static string WriteFeed(string directory, Dictionary<string, string>? replace = null, params string[] omit)
    {
        Directory.CreateDirectory(directory);
        var files = new Dictionary<string, string>
        {
            ["agency.txt"] = "agency_id,agency_name,agency_url,agency_timezone\nSBB,SBB,https://www.sbb.ch,Europe/Zurich\n",
            ["stops.txt"] = "stop_id,stop_name,stop_lat,stop_lon\nS1,\"Zürich, Bahnhof\",47.378,8.540\nS2,Bern,46.948,7.439\nS3,Winterthur Grüze,47.500,8.700\n",
            ["routes.txt"] = "route_id,route_short_name,route_long_name\nR1,IR 15,Zürich - Bern\nR2,,Night bus\n",
            ["trips.txt"] = "route_id,service_id,trip_id,trip_headsign\nR1,WK,T1,Bern\nR1,WK,T2,Bern\nR2,WK,T3,\"Night, Zürich\"\nR1,SUN,T4,Zürich\n",
            ["stop_times.txt"] = "trip_id,arrival_time,departure_time,stop_id,stop_sequence\nT1,08:00:00,08:00:00,S1,1\nT1,09:00:00,09:00:00,S2,2\nT2,08:30:00,08:30:00,S1,1\nT2,09:30:00,09:30:00,S2,2\nT3,24:10:00,24:10:00,S1,1\nT4,10:00:00,10:00:00,S1,1\n",
            ["calendar.txt"] = "service_id,monday,tuesday,wednesday,thursday,friday,saturday,sunday,start_date,end_date\nWK,1,1,1,1,1,0,0,20260101,20261231\nSUN,0,0,0,0,0,0,1,20260101,20261231\n",
            ["calendar_dates.txt"] = "service_id,date,exception_type\nWK,20261208,2\nSUN,20261209,1\n",
        };
        if (replace is not null)
        {
            foreach ((string name, string content) in replace)
            {
                files[name] = content;
            }
        }

        foreach (string name in omit)
        {
            files.Remove(name);
        }

        string path = Path.Combine(directory, "feed.zip");
        using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            foreach ((string name, string content) in files)
            {
                using Stream stream = zip.CreateEntry(name).Open();
                stream.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return path;
    }

    /// <summary>A moment on the Swiss clock. December is CET, one hour ahead of UTC.</summary>
    private static DateTimeOffset Zurich(int year, int month, int day, int hour, int minute, int second) =>
        new(year, month, day, hour, minute, second, TimeSpan.FromHours(1));

    private static TimetableDatabase Import(string zipPath, string directory)
    {
        string database = Path.Combine(directory, "ch.sqlite");
        GtfsImporter.Import(zipPath, database, DateTimeOffset.UnixEpoch);
        return new TimetableDatabase(database, "ch");
    }

    [TestMethod]
    public void ItReadsTheNextDeparturesOfTheWeekdayService()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        // Monday 7 Dec 2026 at 07:30: the 08:00 and the 08:30 from Zürich, then the 24:10 trip of the same service at 00:10 on Tuesday.
        IReadOnlyList<Departure> departures = timetable.Departures("S1", Zurich(2026, 12, 7, 7, 30, 0), count: 5);

        CollectionAssert.AreEqual(
            new[] { new DateTime(2026, 12, 7, 8, 0, 0), new DateTime(2026, 12, 7, 8, 30, 0), new DateTime(2026, 12, 8, 0, 10, 0) },
            departures.Select(departure => departure.Time).ToArray());
        Assert.AreEqual("IR 15", departures[0].Line);
        Assert.AreEqual("Bern", departures[0].Headsign);
    }

    [TestMethod]
    public void TheBoardIsOnTheAgencysClockWhateverTheMachinesZone()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        // 06:30 UTC is 07:30 in Zürich: the same board as the Zürich-clock query, and the 08:00 trip is at 07:00 UTC.
        IReadOnlyList<Departure> departures = timetable.Departures("S1", new DateTimeOffset(2026, 12, 7, 6, 30, 0, TimeSpan.Zero), count: 5);

        Assert.AreEqual(new DateTime(2026, 12, 7, 8, 0, 0), departures[0].Time, "the board shows the agency's clock");
        Assert.AreEqual(new DateTimeOffset(2026, 12, 7, 7, 0, 0, TimeSpan.Zero), departures[0].Instant, "the wait is counted from the same moment");
    }

    [TestMethod]
    public void ACalendarExceptionRemovesTheServiceOnItsDay()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        // Tuesday 8 Dec 2026 is removed from the weekday calendar: nothing from the weekday service is left.
        IReadOnlyList<Departure> departures = timetable.Departures("S1", Zurich(2026, 12, 8, 7, 0, 0), count: 5);

        Assert.AreEqual(0, departures.Count, "the removed day has no weekday departures");
    }

    [TestMethod]
    public void ACalendarExceptionAddsAServiceOnAnotherDay()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        // Wednesday 9 Dec 2026 has the weekday service and the Sunday service added to it; the weekday 24:10 trip is Thursday 00:10.
        IReadOnlyList<Departure> departures = timetable.Departures("S1", Zurich(2026, 12, 9, 7, 0, 0), count: 5);

        CollectionAssert.AreEqual(
            new[] { new DateTime(2026, 12, 9, 8, 0, 0), new DateTime(2026, 12, 9, 8, 30, 0), new DateTime(2026, 12, 9, 10, 0, 0), new DateTime(2026, 12, 10, 0, 10, 0) },
            departures.Select(departure => departure.Time).ToArray());
    }

    [TestMethod]
    public void ASundayServiceRunsOnlyOnSundays()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        // Sunday 6 Dec 2026 at 09:00: the Sunday trip at 10:00; Monday 7 Dec at the same time: not the Sunday trip.
        Assert.AreEqual(new DateTime(2026, 12, 6, 10, 0, 0), timetable.Departures("S1", Zurich(2026, 12, 6, 9, 0, 0), count: 1)[0].Time);
        Assert.IsFalse(timetable.Departures("S1", Zurich(2026, 12, 7, 9, 0, 0), count: 5).Any(departure => departure.Time.Hour == 10));
    }

    [TestMethod]
    public void ATripPastMidnightIsShownOnTheNextDayAndRunsOnYesterdaysService()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        // The 24:10 trip of Monday's service is at 00:10 on Tuesday. Tuesday's own calendar is removed, so yesterday's service alone shows it.
        IReadOnlyList<Departure> departures = timetable.Departures("S1", Zurich(2026, 12, 8, 0, 5, 0), count: 1);

        Assert.AreEqual(new DateTime(2026, 12, 8, 0, 10, 0), departures[0].Time);
        Assert.AreEqual("Night bus", departures[0].Line, "a route without a short name shows its long name");
        Assert.AreEqual("Night, Zürich", departures[0].Headsign, "a quoted field keeps its comma");
    }

    [TestMethod]
    public void TheDepartureCountIsTheLimitAndTheEarliestComeFirst()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        IReadOnlyList<Departure> departures = timetable.Departures("S1", Zurich(2026, 12, 7, 0, 0, 0), count: 2);

        Assert.AreEqual(2, departures.Count);
        Assert.IsTrue(departures[0].Time <= departures[1].Time);
        Assert.AreEqual(new DateTime(2026, 12, 7, 8, 0, 0), departures[0].Time);
    }

    [TestMethod]
    public void StopsAreFoundByNamePartAndWildcardsAreMatchedLiterally()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);

        Assert.AreEqual("S1", timetable.FindStops("bahn", limit: 10).Single().Id, "case does not matter");
        Assert.AreEqual(0, timetable.FindStops("%", limit: 10).Count, "a percent sign is not a wildcard");
        Assert.AreEqual(0, timetable.FindStops("_", limit: 10).Count, "an underscore is not a wildcard");
    }

    [TestMethod]
    public void AFailedImportLeavesTheLastGoodTimetableInPlace()
    {
        TimetableDatabase timetable = Import(WriteFeed(_directory), _directory);
        string broken = WriteFeed(Path.Combine(_directory, "broken"), omit: "stop_times.txt");

        Assert.ThrowsExactly<InvalidDataException>(() => GtfsImporter.Import(broken, Path.Combine(_directory, "ch.sqlite"), DateTimeOffset.UnixEpoch));

        Assert.AreEqual(3, timetable.Departures("S1", Zurich(2026, 12, 7, 7, 30, 0), count: 5).Count, "the old file still answers");
        Assert.IsFalse(File.Exists(Path.Combine(_directory, "ch.sqlite.partial")));
    }

    [TestMethod]
    public void GtfsTimesMayPassMidnightAndMalformedOnesAreRefused()
    {
        Assert.AreEqual(90_600, GtfsImporter.ParseTime("25:10:00"));
        Assert.AreEqual(29_100, GtfsImporter.ParseTime(" 08:05:00 "));
        Assert.IsNull(GtfsImporter.ParseTime("08:61:00"));
        Assert.IsNull(GtfsImporter.ParseTime("noon"));
    }

    [TestMethod]
    public void QuotedFieldsKeepTheirCommasAndDoubledQuotes()
    {
        string[] fields = GtfsCsv.Split("a,\"b, \"\"c\"\"\",,d");

        CollectionAssert.AreEqual(new[] { "a", "b, \"c\"", "", "d" }, fields);
    }

    [TestMethod]
    public void NearbyStopsAreSortedByDistance()
    {
        string zip = WriteFeed(_directory);
        var downloader = new CopyingDownloader(zip);
        var service = new TravelService(new MemorySettings(), downloader, _directory);
        service.ImportAsync(new TravelFeed("ch", "CH", "Test", zip)).GetAwaiter().GetResult();

        // A point at the Zürich station: its own stop is nearest, Bern is over 100 km away.
        IReadOnlyList<TravelStop> nearest = service.NearbyStopsAsync(47.378, 8.540, count: 3).GetAwaiter().GetResult();

        Assert.AreEqual("S1", nearest[0].Id);
        Assert.IsTrue(nearest[0].DistanceMeters < 1, "the stop is at the point");
        Assert.AreEqual("S2", nearest[^1].Id, "Bern is the farthest of the three");
        Assert.AreEqual("ch", nearest[0].FeedId);
    }

    [TestMethod]
    public void ImportReportsTheReadingUpToTheSizeOfTheTablesAndTheIndexes()
    {
        string zip = WriteFeed(_directory);
        var recorder = new ProgressRecorder();

        GtfsImporter.Import(zip, Path.Combine(_directory, "ch.sqlite"), DateTimeOffset.UnixEpoch, recorder);

        GtfsImportProgress lastRead = recorder.Reports.Last(report => report.Phase == TravelImportPhase.Reading);
        Assert.AreEqual(lastRead.Total, lastRead.Done, "the last report of the reading is the size of the tables");
        Assert.IsTrue(lastRead.Total > 0, "the total is the size of the tables read");
        Assert.IsTrue(recorder.Reports.Any(report => report.Phase == TravelImportPhase.Reading && report.Table == "stops.txt"), "the stops table is reported by name");
        Assert.IsTrue(recorder.Reports.Any(report => report.Phase == TravelImportPhase.Indexing), "the indexes are reported");
        Assert.IsTrue(recorder.Reports.All(report => report.Done <= report.Total || report.Total == 0), "progress never passes its total");
    }

    private sealed class ProgressRecorder : IProgress<GtfsImportProgress>
    {
        public List<GtfsImportProgress> Reports { get; } = [];

        public void Report(GtfsImportProgress value) => Reports.Add(value);
    }

    /// <summary>Copies a local zip instead of downloading it: no test reaches the network.</summary>
    private sealed class CopyingDownloader(string zip) : IGtfsDownloader
    {
        public Task DownloadAsync(string source, string destination, IProgress<GtfsImportProgress>? progress = null, CancellationToken cancellationToken = default)
        {
            File.Copy(zip, destination, overwrite: true);
            return Task.CompletedTask;
        }
    }

    internal sealed class MemorySettings : iTerminal.Application.Services.ISettingsService
    {
        private readonly Dictionary<string, string> _values = [];
        public bool IsDirty => false;
        public string? Get(string key) => _values.GetValueOrDefault(key);
        public bool? GetAsBool(string key, bool? defaultValue = false) => defaultValue;
        public void Set(string key, string value) => _values[key] = value;
        public void Write() { }
    }
}

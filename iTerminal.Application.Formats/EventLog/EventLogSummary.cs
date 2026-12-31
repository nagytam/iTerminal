using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace iTerminal.Application.Formats.EventLog;

/// <summary>
/// The summary the F3 viewer shows for a Windows event log (<c>.evtx</c>): the file's version and chunk count, the
/// identifiers and times of its records, the channels, providers and event IDs they hold, and the first records, one
/// line each. The records are decoded from their binary XML; the event data (the message text and its parameters) is
/// not shown, and nothing is resolved against the machine that wrote the log.
/// </summary>
public static class EventLogSummary
{
    /// <summary>The extensions the viewer summarizes.</summary>
    public static readonly IReadOnlySet<string> Extensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "evtx" };

    private const int FileHeaderSize = 4096;
    private const int ChunkSize = 65536;
    private const int ChunkHeaderSize = 512;
    private const int RecordHeaderSize = 24;
    private const int MaxListed = 50;
    private const int MaxRanked = 10;

    private static readonly byte[] FileSignature = "ElfFile\0"u8.ToArray();
    private static readonly byte[] ChunkSignature = "ElfChnk\0"u8.ToArray();
    private static readonly byte[] RecordSignature = [0x2A, 0x2A, 0x00, 0x00];

    private sealed record Event(
        ulong RecordId, DateTimeOffset? Written, string Channel, string Provider, string EventId, string Level, string Computer);

    /// <summary>
    /// The lines to show. Throws <see cref="FormatException"/> when the bytes are not an event log, so the caller can show
    /// the file as text instead.
    /// </summary>
    public static IReadOnlyList<string> Summarize(byte[] content)
    {
        if (content.Length < FileHeaderSize || !content.AsSpan(0, FileSignature.Length).SequenceEqual(FileSignature))
        {
            throw new FormatException("the file does not start with the event log signature");
        }

        ushort minor = BinaryPrimitives.ReadUInt16LittleEndian(content.AsSpan(36));
        ushort major = BinaryPrimitives.ReadUInt16LittleEndian(content.AsSpan(38));
        ushort declaredChunks = BinaryPrimitives.ReadUInt16LittleEndian(content.AsSpan(42));
        ulong nextRecordId = BinaryPrimitives.ReadUInt64LittleEndian(content.AsSpan(24));

        var events = new List<Event>();
        int chunks = 0;
        int undecodedRecords = 0;
        for (int chunk = 0; chunk < declaredChunks; chunk++)
        {
            int start = FileHeaderSize + chunk * ChunkSize;
            if (start + ChunkSize > content.Length)
            {
                break;
            }

            if (!content.AsSpan(start, ChunkSignature.Length).SequenceEqual(ChunkSignature))
            {
                break;
            }

            chunks++;
            byte[] bytes = content.AsSpan(start, ChunkSize).ToArray();
            var reader = new BinXmlReader(bytes);
            int position = ChunkHeaderSize;
            while (position + RecordHeaderSize <= ChunkSize && bytes.AsSpan(position, 4).SequenceEqual(RecordSignature))
            {
                uint size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(position + 4));
                if (size < RecordHeaderSize + 4 || position + size > ChunkSize)
                {
                    break;
                }

                ulong recordId = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(position + 8));
                long written = BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(position + 16));
                events.Add(Decode(reader, bytes, position, (int)size, recordId, written, ref undecodedRecords));
                position += (int)size;
            }
        }

        return Lines(major, minor, chunks, events, nextRecordId, undecodedRecords);
    }

    private static Event Decode(BinXmlReader reader, byte[] chunk, int position, int size, ulong recordId, long written, ref int undecoded)
    {
        // A damaged record can hold a time past the year 9999, which DateTime refuses.
        DateTimeOffset? time = written > 0 && written <= DateTime.MaxValue.ToFileTimeUtc()
            ? new DateTimeOffset(DateTime.FromFileTimeUtc(written), TimeSpan.Zero)
            : null;
        XmlElement? root;
        try
        {
            root = reader.ReadRecord(position + RecordHeaderSize, position + size - 4);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            undecoded++;
            return new Event(recordId, time, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        XmlElement? system = root?.Child("System");
        if (system is null)
        {
            undecoded++;
            return new Event(recordId, time, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        DateTimeOffset? systemTime = time;
        string? timeText = system.Child("TimeCreated")?.Attribute("SystemTime");
        if (timeText is not null && DateTimeOffset.TryParse(timeText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
        {
            systemTime = parsed;
        }

        return new Event(
            recordId,
            systemTime,
            system.Child("Channel")?.Text() ?? string.Empty,
            system.Child("Provider")?.Attribute("Name") ?? string.Empty,
            system.Child("EventID")?.Text() ?? string.Empty,
            system.Child("Level")?.Text() ?? string.Empty,
            system.Child("Computer")?.Text() ?? string.Empty);
    }

    private static IReadOnlyList<string> Lines(ushort major, ushort minor, int chunks, List<Event> events, ulong nextRecordId, int undecoded)
    {
        var lines = new List<string>
        {
            $"Format: Windows event log (EVTX) {major.ToString(CultureInfo.InvariantCulture)}.{minor.ToString(CultureInfo.InvariantCulture)}",
            "Chunks: " + chunks,
            "Records: " + events.Count + (undecoded > 0 ? $" ({undecoded} could not be decoded)" : string.Empty),
        };

        if (events.Count == 0)
        {
            return lines;
        }

        ulong firstId = events.Min(entry => entry.RecordId);
        ulong lastId = events.Max(entry => entry.RecordId);
        lines.Add($"Record identifiers: {firstId} to {lastId} (next {nextRecordId})");

        var times = events.Where(entry => entry.Written is not null).Select(entry => entry.Written!.Value).ToList();
        if (times.Count > 0)
        {
            lines.Add("First written: " + Utc(times.Min()));
            lines.Add("Last written: " + Utc(times.Max()));
        }

        AddRanking(lines, "Channels", events.Select(entry => entry.Channel));
        AddRanking(lines, "Providers", events.Select(entry => entry.Provider));
        AddRanking(lines, "Event IDs", events.Select(entry => entry.EventId));
        AddRanking(lines, "Levels", events.Select(entry => LevelName(entry.Level)));

        lines.Add(string.Empty);
        lines.Add("Records (oldest first):");
        var ordered = events.OrderBy(entry => entry.RecordId).ToList();
        foreach (Event entry in ordered.Take(MaxListed))
        {
            string when = entry.Written is null ? "(no time)" : Utc(entry.Written.Value);
            string level = LevelName(entry.Level);
            string provider = entry.Provider.Length == 0 ? "(not decoded)" : entry.Provider;
            lines.Add($"{entry.RecordId,8}  {when}  {level,-11} {entry.Channel,-12} {entry.EventId,6}  {provider}");
        }

        if (ordered.Count > MaxListed)
        {
            lines.Add($"  ... and {ordered.Count - MaxListed} more records");
        }

        return lines;
    }

    private static void AddRanking(List<string> lines, string label, IEnumerable<string> values)
    {
        var ranked = values
            .Where(value => value.Length > 0)
            .GroupBy(value => value, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Take(MaxRanked)
            .Select(group => $"{group.Key} ({group.Count()})");
        string text = string.Join(", ", ranked);
        if (text.Length > 0)
        {
            lines.Add($"{label}: {text}");
        }
    }

    private static string LevelName(string level) => level switch
    {
        "1" => "Critical",
        "2" => "Error",
        "3" => "Warning",
        "4" => "Information",
        "5" => "Verbose",
        "0" or "" => "Information",
        _ => level,
    };

    private static string Utc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
}

using System.Globalization;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Watch;
using iTerminal.Domain.Model.Watch;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A zone of the list: its name, the zone, and the time and offset there when the list was read.</summary>
public sealed record ZoneRow(string Name, TimeZoneInfo Zone, bool IsOwn, string Text)
{
    public override string ToString() => Text;

    /// <summary>The same zone, whatever the time read: the list keeps its cursor on it as the times tick.</summary>
    public bool Equals(ZoneRow? other) => other is not null && other.Name == Name && other.IsOwn == IsOwn;

    public override int GetHashCode() => HashCode.Combine(Name, IsOwn);
}

/// <summary>
/// The world clock: the computer's own zone first, then the zones added (kept in the settings by the application's <see cref="WatchStore"/>),
/// each with its time and offset. The zone under the cursor is shown large, in digits or on an analog face (V switches); the entry box adds
/// a zone by its system id (<c>Europe/Budapest</c>), and Del removes one after a y. The computer's own zone always stays.
/// </summary>
public sealed class WorldClockModel(WatchStore store, IDateTimeProviderService clock) : ObservableModel
{
    private const int NameWidth = 28;
    private IReadOnlyList<ZoneRow> _rows = [];
    private ZoneRow? _current;
    private string _entry = string.Empty;
    private string _message = string.Empty;
    private string? _asked;
    private bool _analog;

    /// <summary>The width the face is centred in; set by the dialog.</summary>
    public int Width { get; set; } = 60;

    /// <summary>The rows the analog dial is drawn in: what the dialog has for it, at most 13.</summary>
    public int DialRows { get; set; } = 9;

    public IReadOnlyList<ZoneRow> Zones
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public ZoneRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnFaceChanged();
            }
        }
    }

    /// <summary>The name of the zone shown large.</summary>
    public string ZoneName => _current?.Name ?? WatchTimeZones.LocalLabel;

    /// <summary>The date there, in the language chosen, and the offset.</summary>
    public string DateLine
    {
        get
        {
            var zone = _current?.Zone ?? TimeZoneInfo.Local;
            var culture = UiText.Current?.Culture ?? CultureInfo.CurrentCulture;
            return $"{WatchTimeZones.ConvertFromUtc(clock.UtcNow, zone).ToString("D", culture)}  ·  {WatchTimeZones.OffsetLabel(clock.UtcNow, zone)}";
        }
    }

    /// <summary>The time there, in large digits or on an analog face, centred.</summary>
    public string Face
    {
        get
        {
            var time = WatchTimeZones.ConvertFromUtc(clock.UtcNow, _current?.Zone ?? TimeZoneInfo.Local);
            IReadOnlyList<string> lines;
            int faceWidth;
            if (_analog)
            {
                faceWidth = Math.Min(30, Width);
                lines = AnalogClock.Render(faceWidth, Math.Clamp(DialRows, 3, 13), time.TimeOfDay, showSeconds: true);
            }
            else
            {
                var text = WatchTimeZones.FormatTime(time);
                faceWidth = Digits.Measure(text, DigitsStyle.Large);
                lines = Digits.Render(text, DigitsStyle.Large);
            }
            var offset = new string(' ', Math.Max(0, (Width - faceWidth) / 2));
            return string.Join('\n', lines.Select(line => offset + line));
        }
    }

    public bool IsAnalog => _analog;

    public bool IsDigital => !_analog;

    /// <summary>The zone typed: a system id, such as Europe/Budapest.</summary>
    public string Entry
    {
        get => _entry;
        set
        {
            if (Set(ref _entry, value ?? string.Empty))
            {
                Message = string.Empty;
            }
        }
    }

    /// <summary>Why the entry was refused, or the question before a removal.</summary>
    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public bool IsAsking => _asked is not null;

    public static string Footer => "Enter add zone  Tab list  V analog/digital  Del remove  Esc close";

    /// <summary>V: the face between digits and an analog dial.</summary>
    public void ToggleFace()
    {
        _analog = !_analog;
        OnPropertyChanged(nameof(IsAnalog));
        OnPropertyChanged(nameof(IsDigital));
        OnFaceChanged();
    }

    /// <summary>Adds the zone typed; false, with the reason in <see cref="Message"/>, when it is not a zone or already listed.</summary>
    public bool Add()
    {
        var text = _entry.Trim();
        if (text.Length == 0)
        {
            Message = "Type a time zone id, e.g. Europe/Budapest";
            return false;
        }
        if (!WatchTimeZones.TryFind(text, out var zone))
        {
            Message = $"\"{text}\" is not a time zone, e.g. Europe/Budapest";
            return false;
        }
        if (!store.AddWorldClock(zone.Id))
        {
            Message = "That zone is already listed";
            return false;
        }
        Entry = string.Empty;
        Refresh();
        Current = _rows.FirstOrDefault(row => !row.IsOwn && row.Name == zone.Id) ?? _current;
        return true;
    }

    /// <summary>Del: asks about the zone under the cursor; the computer's own zone is never removed.</summary>
    public void AskRemove()
    {
        if (_current is { IsOwn: false } row)
        {
            _asked = row.Name;
            Message = $"Remove \"{row.Name}\"? y removes it, any other key keeps it.";
        }
    }

    public void Answer(bool remove)
    {
        if (remove && _asked is { } id)
        {
            store.RemoveWorldClock(store.WorldClocks.FirstOrDefault(stored => stored == id || (WatchTimeZones.TryFind(stored, out var zone) && zone.Id == id)) ?? id);
        }
        _asked = null;
        Message = string.Empty;
        Refresh();
    }

    /// <summary>Reads the zones and their times again, on every idle pass, keeping the cursor on the same zone.</summary>
    public void Refresh()
    {
        var utcNow = clock.UtcNow;
        List<ZoneRow> rows = [Row(WatchTimeZones.LocalLabel, TimeZoneInfo.Local, isOwn: true, utcNow)];
        foreach (var id in store.WorldClocks)
        {
            rows.Add(WatchTimeZones.TryFind(id, out var zone) ? Row(zone.Id, zone, false, utcNow) : Row(id, TimeZoneInfo.Utc, false, utcNow));
        }
        if (!rows.Select(row => row.Text).SequenceEqual(_rows.Select(row => row.Text)))
        {
            var name = _current?.Name;
            Zones = rows;
            _current = rows.FirstOrDefault(row => row.Name == name) ?? rows[0];
            OnPropertyChanged(nameof(Current));
        }
        OnFaceChanged();
    }

    private static ZoneRow Row(string name, TimeZoneInfo zone, bool isOwn, DateTime utcNow) => new(name, zone, isOwn,
        $"{(name.Length > NameWidth ? name[..NameWidth] : name),-NameWidth} {WatchTimeZones.FormatTime(WatchTimeZones.ConvertFromUtc(utcNow, zone))}  {WatchTimeZones.OffsetLabel(utcNow, zone)}");

    private void OnFaceChanged()
    {
        OnPropertyChanged(nameof(ZoneName));
        OnPropertyChanged(nameof(DateLine));
        OnPropertyChanged(nameof(Face));
    }
}

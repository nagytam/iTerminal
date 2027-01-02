using System.Globalization;
using iConsole.Localization;
using iTerminal.Application.Services.Labels;
using iTerminal.Application.Services.Origin;
using iTerminal.Application.Services.Properties;
using iTerminal.Application.Services.Security;
using iTerminal.Security;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One line of the facts block; an error or warning is drawn in the error colour.</summary>
public readonly record struct PropertyLine(string Text, bool IsError = false);

/// <summary>
/// What the disk records about one file or folder, and the part of it a user can change: the attributes on Windows, the permission
/// bits elsewhere, and the dates. A folder is added up, and the download mark read and removed, on background tasks.
/// </summary>
public sealed class PropertiesModel : ObservableModel
{
    private static readonly string[] CaptionNames = ["Name", "Location", "Type", "Points to", "Size", "Contains", "Created", "Modified", "Accessed", "Permissions", "Colour", "Tags"];
    private static readonly string[] DateFormats = ["yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm"];

    private readonly IFilePropertiesService _service;
    private readonly IFileOriginService? _origins;
    private readonly IFileLabelService? _labels;
    private readonly CancellationTokenSource _cancellation = new();
    private volatile FolderMeasure? _measure;
    private volatile bool _measured;
    private volatile FileOrigin? _origin;
    private volatile string? _removeError;
    private volatile bool _changed;
    private string _mode = string.Empty;
    private string _created = string.Empty;
    private string _modified = string.Empty;
    private string _accessed = string.Empty;
    private string _error = string.Empty;
    private bool _readOnly;
    private bool _hidden;
    private bool _system;
    private bool _archive;

    public PropertiesModel(string path, IFilePropertiesService service, IFileOriginService? origins = null, IFileLabelService? labels = null)
    {
        Path = path;
        _service = service;
        _origins = origins;
        _labels = labels;
        try
        {
            // One stat: quick enough for the key handler, and the dialog opens already filled in.
            Properties = service.Read(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _error = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message);
            return;
        }
        var attributes = Properties.Attributes;
        _readOnly = (attributes & FileAttributes.ReadOnly) != 0;
        _hidden = (attributes & FileAttributes.Hidden) != 0;
        _system = (attributes & FileAttributes.System) != 0;
        _archive = (attributes & FileAttributes.Archive) != 0;
        _mode = Properties.UnixMode is { } mode ? FilePropertiesService.ToOctal(mode) : string.Empty;
        _created = Date(Properties.Created);
        _modified = Date(Properties.Modified);
        _accessed = Date(Properties.Accessed);
        Start(Properties);
    }

    public string Path { get; }

    /// <summary>What was read when the dialog opened; null when the entry could not be read.</summary>
    public FileProperties? Properties { get; }

    public string Title => Properties is { } properties
        ? string.Format(UiText.Get("Dialog.PropertiesOf", "Properties of {0}"), properties.Name)
        : UiText.Get("Menu.Properties", "Properties");

    public bool ReadOnly { get => _readOnly; set => Set(ref _readOnly, value); }
    public bool Hidden { get => _hidden; set => Set(ref _hidden, value); }
    public bool System { get => _system; set => Set(ref _system, value); }
    public bool Archive { get => _archive; set => Set(ref _archive, value); }

    public string ReadOnlyLabel => UiText.Get("Field.ReadOnly", "Read-only");
    public string HiddenLabel => UiText.Get("Field.Hidden", "Hidden");
    public string SystemLabel => UiText.Get("Field.System", "System");
    public string ArchiveLabel => UiText.Get("Field.Archive", "Archive");
    public string ModeLabel => UiText.Get("Field.ModeOctal", "Mode (octal)");

    // The date boxes are labelled to the same width, so their fields start in one column.
    private static int DateLabelWidth => new[] { UiText.Get("Field.Created", "Created"), UiText.Get("Field.Modified", "Modified"), UiText.Get("Field.Accessed", "Accessed") }.Max(label => label.Length);

    public string CreatedLabel => UiText.Get("Field.Created", "Created").PadLeft(DateLabelWidth);
    public string ModifiedLabel => UiText.Get("Field.Modified", "Modified").PadLeft(DateLabelWidth);
    public string AccessedLabel => UiText.Get("Field.Accessed", "Accessed").PadLeft(DateLabelWidth);

    public string ApplyText => UiText.Get("Common.Apply", "Apply");

    public string Mode { get => _mode; set => Edit(ref _mode, value); }
    public string Created { get => _created; set => Edit(ref _created, value); }
    public string Modified { get => _modified; set => Edit(ref _modified, value); }
    public string Accessed { get => _accessed; set => Edit(ref _accessed, value); }

    public string Error { get => _error; private set => Set(ref _error, value); }

    /// <summary>True between asking to remove the download mark and the answer.</summary>
    public bool IsAsking { get; private set; }

    /// <summary>The read of the mark, or its removal; nothing waits on it, it exists so a test can.</summary>
    public Task OriginTask { get; private set; } = Task.CompletedTask;

    /// <summary>True when a background task has changed what <see cref="Lines"/> says since the last call.</summary>
    public bool TakeChange()
    {
        var changed = _changed;
        _changed = false;
        return changed;
    }

    public void AskRemoveMark()
    {
        if (_origin is null || !CanHaveOrigin)
        {
            return;
        }
        _removeError = null;
        IsAsking = true;
        _changed = true;
    }

    /// <summary>The answer to the question: yes removes the mark on a task and reads it again.</summary>
    public void Answer(bool yes)
    {
        IsAsking = false;
        _changed = true;
        if (!yes || Properties is not { } properties || _origins is not { } origins)
        {
            return;
        }
        var token = _cancellation.Token;
        OriginTask = Task.Run(async () =>
        {
            try
            {
                var removed = await origins.RemoveAsync(properties.Path, token);
                _origin = await origins.ReadAsync(properties.Path, token);
                _removeError = removed ? null : UiText.Get("Msg.RemoveMarkFailed", "Error: the mark could not be removed.");
            }
            catch (OperationCanceledException)
            {
                // The dialog was closed.
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _removeError = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message);
            }
            _changed = true;
        }, CancellationToken.None);
    }

    /// <summary>Stops the folder walk and the reads: nobody is left to see them.</summary>
    public void Stop()
    {
        IsAsking = false;
        _cancellation.Cancel();
    }

    /// <summary>
    /// Writes the attributes, the mode and the dates that differ from what was read. False, with <see cref="Error"/> saying why, when
    /// a date or the mode is not one or the disk refuses. Nothing is written when a date does not parse.
    /// </summary>
    public bool Apply()
    {
        if (Properties is not { } properties)
        {
            return true;
        }
        if (!TryChanged(_created, properties.Created, out var created)
            || !TryChanged(_modified, properties.Modified, out var modified)
            || !TryChanged(_accessed, properties.Accessed, out var accessed))
        {
            Error = UiText.Get("Msg.ErrorDate", "Error: a date is yyyy-MM-dd HH:mm:ss, such as 2024-05-01 10:20:30.");
            return false;
        }
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var wanted = (_readOnly ? FileAttributes.ReadOnly : 0) | (_hidden ? FileAttributes.Hidden : 0)
                    | (_system ? FileAttributes.System : 0) | (_archive ? FileAttributes.Archive : 0);
                if (wanted != (properties.Attributes & FilePropertiesService.ChangeableAttributes))
                {
                    _service.Apply(properties.Path, wanted, unixMode: null);
                }
            }
            else
            {
                if (FilePropertiesService.ParseOctal(_mode) is not { } mode)
                {
                    Error = UiText.Get("Msg.ErrorMode", "Error: the mode is three or four octal digits, such as 644 or 755.");
                    return false;
                }
                if (mode != properties.UnixMode)
                {
                    _service.Apply(properties.Path, attributes: null, mode);
                }
            }
            if (created is not null || modified is not null || accessed is not null)
            {
                _service.SetTimes(properties.Path, created, modified, accessed);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Error = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message);
            return false;
        }
        return true;
    }

    /// <summary>The facts, a caption and a value a line, cut to <paramref name="width"/>.</summary>
    public IReadOnlyList<PropertyLine> Lines(int width)
    {
        if (Properties is not { } properties)
        {
            return [];
        }
        var valueWidth = Math.Max(10, width - CaptionWidth);
        string Cut(string? text) => (text ?? string.Empty).Length <= valueWidth ? text ?? string.Empty : text![..(valueWidth - 1)] + "…";
        var isLink = properties.LinkTarget is not null;
        var kind = isLink
            ? properties.IsFolder ? UiText.Get("Properties.Kind.LinkFolder", "Link to a folder") : UiText.Get("Properties.Kind.LinkFile", "Link to a file")
            : properties.IsFolder ? UiText.Get("Properties.Kind.Folder", "Folder") : UiText.Get("Properties.Kind.File", "File");
        var lines = new List<PropertyLine>
        {
            new(Row("Name", Cut(FileDisguise.Mask(properties.Name)))),
            new(Row("Location", Cut(global::System.IO.Path.GetDirectoryName(properties.Path)))),
            new(Row("Type", kind)),
        };
        if (!properties.IsFolder && !isLink)
        {
            // Name checks, plus the first bytes when they have been read already (the cache; no I/O here).
            var findings = FileDisguiseCache.Findings(properties.Path, properties.Name);
            FileDisguiseCache.TryGet(properties.Path, out var detected);
            foreach (var sentence in FileDisguiseMessage.Describe(properties.Name, findings, detected))
            {
                lines.Add(new(Row(UiText.Get("Disguise.Caption", "Warning"), Cut(sentence)), true));
            }
            if (findings.HasFlag(DisguiseFindings.HiddenCharacters))
            {
                lines.Add(new(Row(string.Empty, Cut(FileDisguise.Reveal(properties.Name))), true));
            }
        }
        if (isLink)
        {
            lines.Add(new(Row("Points to", Cut(properties.LinkTarget))));
        }
        // A file with another name on its volume is a hard link too: every name leads to the same data, and removing one leaves the rest.
        if (!properties.IsFolder && !isLink && properties.NameCount > 1)
        {
            lines.Add(new(Row("Hard links", properties.NameCount.ToString())));
        }
        if (properties.Size is { } size)
        {
            lines.Add(new(Row("Size", FilePropertiesService.FormatSize(size))));
        }
        else if (!isLink)
        {
            var measure = _measure ?? FolderMeasure.Empty;
            var contains = $"{Counted(measure.Files, "Files")}, {Counted(measure.Folders, "Folders")}";
            lines.Add(new(Row("Size", FilePropertiesService.FormatSize(measure.Bytes) + (_measured ? string.Empty : " …"))));
            lines.Add(new(Row("Contains", _measured ? contains : string.Format(UiText.Get("Properties.SoFar", "{0} so far"), contains))));
            if (measure.Unreadable > 0)
            {
                lines.Add(new(Row(string.Empty, string.Format(UiText.Get("Properties.Unreadable", "at least — {0} could not be read"), Counted(measure.Unreadable, "Folders"))), true));
            }
        }
        lines.Add(new(Row("Created", Date(properties.Created))));
        lines.Add(new(Row("Modified", Date(properties.Modified))));
        lines.Add(new(Row("Accessed", Date(properties.Accessed))));
        if (properties.UnixMode is { } unix)
        {
            lines.Add(new(Row("Permissions", FilePropertiesService.ToSymbolic(unix))));
        }
        if (_labels is not null)
        {
            var label = _labels.Get(properties.Path);
            lines.Add(new(Row("Colour", label.Colour == LabelColour.None ? UiText.Get("Properties.NoColour", "none") : LabelColours.Name(label.Colour))));
            lines.Add(new(Row("Tags", label.Tags.Count == 0 ? UiText.Get("Properties.NoTags", "none") : Cut(FileLabelTags.Format(label.Tags)))));
        }
        if (CanHaveOrigin)
        {
            AddOrigin(lines, Cut);
        }
        return lines;
    }

    private bool CanHaveOrigin => _origins is not null && Properties is { IsFolder: false, LinkTarget: null };

    private void AddOrigin(List<PropertyLine> lines, Func<string?, string> cut)
    {
        if (_origin is { } origin)
        {
            var marked = origin.ZoneId is { } zone ? $"{origin.ZoneName} (zone {zone})"
                : origin.Quarantine is not null ? UiText.Get("Field.OriginQuarantined", "Quarantined") : UiText.Get("Field.OriginDownloaded", "Downloaded");
            lines.Add(new(Row(UiText.Get("Field.OriginMarked", "Marked"), cut(marked)), origin.ZoneId is not < 3));
            if (origin.Source is { } source)
            {
                lines.Add(new(Row(UiText.Get("Field.OriginFrom", "From"), cut(source))));
            }
            if (origin.ReferrerUrl is { } referrer)
            {
                lines.Add(new(Row(UiText.Get("Field.OriginReferrer", "Referrer"), cut(referrer))));
            }
        }
        if (IsAsking)
        {
            lines.Add(new(UiText.Get("Msg.RemoveMarkAsk", "Remove the mark so the file is no longer flagged as downloaded? y/n"), true));
        }
        else if (_removeError is { } error)
        {
            lines.Add(new(error, true));
        }
    }

    private void Start(FileProperties properties)
    {
        var token = _cancellation.Token;
        // A linked folder is not measured: what is behind it is another folder's.
        if (properties is { IsFolder: true, LinkTarget: null })
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    var progress = new InlineProgress(measure => { _measure = measure; _changed = true; });
                    _measure = await _service.MeasureAsync(properties.Path, progress, token);
                    _measured = true;
                }
                catch (OperationCanceledException)
                {
                    // The dialog was closed.
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    _measured = true;
                }
                _changed = true;
            }, CancellationToken.None);
        }
        if (CanHaveOrigin)
        {
            OriginTask = Task.Run(async () =>
            {
                try
                {
                    _origin = await _origins!.ReadAsync(properties.Path, token);
                }
                catch (OperationCanceledException)
                {
                    // The dialog was closed.
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // A file whose mark cannot be read shows none.
                }
                _changed = true;
            }, CancellationToken.None);
        }
    }

    private void Edit(ref string field, string? value, [global::System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (Set(ref field, value ?? string.Empty, name))
        {
            Error = string.Empty;
        }
    }

    private static bool TryChanged(string text, DateTime current, out DateTime? changed)
    {
        changed = null;
        if (!DateTime.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return false;
        }
        // The disk keeps finer than the text shows, so the comparison is to the second.
        if (Date(time) != Date(current))
        {
            changed = time;
        }
        return true;
    }

    private static string Caption(string english) =>
        english.Length > 0 && Array.IndexOf(CaptionNames, english) >= 0 ? UiText.Get("Properties.Cap." + english.Replace(" ", string.Empty), english) : english;

    private static int CaptionWidth => Math.Max(CaptionNames.Max(name => Caption(name).Length), UiText.Get("Disguise.Caption", "Warning").Length) + 1;

    private static string Row(string caption, string value) => Caption(caption).PadRight(CaptionWidth) + value;

    private static string Counted(long count, string noun)
    {
        var key = $"Properties.{noun}.{(count == 1 ? "One" : "Many")}";
        var singular = noun == "Files" ? "{0} file" : "{0} folder";
        var plural = noun == "Files" ? "{0} files" : "{0} folders";
        return string.Format(UiText.Get(key, count == 1 ? singular : plural), count.ToString("N0", CultureInfo.InvariantCulture));
    }

    private static string Date(DateTime time) => time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary><see cref="Progress{T}"/> posts to a synchronization context; this reports where it is called.</summary>
    private sealed class InlineProgress(Action<FolderMeasure> report) : IProgress<FolderMeasure>
    {
        public void Report(FolderMeasure value) => report(value);
    }
}

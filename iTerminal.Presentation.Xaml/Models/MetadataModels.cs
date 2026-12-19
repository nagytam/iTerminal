using iTerminal.Application.Services.Images;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data.Music;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A form that writes a file's metadata in the background: its Enter checks, then saves; <see cref="Tick"/> takes the outcome.</summary>
public abstract class MetadataModel : ObservableModel
{
    private string _message = string.Empty;
    private Task? _saving;

    public string Message
    {
        get => _message;
        protected set => Set(ref _message, value);
    }

    /// <summary>What is wrong with the fields, or null when they can be saved.</summary>
    protected virtual string? Validate() => null;

    /// <summary>The write itself, run off the key handler.</summary>
    protected abstract Action Writer();

    public void Save()
    {
        if (_saving is { IsCompleted: false })
        {
            return;
        }
        if (Validate() is { } problem)
        {
            Message = problem;
            return;
        }
        var write = Writer();
        Message = "Saving…";
        _saving = Task.Run(write);
    }

    /// <summary>True once, when the save went through; a failure is put in <see cref="Message"/>.</summary>
    public bool Tick()
    {
        if (_saving is not { IsCompleted: true } done)
        {
            return false;
        }
        _saving = null;
        if (done.IsFaulted)
        {
            Message = $"Could not save: {done.Exception?.GetBaseException().Message}";
            return false;
        }
        return true;
    }
}

/// <summary>The tags of an MP3 or a FLAC, prefilled with what the file has. The year is blank or four digits, the track a number or n/total.</summary>
public sealed class TagsModel : MetadataModel
{
    public const string Footer = "Tab next field  Enter save  Esc close without saving";

    private readonly string _path;
    private string _title;
    private string _artist;
    private string _album;
    private string _year;
    private string _track;
    private string _genre;
    private string _comment;

    public TagsModel(string path, MusicTagSet current)
    {
        _path = path;
        _title = current.Title;
        _artist = current.Artist;
        _album = current.Album;
        _year = Value(current, "Year", "Recorded");
        _track = Value(current, "Track");
        _genre = Value(current, "Genre");
        _comment = Value(current, "Comment");
    }

    public string TrackTitle { get => _title; set => Set(ref _title, value); }

    public string Artist { get => _artist; set => Set(ref _artist, value); }

    public string Album { get => _album; set => Set(ref _album, value); }

    public string Year { get => _year; set => Set(ref _year, value); }

    public string Track { get => _track; set => Set(ref _track, value); }

    public string Genre { get => _genre; set => Set(ref _genre, value); }

    public string Comment { get => _comment; set => Set(ref _comment, value); }

    protected override string? Validate()
    {
        var year = _year.Trim();
        if (year.Length > 0 && !(year.Length == 4 && year.All(char.IsAsciiDigit)))
        {
            return "The year is four digits, or blank.";
        }
        var parts = _track.Trim().Split('/');
        return _track.Trim().Length > 0 && (parts.Length > 2 || parts.Any(part => part.Length == 0 || !part.All(char.IsAsciiDigit)))
            ? "The track is a number, or number/total, or blank."
            : null;
    }

    protected override Action Writer()
    {
        var edit = new AudioTagEdit(_title.Trim(), _artist.Trim(), _album.Trim(), _year.Trim(), _track.Trim(), _genre.Trim(), _comment.Trim());
        var path = _path;
        return () => AudioTagWriter.Write(path, edit);
    }

    private static string Value(MusicTagSet tags, params string[] names) =>
        names.Select(name => tags.Tags.FirstOrDefault(tag => tag.Name == name).Value).FirstOrDefault(value => !string.IsNullOrEmpty(value)) ?? string.Empty;
}

/// <summary>The description, artist, copyright and comment of a JPEG or a PNG; the other metadata of the picture is kept.</summary>
public sealed class ImageTextModel : MetadataModel
{
    public const string Footer = "Tab next field  Enter save  Esc close without saving";

    private readonly string _path;
    private string _description;
    private string _artist;
    private string _copyright;
    private string _comment;

    public ImageTextModel(string path, ImageMetadataEdit current)
    {
        _path = path;
        _description = current.Description;
        _artist = current.Artist;
        _copyright = current.Copyright;
        _comment = current.Comment;
    }

    public string Description { get => _description; set => Set(ref _description, value); }

    public string Artist { get => _artist; set => Set(ref _artist, value); }

    public string Copyright { get => _copyright; set => Set(ref _copyright, value); }

    public string Comment { get => _comment; set => Set(ref _comment, value); }

    protected override Action Writer()
    {
        var edit = new ImageMetadataEdit(_description.Trim(), _artist.Trim(), _copyright.Trim(), _comment.Trim());
        var path = _path;
        return () => ImageMetadataWriter.Write(path, edit);
    }
}

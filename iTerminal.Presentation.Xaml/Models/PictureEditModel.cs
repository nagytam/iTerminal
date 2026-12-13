using iTerminal.Application.Services.Images;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>E on a picture: the four texts a JPEG or PNG file keeps about itself, written back into it on Enter.</summary>
public sealed class PictureEditModel(string path, ImageMetadataEdit current) : ObservableModel
{
    public const string Footer = "Enter save into the file  Tab next  Esc cancel";

    private string _description = current.Description;
    private string _artist = current.Artist;
    private string _copyright = current.Copyright;
    private string _comment = current.Comment;
    private string _status = string.Empty;
    private Task? _write;

    public string Description { get => _description; set => Set(ref _description, value); }

    public string Artist { get => _artist; set => Set(ref _artist, value); }

    public string Copyright { get => _copyright; set => Set(ref _copyright, value); }

    public string Comment { get => _comment; set => Set(ref _comment, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public void Save()
    {
        if (_write is null)
        {
            var edit = new ImageMetadataEdit(Description, Artist, Copyright, Comment);
            Status = "Writing…";
            _write = Task.Run(() => ImageMetadataWriter.Write(path, edit));
        }
    }

    /// <summary>True once the file has been written.</summary>
    public bool Tick()
    {
        if (_write is not { IsCompleted: true } written)
        {
            return false;
        }
        _write = null;
        if (written.IsCompletedSuccessfully)
        {
            return true;
        }
        Status = written.Exception?.GetBaseException().Message ?? "Cancelled.";
        return false;
    }
}

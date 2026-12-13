using System.Globalization;
using iTerminal.Application.Services.Origin;
using iTerminal.Application.Services.Properties;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The properties of one file or folder: what the disk records about it, how much is in a folder, and where a downloaded file came
/// from. The folder is measured and the origin read on background tasks.
/// </summary>
public sealed class PropertiesModel : ObservableModel
{
    private readonly FileSystemInfo _info;
    private readonly IFileOriginService? _origins;
    private Task<FolderMeasure>? _measure;
    private Task<FileOrigin?>? _reading;
    private Task<bool>? _removing;
    private string _size;
    private string _origin = string.Empty;
    private string _status = string.Empty;

    public PropertiesModel(string path, IFilePropertiesService? properties = null, IFileOriginService? origins = null)
    {
        Path = path;
        _origins = origins;
        _info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
        _size = _info is FileInfo file ? file.Length.ToString("N0", CultureInfo.InvariantCulture) + " bytes" : "-";
        if (_info is DirectoryInfo && properties is not null)
        {
            _size = "measuring…";
            _measure = Task.Run(() => properties.MeasureAsync(path));
        }
        if (_info is FileInfo && origins is not null)
        {
            _reading = Task.Run(() => origins.ReadAsync(path));
        }
    }

    public string Path { get; }

    public string Name => _info.Name;

    public string Kind => (_info is DirectoryInfo ? "Folder" : "File") + (_info.LinkTarget is { } target ? $", a link to {target}" : string.Empty);

    public string Size { get => _size; private set => Set(ref _size, value); }

    public string Modified => Time(_info.LastWriteTime);

    public string Times => $"Created {Time(_info.CreationTime)}  Accessed {Time(_info.LastAccessTime)}";

    public string Attributes => OperatingSystem.IsWindows() ? _info.Attributes.ToString() : $"{_info.Attributes}  {_info.UnixFileMode}";

    public string Location => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;

    /// <summary>Where the file was downloaded from, when the system marked it.</summary>
    public string Origin { get => _origin; private set => Set(ref _origin, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool HasOrigin => Origin.Length > 0;

    /// <summary>Whether the y/n question about removing the mark is waiting.</summary>
    public bool IsAsking { get; private set; }

    public string Footer => "Ctrl+P permissions  Ctrl+F remove download mark  Esc to close";

    public void AskRemoveOrigin()
    {
        if (!HasOrigin)
        {
            Status = "This file carries no download mark.";
            return;
        }
        IsAsking = true;
        Status = "Remove the download mark from this file? (y/n)";
    }

    public void Answer(bool yes)
    {
        IsAsking = false;
        Status = string.Empty;
        if (yes && _origins is { } origins)
        {
            _removing = Task.Run(() => origins.RemoveAsync(Path));
        }
    }

    public void Tick()
    {
        if (_measure is { IsCompleted: true } measured)
        {
            _measure = null;
            Size = measured.IsFaulted ? "could not be measured"
                : $"{measured.Result.Bytes.ToString("N0", CultureInfo.InvariantCulture)} bytes in {measured.Result.Files} files, {measured.Result.Folders} folders"
                    + (measured.Result.Unreadable > 0 ? " and more that could not be read" : string.Empty);
        }
        if (_reading is { IsCompleted: true } read)
        {
            _reading = null;
            if (read.IsCompletedSuccessfully && read.Result is { } origin)
            {
                Origin = $"Downloaded from {origin.Source ?? origin.ZoneName ?? "another computer"}";
            }
        }
        if (_removing is { IsCompleted: true } removed)
        {
            _removing = null;
            var gone = removed.IsCompletedSuccessfully && removed.Result;
            Status = gone ? "The download mark was removed." : "The download mark could not be removed.";
            if (gone)
            {
                Origin = string.Empty;
            }
        }
    }

    private static string Time(DateTime time) => time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}

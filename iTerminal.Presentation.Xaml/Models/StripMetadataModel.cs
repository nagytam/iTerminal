using iConsole.Data;
using iTerminal.Application.Services.Images;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Strips the metadata from the marked JPEG and PNG files, or the one under the cursor (<see cref="ImageMetadataWriter.Strip"/>): the
/// camera, the GPS position, the author and the comments go, the picture stays. The files are overwritten, so Enter asks twice; any other
/// key withdraws. Other files in the selection are counted and skipped. The run is on a background task.
/// </summary>
public sealed class StripMetadataModel(IReadOnlyList<string> paths) : ObservableModel
{
    private bool _armed;
    private string _status = "Enter says what will be removed; nothing is changed yet.";
    private Task<string>? _work;

    public IReadOnlyList<string> Images { get; } = [.. paths.Where(ImageMetadataWriter.CanWrite)];

    public string Heading => Images.Count == paths.Count
        ? $"Strip the metadata from {Describe(Images)}."
        : $"Strip the metadata from {Describe(Images)}; {paths.Count - Images.Count} other files are skipped (only JPEG and PNG).";

    public static string Overwrite => "The files are overwritten; the removed text cannot be recovered.";

    public static string Removed => "Removed: camera and EXIF data, GPS position, XMP and IPTC, author, comments and text. Kept: the picture and its colour profile.";

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsOver { get; private set; }

    public static string Footer => "Enter, then Enter again: strip  Esc close";

    /// <summary>Enter: arms it the first time, strips the second.</summary>
    public void Confirm()
    {
        if (_work is not null || IsOver)
        {
            return;
        }
        if (Images.Count == 0)
        {
            Status = "Nothing to strip: mark JPEG or PNG files first.";
            return;
        }
        if (!_armed)
        {
            _armed = true;
            Status = $"The files are overwritten: {Describe(Images)}. Enter again to strip.";
            return;
        }
        var files = Images;
        Status = "Stripping…";
        _work = Task.Run(() =>
        {
            int stripped = 0, unchanged = 0;
            var failures = new List<string>();
            foreach (var file in files)
            {
                try
                {
                    if (ImageMetadataWriter.Strip(file))
                    {
                        stripped++;
                    }
                    else
                    {
                        unchanged++;
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
                {
                    failures.Add($"{Path.GetFileName(file)}: {exception.Message}");
                }
            }
            return $"Stripped {stripped}; {unchanged} had nothing to remove." + (failures.Count > 0 ? " Failed: " + string.Join("; ", failures) : string.Empty);
        });
    }

    public void Disarm()
    {
        if (_armed && _work is null && !IsOver)
        {
            _armed = false;
            Status = "Withdrawn. Enter asks again.";
        }
    }

    /// <summary>On the idle passes: the outcome; true once, when the run has just ended.</summary>
    public bool Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return false;
        }
        _work = null;
        IsOver = true;
        Status = work.IsFaulted ? $"Failed: {work.Exception?.GetBaseException().Message}" : work.Result;
        return true;
    }

    private static string Describe(IReadOnlyList<string> files) => files.Count == 1 ? Path.GetFileName(files[0]) : $"{files.Count} pictures";
}

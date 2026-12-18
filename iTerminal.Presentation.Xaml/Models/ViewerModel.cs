using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The file the F3 viewer shows: its name, and its text as lines. The file comes through the application's file system service, so
/// the viewer reads what the panels show.
/// </summary>
public sealed class ViewerModel(IFileSystemService files, string path) : INotifyPropertyChanged
{
    private string _status = string.Empty;

    /// <summary>The byte offset each line starts at, counted in the file's raw bytes; the first is 0.</summary>
    private long[] _lineStarts = [0];

    /// <summary>The file's length in bytes, as it was read.</summary>
    private long _length;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => System.IO.Path.GetFileName(path);

    public string Status
    {
        get => _status;
        private set
        {
            _status = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }

    /// <summary>Reads the file. A file that cannot be read gives no lines and says so in the status.</summary>
    public async Task<IReadOnlyList<string>> LoadAsync()
    {
        var file = await files.ReadFileAsync(path);
        if (file?.Content is null)
        {
            Status = "Cannot read this file.";
            _lineStarts = [0];
            _length = 0;
            return [];
        }

        var bytes = file.Content;
        _length = bytes.Length;
        var starts = new List<long> { 0 };
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }
        _lineStarts = starts.ToArray();

        var text = Encoding.UTF8.GetString(bytes);
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        Status = $"{lines.Length} lines   F7 Search   Esc Close";
        return lines;
    }

    /// <summary>
    /// The line a byte offset of the file falls in. An offset past the end goes to the last byte, as the original's hex dump does,
    /// so it lands on the last line; an empty file has only line 0.
    /// </summary>
    public long LineOf(long offset)
    {
        var clamped = Math.Clamp(offset, 0, Math.Max(0, _length - 1));
        var index = Array.BinarySearch(_lineStarts, clamped);
        return index >= 0 ? index : ~index - 1;
    }
}

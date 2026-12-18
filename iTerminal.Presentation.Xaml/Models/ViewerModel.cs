using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using iConsole.Data;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The file the F3 viewer shows: its name, and its text as lines. The file comes through the application's file system service, so
/// the viewer reads what the panels show.
/// </summary>
public sealed class ViewerModel(IFileSystemService files, IFileToTextConverterService converter, string path) : INotifyPropertyChanged
{
    private string _status = string.Empty;

    /// <summary>The byte offset each line starts at, counted in the file's raw bytes; the first is 0.</summary>
    private long[] _lineStarts = [0];

    /// <summary>The file's length in bytes, as it was read.</summary>
    private long _length;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The file's path, as the viewer was given it.</summary>
    public string FilePath => path;

    /// <summary>The file's name, marked [HEX] while the bytes are shown.</summary>
    public string Title => System.IO.Path.GetFileName(path) + (_hexView ? " [HEX]" : string.Empty);

    private bool _hexView;

    /// <summary>True while the viewer shows the hex dump: the title says so.</summary>
    public bool HexView
    {
        get => _hexView;
        set
        {
            if (_hexView == value)
            {
                return;
            }

            _hexView = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
    }

    /// <summary>The line the status shows while the text is shown; the hex view says its own.</summary>
    public string TextStatus { get; private set; } = string.Empty;

    /// <summary>The file's bytes as they were read: the hex view shows them.</summary>
    public byte[] Bytes { get; private set; } = [];

    /// <summary>The file's length in bytes, for the go-to-offset dialog and the hex view's status.</summary>
    public long Length => _length;

    public string Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }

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
            Bytes = [];
            return [];
        }

        var bytes = file.Content;
        Bytes = bytes;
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
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        // A document, a PDF or an e-book is shown as the text its reader gives, not as the bytes it is stored in. The hex view keeps
        // those bytes. A file the reader cannot read is shown as its bytes, as before.
        var url = new Url(path);
        if (!converter.IsEncodingRelevant(url))
        {
            try
            {
                var model = new TextModel();
                await converter.ReadFileAsync(url, files, model);
                if (model.Lines.Count > 0)
                {
                    lines = [.. model.Lines];
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Status = "This file could not be read as a document; its bytes are shown.";
            }
        }
        TextStatus = $"{lines.Length} lines   F7 Search   Esc Close";
        Status = TextStatus;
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

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The file the F4 editor changes: its name, its text as lines, its bytes for the hex view, and the save. A save writes the lines back
/// with the file's own line ending, or the bytes as the hex view shows them, through the application's file system service.
/// </summary>
public sealed class EditorModel(IFileSystemService files, string path) : INotifyPropertyChanged
{
    private string _status = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => System.IO.Path.GetFileName(path);

    public string FilePath => path;

    /// <summary>The line ending the file was read with, kept for the save.</summary>
    public string LineEnding { get; internal set; } = "\n";

    /// <summary>The message in place of the path: a file that cannot be read or saved, or a hex edit that is not text.</summary>
    public string Status
    {
        get => _status;
        internal set => Set(ref _status, value);
    }

    /// <summary>Reads the file as lines. A file that cannot be read gives no lines and says so in the status.</summary>
    public async Task<IReadOnlyList<string>> LoadAsync()
    {
        var file = await files.ReadFileAsync(path);
        if (file?.Content is null)
        {
            Status = "Cannot read this file.";
            return [];
        }

        var text = Encoding.UTF8.GetString(file.Content);
        LineEnding = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        Status = string.Empty;
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
    }

    /// <summary>The file's bytes as they are on disk now, for the hex view; empty when the file cannot be read.</summary>
    public async Task<byte[]> ReadBytesAsync()
    {
        var file = await files.ReadFileAsync(path);
        return file?.Content ?? [];
    }

    /// <summary>Writes the lines to the file. A save that fails says so in the status; one that works leaves it empty, as the original does.</summary>
    public async Task<bool> SaveAsync(IReadOnlyList<string> lines)
    {
        var content = string.Join(LineEnding, lines);
        return await WriteAsync(Encoding.UTF8.GetBytes(content));
    }

    /// <summary>Writes the bytes of the hex view to the file, as they are shown.</summary>
    public Task<bool> SaveBytesAsync(byte[] bytes) => WriteAsync(bytes);

    private async Task<bool> WriteAsync(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        try
        {
            await files.WriteFileAsync(path, stream);
            Status = string.Empty;
            return true;
        }
        catch (IOException)
        {
            Status = $"Cannot save {Title}.";
            return false;
        }
    }

    /// <summary>
    /// Decodes <paramref name="bytes"/> as UTF-8 text, and only when encoding that text again gives back the same bytes: a byte order mark
    /// is kept or dropped as the file had it, and the line break is the one the file uses. Mixed breaks, and bytes that are not valid UTF-8,
    /// do not read back, so they are refused.
    /// </summary>
    public static bool TryDecodeExactly(byte[] bytes, string defaultLineEnding, out string[] lines, out string lineEnding)
    {
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        byte[] preamble = [0xEF, 0xBB, 0xBF];
        bool hasByteOrderMark = bytes.AsSpan().StartsWith(preamble);
        string text;
        try
        {
            text = encoding.GetString(bytes, hasByteOrderMark ? preamble.Length : 0, bytes.Length - (hasByteOrderMark ? preamble.Length : 0));
        }
        catch (DecoderFallbackException)
        {
            lines = [];
            lineEnding = defaultLineEnding;
            return false;
        }

        if (text.Contains("\r\n", StringComparison.Ordinal)) lineEnding = "\r\n";
        else if (text.Contains('\n')) lineEnding = "\n";
        else if (text.Contains('\r')) lineEnding = "\r";
        else lineEnding = defaultLineEnding;
        lines = text.ReplaceLineEndings("\n").Split('\n');

        byte[] body = encoding.GetBytes(string.Join(lineEnding, lines));
        byte[] expected = hasByteOrderMark ? [.. preamble, .. body] : body;
        return expected.AsSpan().SequenceEqual(bytes);
    }

    private void Set(ref string field, string value, [CallerMemberName] string? name = null)
    {
        if (field == value)
        {
            return;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

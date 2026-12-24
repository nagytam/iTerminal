using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using iConsole.Helper;
using iConsole.Localization;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The file the F4 editor changes: its name, its text as lines, its bytes for the hex view, and the save. A save writes the lines back
/// with the file's own encoding, byte order mark and line ending, or the bytes as the hex view shows them, through the application's
/// file system service. A save that would change bytes nobody edited, or lose a character, is refused.
/// </summary>
public sealed class EditorModel(IFileSystemService files, string path) : INotifyPropertyChanged
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private string _status = string.Empty;

    /// <summary>The bytes and lines of the last load or save: saving the same lines writes these bytes again.</summary>
    private byte[]? _baselineBytes;
    private string[] _baselineLines = [];
    private string _baselineLineEnding = "\n";

    /// <summary>The file could not be read, so there is nothing a save may replace it with.</summary>
    private bool _readFailed;

    /// <summary>The text is the file's: it was loaded, or read from the hex view's bytes. Until then a text save would replace a file it never held.</summary>
    private bool _hasText;

    /// <summary>The text does not encode back to the file's bytes, so writing it would change them.</summary>
    private bool _lossy;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => System.IO.Path.GetFileName(path);

    public string FilePath => path;

    /// <summary>The encoding the file was read with, kept for the save.</summary>
    public Encoding Encoding { get; private set; } = Utf8NoBom;

    /// <summary>True when the file begins with its encoding's byte order mark, which the save writes again.</summary>
    public bool HasByteOrderMark { get; private set; }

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
        byte[]? bytes = await ReadBytesAsync();
        if (bytes is null)
        {
            return [];
        }

        string text = TextEncodings.Decode(bytes, out Encoding encoding);
        Encoding = encoding;
        byte[] preamble = Preamble(encoding);
        HasByteOrderMark = preamble.Length > 0 && bytes.AsSpan().StartsWith(preamble);
        LineEnding = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');

        _lossy = !TryEncode(text, out byte[] again) || !again.AsSpan().SequenceEqual(bytes);
        SetBaseline(bytes, lines);
        _hasText = true;
        Status = string.Empty;
        return lines;
    }

    /// <summary>The file's bytes as they are on disk now, for the hex view; null, with the status saying so, when they cannot be read.</summary>
    public async Task<byte[]?> ReadBytesAsync()
    {
        byte[]? content;
        try
        {
            content = (await files.ReadFileAsync(path))?.Content;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            content = null;
        }

        _readFailed = content is null;
        if (_readFailed)
        {
            Status = CannotRead;
        }
        return content;
    }

    /// <summary>The bytes a save of the lines writes. False, with the status saying why, when saving them is refused.</summary>
    public bool TryGetBytes(IReadOnlyList<string> lines, out byte[] bytes)
    {
        bytes = [];
        if (!_hasText)
        {
            Status = CannotRead;
            return false;
        }

        if (_baselineBytes is not null && LineEnding == _baselineLineEnding && lines.SequenceEqual(_baselineLines, StringComparer.Ordinal))
        {
            bytes = _baselineBytes;
            return true;
        }

        if (_lossy)
        {
            Status = string.Format(UiText.Get("Editor.LossyText", "Cannot save: the file does not read back unchanged in {0}. Edit its bytes with F4."), Encoding.WebName);
            return false;
        }

        if (!TryEncode(string.Join(LineEnding, lines), out bytes))
        {
            Status = string.Format(UiText.Get("Editor.CannotEncode", "Cannot save: the text has characters that {0} cannot hold."), Encoding.WebName);
            return false;
        }
        return true;
    }

    /// <summary>Writes the lines to the file. A save that fails says so in the status; one that works leaves it empty.</summary>
    public async Task<bool> SaveAsync(IReadOnlyList<string> lines)
    {
        string[] saved = [.. lines];
        if (!TryGetBytes(saved, out byte[] bytes) || !await WriteAsync(bytes))
        {
            return false;
        }

        SetBaseline(bytes, saved);
        return true;
    }

    /// <summary>Writes the bytes of the hex view to the file, as they are shown.</summary>
    public async Task<bool> SaveBytesAsync(byte[] bytes)
    {
        if (_readFailed)
        {
            Status = CannotRead;
            return false;
        }

        if (!await WriteAsync(bytes))
        {
            return false;
        }

        // Writing the loaded bytes back changes nothing, so the unedited text still stands for them.
        if (_baselineBytes is not null && !bytes.AsSpan().SequenceEqual(_baselineBytes))
        {
            _baselineBytes = null;
        }
        return true;
    }

    /// <summary>Takes the text of the hex view's bytes as the file's text, when they read back unchanged in the file's encoding.</summary>
    internal bool TryAdoptBytes(byte[] bytes, out string[] lines)
    {
        if (!TryDecodeExactly(bytes, Encoding, LineEnding, out lines, out string lineEnding))
        {
            return false;
        }

        byte[] preamble = Preamble(Encoding);
        HasByteOrderMark = preamble.Length > 0 && bytes.AsSpan().StartsWith(preamble);
        LineEnding = lineEnding;
        _hasText = true;
        _lossy = false;
        _baselineBytes = null;
        return true;
    }

    private static string CannotRead => UiText.Get("Editor.CannotRead", "Cannot read this file.");

    private void SetBaseline(byte[] bytes, string[] lines)
    {
        _baselineBytes = bytes;
        _baselineLines = lines;
        _baselineLineEnding = LineEnding;
    }

    /// <summary>Encodes with the file's encoding and byte order mark. A character the encoding cannot hold fails, and is never replaced.</summary>
    private bool TryEncode(string text, out byte[] bytes)
    {
        Encoding strict = (Encoding)Encoding.Clone();
        strict.EncoderFallback = EncoderFallback.ExceptionFallback;
        try
        {
            byte[] body = strict.GetBytes(text);
            bytes = HasByteOrderMark ? [.. Preamble(Encoding), .. body] : body;
            return true;
        }
        catch (EncoderFallbackException)
        {
            bytes = [];
            return false;
        }
    }

    /// <summary>The byte order mark of an encoding, also for the UTF-8 instance that does not write one itself.</summary>
    private static byte[] Preamble(Encoding encoding) => encoding.CodePage == 65001 ? [0xEF, 0xBB, 0xBF] : encoding.GetPreamble();

    private async Task<bool> WriteAsync(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        try
        {
            await files.WriteFileAsync(path, stream);
            Status = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status = $"Cannot save {Title}.";
            return false;
        }
    }

    /// <summary>
    /// Decodes <paramref name="bytes"/> as text in <paramref name="encoding"/>, and only when encoding that text again gives back the same
    /// bytes: a byte order mark is kept or dropped as the bytes have it, and the line break is the one they use. Mixed breaks, and bytes
    /// that are not valid in the encoding, do not read back, so they are refused.
    /// </summary>
    public static bool TryDecodeExactly(byte[] bytes, Encoding encoding, string defaultLineEnding, out string[] lines, out string lineEnding)
    {
        byte[] preamble = Preamble(encoding);
        int skip = preamble.Length > 0 && bytes.AsSpan().StartsWith(preamble) ? preamble.Length : 0;
        Encoding strict = (Encoding)encoding.Clone();
        strict.EncoderFallback = EncoderFallback.ExceptionFallback;
        strict.DecoderFallback = DecoderFallback.ExceptionFallback;
        try
        {
            string text = strict.GetString(bytes, skip, bytes.Length - skip);

            if (text.Contains("\r\n", StringComparison.Ordinal)) lineEnding = "\r\n";
            else if (text.Contains('\n')) lineEnding = "\n";
            else if (text.Contains('\r')) lineEnding = "\r";
            else lineEnding = defaultLineEnding;
            lines = text.ReplaceLineEndings("\n").Split('\n');

            byte[] body = strict.GetBytes(string.Join(lineEnding, lines));
            return bytes.AsSpan(skip).SequenceEqual(body);
        }
        catch (Exception exception) when (exception is DecoderFallbackException or EncoderFallbackException)
        {
            lines = [];
            lineEnding = defaultLineEnding;
            return false;
        }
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

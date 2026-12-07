using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// NumPy arrays: <c>.npy</c> (one array) and <c>.npz</c> (a zip of named arrays). The text is what the file says about each
/// array: its element type, its shape and its memory order. The values are not read, so a large array costs no more to index
/// than a small one.
///
/// <para>A <c>.npy</c> file starts with the magic <c>\x93NUMPY</c>, a version, and a header of Python dict text, such as
/// <c>{'descr': '&lt;f8', 'fortran_order': False, 'shape': (3, 4), }</c>. The header length is 2 bytes for version 1 and 4
/// bytes for versions 2 and 3. An <c>.npz</c> file holds one <c>.npy</c> member per array, named <c>key.npy</c>.</para>
/// </summary>
public sealed partial class NumPyTextExtractor : IDocumentTextExtractor
{
    /// <summary>How many members of an <c>.npz</c> file are listed, so an archive of thousands of arrays stays bounded.</summary>
    private const int MaxMembers = 500;

    /// <summary>The longest header accepted. Real headers are a few hundred bytes; a larger length means the file is not a NumPy array.</summary>
    private const int MaxHeaderLength = 64 * 1024;

    private static readonly byte[] Magic = [0x93, (byte)'N', (byte)'U', (byte)'M', (byte)'P', (byte)'Y'];

    /// <summary>A header is a few hundred bytes, so a pattern that runs this long is stuck, not slow.</summary>
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    public IReadOnlyCollection<string> Extensions { get; } = [".npy", ".npz"];

    public DocumentTextResult Extract(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            string text = extension == ".npz" ? ReadArchive(path, cancellationToken) : ReadArray(path);
            if (text.Length == 0)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Empty);
            }

            return new DocumentTextResult(DocumentTextLimits.Normalize(text), DocumentExtractionStatus.Extracted);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or FormatException or UnauthorizedAccessException)
        {
            return DocumentTextResult.None(DocumentExtractionStatus.Failed, exception.Message);
        }
    }

    /// <summary>The description of one <c>.npy</c> file, read from its header.</summary>
    private static string ReadArray(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Describe(stream);
    }

    /// <summary>One line per member of an <c>.npz</c> archive: the array's name, element type, shape and order.</summary>
    private static string ReadArchive(string path, CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(path);
        var lines = new List<string>();
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!entry.FullName.EndsWith(".npy", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (lines.Count >= MaxMembers)
            {
                break;
            }

            using Stream member = entry.Open();
            string name = entry.FullName[..^4];
            lines.Add($"{name}: {Describe(member)}");
        }

        return string.Join("\n", lines);
    }

    /// <summary>Reads the magic and the header of one array and returns the description. Throws when the bytes are not an array.</summary>
    private static string Describe(Stream stream)
    {
        byte[] magic = new byte[Magic.Length];
        if (stream.ReadAtLeast(magic, magic.Length, throwOnEndOfStream: false) < magic.Length || !magic.AsSpan().SequenceEqual(Magic))
        {
            throw new InvalidDataException("The file does not start with the NumPy magic");
        }

        byte[] version = new byte[2];
        stream.ReadExactly(version);

        int lengthBytes = version[0] == 1 ? 2 : 4;
        byte[] lengthField = new byte[lengthBytes];
        stream.ReadExactly(lengthField);
        int headerLength = lengthBytes == 2
            ? BitConverter.ToUInt16(lengthField)
            : (int)BitConverter.ToUInt32(lengthField);
        if (headerLength <= 0 || headerLength > MaxHeaderLength)
        {
            throw new InvalidDataException("The NumPy header length is out of range");
        }

        byte[] header = new byte[headerLength];
        stream.ReadExactly(header);
        string dict = Encoding.UTF8.GetString(header);

        string descr = Field(dict, "descr") ?? "?";
        string order = Field(dict, "fortran_order") == "True" ? "Fortran" : "C";
        string shape = ShapeField(dict) ?? "?";
        return $"{Friendly(descr)} {shape}, {order} order";
    }

    /// <summary>The value of one <c>'key': value</c> pair of the header, unquoted; null when the key is missing.</summary>
    private static string? Field(string dict, string key)
    {
        Match match = Regex.Match(dict, $"'{Regex.Escape(key)}'\\s*:\\s*('(?<text>[^']*)'|(?<word>[A-Za-z]+))", RegexOptions.None, RegexTimeout);
        return !match.Success ? null : match.Groups["text"].Success ? match.Groups["text"].Value : match.Groups["word"].Value;
    }

    /// <summary>The shape tuple as written, such as <c>(3, 4)</c> or <c>(5,)</c>.</summary>
    private static string? ShapeField(string dict)
    {
        Match match = Regex.Match(dict, "'shape'\\s*:\\s*(\\([^)]*\\))", RegexOptions.None, RegexTimeout);
        return match.Success ? "shape " + match.Groups[1].Value : null;
    }

    /// <summary>The element type of a NumPy type string, such as <c>&lt;f8</c> (float64) or <c>|b1</c> (bool).</summary>
    private static string Friendly(string descr)
    {
        if (descr.Length < 2)
        {
            return descr;
        }

        // The first character is the byte order ('<', '>', '|' or '='); the rest is the kind and the size in bytes.
        string kind = descr[1..];
        string bits = kind.Length > 1 && int.TryParse(kind[1..], out int size) ? (size * 8).ToString() : string.Empty;
        return kind[0] switch
        {
            'f' => $"float{bits}",
            'i' => $"int{bits}",
            'u' => $"uint{bits}",
            'c' => $"complex{bits}",
            'b' => "bool",
            'S' => $"bytes({kind[1..]})",
            'U' => $"unicode({kind[1..]})",
            'M' => "datetime64",
            'm' => "timedelta64",
            'O' => "object",
            'V' => "void",
            _ => descr,
        };
    }
}

using System.IO.Compression;
using System.Text;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// MATLAB MAT-files, level 5 (MATLAB 6 to 7.2): the header line and the name, class and size of each top-level variable.
/// The values are not read.
///
/// <para>After a 128-byte header the file is a sequence of data elements, each a type and a byte count followed by the data.
/// A variable is a matrix element whose first sub-element holds the array flags (the class, such as double or char), then
/// the dimensions and the name. An element can be compressed with zlib, in which case it is inflated and read the same way.
/// </para>
///
/// <para>MATLAB 7.3 and later are HDF5 files. They are not read here; the HDF5 viewer opens them. Such a file reports
/// <see cref="DocumentExtractionStatus.Unsupported"/>.</para>
/// </summary>
public sealed class MatlabTextExtractor : IDocumentTextExtractor
{
    /// <summary>The most variables listed; a file with more is cut off, which is what a search needs.</summary>
    private const int MaxVariables = 2000;

    private const int HeaderLength = 128;

    // Data element types (the ones this reader needs).
    private const uint MiInt8 = 1;
    private const uint MiInt32 = 5;
    private const uint MiUInt32 = 6;
    private const uint MiUtf8 = 16;
    private const uint MiMatrix = 14;
    private const uint MiCompressed = 15;

    // Array classes, from the low byte of the array flags.
    private static readonly string[] ClassNames =
    [
        "unknown", "cell", "struct", "object", "char", "sparse", "double", "single", "int8", "uint8",
        "int16", "uint16", "int32", "uint32", "int64", "uint64",
    ];

    public IReadOnlyCollection<string> Extensions { get; } = [".mat"];

    public DocumentTextResult Extract(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length == 0)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Empty);
            }

            if (bytes.Length < HeaderLength || !Encoding.ASCII.GetString(bytes, 0, 6).Equals("MATLAB", StringComparison.Ordinal))
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Failed, "The file does not start with a MATLAB header");
            }

            bool little = bytes[126] == (byte)'I';
            ushort version = little ? BitConverter.ToUInt16(bytes, 124) : (ushort)((bytes[124] << 8) | bytes[125]);
            if (version == 0x0200)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Unsupported, "MATLAB 7.3 files are HDF5 and are read by the HDF5 viewer");
            }

            string description = Encoding.ASCII.GetString(bytes, 0, 116).TrimEnd('\0', ' ');
            var lines = new List<string> { description };
            ReadElements(bytes, HeaderLength, bytes.Length, little, lines, cancellationToken);

            return new DocumentTextResult(DocumentTextLimits.Normalize(string.Join("\n", lines)), DocumentExtractionStatus.Extracted);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or IndexOutOfRangeException or ArgumentException)
        {
            return DocumentTextResult.None(DocumentExtractionStatus.Failed, exception.Message);
        }
    }

    /// <summary>Reads the top-level elements of a range and adds one line per variable found.</summary>
    private static void ReadElements(byte[] bytes, int start, int end, bool little, List<string> lines, CancellationToken cancellationToken)
    {
        foreach (Element element in Elements(bytes, start, end, little))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (lines.Count > MaxVariables)
            {
                return;
            }

            if (element.Type == MiCompressed)
            {
                byte[] inflated = Inflate(bytes, element.DataStart, element.Size);
                ReadElements(inflated, 0, inflated.Length, little, lines, cancellationToken);
            }
            else if (element.Type == MiMatrix)
            {
                lines.Add(DescribeVariable(bytes, element, little));
            }
        }
    }

    /// <summary>One line for a variable: its name, class and dimensions, such as <c>matrix: double 3 x 3</c>.</summary>
    private static string DescribeVariable(byte[] bytes, Element matrix, bool little)
    {
        string? className = null;
        string? dimensions = null;
        string? name = null;

        foreach (Element sub in Elements(bytes, matrix.DataStart, matrix.DataStart + matrix.Size, little))
        {
            if (className is null && sub.Type == MiUInt32 && sub.Size >= 4)
            {
                uint flags = ReadUInt32(bytes, sub.DataStart, little);
                uint classId = flags & 0xFF;
                className = classId < ClassNames.Length ? ClassNames[classId] : $"class {classId}";
            }
            else if (dimensions is null && sub.Type == MiInt32)
            {
                var sizes = new List<string>();
                for (int offset = 0; offset + 4 <= sub.Size; offset += 4)
                {
                    sizes.Add(ReadInt32(bytes, sub.DataStart + offset, little).ToString(System.Globalization.CultureInfo.InvariantCulture));
                }

                dimensions = string.Join(" x ", sizes);
            }
            else if (name is null && sub.Type is MiInt8 or MiUtf8)
            {
                name = Encoding.UTF8.GetString(bytes, sub.DataStart, sub.Size);
            }
        }

        return $"{name ?? "(unnamed)"}: {className ?? "unknown"} {dimensions ?? "?"}";
    }

    /// <summary>
    /// The data elements in a range. A small element stores its data in the tag itself (the byte count is in the upper
    /// half), and a normal element is padded to a multiple of eight bytes; a compressed one is not padded.
    /// </summary>
    private static IEnumerable<Element> Elements(byte[] bytes, int start, int end, bool little)
    {
        int position = start;
        while (position + 8 <= end)
        {
            uint tag = ReadUInt32(bytes, position, little);
            uint type = tag & 0xFFFF;
            uint small = tag >> 16;

            int size;
            int dataStart;
            int next;
            if (small != 0)
            {
                size = (int)small;
                dataStart = position + 4;
                next = position + 8;
            }
            else
            {
                size = (int)ReadUInt32(bytes, position + 4, little);
                dataStart = position + 8;

                // A compressed element is written without the padding that the other elements have, so the next one
                // starts at the byte after its data.
                next = type == MiCompressed ? dataStart + size : dataStart + ((size + 7) & ~7);
            }

            if (size < 0 || dataStart + size > end)
            {
                throw new InvalidDataException("A MAT-file element runs past the end of the file");
            }

            yield return new Element(type, dataStart, size);
            position = next;
        }
    }

    private static byte[] Inflate(byte[] bytes, int start, int size)
    {
        using var input = new MemoryStream(bytes, start, size, writable: false);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return output.ToArray();
    }

    private static uint ReadUInt32(byte[] bytes, int offset, bool little) =>
        little
            ? BitConverter.ToUInt32(bytes, offset)
            : (uint)((bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3]);

    private static int ReadInt32(byte[] bytes, int offset, bool little) => (int)ReadUInt32(bytes, offset, little);

    private readonly record struct Element(uint Type, int DataStart, int Size);
}

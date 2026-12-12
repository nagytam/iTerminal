using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace iTerminal.Application.Formats.R;

/// <summary>
/// The summary the F3 viewer shows for an R data file: a single object saved with <c>saveRDS()</c> (<c>.rds</c>) or a
/// workspace saved with <c>save()</c> or <c>save.image()</c> (<c>.RData</c>, <c>.rda</c>). It reads the header of the
/// serialization: the format (XDR, ASCII or native binary), the R version that wrote the file, the oldest R version that
/// can read it, and the native encoding. Gzip-compressed files are decompressed to read the header. The objects
/// themselves are not decoded, and the file is never run.
/// </summary>
public static class RSerializationSummary
{
    /// <summary>The extensions the viewer summarizes.</summary>
    public static readonly IReadOnlySet<string> Extensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "rds", "rdata", "rda" };

    /// <summary>How much of a compressed file is decompressed: enough for the header, not the objects.</summary>
    private const int MaxHeaderBytes = 64 * 1024;

    private static readonly byte[] WorkspaceMagic2 = "RDX2\n"u8.ToArray();
    private static readonly byte[] WorkspaceMagic3 = "RDX3\n"u8.ToArray();

    /// <summary>
    /// The lines to show. Throws <see cref="FormatException"/> when the bytes are not an R serialization, so the caller
    /// can show the file as text instead.
    /// </summary>
    public static IReadOnlyList<string> Summarize(string fileName, byte[] content)
    {
        string extension = Path.GetExtension(fileName);
        bool workspace = extension.Equals(".rdata", StringComparison.OrdinalIgnoreCase) || extension.Equals(".rda", StringComparison.OrdinalIgnoreCase);
        var lines = new List<string>();

        string compression;
        byte[] data;
        if (content.Length >= 2 && content[0] == 0x1F && content[1] == 0x8B)
        {
            compression = "gzip";
            data = Gunzip(content);
        }
        else if (content.Length >= 3 && content[0] == 'B' && content[1] == 'Z' && content[2] == 'h')
        {
            return [Title(workspace), "Compression: bzip2 (the header is not decoded; bzip2 is not read)"];
        }
        else if (content.Length >= 6 && content[0] == 0xFD && content[1] == '7' && content[2] == 'z' && content[3] == 'X' && content[4] == 'Z' && content[5] == 0)
        {
            return [Title(workspace), "Compression: xz (the header is not decoded; xz is not read)"];
        }
        else
        {
            compression = "none";
            data = content;
        }

        int offset = 0;
        string? workspaceVersion = null;
        if (workspace)
        {
            if (data.AsSpan().StartsWith(WorkspaceMagic2))
            {
                workspaceVersion = "2";
                offset = WorkspaceMagic2.Length;
            }
            else if (data.AsSpan().StartsWith(WorkspaceMagic3))
            {
                workspaceVersion = "3";
                offset = WorkspaceMagic3.Length;
            }
            else
            {
                throw new FormatException("the file does not start with an R workspace header");
            }
        }

        string format = Format(data, offset, out int next);
        lines.Add(Title(workspace) + (workspaceVersion is null ? string.Empty : " (workspace format " + workspaceVersion + ")"));
        lines.Add("Serialization: " + format);
        lines.Add("Compression: " + compression);

        int formatVersion = ReadInt(data, ref next, format);
        int writer = ReadInt(data, ref next, format);
        int reader = ReadInt(data, ref next, format);
        lines.Add($"Serialization version: {formatVersion}");
        lines.Add($"Written by R {Version(writer)}");
        lines.Add($"Readable by R {Version(reader)} or later");
        if (formatVersion >= 3)
        {
            int length = ReadInt(data, ref next, format);
            if (length < 0 || length > data.Length - next)
            {
                throw new FormatException("the native encoding is not readable");
            }

            if (format.StartsWith("ASCII", StringComparison.Ordinal))
            {
                // The ASCII form puts a line break between the length and the name.
                while (next < data.Length && char.IsWhiteSpace((char)data[next]))
                {
                    next++;
                }
            }

            if (length > data.Length - next)
            {
                throw new FormatException("the native encoding is not readable");
            }

            lines.Add("Native encoding: " + Encoding.ASCII.GetString(data, next, length));
        }

        lines.Add("The objects are not decoded; only the header is read.");
        return lines;
    }

    private static string Title(bool workspace) => workspace ? "R workspace (RData)" : "R object (RDS)";

    private static string Format(byte[] data, int offset, out int next)
    {
        if (data.Length < offset + 2 || data[offset + 1] != '\n')
        {
            throw new FormatException("the R serialization has no format mark");
        }

        next = offset + 2;
        return data[offset] switch
        {
            (byte)'X' => "XDR (big-endian binary)",
            (byte)'A' => "ASCII text",
            (byte)'B' => "native binary (little-endian)",
            _ => throw new FormatException("the R serialization format is not recognized"),
        };
    }

    /// <summary>The next integer: a 4-byte value in the format's byte order, or a word of ASCII text.</summary>
    private static int ReadInt(byte[] data, ref int position, string format)
    {
        if (format.StartsWith("ASCII", StringComparison.Ordinal))
        {
            while (position < data.Length && char.IsWhiteSpace((char)data[position]))
            {
                position++;
            }

            int start = position;
            while (position < data.Length && !char.IsWhiteSpace((char)data[position]))
            {
                position++;
            }

            if (!int.TryParse(Encoding.ASCII.GetString(data, start, position - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out int text))
            {
                throw new FormatException("an integer was expected in the ASCII serialization");
            }

            return text;
        }

        if (position + 4 > data.Length)
        {
            throw new FormatException("the R serialization ends inside its header");
        }

        int value = format.StartsWith("XDR", StringComparison.Ordinal)
            ? BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(position))
            : BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));
        position += 4;
        return value;
    }

    /// <summary>An R version packed as major * 65536 + minor * 256 + patch.</summary>
    private static string Version(int packed)
    {
        int major = packed / 65536;
        int minor = packed / 256 % 256;
        int patch = packed % 256;
        return $"{major.ToString(CultureInfo.InvariantCulture)}.{minor.ToString(CultureInfo.InvariantCulture)}.{patch.ToString(CultureInfo.InvariantCulture)}";
    }

    private static byte[] Gunzip(byte[] content)
    {
        using var input = new MemoryStream(content);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        // The header is at the start, so only the first part of the stream is decompressed.
        using var output = new MemoryStream();
        var buffer = new byte[8192];
        try
        {
            while (output.Length < MaxHeaderBytes)
            {
                int read = gzip.Read(buffer, 0, buffer.Length);
                if (read == 0)
                {
                    break;
                }

                output.Write(buffer, 0, read);
            }
        }
        catch (InvalidDataException exception)
        {
            throw new FormatException("the gzip stream is damaged", exception);
        }

        return output.ToArray();
    }
}

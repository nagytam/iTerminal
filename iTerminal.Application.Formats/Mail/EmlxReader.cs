using System.Text;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Mail;

/// <summary>
/// Reads an Apple Mail message (<c>.emlx</c>). The file is a first line with the decimal length of the message, the
/// message itself as an RFC 822 e-mail, and a trailing property list with the flags Mail keeps. The message is read by
/// <see cref="MimeMessageReader"/>, as an <c>.eml</c> file is; the trailing property list is not shown. A file whose first
/// line is not a length, or whose length runs past the end of the file, gives <see cref="FormatException"/>.
/// </summary>
public static class EmlxReader
{
    private const int MaxLengthDigits = 12;

    /// <summary>The lines of the message. Throws <see cref="FormatException"/> when the file is not an emlx message.</summary>
    public static IReadOnlyList<string> Read(byte[] bytes)
    {
        int newline = Array.IndexOf(bytes, (byte)'\n', 0, Math.Min(bytes.Length, MaxLengthDigits + 2));
        if (newline <= 0)
        {
            throw new FormatException("the first line does not give the message's length");
        }

        string digits = Encoding.ASCII.GetString(bytes, 0, newline).Trim();
        if (digits.Length == 0 || digits.Length > MaxLengthDigits || !digits.All(char.IsAsciiDigit) || !long.TryParse(digits, out long length))
        {
            throw new FormatException("the first line does not give the message's length");
        }

        long start = newline + 1;
        if (start + length > bytes.Length)
        {
            throw new FormatException("the message runs past the end of the file");
        }

        byte[] message = bytes.AsSpan((int)start, (int)length).ToArray();
        return MimeMessageReader.Read(message);
    }
}

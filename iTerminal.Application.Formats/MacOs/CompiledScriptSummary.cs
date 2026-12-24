using System.Text;

namespace iTerminal.Application.Formats.MacOs;

/// <summary>
/// Reads a compiled AppleScript (<c>.scpt</c>, an Open Scripting Architecture file that starts with <c>FasdUAS</c>): the
/// language version the script was compiled with, and the text the compiled form keeps, such as handler and variable
/// names, string literals and comments. The code itself is not decompiled, so the lines are the script's readable text
/// and not its source. A file that does not start with the header is shown as text.
/// </summary>
public static class CompiledScriptSummary
{
    private static readonly byte[] Magic = "FasdUAS "u8.ToArray();
    private const int MinimumRun = 4;
    private const int MaxStrings = 200;

    /// <summary>True when the bytes start with the compiled-script header.</summary>
    public static bool IsCompiledScript(ReadOnlySpan<byte> bytes) => bytes.Length >= Magic.Length && bytes[..Magic.Length].SequenceEqual(Magic);

    /// <summary>The lines for a compiled script. Throws <see cref="FormatException"/> when the bytes do not start with the header.</summary>
    public static IReadOnlyList<string> Summarize(byte[] bytes)
    {
        if (!IsCompiledScript(bytes))
        {
            throw new FormatException("the file does not start with the compiled-script header");
        }

        int versionStart = Magic.Length;
        int versionEnd = versionStart;
        while (versionEnd < bytes.Length && (char.IsAsciiDigit((char)bytes[versionEnd]) || bytes[versionEnd] == '.'))
        {
            versionEnd++;
        }

        string version = Encoding.ASCII.GetString(bytes, versionStart, versionEnd - versionStart);
        var lines = new List<string>
        {
            "Compiled AppleScript (.scpt, Open Scripting Architecture)",
            $"Size: {bytes.Length:N0} bytes",
            $"Compiled with language version: {(version.Length == 0 ? "(not given)" : version)}",
            string.Empty,
            "Text kept in the compiled script (names, literals and comments; the code is not decompiled):",
        };

        var seen = new HashSet<string>(StringComparer.Ordinal);
        int count = 0;
        foreach (string run in PrintableRuns(bytes, versionEnd))
        {
            if (count >= MaxStrings)
            {
                lines.Add($"  … and more ({MaxStrings} shown)");
                break;
            }

            if (seen.Add(run))
            {
                lines.Add("  " + run);
                count++;
            }
        }

        if (count == 0)
        {
            lines.Add("  (none)");
        }

        return lines;
    }

    /// <summary>The runs of printable ASCII of at least <see cref="MinimumRun"/> characters, in the order they occur.</summary>
    private static IEnumerable<string> PrintableRuns(byte[] bytes, int start)
    {
        int runStart = -1;
        for (int i = start; i <= bytes.Length; i++)
        {
            bool printable = i < bytes.Length && bytes[i] is >= 0x20 and < 0x7F;
            if (printable)
            {
                runStart = runStart < 0 ? i : runStart;
                continue;
            }

            if (runStart >= 0 && i - runStart >= MinimumRun)
            {
                yield return Encoding.ASCII.GetString(bytes, runStart, i - runStart).Trim();
            }

            runStart = -1;
        }
    }
}

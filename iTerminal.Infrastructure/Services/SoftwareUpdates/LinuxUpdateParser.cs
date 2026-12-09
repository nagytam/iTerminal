using System.Text.RegularExpressions;
using iTerminal.Application.Services.SoftwareUpdates;

namespace iTerminal.Infrastructure.Services.SoftwareUpdates;

/// <summary>
/// Reads the listings of the pending upgrades that APT, DNF, Zypper and pacman print. Pure text in, updates out, so the
/// formats are pinned by tests without any package manager installed.
/// </summary>
public static partial class LinuxUpdateParser
{
    // "bash/jammy-updates 5.1-6ubuntu1.1 amd64 [upgradable from: 5.1-6ubuntu1]". The bracket is read for its last word
    // only, so a translated "upgradable from" wording still gives the installed version.
    [GeneratedRegex(@"^(?<name>[^/\s]+)/\S+\s+(?<new>\S+)\s+\S+\s+\[(?<note>[^\]]*)\]\s*$")]
    private static partial Regex AptLine();

    // "bash 5.2.015-1 -> 5.2.026-1": pacman -Qu and checkupdates.
    [GeneratedRegex(@"^(?<name>\S+) (?<current>\S+) -> (?<new>\S+)$")]
    private static partial Regex PacmanLine();

    /// <summary>Lines of <c>apt list --upgradable</c>. The "Listing..." header and apt's stderr notes carry no slash and are skipped.</summary>
    public static IReadOnlyList<SoftwareUpdate> ParseApt(string output)
    {
        var updates = new List<SoftwareUpdate>();
        foreach (string line in Lines(output))
        {
            Match match = AptLine().Match(line.Trim());
            if (!match.Success)
            {
                continue;
            }

            string[] note = match.Groups["note"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string current = note.Length > 0 ? note[^1] : string.Empty;
            updates.Add(new SoftwareUpdate(match.Groups["name"].Value, current, match.Groups["new"].Value, "APT"));
        }

        return updates;
    }

    /// <summary>
    /// The output of <c>dnf --quiet check-update</c>: "name.arch  version  repository" per package. A name too long for
    /// the column wraps onto the next line, which then holds the version and the repository. The listing ends at
    /// "Obsoleting Packages", whose indented lines are not upgrades.
    /// </summary>
    public static IReadOnlyList<SoftwareUpdate> ParseDnf(string output)
    {
        var updates = new List<SoftwareUpdate>();
        string? wrappedName = null;
        foreach (string raw in Lines(output))
        {
            string line = raw.Trim();
            if (line.StartsWith("Obsoleting Packages", StringComparison.Ordinal))
            {
                break;
            }

            string[] fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (wrappedName is not null && fields.Length == 2)
            {
                updates.Add(new SoftwareUpdate(wrappedName, string.Empty, fields[0], "DNF"));
                wrappedName = null;
                continue;
            }

            wrappedName = null;
            if (fields.Length == 1 && fields[0].Contains('.', StringComparison.Ordinal))
            {
                wrappedName = StripArchitecture(fields[0]);
                continue;
            }

            if (fields.Length >= 3 && fields[0].Contains('.', StringComparison.Ordinal))
            {
                updates.Add(new SoftwareUpdate(StripArchitecture(fields[0]), string.Empty, fields[1], "DNF"));
            }
        }

        return updates;
    }

    /// <summary>
    /// The table of <c>zypper list-updates</c>: "S | Repository | Name | Current Version | Available Version | Arch". Only
    /// the rows whose status is "v" (a newer version is available) are upgrades.
    /// </summary>
    public static IReadOnlyList<SoftwareUpdate> ParseZypper(string output)
    {
        var updates = new List<SoftwareUpdate>();
        foreach (string line in Lines(output))
        {
            string[] columns = line.Split('|');
            if (columns.Length < 6 || columns[0].Trim() != "v")
            {
                continue;
            }

            updates.Add(new SoftwareUpdate(columns[2].Trim(), columns[3].Trim(), columns[4].Trim(), "Zypper"));
        }

        return updates;
    }

    /// <summary>The output of <c>pacman -Qu</c> or <c>checkupdates</c>: "name current -&gt; new" per package.</summary>
    public static IReadOnlyList<SoftwareUpdate> ParsePacman(string output)
    {
        var updates = new List<SoftwareUpdate>();
        foreach (string line in Lines(output))
        {
            Match match = PacmanLine().Match(line.Trim());
            if (match.Success)
            {
                updates.Add(new SoftwareUpdate(match.Groups["name"].Value, match.Groups["current"].Value, match.Groups["new"].Value, "pacman"));
            }
        }

        return updates;
    }

    /// <summary>"bash.x86_64" is "bash": the name is what precedes the last dot.</summary>
    private static string StripArchitecture(string nameAndArch)
    {
        int dot = nameAndArch.LastIndexOf('.');
        return dot > 0 ? nameAndArch[..dot] : nameAndArch;
    }

    private static IEnumerable<string> Lines(string output) =>
        output.Replace("\r", string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

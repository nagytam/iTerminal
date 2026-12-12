using System.Text.RegularExpressions;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>
/// What a <c>Cargo.toml</c> says that the studio needs: the package name (null for a virtual workspace, which has no package to
/// build), the names of its binary targets (<c>[[bin]]</c>), and whether it declares a library target (<c>[lib]</c>). It reads
/// the file line by line: the manifest's section headers and the <c>name</c> keys are all the studio uses, so a TOML parser is
/// not needed.
/// </summary>
public sealed partial class CargoManifest
{
    private CargoManifest(string? packageName, bool hasBinaryTarget, IReadOnlyList<string> binaryNames, bool hasLibraryTarget)
    {
        PackageName = packageName;
        HasBinaryTarget = hasBinaryTarget;
        BinaryNames = binaryNames;
        HasLibraryTarget = hasLibraryTarget;
    }

    /// <summary>The name under <c>[package]</c>, or null when the manifest has no package.</summary>
    public string? PackageName { get; }

    /// <summary>Whether the manifest has a <c>[[bin]]</c> table.</summary>
    public bool HasBinaryTarget { get; }

    /// <summary>The names of the <c>[[bin]]</c> targets that set one, in the order the file gives them.</summary>
    public IReadOnlyList<string> BinaryNames { get; }

    /// <summary>Whether the manifest has a <c>[lib]</c> table.</summary>
    public bool HasLibraryTarget { get; }

    [GeneratedRegex(@"^\s*\[\[?\s*([^\]]+?)\s*\]\]?\s*(?:#.*)?$")]
    private static partial Regex HeaderRegex();

    [GeneratedRegex(@"^\s*name\s*=\s*[""']([^""']+)[""']")]
    private static partial Regex NameRegex();

    /// <summary>Reads the manifest text. Malformed lines are skipped rather than failing the scan.</summary>
    public static CargoManifest Parse(string text)
    {
        string? packageName = null;
        var binaryNames = new List<string>();
        bool hasLibrary = false;
        bool hasBinary = false;
        string section = string.Empty;
        bool isBinarySection = false;

        foreach (string line in text.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.StartsWith('['))
            {
                if (HeaderRegex().Match(trimmed) is { Success: true } header)
                {
                    section = header.Groups[1].Value;
                    isBinarySection = trimmed.StartsWith("[[", StringComparison.Ordinal) && section == "bin";
                    if (isBinarySection) hasBinary = true;
                    if (section == "lib") hasLibrary = true;
                }

                continue;
            }

            if (section == "package" && packageName is null && NameRegex().Match(line) is { Success: true } packageMatch)
            {
                packageName = packageMatch.Groups[1].Value;
            }
            else if (isBinarySection && NameRegex().Match(line) is { Success: true } binaryMatch)
            {
                binaryNames.Add(binaryMatch.Groups[1].Value);
                isBinarySection = false;
            }
        }

        return new CargoManifest(packageName, hasBinary, binaryNames, hasLibrary);
    }
}

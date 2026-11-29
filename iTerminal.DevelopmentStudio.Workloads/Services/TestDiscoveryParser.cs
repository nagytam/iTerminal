using iTerminal.DevelopmentStudio.Model;

namespace iTerminal.DevelopmentStudio.Services;

/// <summary>
/// Reads the names of the tests a listing run prints, without running them. VSTest (<c>dotnet test --list-tests</c>) prints the
/// names after a header line, indented. cargo (<c>cargo test -- --list</c>) prints one <c>name: test</c> line per test, and a
/// benchmark as <c>name: bench</c>, which is not a test. Other languages have no discovery here.
/// </summary>
public static class TestDiscoveryParser
{
    private const string DotNetHeader = "The following Tests are available:";
    private const string CargoTestSuffix = ": test";

    /// <summary>The test names in <paramref name="output"/>, in the order the tool printed them. Empty for a language with no discovery.</summary>
    public static IReadOnlyList<string> Parse(DevelopmentLanguage language, IEnumerable<string> output) => language switch
    {
        DevelopmentLanguage.DotNet => ParseDotNet(output),
        DevelopmentLanguage.Rust => ParseCargo(output),
        _ => [],
    };

    private static IReadOnlyList<string> ParseDotNet(IEnumerable<string> output)
    {
        var names = new List<string>();
        bool listing = false;
        foreach (string line in output)
        {
            if (line.Trim() == DotNetHeader)
            {
                listing = true;
                continue;
            }

            // A name is indented; the summary lines after the list are not.
            if (listing && line.Length > 0 && char.IsWhiteSpace(line[0]) && line.Trim().Length > 0) names.Add(line.Trim());
        }

        return names;
    }

    private static IReadOnlyList<string> ParseCargo(IEnumerable<string> output)
    {
        var names = new List<string>();
        foreach (string line in output)
        {
            string trimmed = line.Trim();
            if (!trimmed.EndsWith(CargoTestSuffix, StringComparison.Ordinal)) continue;
            string name = trimmed[..^CargoTestSuffix.Length];
            if (name.Length > 0) names.Add(name);
        }

        return names;
    }
}

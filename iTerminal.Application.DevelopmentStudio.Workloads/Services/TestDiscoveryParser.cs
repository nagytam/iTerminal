using iTerminal.Application.DevelopmentStudio.Workloads.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>
/// Reads the names of the tests a listing run prints, without running them. VSTest (<c>dotnet test --list-tests</c>) prints the
/// names after a header line, indented. cargo (<c>cargo test -- --list</c>) prints one <c>name: test</c> line per test, and a
/// benchmark as <c>name: bench</c>, which is not a test. Other languages have no discovery here.
/// </summary>
public static class TestDiscoveryParser
{
    private const string DotNetHeader = "The following Tests are available:";
    private const string DotNetRunPrefix = "Test run for ";
    private const string CargoTestSuffix = ": test";

    /// <summary>The names one test run listed, with the test assembly it ran (empty when the output named none).</summary>
    public sealed record TestRun(string Assembly, IReadOnlyList<string> Names);

    /// <summary>
    /// The names a listing run printed, grouped by the test run that listed them. VSTest prints a <c>Test run for &lt;assembly&gt;</c>
    /// line before each project's list, so one listing of a whole solution can be split back into its test projects. Only .NET
    /// prints those lines; every other language gets no runs.
    /// </summary>
    public static IReadOnlyList<TestRun> ParseRuns(DevelopmentLanguage language, IEnumerable<string> output)
    {
        if (language != DevelopmentLanguage.DotNet) return [];

        var runs = new List<TestRun>();
        string assembly = string.Empty;
        List<string>? names = null;
        bool listing = false;
        foreach (string line in output)
        {
            if (line.StartsWith(DotNetRunPrefix, StringComparison.Ordinal))
            {
                if (names is not null) runs.Add(new TestRun(assembly, names));
                assembly = AssemblyOf(line);
                names = null;
                listing = false;
                continue;
            }

            if (line.Trim() == DotNetHeader)
            {
                names ??= [];
                listing = true;
                continue;
            }

            if (listing && line.Length > 0 && char.IsWhiteSpace(line[0]) && line.Trim().Length > 0) names!.Add(line.Trim());
        }

        if (names is not null) runs.Add(new TestRun(assembly, names));
        return runs;
    }

    /// <summary>The assembly path in a <c>Test run for &lt;path&gt; (&lt;framework&gt;)</c> line; the path may contain spaces.</summary>
    private static string AssemblyOf(string line)
    {
        string rest = line[DotNetRunPrefix.Length..];
        int framework = rest.LastIndexOf(" (", StringComparison.Ordinal);
        return (framework > 0 ? rest[..framework] : rest).Trim();
    }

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

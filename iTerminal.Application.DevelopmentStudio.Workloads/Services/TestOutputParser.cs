using System.Text.RegularExpressions;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>Pass, fail and skip counts of one test run.</summary>
public sealed record TestTotals(int Passed, int Failed, int Skipped)
{
    public static readonly TestTotals Empty = new(0, 0, 0);

    public TestTotals Add(TestTotals other) => new(Passed + other.Passed, Failed + other.Failed, Skipped + other.Skipped);

    public int Total => Passed + Failed + Skipped;
}

/// <summary>The outcome of one test a run printed a line for: passed, failed, or ignored (skipped).</summary>
public enum TestCaseOutcome { Passed, Failed, Ignored }

/// <summary>
/// Reads the summary of a test run from its output: VSTest (<c>dotnet test</c>), pytest, Pester and cargo (<c>cargo test</c>).
/// Only summary lines are matched, so a test's own printed text does not count.
/// </summary>
public static partial class TestOutputParser
{
    // cargo test prints one summary per test binary: "test result: ok. 3 passed; 0 failed; 1 ignored; 0 measured; 0 filtered out; finished in 0.00s"
    [GeneratedRegex(@"^test result: \w+\. (\d+) passed; (\d+) failed; (\d+) ignored")]
    private static partial Regex CargoSummary();

    // cargo test prints one line per test that ran: "test module::name ... ok", "... FAILED" or "... ignored".
    [GeneratedRegex(@"^test (.+?) \.\.\. (ok|FAILED|ignored)$")]
    private static partial Regex CargoCase();

    // VSTest: "Passed!  - Failed: 0, Passed: 42, Skipped: 0, Total: 42, Duration: 1 s - Foo.dll"
    [GeneratedRegex(@"^(?:Passed|Failed)!\s*-\s*Failed:\s*(\d+),\s*Passed:\s*(\d+),\s*Skipped:\s*(\d+)")]
    private static partial Regex VsTestSummary();

    // Pester 5: "Tests Passed: 3, Failed: 1, Skipped: 0, NotRun: 0"
    [GeneratedRegex(@"Tests Passed:\s*(\d+),\s*Failed:\s*(\d+),\s*Skipped:\s*(\d+)")]
    private static partial Regex PesterSummary();

    // pytest's closing line: "=== 2 passed, 1 failed, 1 skipped in 0.12s ===" (the "=== " is absent with -q)
    [GeneratedRegex(@"^=*\s*((?:\d+ \w+,?\s*)+)\s+in\s+[\d.]+s")]
    private static partial Regex PytestSummary();

    [GeneratedRegex(@"(\d+) (passed|failed|skipped|error|errors|xfailed|xpassed)")]
    private static partial Regex PytestCount();

    // VSTest's normal verbosity prints one line per test: "  Passed Name [5 ms]", "  Failed Name [12 ms]" or "  Skipped Name" (the duration is optional).
    // The summary line starts with "Passed!" or "Failed!", so the space after the word keeps it out.
    [GeneratedRegex(@"^(Passed|Failed|Skipped) (.+?)\s*(?:\[[^\]]*\])?$")]
    private static partial Regex VsTestCase();

    /// <summary>
    /// Whether a line is a VSTest summary: <c>dotnet test</c> prints one as each test project's run ends, so it marks a finished test project.
    /// </summary>
    public static bool IsVsTestSummary(string line) => VsTestSummary().IsMatch(line.Trim());

    /// <summary>
    /// The outcome of each test a run printed a line for (VSTest or cargo): passed, failed, or ignored (a skipped test). Only lines
    /// printed at normal verbosity carry the names.
    /// </summary>
    public static IReadOnlyDictionary<string, TestCaseOutcome> ParseOutcomes(IEnumerable<string> output)
    {
        var cases = new Dictionary<string, TestCaseOutcome>(StringComparer.Ordinal);
        foreach (string line in output)
        {
            string trimmed = line.Trim();
            var match = VsTestCase().Match(trimmed);
            if (match.Success)
            {
                cases[match.Groups[2].Value] = match.Groups[1].Value switch
                {
                    "Passed" => TestCaseOutcome.Passed,
                    "Failed" => TestCaseOutcome.Failed,
                    _ => TestCaseOutcome.Ignored,
                };
                continue;
            }

            var cargo = CargoCase().Match(trimmed);
            if (cargo.Success)
            {
                cases[cargo.Groups[1].Value] = cargo.Groups[2].Value switch
                {
                    "ok" => TestCaseOutcome.Passed,
                    "FAILED" => TestCaseOutcome.Failed,
                    _ => TestCaseOutcome.Ignored,
                };
            }
        }

        return cases;
    }

    /// <summary>
    /// The outcome of each test a run printed a line for, passed or failed only: an ignored test is left out. See
    /// <see cref="ParseOutcomes"/> for all of them.
    /// </summary>
    public static IReadOnlyDictionary<string, bool> ParseCases(IEnumerable<string> output)
    {
        var cases = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var (name, outcome) in ParseOutcomes(output))
        {
            if (outcome != TestCaseOutcome.Ignored) cases[name] = outcome == TestCaseOutcome.Passed;
        }

        return cases;
    }

    /// <summary>
    /// The totals of a run, from the summary lines of <paramref name="output"/>. A run can print several summaries (one per
    /// test project of a solution), so their counts are added. Returns <see cref="TestTotals.Empty"/> when there is none.
    /// </summary>
    public static TestTotals Parse(IEnumerable<string> output)
    {
        TestTotals totals = TestTotals.Empty;
        foreach (string line in output)
        {
            string trimmed = line.Trim();
            var vs = VsTestSummary().Match(trimmed);
            if (vs.Success)
            {
                totals = totals.Add(new TestTotals(int.Parse(vs.Groups[2].Value), int.Parse(vs.Groups[1].Value), int.Parse(vs.Groups[3].Value)));
                continue;
            }

            var pester = PesterSummary().Match(trimmed);
            if (pester.Success)
            {
                totals = totals.Add(new TestTotals(int.Parse(pester.Groups[1].Value), int.Parse(pester.Groups[2].Value), int.Parse(pester.Groups[3].Value)));
                continue;
            }

            var cargo = CargoSummary().Match(trimmed);
            if (cargo.Success)
            {
                totals = totals.Add(new TestTotals(int.Parse(cargo.Groups[1].Value), int.Parse(cargo.Groups[2].Value), int.Parse(cargo.Groups[3].Value)));
                continue;
            }

            var pytest = PytestSummary().Match(trimmed);
            if (pytest.Success)
            {
                int passed = 0, failed = 0, skipped = 0;
                foreach (GroupCollection count in PytestCount().Matches(pytest.Groups[1].Value).Select(m => m.Groups))
                {
                    int value = int.Parse(count[1].Value);
                    switch (count[2].Value)
                    {
                        case "passed": passed += value; break;
                        case "failed": case "error": case "errors": failed += value; break;
                        case "skipped": skipped += value; break;
                    }
                }

                totals = totals.Add(new TestTotals(passed, failed, skipped));
            }
        }

        return totals;
    }
}

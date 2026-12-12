using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class TestOutputParserTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheVsTestSummaryOfDotnetTest()
    {
        var totals = TestOutputParser.Parse(["Passed!  - Failed: 1, Passed: 4, Skipped: 2, Total: 7, Duration: 1 s - App.Test.dll"]);

        Assert.AreEqual(new TestTotals(4, 1, 2), totals);
        Assert.AreEqual(7, totals.Total);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AddsTheSummariesOfSeveralTestProjects()
    {
        var totals = TestOutputParser.Parse([
            "Passed!  - Failed: 0, Passed: 2, Skipped: 0, Total: 2, Duration: 1 s - A.dll",
            "Failed!  - Failed: 3, Passed: 1, Skipped: 0, Total: 4, Duration: 1 s - B.dll",
        ]);

        Assert.AreEqual(new TestTotals(3, 3, 0), totals);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsThePytestClosingLine()
    {
        var totals = TestOutputParser.Parse([".F.s", "=== 2 passed, 1 failed, 1 skipped in 0.12s ==="]);

        Assert.AreEqual(new TestTotals(2, 1, 1), totals);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsPesterTotals()
    {
        var totals = TestOutputParser.Parse(["Tests Passed: 3, Failed: 1, Skipped: 0, NotRun: 0"]);

        Assert.AreEqual(new TestTotals(3, 1, 0), totals);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IgnoresLinesThatOnlyMentionPassing()
    {
        var totals = TestOutputParser.Parse(["Test Passed: the login works", "3 passed in the cache, nothing more"]);

        Assert.AreEqual(TestTotals.Empty, totals);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsThePassedAndFailedLineOfEachTestAtNormalVerbosity()
    {
        var cases = TestOutputParser.ParseCases([
            "  Passed Login.WorksWithAValidPassword [5 ms]",
            "  Failed Login.RejectsAnEmptyName [< 1 ms]",
            "  Skipped Login.Pending",
            "Passed!  - Failed: 1, Passed: 1, Skipped: 1, Total: 3, Duration: 1 s - App.Test.dll",
        ]);

        Assert.AreEqual(2, cases.Count, "a skipped test and the summary line have no result");
        Assert.IsTrue(cases["Login.WorksWithAValidPassword"]);
        Assert.IsFalse(cases["Login.RejectsAnEmptyName"]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheCargoSummaryOfEachTestBinaryAndAddsThem()
    {
        var totals = TestOutputParser.Parse([
            "running 3 tests",
            "test parse::reads_numbers ... ok",
            "test result: ok. 2 passed; 0 failed; 1 ignored; 0 measured; 0 filtered out; finished in 0.00s",
            "test result: FAILED. 1 passed; 2 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.01s",
        ]);

        Assert.AreEqual(new TestTotals(3, 2, 1), totals);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheCargoOutcomeOfEachTestThatRan()
    {
        var cases = TestOutputParser.ParseCases([
            "test parse::reads_numbers ... ok",
            "test parse::rejects_text ... FAILED",
            "test parse::slow ... ignored",
            "test result: ok. 1 passed; 0 failed; 1 ignored; 0 measured; 0 filtered out; finished in 0.00s",
        ]);

        Assert.AreEqual(2, cases.Count, "an ignored test prints no outcome, so it is not a case");
        Assert.IsTrue(cases["parse::reads_numbers"]);
        Assert.IsFalse(cases["parse::rejects_text"]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheIgnoredTestsAsIgnoredOutcomes()
    {
        var outcomes = TestOutputParser.ParseOutcomes([
            "  Passed Login.WorksWithAValidPassword [5 ms]",
            "  Failed Login.RejectsAnEmptyName [< 1 ms]",
            "  Skipped Login.Pending",
            "test parse::slow ... ignored",
        ]);

        Assert.AreEqual(TestCaseOutcome.Passed, outcomes["Login.WorksWithAValidPassword"]);
        Assert.AreEqual(TestCaseOutcome.Failed, outcomes["Login.RejectsAnEmptyName"]);
        Assert.AreEqual(TestCaseOutcome.Ignored, outcomes["Login.Pending"], "a VSTest skipped line is an ignored test");
        Assert.AreEqual(TestCaseOutcome.Ignored, outcomes["parse::slow"], "a cargo ignored line is an ignored test");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ASummaryLineMarksOneFinishedVsTestProject()
    {
        Assert.IsTrue(TestOutputParser.IsVsTestSummary("Passed!  - Failed: 0, Passed: 2, Skipped: 0, Total: 2, Duration: 1 s - App.Test.dll"));
        Assert.IsTrue(TestOutputParser.IsVsTestSummary("Failed!  - Failed: 1, Passed: 0, Skipped: 0, Total: 1, Duration: 1 s - App.Test.dll"));
        Assert.IsFalse(TestOutputParser.IsVsTestSummary("  Passed App.Test.SumTests.Adds [1 ms]"), "a test's own line is not a project's summary");
        Assert.IsFalse(TestOutputParser.IsVsTestSummary("Test run for /src/App.Test.dll (.NETCoreApp,Version=v11.0)"));
    }
}

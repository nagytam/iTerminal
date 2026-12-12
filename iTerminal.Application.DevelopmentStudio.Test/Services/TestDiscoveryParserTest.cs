using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class TestDiscoveryParserTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheVsTestNamesAfterTheListHeader()
    {
        var names = TestDiscoveryParser.Parse(DevelopmentLanguage.DotNet,
        [
            "Test run for /src/App.Test.dll (.NETCoreApp,Version=v11.0)",
            "The following Tests are available:",
            "    App.Test.SumTests.Adds",
            "    App.Test.SumTests.Subtracts",
            "",
        ]);

        CollectionAssert.AreEqual(new[] { "App.Test.SumTests.Adds", "App.Test.SumTests.Subtracts" }, names.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void KeepsTheNamesOfEverySolutionProject()
    {
        var names = TestDiscoveryParser.Parse(DevelopmentLanguage.DotNet,
        [
            "The following Tests are available:",
            "    A.One.Test",
            "The following Tests are available:",
            "    B.Two.Test",
        ]);

        CollectionAssert.AreEqual(new[] { "A.One.Test", "B.Two.Test" }, names.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnotherLanguageHasNoNames()
    {
        Assert.AreEqual(0, TestDiscoveryParser.Parse(DevelopmentLanguage.Python, ["tests/test_tool.py::test_adds"]).Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheCargoTestNamesAndLeavesOutTheBenchmarks()
    {
        var names = TestDiscoveryParser.Parse(DevelopmentLanguage.Rust, [
            "     Running unittests src/lib.rs (target/debug/deps/app-1a2b.exe)",
            "parse::reads_numbers: test",
            "parse::rejects_text: test",
            "bench_sum: bench",
            "",
            "2 tests, 1 benchmarks",
        ]);

        CollectionAssert.AreEqual(new[] { "parse::reads_numbers", "parse::rejects_text" }, names.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SplitsASolutionListingIntoItsTestRuns()
    {
        var runs = TestDiscoveryParser.ParseRuns(DevelopmentLanguage.DotNet,
        [
            @"Test run for C:\src\A.Test\bin\Debug\net11.0\A Tests.dll (.NETCoreApp,Version=v11.0)",
            "The following Tests are available:",
            "    A.One.Test",
            "Test run for /src/B.Test/bin/Debug/net11.0/B.Test.dll (.NETCoreApp,Version=v11.0)",
            "The following Tests are available:",
            "    B.Two.Test",
            "    B.Three.Test",
            "",
            "Total tests: 3",
        ]);

        Assert.AreEqual(2, runs.Count);
        Assert.AreEqual(@"C:\src\A.Test\bin\Debug\net11.0\A Tests.dll", runs[0].Assembly, "a path with a space keeps the whole path");
        CollectionAssert.AreEqual(new[] { "A.One.Test" }, runs[0].Names.ToArray());
        Assert.AreEqual("/src/B.Test/bin/Debug/net11.0/B.Test.dll", runs[1].Assembly);
        CollectionAssert.AreEqual(new[] { "B.Two.Test", "B.Three.Test" }, runs[1].Names.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnotherLanguageHasNoRuns()
    {
        Assert.AreEqual(0, TestDiscoveryParser.ParseRuns(DevelopmentLanguage.Rust, ["parse::reads_numbers: test"]).Count);
    }
}

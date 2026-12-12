using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.PowerShell;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.PowerShell;

[TestClass]
public class PowerShellToolchainTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void PowerShellRunsAndTestsButOffersNoDebugger()
    {
        var script = new DevelopmentProject("tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/tool.ps1");
        var toolchain = new PowerShellToolchain();

        CollectionAssert.AreEqual(new[] { "-NoProfile", "-File", "/src/tool.ps1" }, toolchain.Run(script)!.Arguments.ToArray());
        Assert.IsNull(toolchain.PlanDebug(script, null, debugTests: false));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void BuildRunsTheParserOnPwsh()
    {
        var script = new DevelopmentProject("tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/tool.ps1");

        Assert.AreEqual("pwsh", new PowerShellToolchain().Build(script)!.FileName);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void BuildReportsEachSyntaxErrorInTheBuildDiagnosticShape()
    {
        var script = new DevelopmentProject("tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/tool.ps1");

        string command = new PowerShellToolchain().Build(script)!.Arguments.Last();

        // The format string in the script is the shape BuildDiagnosticParser reads, so a syntax error lands in the Errors list.
        StringAssert.Contains(command, "'{0}({1},{2}): error PowerShell: {3}'");
        var diagnostic = BuildDiagnosticParser.Parse("/src/tool.ps1(3,5): error PowerShell: Missing closing '}' in statement block.");
        Assert.IsNotNull(diagnostic);
        Assert.IsTrue(diagnostic.IsError);
        Assert.AreEqual("/src/tool.ps1", diagnostic.File);
        Assert.AreEqual(3, diagnostic.Line);
        Assert.AreEqual(5, diagnostic.Column);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnalysisRunsScriptAnalyzerOnPwshAndQuotesThePath()
    {
        var script = new DevelopmentProject("Bob's tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/Bob's tool.ps1");

        ProcessCommand command = new PowerShellToolchain().Analyze(script)!;

        Assert.AreEqual("pwsh", command.FileName);
        string text = command.Arguments.Last();
        StringAssert.Contains(text, "Invoke-ScriptAnalyzer -Path ([WildcardPattern]::Escape('/src/Bob''s tool.ps1')) -Severity Error,ParseError,Warning");
        StringAssert.Contains(text, "Install-Module PSScriptAnalyzer");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TypographicSingleQuotesInAPathAreDoubled()
    {
        // PowerShell ends a quoted string at U+2019 as well, so a name holding one must have it doubled too.
        var script = new DevelopmentProject("x’y.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/x’y.ps1");

        string text = new PowerShellToolchain().Analyze(script)!.Arguments.Last();

        StringAssert.Contains(text, "'/src/x’’y.ps1'");
    }
}

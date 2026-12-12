using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class BuildDiagnosticParserTest
{
    [TestMethod]
    public void AnMSBuildCompilerErrorGivesItsFilePositionCodeAndMessage()
    {
        var diagnostic = BuildDiagnosticParser.Parse("/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]");

        Assert.IsNotNull(diagnostic);
        Assert.IsTrue(diagnostic.IsError);
        Assert.AreEqual("/src/App/Program.cs", diagnostic.File);
        Assert.AreEqual(3, diagnostic.Line);
        Assert.AreEqual(5, diagnostic.Column);
        Assert.AreEqual("CS1002: ; expected", diagnostic.Message, "the project in brackets is not part of the message");
    }

    [TestMethod]
    public void AnMSBuildWarningIsNotAnError()
    {
        var diagnostic = BuildDiagnosticParser.Parse("/src/Program.cs(5,9): warning CS0168: The variable 'x' is declared but never used [/src/App.csproj]");

        Assert.IsNotNull(diagnostic);
        Assert.IsFalse(diagnostic.IsError);
        Assert.AreEqual("CS0168: The variable 'x' is declared but never used", diagnostic.Message);
    }

    [TestMethod]
    public void ALinterFindingIsAWarningWithItsRuleCodeInFrontOfTheMessage()
    {
        var diagnostic = BuildDiagnosticParser.Parse("/src/tool.py:3:8: F401 [*] `os` imported but unused");

        Assert.IsNotNull(diagnostic);
        Assert.IsFalse(diagnostic.IsError);
        Assert.AreEqual("/src/tool.py", diagnostic.File);
        Assert.AreEqual(3, diagnostic.Line);
        Assert.AreEqual(8, diagnostic.Column);
        Assert.AreEqual("F401 [*] `os` imported but unused", diagnostic.Message);
    }

    [TestMethod]
    public void ATestFailureAndALinterSummaryAreNotDiagnostics()
    {
        foreach (string line in new[] { "/src/test_tool.py:12: AssertionError", "Found 1 error.", "[*] 1 fixable with the --fix option." })
        {
            Assert.IsNull(BuildDiagnosticParser.Parse(line), $"'{line}' is not a diagnostic");
        }
    }

    [TestMethod]
    public void AWindowsPathWithoutAColumnKeepsItsDriveLetter()
    {
        var diagnostic = BuildDiagnosticParser.Parse(@"C:\src\Program.cs(7): error CS1002: ; expected");

        Assert.IsNotNull(diagnostic);
        Assert.AreEqual(@"C:\src\Program.cs", diagnostic.File);
        Assert.AreEqual(7, diagnostic.Line);
        Assert.AreEqual(0, diagnostic.Column, "no column was printed");
    }

    [TestMethod]
    public void AJavacStyleErrorIsRead()
    {
        var diagnostic = BuildDiagnosticParser.Parse("Main.java:3: error: ';' expected");

        Assert.IsNotNull(diagnostic);
        Assert.IsTrue(diagnostic.IsError);
        Assert.AreEqual("Main.java", diagnostic.File);
        Assert.AreEqual(3, diagnostic.Line);
        Assert.AreEqual("';' expected", diagnostic.Message);
    }

    [TestMethod]
    public void AGccStyleErrorWithAColumnAndAFatalErrorAreRead()
    {
        var error = BuildDiagnosticParser.Parse("src/x.c:10:5: error: 'foo' undeclared");
        var fatal = BuildDiagnosticParser.Parse("x.h:1:10: fatal error: missing.h: No such file");

        Assert.IsNotNull(error);
        Assert.AreEqual(5, error.Column);
        Assert.AreEqual("'foo' undeclared", error.Message);
        Assert.IsNotNull(fatal);
        Assert.IsTrue(fatal.IsError);
        Assert.AreEqual("missing.h: No such file", fatal.Message);
    }

    [TestMethod]
    public void AGccStyleWarningIsNotAnError()
    {
        var diagnostic = BuildDiagnosticParser.Parse("lib/a.c:4:2: warning: unused variable");

        Assert.IsNotNull(diagnostic);
        Assert.IsFalse(diagnostic.IsError);
    }

    [TestMethod]
    public void TheTextIsTheLineAsItWasPrintedWithoutItsIndent()
    {
        var diagnostic = BuildDiagnosticParser.Parse("    /src/Program.cs(1,1): error CS0001: boom");

        Assert.IsNotNull(diagnostic);
        Assert.AreEqual("/src/Program.cs(1,1): error CS0001: boom", diagnostic.Text);
    }

    [TestMethod]
    public void LinesThatAreNotDiagnosticsGiveNull()
    {
        string[] lines =
        [
            "Build succeeded.",
            "    0 Error(s)",
            "Time Elapsed 00:00:01.23",
            "Failed App.Test.Foo [12 ms]",
            "Error: something went wrong",
            "$ dotnet build",
            "",
            "   ",
        ];

        foreach (string line in lines)
        {
            Assert.IsNull(BuildDiagnosticParser.Parse(line), $"'{line}' is not a diagnostic");
        }
    }

    [TestMethod]
    public void AProjectThatFinishesBuildingIsReportedByItsName()
    {
        Assert.AreEqual("App", BuildDiagnosticParser.ProjectBuilt("  App -> /src/App/bin/Debug/net11.0/App.dll"));
        Assert.AreEqual("App.Test", BuildDiagnosticParser.ProjectBuilt("  App.Test -> C:\\src\\App.Test\\bin\\Debug\\net11.0\\App.Test.dll"));
    }

    [TestMethod]
    public void OnlyAProjectOutputLineCountsAsAProjectBuilt()
    {
        string[] lines =
        [
            "Build succeeded.",
            "/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]",
            "  Restored /src/App/App.csproj (in 2 ms).",
            "  App -> /src/App/bin/Debug/net11.0/App.pdb",
        ];

        foreach (string line in lines)
        {
            Assert.IsNull(BuildDiagnosticParser.ProjectBuilt(line), $"'{line}' does not report a built project");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ARustcOrCargoShortErrorNamesItsCodeAndItsPosition()
    {
        var error = BuildDiagnosticParser.Parse("src/main.rs:3:5: error[E0425]: cannot find value `x` in this scope");

        Assert.IsNotNull(error);
        Assert.IsTrue(error.IsError);
        Assert.AreEqual("src/main.rs", error.File);
        Assert.AreEqual(3, error.Line);
        Assert.AreEqual(5, error.Column);
        Assert.AreEqual("cannot find value `x` in this scope", error.Message);

        var warning = BuildDiagnosticParser.Parse("src/lib.rs:7:9: warning: unused variable: `y`");
        Assert.IsNotNull(warning);
        Assert.IsFalse(warning.IsError);
    }
}

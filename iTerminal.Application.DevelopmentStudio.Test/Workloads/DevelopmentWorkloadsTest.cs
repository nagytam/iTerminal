using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet;
using iTerminal.Application.DevelopmentStudio.Workloads.Java;
using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads;

[TestClass]
public class DevelopmentWorkloadsTest
{
    private static readonly DevelopmentWorkloads Registry = new();

    [Timeout(60_000)]
    [TestMethod]
    public void DotnetBuildTestCleanAndRunUseTheDotnetCli()
    {
        var project = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App/App.csproj");
        var toolchain = Registry.ToolchainFor(project);

        CollectionAssert.AreEqual(new[] { "build", "/src/App/App.csproj", "-c", "Debug" }, toolchain.Build(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "test", "/src/App/App.csproj", "--logger", "console;verbosity=normal", "-c", "Debug" }, toolchain.Test(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "clean", "/src/App/App.csproj", "-c", "Debug" }, toolchain.Clean(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "run", "--project", "/src/App/App.csproj", "-c", "Debug" }, toolchain.Run(project)!.Arguments.ToArray());
        Assert.AreEqual(Path.GetDirectoryName("/src/App/App.csproj"), toolchain.Build(project)!.WorkingDirectory);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReleaseConfigurationBuildsAndRunsInReleaseAndHasNoDebugger()
    {
        var project = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App/App.csproj");
        var toolchain = new DotNetToolchain { Configuration = BuildConfiguration.Release };

        CollectionAssert.AreEqual(new[] { "build", "/src/App/App.csproj", "-c", "Release" }, toolchain.Build(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "run", "--project", "/src/App/App.csproj", "-c", "Release" }, toolchain.Run(project)!.Arguments.ToArray());
        Assert.IsNull(toolchain.PlanDebug(project, "/src/App/bin/Release/net11.0/App.dll", debugTests: false), "debugging is disabled in Release");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DotnetRestoreTakesTheConfigurationAsAPropertyBecauseRestoreHasNoConfigurationSwitch()
    {
        var project = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App/App.csproj");

        CollectionAssert.AreEqual(new[] { "restore", "/src/App/App.csproj", "-p:Configuration=Debug" }, Registry.ToolchainFor(project).Restore(project)?.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "restore", "/src/App/App.csproj", "-p:Configuration=Release" }, new DotNetToolchain { Configuration = BuildConfiguration.Release }.Restore(project).Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DotnetListsTheTestsOfTheBuildWithoutBuildingAgain()
    {
        var project = new DevelopmentProject("App.Test", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App.Test/App.Test.csproj", IsTest: true);

        CollectionAssert.AreEqual(new[] { "test", "/src/App.Test/App.Test.csproj", "--no-build", "--list-tests", "-c", "Debug" }, Registry.ToolchainFor(project).ListTests(project)!.Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheBackgroundBuildAndTestReuseTheRestoreAndTheBuild()
    {
        var solution = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, "/src/App.slnx");
        var toolchain = Registry.ToolchainFor(solution);

        CollectionAssert.AreEqual(new[] { "build", "/src/App.slnx", "--no-restore", "-p:BuildsInstaller=false", "-c", "Debug" }, toolchain.BuildAfterRestore(solution)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "test", "/src/App.slnx", "--no-build", "--no-restore", "--logger", "console;verbosity=normal", "-c", "Debug" }, toolchain.TestAfterBuild(solution)!.Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ASolutionCannotBeRun()
    {
        var solution = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, "/src/App.slnx");

        Assert.IsNull(Registry.ToolchainFor(solution).Run(solution));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PythonRunsTestsWithPytestAndDebugsThroughDebugpy()
    {
        var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/tool.py");
        var test = new DevelopmentProject("test_tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/test_tool.py", IsTest: true);
        var toolchain = Registry.ToolchainFor(script);

        CollectionAssert.AreEqual(new[] { "-m", "pytest", "-q", "/src/test_tool.py" }, toolchain.Test(test)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "/src/tool.py" }, toolchain.Run(script)!.Arguments.ToArray());

        var plan = toolchain.PlanDebug(script, null, debugTests: false)!;
        CollectionAssert.AreEqual(new[] { "-m", "debugpy.adapter" }, plan.Arguments.ToArray());
        Assert.AreEqual("/src/tool.py", plan.Launch["program"]!.GetValue<string>());
        Assert.AreEqual("launch", plan.Launch["request"]!.GetValue<string>());

        var testPlan = toolchain.PlanDebug(test, null, debugTests: true)!;
        Assert.AreEqual("pytest", testPlan.Launch["module"]!.GetValue<string>());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DotnetDebugLaunchesTheBuiltAssemblyWithNetcoredbg()
    {
        var project = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App/App.csproj");

        var plan = Registry.ToolchainFor(project).PlanDebug(project, "/src/App/bin/Debug/net11.0/App.dll", debugTests: false)!;

        Assert.AreEqual("netcoredbg", plan.FileName);
        CollectionAssert.AreEqual(new[] { "--interpreter=vscode" }, plan.Arguments.ToArray());
        Assert.AreEqual("coreclr", plan.Launch["type"]!.GetValue<string>());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DotnetAnalysisBuildsTheSolutionWithTheAnalyzersOnAndNoIncrementalBuild()
    {
        var solution = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, "/src/App.slnx");
        var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/tool.py");

        var command = Registry.ToolchainFor(solution).Analyze(solution)!;

        // --no-incremental: an up-to-date build runs no analyzer, so it would report nothing.
        CollectionAssert.AreEqual(new[] { "build", "/src/App.slnx", "--no-incremental", "-p:EnforceCodeStyleInBuild=true", "-p:AnalysisLevel=latest-recommended", "-c", "Debug" }, command.Arguments.ToArray());
        Assert.IsTrue(Registry.ToolchainFor(script).Analyze(script)!.Arguments.Contains("ruff"), "Python is analysed by ruff");
        var powershell = new DevelopmentProject("tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/tool.ps1");
        Assert.IsNotNull(Registry.ToolchainFor(powershell).Analyze(powershell), "PowerShell is analysed by PSScriptAnalyzer");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DotnetCoverageRunsTheTestsUnderCoverletIntoTheResultsFolder()
    {
        var project = new DevelopmentProject("App.Test", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App.Test/App.Test.csproj", IsTest: true);

        var command = Registry.ToolchainFor(project).Coverage(project, "/tmp/results").Single();

        CollectionAssert.AreEqual(new[] { "test", "/src/App.Test/App.Test.csproj", "--collect:XPlat Code Coverage", "--results-directory", "/tmp/results", "-c", "Debug" }, command.Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PythonCoverageRunsThenWritesACoberturaReport()
    {
        var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/tool.py");

        var commands = Registry.ToolchainFor(script).Coverage(script, "/tmp/results");

        CollectionAssert.Contains(commands[0].Arguments.ToList(), "run");
        CollectionAssert.AreEqual(new[] { "-m", "coverage", "xml", "--data-file=" + Path.Combine("/tmp/results", ".coverage"), "-o", Path.Combine("/tmp/results", "coverage.xml") }, commands[1].Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OnlyDotnetAndPythonMeasureCoverageAndOnlyPythonProfiles()
    {
        var powershell = new DevelopmentProject("tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/tool.ps1");
        var java = new DevelopmentProject("Main.java", DevelopmentLanguage.Java, DevelopmentProjectKind.Script, "/src/Main.java");
        var python = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/tool.py");

        Assert.AreEqual(0, Registry.ToolchainFor(powershell).Coverage(powershell, "/tmp/r").Count);
        Assert.AreEqual(0, Registry.ToolchainFor(java).Coverage(java, "/tmp/r").Count);
        Assert.IsNull(Registry.ToolchainFor(powershell).Profile(powershell, "/tmp/p.prof"));
        Assert.AreEqual("-m", Registry.ToolchainFor(python).Profile(python, "/tmp/p.prof")?.Arguments[0]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void JavaBuildsAndTestsWithMavenAndRunsASourceFile()
    {
        var module = new DevelopmentProject("svc", DevelopmentLanguage.Java, DevelopmentProjectKind.JavaProject, "/src/svc/pom.xml");
        var file = new DevelopmentProject("Main.java", DevelopmentLanguage.Java, DevelopmentProjectKind.Script, "/src/Main.java");
        var toolchain = Registry.ToolchainFor(module);

        Assert.AreEqual("mvn", toolchain.Build(module)!.FileName);
        CollectionAssert.AreEqual(new[] { "-B", "test" }, toolchain.Test(module)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "/src/Main.java" }, Registry.ToolchainFor(file).Run(file)!.Arguments.ToArray());
        Assert.AreEqual("javac", Registry.ToolchainFor(file).Build(file)!.FileName);
        Assert.IsNull(Registry.ToolchainFor(file).Test(file), "a single Java file has no test command");
        Assert.IsNull(toolchain.PlanDebug(module, null, debugTests: false), "Java debugging needs the java-debug adapter, which is not offered");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void JavaInAGradleModuleUsesTheWrapperWhenThereIsOne()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"JavaGradle_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            string wrapper = Path.Combine(folder, OperatingSystem.IsWindows() ? "gradlew.bat" : "gradlew");
            File.WriteAllText(wrapper, "#!/bin/sh\n");
            var module = new DevelopmentProject("app", DevelopmentLanguage.Java, DevelopmentProjectKind.JavaProject, Path.Combine(folder, "build.gradle"));

            Assert.AreEqual(wrapper, Registry.ToolchainFor(module).Test(module)!.FileName);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}

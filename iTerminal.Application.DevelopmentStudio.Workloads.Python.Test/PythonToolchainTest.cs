using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Python;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.Python;

[TestClass]
public class PythonToolchainTest : WorkloadTestBase
{
    [Timeout(60_000)]
    [TestMethod]
    public void EveryCommandRunsWithTheInterpreterOfTheProjectsEnvironment()
    {
        string root = CreateFolder("py");
        string environment = Path.Combine(root, ".venv");
        Directory.CreateDirectory(Path.GetDirectoryName(PythonEnvironment.InterpreterOf(environment))!);
        File.WriteAllText(Path.Combine(environment, PythonEnvironment.ConfigFileName), string.Empty);
        File.WriteAllText(PythonEnvironment.InterpreterOf(environment), string.Empty);
        string script = Path.Combine(root, "tool.py");
        var project = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, script);
        var toolchain = new PythonToolchain { Interpreter = "python-base" };
        string venvPython = PythonEnvironment.InterpreterOf(environment);

        Assert.AreEqual(venvPython, toolchain.Build(project).FileName);
        Assert.AreEqual(venvPython, toolchain.Run(project).FileName);
        Assert.AreEqual(venvPython, toolchain.Test(project).FileName);
        Assert.AreEqual(venvPython, toolchain.Coverage(project, Path.Combine(root, "results"))[0].FileName);
        Assert.AreEqual(venvPython, toolchain.Profile(project, Path.Combine(root, "p.prof"))!.FileName);
        Assert.AreEqual(venvPython, toolchain.Analyze(project).FileName);
        Assert.AreEqual(environment, toolchain.Run(project).Environment!["VIRTUAL_ENV"]);
        Assert.AreEqual(root, toolchain.Run(project).WorkingDirectory);
        Assert.AreEqual(venvPython, toolchain.PlanDebug(project, null, debugTests: false)!.FileName);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnalysisRunsRuffOnTheItemWithoutWritingACache()
    {
        var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/tool.py");

        var command = new PythonToolchain { Interpreter = "python-base" }.Analyze(script);

        CollectionAssert.AreEqual(new[] { "-m", "ruff", "check", "--no-cache", "--output-format", "concise", "/src/tool.py" }, command.Arguments.ToArray());
    }
}

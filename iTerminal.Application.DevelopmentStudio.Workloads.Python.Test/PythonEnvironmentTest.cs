using iTerminal.Application.DevelopmentStudio.Workloads.Python;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.Python;

[TestClass]
public class PythonEnvironmentTest : WorkloadTestBase
{
    /// <summary>Makes a virtual environment named <paramref name="name"/> in <paramref name="parent"/>: its <c>pyvenv.cfg</c> and its interpreter.</summary>
    private static string MakeEnvironment(string parent, string name)
    {
        string environment = Path.Combine(parent, name);
        string interpreter = PythonEnvironment.InterpreterOf(environment);
        Directory.CreateDirectory(Path.GetDirectoryName(interpreter)!);
        File.WriteAllText(Path.Combine(environment, PythonEnvironment.ConfigFileName), "home = /usr/bin" + Environment.NewLine);
        File.WriteAllText(interpreter, string.Empty);
        return environment;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AProjectUsesTheVirtualEnvironmentInItsOwnFolderOrAboveIt()
    {
        string root = CreateFolder("py");
        string environment = MakeEnvironment(root, ".venv");
        string project = Path.Combine(root, "app", "tools");
        Directory.CreateDirectory(project);

        PythonInterpreter interpreter = PythonEnvironment.Resolve(project, "python3");

        Assert.AreEqual(PythonEnvironment.InterpreterOf(environment), interpreter.FileName);
        Assert.IsNotNull(interpreter.Variables);
        Assert.AreEqual(environment, interpreter.Variables["VIRTUAL_ENV"]);
        StringAssert.StartsWith(interpreter.Variables["PATH"], Path.GetDirectoryName(PythonEnvironment.InterpreterOf(environment))!);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFolderWithAnInterpreterButNoConfigFileIsNotAnEnvironment()
    {
        string root = CreateFolder("py");
        // A .venv folder with an interpreter but no pyvenv.cfg is not an environment: it was not made by python -m venv.
        string impostor = Path.Combine(root, ".venv");
        Directory.CreateDirectory(Path.GetDirectoryName(PythonEnvironment.InterpreterOf(impostor))!);
        File.WriteAllText(PythonEnvironment.InterpreterOf(impostor), string.Empty);

        PythonInterpreter interpreter = PythonEnvironment.Resolve(root, "python3", virtualEnvironment: null);

        Assert.AreEqual("python3", interpreter.FileName);
        Assert.IsNull(interpreter.Variables);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnEnvironmentFarAboveTheProjectIsNotUsed()
    {
        string root = CreateFolder("py");
        MakeEnvironment(root, ".venv");
        // From the project's folder, the search goes up MaxAncestors folders: the root is one level beyond that.
        string project = Path.Combine(root, "a", "b", "c", "d");
        Directory.CreateDirectory(project);

        Assert.IsNull(PythonEnvironment.FindEnvironment(project));
        Assert.AreEqual("python3", PythonEnvironment.Resolve(project, "python3", virtualEnvironment: null).FileName);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnEnvironmentOfAnyNameIsUsedWhenVirtualEnvNamesIt()
    {
        string root = CreateFolder("py");
        string environment = MakeEnvironment(root, "sandbox-3.14");

        PythonInterpreter interpreter = PythonEnvironment.Resolve(root, "python3", virtualEnvironment: environment);

        Assert.AreEqual(PythonEnvironment.InterpreterOf(environment), interpreter.FileName);
        Assert.AreEqual(environment, interpreter.Variables!["VIRTUAL_ENV"]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnEnvironmentInTheProjectsTreeBeatsTheOneNamedByVirtualEnv()
    {
        string root = CreateFolder("py");
        string nearby = MakeEnvironment(root, "venv");
        string other = MakeEnvironment(CreateFolder("other"), "elsewhere");

        PythonInterpreter interpreter = PythonEnvironment.Resolve(root, "python3", virtualEnvironment: other);

        Assert.AreEqual(PythonEnvironment.InterpreterOf(nearby), interpreter.FileName);
    }
}

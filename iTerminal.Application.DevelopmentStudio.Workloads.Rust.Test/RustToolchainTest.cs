using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.Rust;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.Rust;

[TestClass]
public class RustToolchainTest : WorkloadTestBase
{
    private static string Exe(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    private static DevelopmentProject Package(string folder) =>
        new("app", DevelopmentLanguage.Rust, DevelopmentProjectKind.CargoPackage, Path.Combine(folder, "Cargo.toml"));

    [TestMethod]
    public void ACargoPackageIsBuiltRunTestedCleanedAndAnalysedWithCargo()
    {
        string folder = CreateFolder("RustPackage");
        var project = Package(folder);
        var toolchain = new RustToolchain();

        ProcessCommand build = toolchain.Build(project)!;
        Assert.AreEqual("cargo", build.FileName, "the cargo on the PATH");
        Assert.AreEqual(folder, build.WorkingDirectory, "cargo finds the package from its folder");
        CollectionAssert.AreEqual(new[] { "build", "--message-format=short" }, build.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "run", "--message-format=short" }, toolchain.Run(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "test", "--message-format=short" }, toolchain.Test(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "test", "--", "--list" }, toolchain.ListTests(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "clean" }, toolchain.Clean(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "clippy", "--message-format=short" }, toolchain.Analyze(project)!.Arguments.ToArray());
        Assert.AreEqual(0, toolchain.CacheFolders(project).Count, "a package is cleaned by cargo, not by deleting folders");
    }

    [TestMethod]
    public void ReleaseBuildsAndRunsWithTheReleaseProfile()
    {
        string folder = CreateFolder("RustRelease");
        var project = Package(folder);
        var toolchain = new RustToolchain { Release = true };

        CollectionAssert.AreEqual(new[] { "build", "--release", "--message-format=short" }, toolchain.Build(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "test", "--release", "--message-format=short" }, toolchain.Test(project)!.Arguments.ToArray());
        CollectionAssert.AreEqual(new[] { "test", "--release", "--", "--list" }, toolchain.ListTests(project)!.Arguments.ToArray());
        string binary = Path.Combine(folder, "target", "release", Exe("app"));
        Assert.AreEqual(binary, toolchain.PlanDebug(project, binary, debugTests: false)!.Launch["program"]!.GetValue<string>(), "a release build is debugged from its binary");
    }

    [TestMethod]
    public void CoverageIsMeasuredWithLlvmCovIntoACoberturaReport()
    {
        string folder = CreateFolder("RustCoverage");
        string results = CreateFolder("RustResults");

        IReadOnlyList<ProcessCommand> commands = new RustToolchain().Coverage(Package(folder), results);

        ProcessCommand command = commands.Single();
        CollectionAssert.AreEqual(new[] { "llvm-cov", "--cobertura", "--output-path", Path.Combine(results, "coverage.cobertura.xml") }, command.Arguments.ToArray());
        Assert.AreEqual(folder, command.WorkingDirectory);
    }

    [TestMethod]
    public void ASingleFileCompilesWithRustcIntoItsCacheFolderAndRunsTheBinary()
    {
        string folder = CreateFolder("RustScript");
        string main = Path.Combine(folder, "main.rs");
        File.WriteAllText(main, "fn main() { println!(\"hi\"); }\n");
        var file = new DevelopmentProject("main.rs", DevelopmentLanguage.Rust, DevelopmentProjectKind.Script, main);
        var toolchain = new RustToolchain();
        string cache = Path.Combine(folder, RustToolchain.ScriptFolderName);
        string binary = Path.Combine(cache, Exe("main"));

        ProcessCommand build = toolchain.Build(file)!;
        Assert.AreEqual("rustc", build.FileName);
        CollectionAssert.AreEqual(new[] { "--edition", "2024", "-g", "-o", binary, main }, build.Arguments.ToArray());
        Assert.IsTrue(Directory.Exists(cache), "rustc does not make its output folder, so the build does");
        CollectionAssert.AreEqual(new[] { cache }, toolchain.CacheFolders(file).ToArray(), "the cache folder is what clean deletes");

        ProcessCommand run = toolchain.Run(file)!;
        Assert.AreEqual(binary, run.FileName, "rustc cannot compile and run in one command, so the run starts the binary of the last build");
        Assert.AreEqual(0, run.Arguments.Count);

        Assert.IsNull(toolchain.Test(file), "a single file has no test run here");
        Assert.IsNull(toolchain.Analyze(file));
        Assert.IsNull(toolchain.Clean(file), "a single file is cleaned by deleting its cache folder");
        Assert.AreEqual(0, toolchain.Coverage(file, folder).Count);
    }

    [TestMethod]
    public void TheBinaryOfTheLastBuildIsFoundForAPackageAndAFile()
    {
        string folder = CreateFolder("RustBinary");
        File.WriteAllText(Path.Combine(folder, "Cargo.toml"), "[package]\nname = \"app\"\nversion = \"0.1.0\"\n");
        var project = Package(folder);
        var toolchain = new RustToolchain();
        string binary = Path.Combine(folder, "target", "debug", Exe("app"));

        Assert.IsNull(toolchain.FindBuiltAssembly(project), "nothing is built yet");
        Directory.CreateDirectory(Path.GetDirectoryName(binary)!);
        File.WriteAllText(binary, string.Empty);
        Assert.AreEqual(binary, toolchain.FindBuiltAssembly(project));
    }

    [TestMethod]
    public void AWorkspaceMemberFindsTheBinaryInTheWorkspaceTargetFolder()
    {
        string root = CreateFolder("RustWorkspace");
        File.WriteAllText(Path.Combine(root, "Cargo.toml"), "[workspace]\nmembers = [\"tool\"]\n");
        string member = Path.Combine(root, "tool");
        Directory.CreateDirectory(member);
        File.WriteAllText(Path.Combine(member, "Cargo.toml"), "[package]\nname = \"tool\"\n\n[[bin]]\nname = \"run-tool\"\npath = \"main.rs\"\n");
        string binary = Path.Combine(root, "target", "debug", Exe("run-tool"));
        Directory.CreateDirectory(Path.GetDirectoryName(binary)!);
        File.WriteAllText(binary, string.Empty);

        Assert.AreEqual(binary, new RustToolchain().FindBuiltAssembly(Package(member)), "the first [[bin]] name, found in the workspace's target folder");
    }

    [TestMethod]
    public void TheDebuggerStartsTheBinaryUnderLldbDap()
    {
        string folder = CreateFolder("RustDebug");
        var project = Package(folder);
        var toolchain = new RustToolchain();
        const string binary = "/src/app/target/debug/app";

        DebugPlan plan = toolchain.PlanDebug(project, binary, debugTests: false)!;
        Assert.AreEqual("lldb-dap", plan.FileName);
        CollectionAssert.AreEqual(Array.Empty<string>(), plan.Arguments.ToArray());
        Assert.AreEqual(binary, plan.Launch["program"]!.GetValue<string>());
        Assert.AreEqual("launch", plan.Launch["request"]!.GetValue<string>());
        Assert.AreEqual(folder, plan.Launch["cwd"]!.GetValue<string>());

        Assert.IsNull(toolchain.PlanDebug(project, binary, debugTests: true), "a test run has no debugger here");
        Assert.IsNull(toolchain.PlanDebug(project, null, debugTests: false), "without a built binary there is nothing to start");
    }

    [TestMethod]
    public void TheWorkloadIsRustAndChoosesTheReleaseProfileFromTheSettings()
    {
        var workload = new RustWorkload();
        Assert.AreEqual(DevelopmentLanguage.Rust, workload.Language);
        Assert.AreEqual("Rust", workload.Label);

        var project = new DevelopmentProject("app", DevelopmentLanguage.Rust, DevelopmentProjectKind.CargoPackage, "/src/app/Cargo.toml");
        CollectionAssert.AreEqual(new[] { "build", "--release", "--message-format=short" },
            workload.CreateToolchain(new WorkloadSettings(Configuration: BuildConfiguration.Release)).Build(project)!.Arguments.ToArray());
    }
}

using iTerminal.DevelopmentStudio.Model;
using iTerminal.DevelopmentStudio.Workloads.PowerShell;

namespace iTerminal.DevelopmentStudio.Test.Workloads.PowerShell;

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
}

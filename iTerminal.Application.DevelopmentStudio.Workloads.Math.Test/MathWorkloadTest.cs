using iTerminal.Application.DevelopmentStudio.Workloads.Math;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Test;

[TestClass]
public class MathWorkloadTest
{
    [TestMethod]
    public void TheWorkload_IsLabelledMath_AndItsToolchainRunsNothing()
    {
        var workload = new MathWorkload();
        IDevelopmentToolchain toolchain = workload.CreateToolchain(WorkloadSettings.Default);

        Assert.AreEqual(DevelopmentLanguage.Math, workload.Language);
        Assert.AreEqual("Math", workload.Label);
        Assert.AreEqual(DevelopmentLanguage.Math, toolchain.Language);
        Assert.IsNull(toolchain.Build(null!));
        Assert.IsNull(toolchain.Run(null!));
        Assert.IsNull(toolchain.Test(null!));
        Assert.IsNull(toolchain.Clean(null!));
        Assert.IsNull(toolchain.PlanDebug(null!, null, debugTests: false));
    }
}

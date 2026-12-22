using iTerminal.Application.Services.SystemInfo;

namespace iTerminal.Core.Test.Services.SystemInfo;

/// <summary>The macOS probes call sysctl and the Mach host calls, so they run on a Mac only; elsewhere the test is inconclusive.</summary>
[TestClass]
public class MacOsSystemProbesTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void TheProcessorAndMemoryAreReadFromTheKernel()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Assert.Inconclusive("The macOS probes run on macOS only.");
        }

        var probes = new MacOsSystemProbes();

        Assert.IsFalse(string.IsNullOrWhiteSpace(probes.CpuModel()));
        Assert.IsTrue(probes.ReadCpuTicks().Total > 0);
        var memory = probes.ReadMemory();
        Assert.IsTrue(memory.TotalBytes > 0);
        Assert.IsTrue(memory.AvailableBytes <= memory.TotalBytes);
    }

    [TestMethod]
    public void TheFactoryAnswersAProbeForThisSystem()
    {
        Assert.IsNotNull(new SystemProbeFactory().Create());
    }
}

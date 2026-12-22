using iConsole.Inputs;
using iConsole.Inputs.Posix.Extensions;
using iConsole.Inputs.Posix.Jobs;
using iConsole.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace iConsole.Inputs.Posix.Test;

[TestClass]
public class PosixInputExtensionsTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void AddPosixTerminalInput_ReturnsOriginalServiceCollection()
    {
        ServiceCollection services = [];

        IServiceCollection result = services.AddPosixTerminalInput();

        Assert.AreSame(services, result);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AddPosixTerminalInput_RegistersPosixInputServicesOnlyOnLinuxAndMacOS()
    {
        ServiceCollection services = [];

        services.AddPosixTerminalInput();

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            Assert.IsTrue(services.Any(service => service.ServiceType == typeof(PosixTerminalInputPublisherJob)));
            Assert.IsTrue(services.Any(service => service.ServiceType == typeof(ITerminalInputSource)));
            Assert.IsTrue(services.Count(service => service.ServiceType == typeof(IJob)) >= 2);
            return;
        }

        Assert.IsFalse(services.Any(service => service.ServiceType == typeof(PosixTerminalInputPublisherJob)));
    }
}

using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class DotNetTestPlatformTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "DotNetTestPlatformTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AProjectThatTurnsTheTestingPlatformOnIsMicrosoftTestingPlatform()
    {
        string xunit = Write("Xunit.csproj", "<Project><PropertyGroup><TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport></PropertyGroup></Project>");
        string mstest = Write("MsTest.csproj", "<Project><PropertyGroup><UseMicrosoftTestingPlatformRunner> True </UseMicrosoftTestingPlatformRunner></PropertyGroup></Project>");

        Assert.IsTrue(DotNetTestPlatform.UsesMicrosoftTestingPlatform(xunit));
        Assert.IsTrue(DotNetTestPlatform.UsesMicrosoftTestingPlatform(mstest));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AVSTestProjectOrAFalseSettingIsNot()
    {
        string vstest = Write("VsTest.csproj", "<Project><PropertyGroup><IsTestProject>true</IsTestProject></PropertyGroup></Project>");
        string off = Write("Off.csproj", "<Project><PropertyGroup><TestingPlatformDotnetTestSupport>false</TestingPlatformDotnetTestSupport></PropertyGroup></Project>");

        Assert.IsFalse(DotNetTestPlatform.UsesMicrosoftTestingPlatform(vstest));
        Assert.IsFalse(DotNetTestPlatform.UsesMicrosoftTestingPlatform(off));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AMissingProjectFileCountsAsVSTest()
    {
        Assert.IsFalse(DotNetTestPlatform.UsesMicrosoftTestingPlatform(Path.Combine(_folder, "Gone.csproj")));
    }

    private string Write(string name, string text)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllText(path, text);
        return path;
    }
}

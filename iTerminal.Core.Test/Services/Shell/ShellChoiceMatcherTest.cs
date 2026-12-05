using iTerminal.Application.Services.Shell;
using iTerminal.Core.Services.Shell;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Core.Test.Services.Shell;

[TestClass]
public class ShellChoiceMatcherTest
{
    private static readonly ShellChoice Pwsh = new("PowerShell", "/usr/bin/pwsh", ["-NoLogo"]);
    private static readonly ShellChoice WindowsPowerShell = new("Windows PowerShell", @"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe", ["-NoLogo"]);
    private static readonly ShellChoice Cmd = new("cmd", @"C:\Windows\System32\cmd.exe", []);
    private static readonly ShellChoice Bash = new("bash", "/bin/bash", []);

    [Timeout(60_000)]
    [TestMethod]
    public void TheListedNameWins()
    {
        Assert.AreSame(Bash, ShellChoiceMatcher.Find([Cmd, Bash], "bash"));
        Assert.AreSame(Cmd, ShellChoiceMatcher.Find([Cmd, Bash], "CMD"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PowerShellIsPowerShellSevenWhenItIsInstalled()
    {
        Assert.AreSame(Pwsh, ShellChoiceMatcher.Find([WindowsPowerShell, Pwsh], "powershell"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WindowsPowerShellIsFoundByItsOwnNameOrFileName()
    {
        Assert.AreSame(WindowsPowerShell, ShellChoiceMatcher.Find([Pwsh, WindowsPowerShell], "windows powershell"));
        Assert.AreSame(WindowsPowerShell, ShellChoiceMatcher.Find([Cmd, WindowsPowerShell], "windows_powershell"));
        Assert.AreSame(WindowsPowerShell, ShellChoiceMatcher.Find([Cmd, WindowsPowerShell], "powershell.exe"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PowerShellSevenIsFoundByItsProgramName()
    {
        Assert.AreSame(Pwsh, ShellChoiceMatcher.Find([Pwsh], "pwsh"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnUnknownOrEmptyNameMatchesNothing()
    {
        Assert.IsNull(ShellChoiceMatcher.Find([Cmd, Bash], "fish"));
        Assert.IsNull(ShellChoiceMatcher.Find([Cmd, Bash], "  "));
        Assert.IsNull(ShellChoiceMatcher.Find([Cmd, Bash], null));
        Assert.IsNull(ShellChoiceMatcher.Find([], "bash"));
    }
}

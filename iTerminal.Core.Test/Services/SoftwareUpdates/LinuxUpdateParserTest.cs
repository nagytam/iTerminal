using iTerminal.Application.Services.SoftwareUpdates;
using iTerminal.Infrastructure.Services.SoftwareUpdates;
using static iTerminal.Infrastructure.Services.SoftwareUpdates.LinuxSoftwareUpdateService;

namespace iTerminal.Core.Test.Services.SoftwareUpdates;

/// <summary>The upgrade listings of APT, DNF, Zypper and pacman, and the commands that install them.</summary>
[TestClass]
public class LinuxUpdateParserTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ParseApt_ReadsEachUpgradeWithItsInstalledVersion()
    {
        const string output = """
            Listing...
            bash/jammy-updates 5.1-6ubuntu1.1 amd64 [upgradable from: 5.1-6ubuntu1]
            libc6/jammy-updates 2.35-0ubuntu3.8 amd64 [upgradable from: 2.35-0ubuntu3.7]
            WARNING: apt does not have a stable CLI interface. Use with caution in scripts.
            """;

        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParseApt(output);

        Assert.AreEqual(2, updates.Count);
        Assert.AreEqual(new SoftwareUpdate("bash", "5.1-6ubuntu1", "5.1-6ubuntu1.1", "APT"), updates[0]);
        Assert.AreEqual(new SoftwareUpdate("libc6", "2.35-0ubuntu3.7", "2.35-0ubuntu3.8", "APT"), updates[1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseApt_ReadsTheInstalledVersionWhateverTheLocaleCallsIt()
    {
        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParseApt("tar/stable 1.34+dfsg-1 amd64 [aktualisierbar von: 1.34+dfsg-0]");

        Assert.AreEqual("1.34+dfsg-0", updates.Single().CurrentVersion);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseAptSimulatedInstalls_NamesOnlyThePackagesTheUpgradeWouldInstall()
    {
        const string output = """
            Reading package lists...
            Calculating upgrade...
            Inst bash [5.1-6] (5.1-6ubuntu1.1 Ubuntu:22.04/jammy-updates [amd64]) []
            Conf bash (5.1-6ubuntu1.1 Ubuntu:22.04/jammy-updates [amd64])
            Inst libc6 [2.35-0ubuntu3.7] (2.35-0ubuntu3.8 Ubuntu:22.04/jammy-updates [amd64])
            0 upgraded, 2 newly installed, 0 to remove and 27 not upgraded.
            """;

        HashSet<string> installed = LinuxUpdateParser.ParseAptSimulatedInstalls(output);

        CollectionAssert.AreEquivalent(new[] { "bash", "libc6" }, installed.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseAptPolicyPhased_FindsTheCandidatesOfAPhasedRollout()
    {
        const string output = """
            apt:
              Installed: 3.3.3ubuntu0.1
              Candidate: 3.3.3ubuntu0.2
              Version table:
                 3.3.3ubuntu0.2 500 (phased 30%)
                    500 http://archive.ubuntu.com/ubuntu stonking-updates/main amd64 Packages
             *** 3.3.3ubuntu0.1 500
                    500 http://archive.ubuntu.com/ubuntu stonking-security/main amd64 Packages
            bash:
              Installed: 5.1-6
              Candidate: 5.1-7
              Version table:
                 5.1-7 500
                    500 http://archive.ubuntu.com/ubuntu jammy-updates/main amd64 Packages
            """;

        HashSet<string> phased = LinuxUpdateParser.ParseAptPolicyPhased(output);

        CollectionAssert.AreEqual(new[] { "apt" }, phased.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseApt_IsEmptyWhenNothingIsUpgradable()
    {
        Assert.AreEqual(0, LinuxUpdateParser.ParseApt("Listing...\n").Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseDnf_ReadsTheUpgradesAndStripsTheArchitecture()
    {
        const string output = """
            Last metadata expiration check: 0:12:03 ago on Mon 01 Jan 2024 10:00:00 AM UTC.
            bash.x86_64                        5.2.15-3.fc39            updates
            kernel-core.x86_64                 6.5.9-300.fc39           updates
            """;

        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParseDnf(output);

        Assert.AreEqual(2, updates.Count);
        Assert.AreEqual(new SoftwareUpdate("bash", string.Empty, "5.2.15-3.fc39", "DNF"), updates[0]);
        Assert.AreEqual("kernel-core", updates[1].Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseDnf_JoinsANameThatWrapsOntoTheNextLine()
    {
        const string output = """
            averyveryverylongpackagenamethatwraps.noarch
                                               1.2-3.fc39               updates
            """;

        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParseDnf(output);

        Assert.AreEqual(1, updates.Count);
        Assert.AreEqual("averyveryverylongpackagenamethatwraps", updates[0].Name);
        Assert.AreEqual("1.2-3.fc39", updates[0].NewVersion);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseDnf_StopsAtTheObsoletesSection()
    {
        const string output = """
            bash.x86_64                        5.2.15-3.fc39            updates
            Obsoleting Packages
            foo.x86_64                         2.0-1                    updates
                bar.x86_64                     1.0-1                    fedora
            """;

        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParseDnf(output);

        Assert.AreEqual(1, updates.Count);
        Assert.AreEqual("bash", updates[0].Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseZypper_ReadsTheRowsThatHaveANewerVersion()
    {
        const string output = """
            Loading repository data...
            Reading installed packages...

            S | Repository                 | Name        | Current Version | Available Version | Arch
            --+----------------------------+-------------+-----------------+-------------------+-------
            v | openSUSE-Tumbleweed-Update | libfoo1     | 1.0-1.1         | 1.0-2.1           | x86_64
            v | repo-oss                   | bar         | 3.2-1.1         | 3.3-1.1           | noarch
            """;

        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParseZypper(output);

        Assert.AreEqual(2, updates.Count);
        Assert.AreEqual(new SoftwareUpdate("libfoo1", "1.0-1.1", "1.0-2.1", "Zypper"), updates[0]);
        Assert.AreEqual("bar", updates[1].Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParsePacman_ReadsNameCurrentAndNewVersion()
    {
        const string output = """
            bash 5.2.015-1 -> 5.2.026-1
            linux 6.6.7.arch1-1 -> 6.6.8.arch1-1
            """;

        IReadOnlyList<SoftwareUpdate> updates = LinuxUpdateParser.ParsePacman(output);

        Assert.AreEqual(2, updates.Count);
        Assert.AreEqual(new SoftwareUpdate("linux", "6.6.7.arch1-1", "6.6.8.arch1-1", "pacman"), updates[1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void BuildSteps_PutsSudoInFrontUnlessRunningAsRoot()
    {
        IReadOnlyList<System.Diagnostics.ProcessStartInfo> asUser = BuildSteps(LinuxPackageManager.Apt, isRoot: false);
        Assert.AreEqual(2, asUser.Count);
        Assert.AreEqual("sudo", asUser[0].FileName);
        CollectionAssert.AreEqual(new[] { "apt-get", "update" }, asUser[0].ArgumentList.ToArray());
        CollectionAssert.AreEqual(new[] { "apt-get", "upgrade" }, asUser[1].ArgumentList.ToArray());

        IReadOnlyList<System.Diagnostics.ProcessStartInfo> asRoot = BuildSteps(LinuxPackageManager.Pacman, isRoot: true);
        Assert.AreEqual(1, asRoot.Count);
        Assert.AreEqual("pacman", asRoot[0].FileName);
        CollectionAssert.AreEqual(new[] { "-Syu" }, asRoot[0].ArgumentList.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void BuildSteps_HasNoStepsWithoutAPackageManager()
    {
        Assert.AreEqual(0, BuildSteps(LinuxPackageManager.None, isRoot: false).Count);
    }
}

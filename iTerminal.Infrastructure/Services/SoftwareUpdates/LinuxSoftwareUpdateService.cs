using System.Diagnostics;
using iConsole.Services;
using iTerminal.Application.Services.PackageManager;
using iTerminal.Application.Services.Shell;
using iTerminal.Application.Services.SoftwareUpdates;

namespace iTerminal.Infrastructure.Services.SoftwareUpdates;

/// <summary>
/// The Linux operating system's updates through the system's package manager: APT (Debian, Ubuntu), DNF (Fedora, RHEL),
/// Zypper (openSUSE) or pacman (Arch), whichever is installed. The check only reads the package manager's listing and
/// changes nothing. The install hands the terminal to the package manager (<see cref="ConsoleOwnership"/>), so that
/// <c>sudo</c> can ask for the password and the manager its own confirmations, on the real screen.
/// </summary>
public sealed class LinuxSoftwareUpdateService(ConsoleOwnership consoleOwnership) : ISoftwareUpdateService
{
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromMinutes(5);
    private const string RebootRequiredFile = "/var/run/reboot-required";

    private readonly LinuxPackageManager _manager = DetectManager();

    public string DisplayName => _manager switch
    {
        LinuxPackageManager.Apt => "APT",
        LinuxPackageManager.Dnf => "DNF",
        LinuxPackageManager.Zypper => "Zypper",
        LinuxPackageManager.Pacman => "pacman",
        _ => "Software updates",
    };

    public bool IsSupported => _manager != LinuxPackageManager.None;

    public bool InstallFinishesInline => true;

    /// <summary>The package manager the system has, or <see cref="LinuxPackageManager.None"/>. APT wins where both are present.</summary>
    internal enum LinuxPackageManager
    {
        None,
        Apt,
        Dnf,
        Zypper,
        Pacman,
    }

    internal static LinuxPackageManager DetectManager()
    {
        if (ShellLaunch.FindOnPath("apt-get") is not null && ShellLaunch.FindOnPath("apt") is not null)
        {
            return LinuxPackageManager.Apt;
        }

        if (ShellLaunch.FindOnPath("dnf") is not null)
        {
            return LinuxPackageManager.Dnf;
        }

        if (ShellLaunch.FindOnPath("zypper") is not null)
        {
            return LinuxPackageManager.Zypper;
        }

        return ShellLaunch.FindOnPath("pacman") is not null ? LinuxPackageManager.Pacman : LinuxPackageManager.None;
    }

    public async Task<SoftwareUpdateCheck> CheckAsync(CancellationToken cancellationToken)
    {
        SoftwareUpdateCheck check = _manager switch
        {
            LinuxPackageManager.Apt => await CheckAptAsync(cancellationToken),
            LinuxPackageManager.Dnf => await CheckDnfAsync(cancellationToken),
            LinuxPackageManager.Zypper => await CheckZypperAsync(cancellationToken),
            LinuxPackageManager.Pacman => await CheckPacmanAsync(cancellationToken),
            _ => SoftwareUpdateCheck.Fail("No supported package manager was found (apt, dnf, zypper or pacman)."),
        };

        return check with { RestartPending = File.Exists(RebootRequiredFile) };
    }

    /// <summary>
    /// Runs the upgrade steps on the lent terminal, one after another, and stops at the first that fails. Returns the
    /// result the dialog shows; the caller checks again afterwards.
    /// </summary>
    public async Task<SoftwareUpdateResult> InstallAsync(CancellationToken cancellationToken)
    {
        if (!IsSupported)
        {
            return new SoftwareUpdateResult(false, "No supported package manager was found.");
        }

        bool isRoot = Environment.UserName == "root";
        if (!isRoot && ShellLaunch.FindOnPath("sudo") is null)
        {
            return new SoftwareUpdateResult(false, "Installing updates needs root: install sudo, or run iTerminal as root.");
        }

        IReadOnlyList<ProcessStartInfo> steps = BuildSteps(_manager, isRoot);
        (int exitCode, string message) = await consoleOwnership.LendAsync(() => RunSteps(steps), cancellationToken);
        return new SoftwareUpdateResult(exitCode == 0, message);
    }

    /// <summary>The commands that upgrade the system with <paramref name="manager"/>; <c>sudo</c> in front unless running as root.</summary>
    internal static IReadOnlyList<ProcessStartInfo> BuildSteps(LinuxPackageManager manager, bool isRoot)
    {
        (string Program, string[] Arguments)[] commands = manager switch
        {
            LinuxPackageManager.Apt => [("apt-get", ["update"]), ("apt-get", ["upgrade"])],
            LinuxPackageManager.Dnf => [("dnf", ["upgrade"])],
            LinuxPackageManager.Zypper => [("zypper", ["refresh"]), ("zypper", ["update"])],
            LinuxPackageManager.Pacman => [("pacman", ["-Syu"])],
            _ => [],
        };

        return commands.Select(command =>
        {
            var start = new ProcessStartInfo(isRoot ? command.Program : "sudo") { UseShellExecute = false };
            if (!isRoot)
            {
                start.ArgumentList.Add(command.Program);
            }

            foreach (string argument in command.Arguments)
            {
                start.ArgumentList.Add(argument);
            }

            return start;
        }).ToList();
    }

    /// <summary>Runs the steps on the lent terminal. Returns the first non-zero status, or 0 when all of them finished.</summary>
    private static (int ExitCode, string Message) RunSteps(IReadOnlyList<ProcessStartInfo> steps)
    {
        foreach (ProcessStartInfo step in steps)
        {
            string command = string.Join(' ', [step.FileName, .. step.ArgumentList]);
            int exitCode;
            try
            {
                exitCode = ConsoleOwnership.RunInherited(step);
            }
            catch (Exception exception)
            {
                return (-1, $"{command} could not start: {exception.Message}");
            }

            if (exitCode != 0)
            {
                return (exitCode, $"{command} exited with status {exitCode}.");
            }
        }

        return (0, "The updates were installed.");
    }

    private static async Task<SoftwareUpdateCheck> CheckAptAsync(CancellationToken cancellationToken)
    {
        // Reads the lists apt downloaded last time; "Install updates" refreshes them with apt-get update first.
        PackageManagerProcess.ProcessResult result = await PackageManagerProcess.RunCaptureAsync("apt", CheckTimeout, cancellationToken, "list", "--upgradable");
        if (!result.Success)
        {
            return Failed(result);
        }

        IReadOnlyList<SoftwareUpdate> listed = LinuxUpdateParser.ParseApt(result.StandardOutput);
        return await SplitAptDeferredAsync(listed, cancellationToken);
    }

    /// <summary>
    /// <c>apt list --upgradable</c> also lists what <c>apt-get upgrade</c> leaves alone: packages of a phased rollout that
    /// has not reached this system, and packages the upgrade keeps back. A simulated upgrade (changes nothing) names what
    /// it would install; the rest is deferred, and the phased ones are told apart by <c>apt-cache policy</c>. When the
    /// simulation cannot run, every listed package stays in the list.
    /// </summary>
    private static async Task<SoftwareUpdateCheck> SplitAptDeferredAsync(IReadOnlyList<SoftwareUpdate> listed, CancellationToken cancellationToken)
    {
        PackageManagerProcess.ProcessResult simulation = await PackageManagerProcess.RunCaptureAsync("apt-get", CheckTimeout, cancellationToken, "-s", "upgrade");
        if (!simulation.Success)
        {
            return new SoftwareUpdateCheck(true, listed, string.Empty, false);
        }

        HashSet<string> installed = LinuxUpdateParser.ParseAptSimulatedInstalls(simulation.StandardOutput);
        List<SoftwareUpdate> waiting = listed.Where(update => installed.Contains(update.Name)).ToList();
        List<SoftwareUpdate> notTaken = listed.Where(update => !installed.Contains(update.Name)).ToList();
        if (notTaken.Count == 0)
        {
            return new SoftwareUpdateCheck(true, waiting, string.Empty, false);
        }

        HashSet<string> phased = [];
        PackageManagerProcess.ProcessResult policy = await PackageManagerProcess.RunCaptureAsync(
            "apt-cache", CheckTimeout, cancellationToken, [.. new[] { "policy" }, .. notTaken.Select(update => update.Name)]);
        if (policy.Success)
        {
            phased = LinuxUpdateParser.ParseAptPolicyPhased(policy.StandardOutput);
        }

        List<DeferredUpdate> deferred = notTaken.Select(update => new DeferredUpdate(update, phased.Contains(update.Name))).ToList();
        return new SoftwareUpdateCheck(true, waiting, string.Empty, false) { Deferred = deferred };
    }

    private static async Task<SoftwareUpdateCheck> CheckDnfAsync(CancellationToken cancellationToken)
    {
        // dnf check-update exits with 100 when there are updates and 0 when there are none.
        PackageManagerProcess.ProcessResult result = await PackageManagerProcess.RunCaptureAsync("dnf", CheckTimeout, cancellationToken, "--quiet", "check-update");
        return result.Success || result.ExitCode == 100
            ? new SoftwareUpdateCheck(true, LinuxUpdateParser.ParseDnf(result.StandardOutput), string.Empty, false)
            : Failed(result);
    }

    private static async Task<SoftwareUpdateCheck> CheckZypperAsync(CancellationToken cancellationToken)
    {
        PackageManagerProcess.ProcessResult result = await PackageManagerProcess.RunCaptureAsync("zypper", CheckTimeout, cancellationToken, "--non-interactive", "list-updates");
        return result.Success
            ? new SoftwareUpdateCheck(true, LinuxUpdateParser.ParseZypper(result.StandardOutput), string.Empty, false)
            : Failed(result);
    }

    private static async Task<SoftwareUpdateCheck> CheckPacmanAsync(CancellationToken cancellationToken)
    {
        // checkupdates (pacman-contrib) works on a copy of the sync database and exits with 2 when there is nothing to
        // upgrade; plain pacman -Qu uses the local database and exits with 1 in that case.
        bool hasCheckupdates = ShellLaunch.FindOnPath("checkupdates") is not null;
        string tool = hasCheckupdates ? "checkupdates" : "pacman";
        string[] arguments = hasCheckupdates ? [] : ["-Qu"];
        int noneExitCode = hasCheckupdates ? 2 : 1;

        PackageManagerProcess.ProcessResult result = await PackageManagerProcess.RunCaptureAsync(tool, CheckTimeout, cancellationToken, arguments);
        if (result.Success)
        {
            return new SoftwareUpdateCheck(true, LinuxUpdateParser.ParsePacman(result.StandardOutput), string.Empty, false);
        }

        return result.ExitCode == noneExitCode
            ? new SoftwareUpdateCheck(true, [], string.Empty, false)
            : Failed(result);
    }

    private static SoftwareUpdateCheck Failed(PackageManagerProcess.ProcessResult result) =>
        SoftwareUpdateCheck.Fail(PackageManagerProcess.FirstNonEmpty(result.StandardError, result.StandardOutput, "The package manager did not answer."));
}

namespace iTerminal.Application.Services.SoftwareUpdates;

/// <summary>
/// One pending update of the operating system or of a package it ships: a Windows Update, or an APT, DNF, Zypper or
/// pacman package. <paramref name="CurrentVersion"/> is empty when the source does not report one (Windows Update
/// names a KB article, not a version) and <paramref name="NewVersion"/> is what it installs.
/// </summary>
public sealed record SoftwareUpdate(string Name, string CurrentVersion, string NewVersion, string Source);

/// <summary>The outcome of asking the system for its pending updates.</summary>
/// <param name="Success">False when the source could not be asked; <paramref name="Error"/> says why.</param>
/// <param name="Updates">The pending updates, in the order the source lists them.</param>
/// <param name="Error">The reason the check failed; empty on success.</param>
/// <param name="RestartPending">True when an update that was already installed still needs a restart to finish.</param>
public sealed record SoftwareUpdateCheck(bool Success, IReadOnlyList<SoftwareUpdate> Updates, string Error, bool RestartPending)
{
    /// <summary>
    /// Listed by the source but not installed by the install step yet: a phased rollout that has not reached this system,
    /// or a package the upgrade keeps back. They are not in <see cref="Updates"/>, so they do not count as waiting.
    /// </summary>
    public IReadOnlyList<DeferredUpdate> Deferred { get; init; } = [];

    public static SoftwareUpdateCheck Fail(string error) => new(false, [], error, false);
}

/// <summary>An update the source lists that the install does not take yet, and why.</summary>
/// <param name="Update">The package as the source lists it.</param>
/// <param name="PhasedRollout">True for a phased rollout that has not reached this system; false when the upgrade keeps it back.</param>
public sealed record DeferredUpdate(SoftwareUpdate Update, bool PhasedRollout);

/// <summary>The outcome of starting the installation of the pending updates.</summary>
/// <param name="Success">True when the installation ran and finished without an error (or, on Windows, was started).</param>
/// <param name="Message">What happened, for the person to read.</param>
public sealed record SoftwareUpdateResult(bool Success, string Message);

/// <summary>
/// The operating system's own updates: Windows Update on Windows; the package manager's upgrades on Linux (APT, DNF,
/// Zypper or pacman, whichever the system has). Checking reads the sources and never changes the system. Installing
/// upgrades everything the source lists, and needs administrator rights, which the implementation asks for. Callers
/// must never await these from a render or key path.
/// </summary>
public interface ISoftwareUpdateService
{
    /// <summary>The name shown in the dialog: "Windows Update", "APT", "DNF", "Zypper" or "pacman".</summary>
    string DisplayName { get; }

    /// <summary>False when this system has no update source the service can ask (no supported package manager).</summary>
    bool IsSupported { get; }

    /// <summary>Asks the source for the pending updates. May take minutes on a slow network; it can be cancelled.</summary>
    Task<SoftwareUpdateCheck> CheckAsync(CancellationToken cancellationToken);

    /// <summary>
    /// True when <see cref="InstallAsync"/> returns once the installation has finished (Linux: the package manager ran on
    /// the terminal), so the pending updates can be read again straight after. False when it only starts the
    /// installation somewhere else (Windows: an elevated window), and the result says only that it was started.
    /// </summary>
    bool InstallFinishesInline { get; }

    /// <summary>
    /// Installs the pending updates. On Linux the package manager runs on the terminal (it asks for the password and
    /// its own confirmations there) and the result is its exit status. On Windows the installation runs in an
    /// elevated PowerShell window, so the result says only that it was started.
    /// </summary>
    Task<SoftwareUpdateResult> InstallAsync(CancellationToken cancellationToken);
}

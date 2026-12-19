using iConsole.Data;
using iTerminal.Application.Services.Updates;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Offers a newer release of iTerminal (<see cref="IUpdateService"/>). Where this copy can install it (the MSI, or a portable copy),
/// Enter downloads the release and starts its installer, and the app closes so its files can be replaced; elsewhere the dialog says
/// where the release is, or that WinGet updates it. S skips the release until a newer one appears; Esc asks again at the next start.
/// The download runs on a background task, and the bar shows how far it is.
/// </summary>
public sealed class UpdateModel(IUpdateService service, Action? installerStarted) : ObservableModel
{
    private const int LogRows = 4;

    private IReadOnlyList<string> _log = [];
    private int _percent;
    private string _progress = string.Empty;
    private string _note = string.Empty;
    private Task<bool>? _install;
    private bool _failed;

    public string Heading => $"iTerminal {service.Available?.Version ?? "?"} is available. You have {service.CurrentVersion}.";

    /// <summary>What Enter will do, or what to do instead; after a failed attempt, that it failed.</summary>
    public string Note
    {
        get => _note.Length > 0 ? _note : _note = NoteText();
        private set => Set(ref _note, value);
    }

    public IReadOnlyList<string> Log
    {
        get => _log;
        private set => Set(ref _log, value);
    }

    public int Percent
    {
        get => _percent;
        private set => Set(ref _percent, value);
    }

    public string Progress
    {
        get => _progress;
        private set => Set(ref _progress, value);
    }

    public string Footer => service.CanInstall && service.Available?.Installer is not null
        ? "Enter install the update  S skip this release  Esc later"
        : "S skip this release  Esc close";

    /// <summary>Set once the installer runs: the dialog closes, and the app with it.</summary>
    public bool InstallerRunning { get; private set; }

    /// <summary>Enter: starts the download and install. False when there is nothing to install, or it is already running.</summary>
    public bool Install()
    {
        if (!service.CanInstall || service.Available?.Installer is null || _install is not null || service.IsBusy)
        {
            return false;
        }
        _failed = false;
        Note = "Working…";
        _install = Task.Run(() => service.InstallAsync(CancellationToken.None));
        return true;
    }

    public void Skip() => service.Skip();

    /// <summary>On the idle passes: the download's progress and log, and the outcome once it is known.</summary>
    public void Tick()
    {
        var log = service.Log;
        if (log.Count != _log.Count || (log.Count > 0 && log[^1] != _log[^1]))
        {
            Log = [.. log.Skip(Math.Max(0, log.Count - LogRows))];
        }
        if (service.Transfer is { } transfer)
        {
            Percent = transfer.Total is > 0 and var total ? (int)Math.Clamp(transfer.Received * 100 / total, 0, 100) : 0;
            Progress = transfer.Total is { } size
                ? $"{transfer.Received / 1_048_576.0:0.0} of {size / 1_048_576.0:0.0} MB"
                : $"{transfer.Received / 1_048_576.0:0.0} MB";
        }
        if (_install is not { IsCompleted: true } install)
        {
            return;
        }
        _install = null;
        if (!install.IsFaulted && install.Result)
        {
            InstallerRunning = true;
            installerStarted?.Invoke();
            return;
        }
        _failed = true;
        Note = install.IsFaulted
            ? $"The update did not install: {install.Exception?.GetBaseException().Message} Press Enter to try again."
            : "The update did not install. Press Enter to try again.";
    }

    private string NoteText()
    {
        if (_failed)
        {
            return "The update did not install. Press Enter to try again.";
        }
        if (!service.CanInstall)
        {
            return service.InstallKind == UpdateInstallKind.PackageManager
                ? "Installed with WinGet, which updates it. Run: winget upgrade TamasNagy.iTerminal"
                : $"Download it from {service.ReleasesAddress}";
        }
        if (service.Available?.Installer is null)
        {
            return service.InstallKind == UpdateInstallKind.PortableArchive
                ? "This release has no portable archive yet."
                : "This release has no Windows installer yet.";
        }
        if (service.InstallKind != UpdateInstallKind.PortableArchive)
        {
            return "iTerminal closes while the installer runs.";
        }
        return OperatingSystem.IsWindows()
            ? "iTerminal closes while its files are replaced, then starts again."
            : "iTerminal closes while its files are replaced. Start it again to run the new release.";
    }
}

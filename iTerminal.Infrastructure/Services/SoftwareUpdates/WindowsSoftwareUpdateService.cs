using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;
using iTerminal.Application.Services.SoftwareUpdates;

namespace iTerminal.Infrastructure.Services.SoftwareUpdates;

/// <summary>
/// Windows Update through the Windows Update Agent (<c>Microsoft.Update.Session</c>). The check searches for the software
/// updates that are not installed and not hidden; it needs no administrator rights and changes nothing. The agent
/// refuses to install from a process that is not elevated, so the install runs a PowerShell script that does the
/// download and the install, in a window of its own that Windows elevates (the administrator prompt appears there).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSoftwareUpdateService : ISoftwareUpdateService
{
    private const string SearchCriteria = "IsInstalled=0 and Type='Software' and IsHidden=0";

    // Runs in Windows PowerShell 5.1, which every supported Windows has. Read as one line of base64 on the command line.
    private const string InstallScript = """
        $ErrorActionPreference = 'Stop'
        $session = New-Object -ComObject Microsoft.Update.Session
        $session.ClientApplicationID = 'iTerminal'
        $found = $session.CreateUpdateSearcher().Search("IsInstalled=0 and Type='Software' and IsHidden=0")
        if ($found.Updates.Count -eq 0) {
            Write-Host 'Nothing to install: the system is up to date.'
        } else {
            $list = New-Object -ComObject Microsoft.Update.UpdateColl
            foreach ($update in $found.Updates) {
                if (-not $update.EulaAccepted) { $update.AcceptEula() }
                [void]$list.Add($update)
            }
            Write-Host "Downloading $($list.Count) update(s)..."
            $downloader = $session.CreateUpdateDownloader()
            $downloader.Updates = $list
            [void]$downloader.Download()
            Write-Host 'Installing...'
            $installer = $session.CreateUpdateInstaller()
            $installer.Updates = $list
            $result = $installer.Install()
            Write-Host "Result code: $($result.ResultCode) (2 = succeeded, 3 = succeeded with errors, 4 = failed). Restart required: $($result.RebootRequired)"
        }
        Read-Host 'Press Enter to close this window'
        """;

    public string DisplayName => "Windows Update";

    public bool IsSupported => true;

    public bool InstallFinishesInline => false;

    /// <summary>Searches the agent on a worker thread. The COM search cannot be interrupted, so a cancelled check finishes in the background and its result is dropped.</summary>
    public Task<SoftwareUpdateCheck> CheckAsync(CancellationToken cancellationToken) =>
        Task.Run(Search, cancellationToken);

    public Task<SoftwareUpdateResult> InstallAsync(CancellationToken cancellationToken) =>
        Task.Run(StartElevatedInstall, cancellationToken);

    private static SoftwareUpdateCheck Search()
    {
        try
        {
            dynamic session = CreateComObject("Microsoft.Update.Session");
            session.ClientApplicationID = "iTerminal";
            dynamic searchResult = session.CreateUpdateSearcher().Search(SearchCriteria);

            var updates = new List<SoftwareUpdate>();
            int count = (int)searchResult.Updates.Count;
            for (int i = 0; i < count; i++)
            {
                dynamic update = searchResult.Updates.Item(i);

                // The agent reports a title and a KB article, not a version: the title is what the person reads.
                updates.Add(new SoftwareUpdate((string)update.Title, string.Empty, string.Empty, "Windows Update"));
            }

            dynamic systemInfo = CreateComObject("Microsoft.Update.SystemInfo");
            return new SoftwareUpdateCheck(true, updates, string.Empty, (bool)systemInfo.RebootRequired);
        }
        catch (Exception exception)
        {
            return SoftwareUpdateCheck.Fail(exception.Message);
        }
    }

    private static object CreateComObject(string progId)
    {
        Type type = Type.GetTypeFromProgID(progId)
            ?? throw new InvalidOperationException($"The Windows component {progId} is not registered on this system.");
        return Activator.CreateInstance(type)
            ?? throw new InvalidOperationException($"The Windows component {progId} could not be created.");
    }

    /// <summary>Starts the install script in an elevated PowerShell window. It does not wait for the window: the install can take an hour.</summary>
    private static SoftwareUpdateResult StartElevatedInstall()
    {
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(InstallScript));
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"))
        {
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            UseShellExecute = true,
            Verb = "runas",
        };

        try
        {
            using Process? process = Process.Start(start);
            return process is null
                ? new SoftwareUpdateResult(false, "PowerShell did not start, so Windows Update was not started.")
                : new SoftwareUpdateResult(true, "Windows Update is installing in an elevated PowerShell window. Check that window for the result.");
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            // ERROR_CANCELLED: the administrator prompt was refused.
            return new SoftwareUpdateResult(false, "The administrator prompt was cancelled, so nothing was installed.");
        }
        catch (Exception exception)
        {
            return new SoftwareUpdateResult(false, exception.Message);
        }
    }
}

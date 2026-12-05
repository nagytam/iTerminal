using System.Diagnostics;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Infrastructure.Services.RuntimeDependencies;
using iTerminal.Application.Services.Updates;

namespace iTerminal.Infrastructure.Services.Updates;

/// <summary>
/// The <c>--update</c> command line switch: checks for a newer release, installs it without asking, and returns, so
/// that the application runs no interface. The installer or update script takes over from there, and the caller
/// exits, which lets the script replace the files (on Linux, and on Windows where the MSI or portable script needs them).
/// </summary>
public static class UpdateCommandLine
{
    public const string Argument = "--update";

    /// <summary>Exit code: nothing needed installing, or the update was started.</summary>
    public const int Success = 0;

    /// <summary>Exit code: a release was found but could not be installed by this copy.</summary>
    public const int Failed = 1;

    /// <summary>How often the download bar is redrawn from the progress the update service reports.</summary>
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>The narrowest bar drawn, and the width used when the terminal size cannot be read.</summary>
    private const int MinimumBarColumns = 40;
    private const int DefaultBarColumns = 80;

    /// <summary>
    /// Installs the newest release, reporting each step to <paramref name="output"/>. A newer release that is only
    /// announced (a Linux package) is a failure, because nothing was updated. Skipping a release does not stop it:
    /// asking for the update is the answer to it. The download is shown as a progress bar redrawn in place when
    /// <paramref name="barColumns"/> is the width of the terminal, and as a line per tenth otherwise (redirected output).
    /// </summary>
    public static async Task<int> RunAsync(IUpdateService updates, TextWriter output, CancellationToken cancellationToken, int? barColumns = null)
    {
        try
        {
            return await RunCoreAsync(updates, output, cancellationToken, barColumns);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancelled (Ctrl+C): nothing is reported as installed, and the download is left as a .partial file.
            await output.WriteLineAsync("The update was cancelled. Nothing was installed.", CancellationToken.None);
            return Failed;
        }
    }

    /// <summary>
    /// The width the download bar is drawn to, or null when standard output is redirected to a file or a pipe and
    /// there is no line to redraw.
    /// </summary>
    public static int? ConsoleBarColumns()
    {
        if (Console.IsOutputRedirected)
        {
            return null;
        }

        try
        {
            return Math.Max(Console.WindowWidth, MinimumBarColumns);
        }
        catch (IOException)
        {
            return DefaultBarColumns;
        }
    }

    private static async Task<int> RunCoreAsync(IUpdateService updates, TextWriter output, CancellationToken cancellationToken, int? barColumns)
    {
        await output.WriteLineAsync($"iTerminal {updates.CurrentVersion}: looking for a newer release...", CancellationToken.None);
        UpdateInfo? update = await updates.CheckAsync(cancellationToken);
        if (cancellationToken.IsCancellationRequested)
        {
            await output.WriteLineAsync("The update was cancelled. Nothing was installed.", CancellationToken.None);
            return Failed;
        }

        if (update is null)
        {
            await output.WriteLineAsync("iTerminal is up to date, or GitHub could not be reached.", CancellationToken.None);
            return Success;
        }

        if (updates.InstallKind == UpdateInstallKind.PackageManager)
        {
            await output.WriteLineAsync($"iTerminal {update.Version} is available. WinGet installed this copy and updates it: run winget upgrade {UpdateService.WinGetPackageId}", CancellationToken.None);
            return Failed;
        }

        if (!updates.CanInstall)
        {
            await output.WriteLineAsync($"iTerminal {update.Version} is available, but this copy cannot update itself. Download it from {updates.ReleasesAddress}", CancellationToken.None);
            return Failed;
        }

        await output.WriteLineAsync($"Installing iTerminal {update.Version}...", CancellationToken.None);
        bool started = await InstallWithProgressAsync(updates, output, update.Version, barColumns, cancellationToken);
        foreach (string line in updates.Log)
        {
            await output.WriteLineAsync(line, CancellationToken.None);
        }

        if (started)
        {
            await output.WriteLineAsync("The new files are written a few seconds after this command exits. Wait for them before you start iTerminal again.", CancellationToken.None);
            return Success;
        }

        return Failed;
    }

    /// <summary>
    /// Runs the install and redraws the download bar until it finishes. The bar is finished (its line ended) however the
    /// install ends, so a cancelled download leaves the terminal on a fresh line.
    /// </summary>
    private static async Task<bool> InstallWithProgressAsync(IUpdateService updates, TextWriter output, string version, int? barColumns, CancellationToken cancellationToken)
    {
        var bar = new TransferBar(output, barColumns, $"Downloading iTerminal {version}");
        Task<bool> install = updates.InstallAsync(cancellationToken);
        try
        {
            while (!install.IsCompleted)
            {
                await bar.ShowAsync(updates.Transfer);
                await Task.WhenAny(install, Task.Delay(RefreshInterval, CancellationToken.None));
            }

            return await install;
        }
        finally
        {
            await bar.FinishAsync(updates.Transfer);
        }
    }

    /// <summary>
    /// Draws the download as a bar redrawn in place (<c>Downloading iTerminal 1.2.0 [####----] 45%  28.1 of 62.4 MB  3.2 MB/s</c>),
    /// or, when there is no width to draw to, a line each tenth. Nothing is drawn before the download reports its size.
    /// </summary>
    internal sealed class TransferBar(TextWriter output, int? columns, string label)
    {
        private const double MebiByte = 1048576.0;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private string? _lastFrame;
        private int _lastTenth;
        private bool _drawn;

        public async Task ShowAsync(TransferProgress? transfer)
        {
            if (transfer is not { } progress)
            {
                return;
            }

            if (columns is { } width)
            {
                string frame = Frame(progress, _clock.Elapsed, label, width);
                if (frame == _lastFrame)
                {
                    return;
                }

                _lastFrame = frame;
                _drawn = true;
                await output.WriteAsync("\r" + frame.PadRight(width - 1));
                return;
            }

            if (progress.Total is { } total and > 0)
            {
                int tenth = (int)Math.Min(10, progress.Received * 10 / total);
                if (tenth > _lastTenth)
                {
                    _lastTenth = tenth;
                    await output.WriteLineAsync($"{label}: {tenth * 10}% ({progress.Received / MebiByte:0.0} of {total / MebiByte:0.0} MB)");
                }
            }
        }

        /// <summary>Draws the final state and ends the bar's line, if a bar was drawn.</summary>
        public async Task FinishAsync(TransferProgress? transfer)
        {
            await ShowAsync(transfer);
            if (_drawn)
            {
                await output.WriteLineAsync();
            }
        }

        /// <summary>One line of the bar for <paramref name="transfer"/>, no wider than <paramref name="columns"/> minus one.</summary>
        internal static string Frame(TransferProgress transfer, TimeSpan elapsed, string label, int columns)
        {
            double received = transfer.Received / MebiByte;
            double rate = elapsed.TotalSeconds > 0.2 ? received / elapsed.TotalSeconds : 0;
            string rateText = $"{rate:0.0} MB/s";
            long? size = transfer.Total;
            if (size is not > 0)
            {
                return $"{label}: {received:0.0} MB  {rateText}";
            }

            double fraction = Math.Clamp((double)transfer.Received / size.Value, 0, 1);
            string tail = $" {fraction * 100:0}%  {received:0.0} of {size.Value / MebiByte:0.0} MB  {rateText}";
            string prefix = label + " [";
            int barWidth = Math.Clamp(columns - 1 - prefix.Length - 1 - tail.Length, 10, 40);
            int filled = (int)Math.Round(fraction * barWidth);
            return $"{prefix}{new string('#', filled)}{new string('-', barWidth - filled)}]{tail}";
        }
    }
}

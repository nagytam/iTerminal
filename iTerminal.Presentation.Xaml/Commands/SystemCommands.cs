using iConsole.Data;
using iTerminal.Application.Services.Defender;
using iTerminal.Application.Services.Elevation;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Ctrl+Shift+R: runs the program or script under the cursor as administrator.</summary>
public sealed class RunElevatedCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Run as administrator";

    public override string Description => "Run the program under the cursor with administrator (root) rights.";

    public override Key? Key { get; init; } = new(ConsoleKey.R, true, false, true);

    protected override bool WorksOnDrives => false;

    private string? Target => !Screen.ViewModel.IsOnDrive(Screen.ActiveSide) && ActiveOperableEntry() is { IsFolder: false } entry
        && Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), entry.Name) is var path
        && Screen.Services.GetService<IElevationService>()?.CanRunElevated(path) == true
            ? path
            : null;

    public override bool CanExecute() => base.CanExecute() && Target is not null;

    protected override Task OpenAsync()
    {
        if (Target is not { } path)
        {
            return Task.CompletedTask;
        }
        var elevation = Screen.Services.GetRequiredService<IElevationService>();
        Begin(async () =>
        {
            var outcome = await elevation.RunElevatedAsync(path);
            Screen.ViewModel.Relist(outcome.Started
                ? $"Started {Path.GetFileName(path)} as administrator."
                : outcome.Message ?? $"{Path.GetFileName(path)} was not run.");
        }, Title);
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+A: starts the file manager again as administrator, and closes this one.</summary>
public sealed class RestartElevatedCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Restart as administrator";

    public override string Description => "Start iTerminal again with administrator (root) rights, and close this copy.";

    public override Key? Key { get; init; } = new(ConsoleKey.A, true, false, true);

    public override bool CanExecute() => base.CanExecute() && Screen.Services.GetService<IElevationService>() is { IsSupported: true, IsElevated: false };

    protected override Task OpenAsync()
    {
        var elevation = Screen.Services.GetRequiredService<IElevationService>();
        var desktop = Screen.Desktop;
        Begin(async () =>
        {
            var outcome = await elevation.RestartElevatedAsync();
            if (outcome.Started)
            {
                desktop?.CancellationTokenSource.Cancel();
                return;
            }
            Screen.ViewModel.Status = outcome.Message ?? "Not restarted as administrator.";
        }, Title);
        return Task.CompletedTask;
    }
}

/// <summary>Scans the marked files, or the entry under the cursor, with the system's anti-malware program.</summary>
public sealed class MalwareScanCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Scan with Microsoft Defender";

    public override string Description => "Scan the marked files and folders (or the one under the cursor) for malware with Microsoft Defender.";

    protected override bool WorksOnDrives => false;

    protected override Task OpenAsync()
    {
        if (Screen.Services.GetService<IMalwareScanService>() is not { IsAvailable: true } scanner)
        {
            Screen.ViewModel.Status = "Microsoft Defender is not available on this system.";
            return Task.CompletedTask;
        }
        var entries = ActiveSelection();
        if (entries.Count == 0)
        {
            return Task.CompletedTask;
        }
        var folder = Screen.ViewModel.FolderOf(Screen.ActiveSide);
        var label = Models.ShellViewModel.Describe(entries);
        Screen.ViewModel.Status = $"Scanning {label}…";
        Begin(async () =>
        {
            var threats = 0;
            string? failure = null;
            foreach (var entry in entries)
            {
                var result = await scanner.ScanAsync(Path.Combine(folder, entry.Name));
                threats += result.Outcome == ScanOutcome.ThreatsFound ? 1 : 0;
                failure ??= result.Outcome == ScanOutcome.Failed ? result.Message : null;
            }
            Screen.ViewModel.Relist(threats > 0 ? $"Threats found in {threats} of {entries.Count}. Open Windows Security for details."
                : failure ?? $"No threats found in {label}.");
        }, Title);
        return Task.CompletedTask;
    }
}

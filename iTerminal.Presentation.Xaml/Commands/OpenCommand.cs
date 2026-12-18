using System.IO;
using iConsole.Commands;
using iConsole.Data;
using iTerminal.Application.Services.FileAssociations;
using Microsoft.Extensions.DependencyInjection;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Enter: opens the row under the cursor of the active panel.</summary>
public sealed class OpenCommand(MainScreen screen) : Command
{
    public override string Title => "Open";
    public override string Description => "Open the row under the cursor: a folder is entered, a file runs with its program.";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        var entry = screen.ActivePanel.CurrentEntry;
        if (entry is null)
        {
            return Task.CompletedTask;
        }
        var side = screen.ActiveSide;
        // A plain file on a folder of the disk runs with the program the system has for it, in an external viewer or editor.
        // A folder, "..", a browsable archive and a row of a drive keep what the panel does with them.
        if (!entry.IsFolder && entry.Name != ".." && !screen.ViewModel.IsOnDrive(side) && !ShellViewModel.IsBrowsableArchive(entry.Name))
        {
            LaunchInProgram(side, entry.Name);
            return Task.CompletedTask;
        }
        screen.ViewModel.Open(side, entry);
        return Task.CompletedTask;
    }

    /// <summary>Starts the file with the system's program on a background task, then says in the status line what happened.</summary>
    private void LaunchInProgram(PanelSide side, string name)
    {
        var shell = screen.ViewModel;
        var path = Path.Combine(shell.FolderOf(side), name);
        var launcher = screen.Services.GetRequiredService<IFileLauncher>();
        _ = Task.Run(async () =>
        {
            var outcome = await launcher.OpenWithSystemDefaultAsync(path);
            shell.Relist(outcome.Started ? $"Opened {name} in its program." : $"Could not open {name}: {outcome.Failure}");
        });
    }
}

/// <summary>Backspace: shows the parent of the active panel's folder.</summary>
public sealed class GoUpCommand(MainScreen screen) : Command
{
    public override string Title => "Up";
    public override string Description => "Go up to the parent folder.";

    public override Key? Key { get; init; } = new(ConsoleKey.Backspace, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        screen.ViewModel.GoUp(screen.ActiveSide);
        return Task.CompletedTask;
    }
}

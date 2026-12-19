using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Panels;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Clipboard;
using iTerminal.Application.Services.Properties;
using iTerminal.Application.Services.Shell;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>A command of the panels: its key is left to whatever else has the focus, such as the AI bar's input box.</summary>
public abstract class PanelCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override bool CanExecute() => Screen.IsPanelFocused;
}

/// <summary>Ctrl+Shift+S: shows or hides hidden files in both panels, and keeps the choice.</summary>
public sealed class HiddenFilesCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Show or hide hidden files";

    public override string Description => iConsole.Localization.UiText.Describe("Show or hide hidden files and folders in both panels.");

    public override Key? Key { get; init; } = new(ConsoleKey.S, true, false, true);

    protected override Task OpenAsync()
    {
        var options = Screen.ViewModel.Options;
        options = options with { ShowHidden = !options.ShowHidden };
        Screen.ViewModel.Options = options;
        if (Screen.Services.GetService<ISettingsService>() is { } settings)
        {
            options.Save(settings);
        }
        Screen.ViewModel.Status = options.ShowHidden ? "Hidden files are shown." : "Hidden files are not shown.";
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+D: the other panel shows the folder of this one.</summary>
public sealed class SameFolderCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Same folder in the other panel";

    public override string Description => iConsole.Localization.UiText.Describe("Show the folder of the focused panel in the other panel too.");

    public override Key? Key { get; init; } = new(ConsoleKey.D, true, false, true);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var other = side == Models.PanelSide.Left ? Models.PanelSide.Right : Models.PanelSide.Left;
        if (Screen.ViewModel.DriveOf(side) is { } drive)
        {
            Screen.ViewModel.OpenUrl(other, drive.Url);
        }
        else
        {
            Screen.ViewModel.NavigateTo(other, Screen.ViewModel.FolderOf(side));
        }
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+Z: the active panel across the whole width, or both again.</summary>
public sealed class ZoomPanelCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Zoom the focused panel";

    public override string Description => iConsole.Localization.UiText.Describe("Show the focused file panel across the whole width, or both panels again.");

    public override Key? Key { get; init; } = new(ConsoleKey.Z, true, false, true);

    protected override Task OpenAsync()
    {
        Screen.ToggleZoom();
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Space: how much is in the folder under the cursor, or in the marked folders, in the panel's size column.</summary>
public sealed class FolderSizeCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Folder size";

    public override string Description => "Calculate the size of the folder under the cursor (or of the marked folders).";

    public override Key? Key { get; init; } = new(ConsoleKey.Spacebar, false, false, true);

    protected override bool WorksOnDrives => false;

    protected override Task OpenAsync()
    {
        var properties = Screen.Services.GetService<IFilePropertiesService>() ?? new FilePropertiesService();
        var side = Screen.ActiveSide;
        var folder = Screen.ViewModel.FolderOf(side);
        foreach (var name in ActiveSelection().Where(entry => entry.IsFolder).Select(entry => entry.Name).ToList())
        {
            Screen.ShowSize(side, folder, name, "…");
            _ = Task.Run(async () =>
            {
                try
                {
                    var measure = await properties.MeasureAsync(Path.Combine(folder, name));
                    // A plus: some of it could not be read, so there is more than this.
                    Screen.ShowSize(side, folder, name, $"{measure.Bytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} B{(measure.Unreadable > 0 ? "+" : string.Empty)}");
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Screen.ShowSize(side, folder, name, "?");
                }
            });
        }
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+N and Ctrl+Shift+Insert: the name, or the full path, of the entry under the cursor as text on the clipboard.</summary>
public sealed class CopyTextCommand(MainScreen screen, bool path) : PanelCommand(screen)
{
    public override string Title => path ? "Copy the path of the entry" : "Copy the name of the entry";
    public override string Description => "Copy the name or the path of the row under the cursor to the clipboard.";

    public override Key? Key { get; init; } = path ? new(ConsoleKey.Insert, true, false, true) : new(ConsoleKey.N, true, false, true);

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { } entry)
        {
            return Task.CompletedTask;
        }
        var text = !path ? entry.Name
            : Screen.ViewModel.IsOnDrive(Screen.ActiveSide) ? entry.Url?.FullUrl ?? entry.Name
            : Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), entry.Name);
        var clipboard = Screen.Services.GetRequiredService<ITextClipboardService>();
        Begin(async () =>
        {
            await clipboard.SetTextAsync(text);
            Screen.ViewModel.Status = $"Copied {text}";
        }, Title);
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+C and Ctrl+X: the marked files, or the one under the cursor, on the system clipboard.</summary>
public sealed class ClipboardFilesCommand(MainScreen screen, bool cut) : PanelCommand(screen)
{
    public override string Title => cut ? "Cut to clipboard" : "Copy to clipboard";
    public override string Description => "Copy or cut the marked files to the clipboard, to paste them elsewhere.";

    public override Key? Key { get; init; } = new(cut ? ConsoleKey.X : ConsoleKey.C, false, false, true);

    protected override bool WorksOnDrives => false;

    // With nothing to take, Ctrl+C stays the way to quit.
    public override bool CanExecute() => base.CanExecute() && ActiveSelection().Count > 0;

    protected override Task OpenAsync()
    {
        var entries = ActiveSelection();
        var folder = Screen.ViewModel.FolderOf(Screen.ActiveSide);
        string[] paths = [.. entries.Select(entry => Path.Combine(folder, entry.Name))];
        var clipboard = Screen.Services.GetRequiredService<IFileClipboardService>();
        Begin(async () =>
        {
            await clipboard.SetFilesAsync(paths, cut);
            Screen.ViewModel.Status = $"{(cut ? "Cut" : "Copied")} {Models.ShellViewModel.Describe(entries)} to the clipboard.";
        }, Title);
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+V: what is on the clipboard into the panel's folder.</summary>
public sealed class PasteFilesCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Paste from clipboard";

    public override string Description => "Copy or move the files on the system clipboard into the folder this panel shows.";

    public override Key? Key { get; init; } = new(ConsoleKey.V, false, false, true);

    protected override bool WorksOnDrives => false;

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var clipboard = Screen.Services.GetRequiredService<IFileClipboardService>();
        Begin(async () =>
        {
            if (await clipboard.GetFilesAsync() is { Paths.Count: > 0 } content)
            {
                // The plan reads the disk, so it is made here on the worker; the copy or move runs in the screen's paste, as copy does.
                var leftOut = new List<string>();
                var pairs = Screen.ViewModel.PlanPaste(side, content.Paths, content.IsCut, leftOut);
                Screen.StartPaste(content.IsCut, pairs, leftOut);
            }
            else
            {
                Screen.ViewModel.Status = "There are no files on the clipboard.";
            }
        }, Title);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Ctrl+O: the whole terminal to an interactive shell where the active panel is: the user's shell in its folder, or in a container or
/// on a host the drive's own. <c>exit</c> comes back, and the panels are listed again.
/// </summary>
public sealed class ShellCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Shell";

    public override string Description => "Open an interactive shell where the focused panel is — a local folder, a Docker container, an SSH host; exit comes back.";

    public override Key? Key { get; init; } = new(ConsoleKey.O, false, false, true);

    public override bool CanExecute() => base.CanExecute() && Screen.Services.GetService<IInteractiveShellService>() is { IsRunning: false };

    protected override Task OpenAsync()
    {
        var shell = Screen.Services.GetRequiredService<IInteractiveShellService>();
        var configured = Screen.Services.GetService<ISettingsService>()?.Get(ShellLaunch.ShellSettingKey);
        var side = Screen.ActiveSide;
        var launch = (Screen.ViewModel.DriveOf(side) as IShellLaunchSource)?.GetShellLaunch(configured)
            ?? ShellLaunch.Local(Screen.ViewModel.LocalFolderOf(side), configured);
        // The session lasts as long as the user likes, so the key only starts it.
        _ = Task.Run(async () =>
        {
            await shell.RunAsync(launch);
            Screen.ViewModel.Relist("The shell has ended.");
        });
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Z: the last rename, undone.</summary>
public sealed class UndoRenameCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Undo rename";
    public override string Description => "Undo the last rename.";

    public override Key? Key { get; init; } = new(ConsoleKey.Z, false, false, true);

    protected override Task OpenAsync()
    {
        Begin(Screen.ViewModel.UndoRenameAsync, Title);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Alt+Enter or Ctrl+Enter writes the name under the cursor on the command line, Shift+Enter the marked names, and Ctrl+Shift+Enter the
/// panel's folder; a name holding a blank is quoted.
/// </summary>
public sealed class InsertNameCommand(MainScreen screen, iTerminal.Presentation.Commands.CommandLine.CommandLineInsert kind) : PanelCommand(screen)
{
    public override string Title => kind switch
    {
        iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.FileName => "File name to command line",
        iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.Marked => "Marked files to command line",
        _ => "Folder path to command line",
    };

    public override string Description => kind switch
    {
        iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.FileName => "Copy the name of the file under the cursor to the command line.",
        iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.Marked => "Copy the names of the marked files (or the file under the cursor) to the command line.",
        _ => "Copy the path of the folder this panel shows to the command line.",
    };

    public override bool CanExecute() => base.CanExecute() && Text() is not null;

    /// <summary>What would be inserted now, or null when there is nothing to insert.</summary>
    private string? Text()
    {
        if (kind == iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.FolderPath)
        {
            var folder = Path.TrimEndingDirectorySeparator(Screen.ViewModel.FolderOf(Screen.ActiveSide));
            return folder.Length == 0 ? null : Quote(folder);
        }
        var entries = kind == iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.Marked
            ? ActiveSelection()
            : ActiveOperableEntry() is { } current ? [current] : [];
        return entries.Count == 0 ? null : string.Join(' ', entries.Select(entry => Quote(entry.Name)));
    }

    private static string Quote(string name) => iTerminal.Presentation.Model.TerminalModel.QuoteName(name);

    protected override Task OpenAsync()
    {
        if (Text() is { } text)
        {
            var line = Screen.ViewModel.CommandText;
            Screen.ViewModel.CommandText = line.Length == 0 || line.EndsWith(' ') ? line + text : line + " " + text;
        }
        return Task.CompletedTask;
    }
}

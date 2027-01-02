using iConsole.Data;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>The keys that move the panels about: refresh, parent, root, swap, reverse the order and the drives.</summary>
public static class NavigationCommands
{
    public static IReadOnlyList<PanelCommand> All(MainScreen screen) =>
    [
        new RefreshCommand(screen),
        new ParentFolderCommand(screen),
        new RootFolderCommand(screen),
        new SwapPanelsCommand(screen),
        new ReverseSortCommand(screen),
        new DriveToggleCommand(screen, "Git history", ContainerType.Git, ConsoleKey.F6, GitUrl),
        new DriveToggleCommand(screen, "Recycle bin", ContainerType.Recycle, ConsoleKey.F8, _ => new Url(Container.RECYCLE)),
        new DriveToggleCommand(screen, "Docker containers", ContainerType.Docker, ConsoleKey.F9, _ => new Url(Container.DOCKER)),
    ];

    /// <summary>The history of the repository the folder is in, or the drive's own top outside one.</summary>
    private static Url GitUrl(string folder)
    {
        for (var directory = new DirectoryInfo(folder); directory is not null; directory = directory.Parent)
        {
            var dotGit = Path.Combine(directory.FullName, ".git");
            if (Directory.Exists(dotGit) || File.Exists(dotGit))
            {
                return iTerminal.Application.Services.Git.GitDriveUrl.Build(directory.FullName.TrimEnd(Path.DirectorySeparatorChar));
            }
        }
        return new Url(Container.GIT);
    }
}

/// <summary>Ctrl+R: the active panel is listed again.</summary>
public sealed class RefreshCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Refresh";

    public override string Description => "Reload the current folder content; a remote folder is connected again first.";

    public override Key? Key { get; init; } = new(ConsoleKey.R, false, false, true);

    protected override Task OpenAsync()
    {
        // A remote panel is connected again before it is listed: its session may have dropped since it was last read.
        if (Screen.ViewModel.DriveOf(Screen.ActiveSide) is not null)
        {
            Screen.ViewModel.ReconnectDrive(Screen.ActiveSide);
        }
        else
        {
            Screen.ViewModel.Relist(string.Empty);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+PageUp: the parent folder.</summary>
public sealed class ParentFolderCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Parent folder";

    public override string Description => "Go to the parent folder of the current location.";

    public override Key? Key { get; init; } = new(ConsoleKey.PageUp, false, false, true);

    protected override Task OpenAsync()
    {
        Screen.ViewModel.GoUp(Screen.ActiveSide);
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+\: the root of the drive the panel shows.</summary>
public sealed class RootFolderCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Root folder";

    public override string Description => "Jump to the root of the current drive or container.";

    public override Key? Key { get; init; } = new(ConsoleKey.Oem5, false, false, true);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        if (Screen.ViewModel.DriveOf(side) is { } drive)
        {
            Screen.ViewModel.OpenUrl(side, new Url(drive.Url.RootUrl));
        }
        else if (Path.GetPathRoot(Screen.ViewModel.FolderOf(side)) is { Length: > 0 } root)
        {
            Screen.ViewModel.NavigateTo(side, root);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+U: the two panels swap what they show.</summary>
public sealed class SwapPanelsCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Swap panels";

    public override string Description => "Swap the folders shown in the left and right panels.";

    public override Key? Key { get; init; } = new(ConsoleKey.U, false, false, true);

    protected override Task OpenAsync()
    {
        var left = Shown(PanelSide.Left);
        var right = Shown(PanelSide.Right);
        Screen.ViewModel.OpenUrl(PanelSide.Left, right);
        Screen.ViewModel.OpenUrl(PanelSide.Right, left);
        return Task.CompletedTask;
    }

    private Url Shown(PanelSide side) => Screen.ViewModel.DriveOf(side)?.Url ?? new Url(Screen.ViewModel.FolderOf(side));
}

/// <summary>Ctrl+Shift+U: the active panel's order the other way round, kept for the next start.</summary>
public sealed class ReverseSortCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Reverse the sort order";

    public override string Description => iConsole.Localization.UiText.Describe("Flip the sort direction of the focused panel, saved for the next start-up.");

    public override Key? Key { get; init; } = new(ConsoleKey.U, true, false, true);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var order = Screen.ViewModel.OrderOf(side);
        var reversed = order with { Descending = !order.Descending };
        Screen.ViewModel.SetOrder(side, reversed);
        Screen.Services.GetService<iTerminal.Application.Services.ISettingsService>()
            ?.Set(iTerminal.Domain.Model.PanelSort.SettingsKey(side.ToString()), reversed.ToSetting());
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+F6, Ctrl+F8 and Ctrl+F9: a drive in the active panel; pressed again on that drive, the folder it was opened from.</summary>
public sealed class DriveToggleCommand(MainScreen screen, string title, ContainerType type, ConsoleKey key, Func<string, Url> destination)
    : PanelCommand(screen)
{
    public override string Title => title;
    public override string Description => "Switch the panel between its drives.";

    public override Key? Key { get; init; } = new(key, false, false, true);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var folder = Screen.ViewModel.LocalFolderOf(side);
        if (Screen.ViewModel.DriveOf(side)?.Url.ContainerType == type)
        {
            Screen.ViewModel.NavigateTo(side, folder);
        }
        else
        {
            Screen.ViewModel.OpenUrl(side, destination(folder));
        }
        return Task.CompletedTask;
    }
}

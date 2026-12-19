using iConsole.Data;
using iTerminal.Presentation.Xaml.Screens;
using iTerminal.Presentation.Xaml.Services;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Insert from the menu: marks the row under the cursor, or unmarks it, and moves on. In a panel the key does it itself.</summary>
public sealed class MarkCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Mark";

    public override string Description => "Mark or unmark the row under the cursor and step down.";

    protected override Task OpenAsync()
    {
        Screen.ActivePanel.ViewModel.ToggleMark();
        return Task.CompletedTask;
    }
}

/// <summary>Edit > Mark All and Unmark All.</summary>
public sealed class MarkAllCommand(MainScreen screen, bool mark) : PanelCommand(screen)
{
    public override string Title => mark ? "Mark all" : "Unmark all";
    public override string Description => "Mark every row of the panel, or clear all the marks.";

    protected override Task OpenAsync()
    {
        Screen.ActivePanel.ViewModel.SetMarks(_ => true, mark);
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+M: the music catalog in the left panel and the playlist in the right one.</summary>
public sealed class MusicPanelsCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Music player";

    public override string Description => "Show the music catalog and the playlist as the two file panels.";

    public override Key? Key { get; init; } = new(ConsoleKey.M, true, false, true);

    protected override Task OpenAsync()
    {
        Screen.ViewModel.OpenUrl(Models.PanelSide.Left, new Url(Container.MUSIC_CATALOG));
        Screen.ViewModel.OpenUrl(Models.PanelSide.Right, new Url(Container.MUSIC_PLAYLIST));
        return Task.CompletedTask;
    }
}

/// <summary>A tool of the XAML projects (a widget, the calculator), run from the menu or by its key.</summary>
public sealed class ToolCommand(MainScreen screen, IXamlTool tool) : PanelCommand(screen)
{
    public IXamlTool Tool => tool;

    public override string Title => tool.Title;
    public override string Description => "Run this tool from the Tools menu.";

    public override Key? Key { get; init; } = tool.Key;

    protected override Task OpenAsync() => Screen.ShowDialogAsync(tool.Create(Screen.Services));
}

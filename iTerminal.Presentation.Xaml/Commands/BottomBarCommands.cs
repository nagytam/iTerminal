using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Ctrl+B: the bottom slot's next content — the AI bar, the command line, the shell, the PowerShell session.</summary>
public sealed class CycleBottomBarCommand(MainScreen screen) : Command
{
    public override string Title => "AI bar / terminal bar / shell";

    public override string Description => "Move the bar under the panels through the AI prompt, the terminal command line, the shell pane and an open PowerShell session, in turn.";

    public override Key? Key { get; init; } = new(ConsoleKey.B, false, false, true);

    public override Task ExecuteAsync(object? args)
    {
        screen.CycleBottomBar();
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+F: a menu of everything the bottom slot can show.</summary>
public sealed class SwitchBottomBarCommand(MainScreen screen) : Command
{
    public override string Title => "Switch terminal";

    public override string Description => "Choose what fills the bottom slot under the panels: the AI bar, the command line, a shell or a new one, or the full-screen command log.";

    public override Key? Key { get; init; } = new(ConsoleKey.F, true, false, true);

    public override Task ExecuteAsync(object? args) => screen.ShowBottomBarMenuAsync();
}

/// <summary>Ctrl+Shift+O: the command log over the whole screen, and back.</summary>
public sealed class CommandLogCommand(MainScreen screen) : Command
{
    public override string Title => "Full-screen command log";

    public override string Description => "Show or hide the terminal panel full screen: commands run one at a time, with their output kept.";

    public override Key? Key { get; init; } = new(ConsoleKey.O, true, false, true);

    public override Task ExecuteAsync(object? args)
    {
        screen.ToggleCommandLog();
        return Task.CompletedTask;
    }
}

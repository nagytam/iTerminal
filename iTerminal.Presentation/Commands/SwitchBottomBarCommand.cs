using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Domain.Model.Workspaces;
using iTerminal.Application.Services.Shell;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// Ctrl+Shift+F: a menu of everything the bottom slot can show, so any one of them is a choice away rather than some presses of
/// Ctrl+B: the AI bar, the command line, each shell of the pane, a new shell (one for each program installed here), an ended shell
/// to close, and the full-screen command log. The entry for what is shown now is marked with a bullet. Choosing an entry shows it
/// and gives it the focus.
/// </summary>
public class SwitchBottomBarCommand(Content? content, IPopoverService? popovers, IThemeService? themeService) : Command
{
    public override string Title => "Switch terminal";
    public override string Description => "Choose what fills the bottom slot under the panels: the AI bar, the command line, a shell or a new one, or the full-screen command log.";

    // Ctrl+Shift+F. Ctrl+Shift+Y is the online radio's (OnlineRadioDialogCommand), and the command was bound to it too, so the
    // radio never opened. The shell pane does not take this chord.
    public override Key? Key { get; init; } = new Key(ConsoleKey.F, true, false, true);

    public override bool CanExecute() => content is not null && popovers is not null && themeService is not null;

    public override async Task ExecuteAsync(object? args)
    {
        if (content is null || popovers is null || themeService is null) return;

        var items = BuildItems(content);
        var menu = new ContextMenu(popovers, themeService);
        foreach (var item in items)
        {
            menu.Items.Add(item);
        }

        // Above the bottom slot, where the menu does not cover the bar it is switching.
        var top = Math.Max(0, (int)content.ViewSize.Height - items.Count - 2);
        await menu.OpenAtAsync(content, new Position(2, top));
    }

    /// <summary>The menu's entries for the content as it is now: the bars first, then the shells, then the full-screen log.</summary>
    internal static List<ContextMenuItem> BuildItems(Content content)
    {
        var items = new List<ContextMenuItem>();
        var shown = content.CurrentBar;
        var ended = UiText.Get("EmbeddedTerminal.TabEnded", "(ended)");

        items.Add(Item(Mark(shown == WorkspaceBar.Ai, UiText.Get("BottomBar.AiBar", "AI bar")), content.ShowAiBar));
        items.Add(Item(Mark(shown == WorkspaceBar.Terminal, UiText.Get("BottomBar.CommandLine", "Command line")), content.ShowTerminalBar));

        if (content.HasShellPane)
        {
            items.Add(ContextMenuItem.Separator());
            var sessions = content.ShellSessions;
            for (var index = 0; index < sessions.Count; index++)
            {
                var session = sessions[index];
                var title = string.Format(UiText.Get("BottomBar.Shell", "Shell {0}: {1}"), index + 1, session.Title);
                if (session.HasEnded) title += " " + ended;
                var position = index;
                items.Add(Item(Mark(shown == WorkspaceBar.Shell && session.IsActive, title), () => content.ShowShellSession(position)));
            }

            var choices = content.ShellChoicesHere();
            if (choices.Count == 0)
            {
                items.Add(Item(UiText.Get("BottomBar.NewShell", "New shell"), () => content.NewShellSession(null)));
            }
            else
            {
                foreach (var choice in choices)
                {
                    var chosen = choice;
                    items.Add(Item(string.Format(UiText.Get("BottomBar.NewShellWith", "New {0}"), chosen.Name), () => content.NewShellSession(chosen)));
                }
            }

            for (var index = 0; index < sessions.Count; index++)
            {
                if (!sessions[index].HasEnded) continue;
                var position = index;
                items.Add(Item(string.Format(UiText.Get("BottomBar.CloseShell", "Close shell {0}: {1}"), index + 1, sessions[index].Title),
                    () => content.CloseEndedShellSession(position)));
            }
        }

        items.Add(ContextMenuItem.Separator());
        items.Add(Item(Mark(shown == WorkspaceBar.FullTerminal, UiText.Get("BottomBar.FullScreenLog", "Full-screen command log")), content.ShowFullTerminal));
        return items;
    }

    private static string Mark(bool current, string title) => (current ? "• " : "  ") + title;

    private static ContextMenuItem Item(string title, Action action) => new(title)
    {
        Execute = () =>
        {
            action();
            return Task.CompletedTask;
        },
    };
}

using iConsole.Data;

namespace iTerminal.Presentation.Controls.Terminals;

/// <summary>The keys the shell pane does not take, so that the screen gets them.</summary>
public static class ShellPaneKeys
{
    /// <summary>Ctrl+Shift+P: shows the shell pane, or leaves it.</summary>
    public static bool IsToggleKey(Key key) => key.ConsoleKey == ConsoleKey.P && key.Shift && !key.Alt && key.Control;

    /// <summary>Ctrl+B: moves the bottom bar to its next mode. Without this the program in the shell would take it.</summary>
    public static bool IsCycleKey(Key key) => key.ConsoleKey == ConsoleKey.B && key.Control && !key.Shift && !key.Alt;
}

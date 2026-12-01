namespace iTerminal.Core.Controls.Contents;

/// <summary>
/// What fills the bottom slot under the file panels. Ctrl+B cycles through them in this order: the AI prompt, the command
/// line, the shell pane, and back to the AI prompt.
/// </summary>
public enum BottomBarMode
{
    Ai,
    Terminal,
    Shell,
}

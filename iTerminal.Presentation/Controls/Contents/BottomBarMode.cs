namespace iTerminal.Presentation.Controls.Contents;

/// <summary>
/// What fills the bottom slot under the file panels. Ctrl+B cycles through them in this order: the AI prompt, the command
/// line, the shell pane, the PowerShell session (when one is open and the shell pane is not already on it), and back to the
/// AI prompt. <see cref="PowerShell"/> is the shell pane showing a PowerShell session; the pane is the same on screen.
/// </summary>
public enum BottomBarMode
{
    Ai,
    Terminal,
    Shell,
    PowerShell,
}

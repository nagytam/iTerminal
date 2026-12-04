namespace iTerminal.Core.AI;

public interface IUiService
{
    void ShowFilePanels();
    void ShowFullTerminal();
    void ShowTerminalBar();
    void ShowAiBar();
    void FocusLeftPanel();
    void FocusRightPanel();

    /// <summary>The names <see cref="OpenDialogAsync"/> accepts: the built-in ones, then the ones features contribute.</summary>
    IReadOnlyList<string> OpenableDialogNames { get; }

    /// <summary>Opens the dialog with this name. False when no dialog has that name.</summary>
    Task<bool> OpenDialogAsync(string name);

    /// <summary>
    /// Starts an installed shell (<c>bash</c>, <c>cmd</c>, <c>powershell</c>, ...) in the bottom slot and shows it, in the focused
    /// panel's folder. <c>default</c> or an empty name starts the place's own shell. Returns what happened, for the model to read.
    /// </summary>
    string OpenShell(string name);

    void Quit();
}

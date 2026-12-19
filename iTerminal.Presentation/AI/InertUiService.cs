using iTerminal.Application.Services.CommandPalette;

namespace iTerminal.Presentation.AI;

/// <summary>
/// The assistant's UI actions for a host that has no file-panel screen of its own: nothing is opened, focused or run, and the
/// assistant is told so (no dialog names, no commands, and a dialog or a command that did not run). A host with a screen replaces it.
/// </summary>
public sealed class InertUiService : IUiService
{
    public void ShowFilePanels() { }

    public void ShowFullTerminal() { }

    public void ShowTerminalBar() { }

    public void ShowAiBar() { }

    public void FocusLeftPanel() { }

    public void FocusRightPanel() { }

    public IReadOnlyList<string> OpenableDialogNames { get; } = [];

    public Task<bool> OpenDialogAsync(string name) => Task.FromResult(false);

    public string OpenShell(string name) => "No shell can be opened in this window.";

    public IReadOnlyList<PaletteEntry> CommandsOffered(string panel) => [];

    public Task<bool> RunCommandAsync(string panel, PaletteEntry entry) => Task.FromResult(false);

    public void Quit() { }
}

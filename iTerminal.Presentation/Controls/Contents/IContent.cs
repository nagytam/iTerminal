namespace iTerminal.Presentation.Controls.Contents;

public interface IContent
{
    void ShowFilePanels();
    void ShowFullTerminal();
    void ShowTerminalBar();
    void ShowAiBar();
    void ShowShellBar();
    void FocusLeftPanel();
    void FocusRightPanel();
    void FocusAiBar();
    void FocusTerminalBar();
}

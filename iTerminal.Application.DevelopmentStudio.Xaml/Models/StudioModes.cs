namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>The modes the studio's panels show, moved out of the original dialog (the XAML studio lists them).</summary>
public static class StudioModes
{
    /// <summary>The explorer's tabs.</summary>
    public enum ExplorerMode { Solution, Tests, Files, Specs, Worktrees, Documents }

    /// <summary>The tabs of the bottom output panel.</summary>
    public enum OutputTab { Output, Errors, Analysis, Debug, Coverage, Profile }
}

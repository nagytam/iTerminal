namespace iTerminal.Presentation.Services.DialogCommands;

/// <summary>A command that can be offered for the file under the focus only when it has a local file to print.</summary>
public interface IPrintableFileCommand
{
    bool HasPrintableFile { get; }
}

using iConsole.Controls;
using iConsole.Data;

namespace iTerminal.Presentation.Services.Clipboard;

/// <summary>
/// Copies or moves files into a folder for a paste, with the progress window and the conflict prompts. The transfer
/// commands it runs live in the XAML presentation project, which an application registers in place of the inert default.
/// </summary>
public interface IFilePasteRunner
{
    Task StartAsync(bool cut, Control host, IReadOnlyList<Url> sources, IReadOnlyList<Url> targets, Url targetFolder);
}

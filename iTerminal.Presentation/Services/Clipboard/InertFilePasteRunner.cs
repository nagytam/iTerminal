using iConsole.Controls;
using iConsole.Data;

namespace iTerminal.Presentation.Services.Clipboard;

/// <summary>
/// The paste of a host without the original transfer dialogs: nothing is copied or moved, so a paste does nothing rather than
/// reach a dialog that is not there.
/// </summary>
public sealed class InertFilePasteRunner : IFilePasteRunner
{
    public Task StartAsync(bool cut, Control host, IReadOnlyList<Url> sources, IReadOnlyList<Url> targets, Url targetFolder) => Task.CompletedTask;
}

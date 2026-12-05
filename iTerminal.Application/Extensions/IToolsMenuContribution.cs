using iConsole.Commands;

namespace iTerminal.Application.Extensions;

/// <summary>
/// A Tools menu entry that a feature outside iTerminal.Presentation adds (the online information widgets, for one). The
/// menu places it in the submenu named by <see cref="Group"/>: "files", "net", "office", "games" or "sys".
/// </summary>
public interface IToolsMenuContribution
{
    string Group { get; }

    ICommand Command { get; }
}

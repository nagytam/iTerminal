using iConsole.Commands;

namespace iTerminal.Application.Extensions;

/// <summary>
/// An entry of the Development menu that a feature outside iTerminal.Presentation adds (the Development studio, for one).
/// The menu lists the entries in the order they are registered, after the entries it builds itself.
/// </summary>
public interface IDevelopmentMenuContribution
{
    ICommand Command { get; }
}

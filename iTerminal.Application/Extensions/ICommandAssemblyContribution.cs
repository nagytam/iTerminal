using System.Reflection;

namespace iTerminal.Application.Extensions;

/// <summary>
/// An assembly whose commands the key map may bind by name (keymap.json), beyond iConsole and iTerminal.Application, which the
/// key map always scans. The Presentation assembly and each feature project register theirs here.
/// </summary>
public interface ICommandAssemblyContribution
{
    Assembly Assembly { get; }
}

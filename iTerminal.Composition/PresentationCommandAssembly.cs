using System.Reflection;
using iTerminal.Application.Extensions;

namespace iTerminal.Composition;

/// <summary>The Presentation assembly, whose commands the key map binds by name (keymap.json).</summary>
internal sealed record PresentationCommandAssembly(Assembly Assembly) : ICommandAssemblyContribution;

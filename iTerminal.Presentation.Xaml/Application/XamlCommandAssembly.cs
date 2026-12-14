using System.Reflection;
using iTerminal.Application.Extensions;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// The XAML app's own command assembly. The key map (<c>keymap.json</c>) binds commands by name from the assemblies it scans, so
/// the XAML commands are reachable from it only when this contribution is registered.
/// </summary>
public sealed record XamlCommandAssembly(Assembly Assembly) : ICommandAssemblyContribution;

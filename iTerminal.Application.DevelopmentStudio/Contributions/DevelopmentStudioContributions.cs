using iTerminal.Application.Extensions;
using iConsole.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Contributions;

/// <summary>A Development menu entry the studio adds to the menu bar of iTerminal.Presentation.</summary>
public sealed record DevelopmentStudioDevelopmentMenuEntry(ICommand Command) : IDevelopmentMenuContribution;

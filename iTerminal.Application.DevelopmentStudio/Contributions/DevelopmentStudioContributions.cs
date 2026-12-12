using iTerminal.Application.Extensions;
using iConsole.Commands;
using iConsole.Dialogs;
using iTerminal.Application.DevelopmentStudio.Dialogs;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Contributions;

/// <summary>A Development menu entry the studio adds to the menu bar of iTerminal.Presentation.</summary>
public sealed record DevelopmentStudioDevelopmentMenuEntry(ICommand Command) : IDevelopmentMenuContribution;

/// <summary>Opens a solution in a fresh studio dialog, scoped to that solution (F3 on a <c>.sln</c> or <c>.slnx</c>).</summary>
public sealed class DevelopmentStudioSolutionDialogFactory(IServiceProvider services) : ISolutionDialogFactory
{
    public Dialog Create(string solutionPath)
    {
        var dialog = services.GetRequiredService<DevelopmentStudioDialog>();
        dialog.SolutionPath = solutionPath;
        return dialog;
    }
}

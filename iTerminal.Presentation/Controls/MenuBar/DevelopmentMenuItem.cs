using iConsole.Commands;
using iConsole.Controls;
using iConsole.Services;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>
/// The Development menu of the menu bar, beside Tools. It lists the development tools: the Development studio, which
/// arrives from its own project as a contribution, and the Virtual machine manager, which is built in. The menu is
/// added to the bar only when it has an entry (see <see cref="TerminalMenuBar"/>).
/// </summary>
public class DevelopmentMenuItem : MenuItem
{
    public DevelopmentMenuItem(
        IThemeService themeService,
        VirtualMachineManagerDialog? virtualMachineManagerDialog = null,
        IEnumerable<IDevelopmentMenuContribution>? contributions = null)
        : base("Development", null, [], themeService)
    {
        HotKeyChar = 'D';

        bool hasContribution = false;
        foreach (IDevelopmentMenuContribution contribution in contributions ?? [])
        {
            AddMenuItem(CreateEntry(contribution.Command, themeService));
            hasContribution = true;
        }

        if (virtualMachineManagerDialog is not null && VirtualMachineManagerDialogCommand.IsSupported)
        {
            if (hasContribution)
            {
                AddMenuItem(new MenuItem("-", null, [], themeService));
            }

            AddMenuItem(CreateEntry(new VirtualMachineManagerDialogCommand(virtualMachineManagerDialog), themeService));
        }
    }

    /// <summary>Whether the menu has an entry to show; an empty menu is left off the bar.</summary>
    public bool HasEntries => MenuItems.Count > 0;

    private static MenuItem CreateEntry(ICommand command, IThemeService themeService)
    {
        string label = string.IsNullOrEmpty(command.KeyDisplayText)
            ? command.Title
            : $"{command.Title}\t{command.KeyDisplayText}";
        return new MenuItem(label, command, [], themeService);
    }
}

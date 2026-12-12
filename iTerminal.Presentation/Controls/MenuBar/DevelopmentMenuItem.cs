using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Commands.Drives;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>
/// The Development menu of the menu bar, beside Tools. It lists the development tools: the Git client, the Docker
/// containers drive, the Development studio, which arrives from its own project as a contribution, and the Virtual
/// machine manager, which is built in. The groups are separated by a rule. The menu is added to the bar only when it
/// has an entry (see <see cref="TerminalMenuBar"/>).
/// </summary>
public class DevelopmentMenuItem : MenuItem
{
    public DevelopmentMenuItem(IDialogCommandScope dialogs, IThemeService themeService, IEnumerable<IDevelopmentMenuContribution>? contributions = null, IContentModelService? contentModelService = null)
        : base("Development", null, [], themeService)
    {
        HotKeyChar = 'D';

        AddMenuItem(CreateEntry(dialogs.Command(DialogCommandKind.GitClientDialog), themeService));

        if (contentModelService is not null)
        {
            AddMenuItem(CreateEntry(new DockerDriveCommand(contentModelService), themeService));
        }

        List<IDevelopmentMenuContribution> studio = (contributions ?? []).ToList();
        if (studio.Count > 0)
        {
            AddGroupRule(themeService);
            foreach (IDevelopmentMenuContribution contribution in studio)
            {
                AddMenuItem(CreateEntry(contribution.Command, themeService));
            }
        }

        if (dialogs.Supports(DialogCommandKind.VirtualMachineManagerDialog))
        {
            AddGroupRule(themeService);
            AddMenuItem(CreateEntry(dialogs.Command(DialogCommandKind.VirtualMachineManagerDialog), themeService));
        }
    }

    /// <summary>A rule before a group, but not before the first one.</summary>
    private void AddGroupRule(IThemeService themeService)
    {
        if (MenuItems.Count > 0)
        {
            AddMenuItem(new MenuItem("-", null, [], themeService));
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

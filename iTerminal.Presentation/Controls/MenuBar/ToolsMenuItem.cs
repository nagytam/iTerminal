using iTerminal.Presentation.Services.DialogCommands;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iConsole.Controls;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Extensions;

namespace iTerminal.Presentation.Controls.MenuBar;

public class ToolsMenuItem : MenuItem
{
    public ToolsMenuItem(IDialogCommandScope dialogs, iConsole.Interfaces.IContentModelService contentModelService, IThemeService themeService, iTerminal.Application.Services.ISettingsService? settingsService = null, iTerminal.Application.Services.Elevation.IElevationService? elevationService = null, INotificationService? notificationService = null, IEnumerable<IToolsMenuContribution>? widgetContributions = null)
        : base("Tools", null, [], themeService)
    {
        HotKeyChar = 'T';

        AddMenuItem(new MenuItem("Terminal\tF2",          dialogs.Command(DialogCommandKind.TerminalDialog), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Disk Manager\tAlt+F9", dialogs.Command(DialogCommandKind.DiskManagerDialog), [], themeService));
        AddMenuItem(new MenuItem("Network Manager\tCtrl+F5",   dialogs.Command(DialogCommandKind.NetworkManagerDialog), [], themeService));
        AddMenuItem(new MenuItem("iPhone Browser\tAlt+F11",      dialogs.Command(DialogCommandKind.IPhoneBrowserDialog), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Settings\tShift+F8",         dialogs.Command(DialogCommandKind.SettingsDialog), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Task Manager\tF9",           dialogs.Command(DialogCommandKind.TaskManagerDialog), [], themeService));
        AddMenuItem(new MenuItem("Process Manager\tAlt+F12", dialogs.Command(DialogCommandKind.ProcessManagerDialog), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Scan…\tCtrl+Shift+I", dialogs.Command(DialogCommandKind.ScannerDialog, contentModelService), [], themeService));

        AddMenuItem(new MenuItem("System Info\tCtrl+F11",      dialogs.Command(DialogCommandKind.SystemInfoDialog), [], themeService));

        // The app's larger features were reachable only through hot keys nothing listed — no menu
        // led to the Git client, the document search or the calculator. Their labels are built
        // from the commands themselves, so the menu cannot teach a key the command does not answer to.
        Dictionary<string, List<iConsole.Commands.ICommand>> groups = new[] { "files", "media", "net", "office", "games", "sys" }.ToDictionary(k => k, _ => new List<iConsole.Commands.ICommand>());
        // Both chords (Ctrl+Shift+M and Ctrl+F7) come from the command, so the label cannot drift from them.
        // The video and radio players follow it from the widgets.
        groups["media"].Add(new iTerminal.Presentation.Commands.Music.MusicPanelsCommand(contentModelService));
        groups["media"].Add(dialogs.Command(DialogCommandKind.VoiceRecorderDialog));
        groups["files"].Add(dialogs.Command(DialogCommandKind.DocumentManagerDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.NetworkBrowserDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.NetworkToolsDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.FileTransferDialog, contentModelService));
        groups["files"].Add(dialogs.Command(DialogCommandKind.PackageManagerDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.CalculatorDialog));
        if (dialogs.Supports(DialogCommandKind.UserGroupManagerDialog)) groups["sys"].Add(dialogs.Command(DialogCommandKind.UserGroupManagerDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.UnitConverterDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.CalendarDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.WatchDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.ToDoListDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.MailDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.WebBrowserDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.TorrentManagerDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.ContactManagerDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.EnvironmentVariablesDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.PerformanceBenchmarkDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.TicTacToeDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.ChessDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.GoDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.NineMensMorrisDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.SnakeDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.TetrisDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.RiskDialog));
        groups["games"].Add(dialogs.Command(DialogCommandKind.JassDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.BluetoothDeviceManagerDialog));
        groups["net"].Add(dialogs.Command(DialogCommandKind.RemoteConnectionManagerDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.WorkspaceManagerDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.LanguageDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.PluginManagerDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.PasswordManagerDialog));
        groups["office"].Add(dialogs.Command(DialogCommandKind.RecipeManagerDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.SystemSettingsDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.RuntimeDependencyDialog));
        groups["sys"].Add(dialogs.Command(DialogCommandKind.SoftwareUpdates));
        groups["files"].Add(dialogs.Command(DialogCommandKind.DiskUsageDialog, contentModelService));
        groups["files"].Add(dialogs.Command(DialogCommandKind.DuplicateFinderDialog, contentModelService));
        // Entries that features outside this assembly add (the online information widgets). They follow the entries above in their submenu.
        foreach (IToolsMenuContribution contribution in widgetContributions ?? [])
        {
            if (groups.TryGetValue(contribution.Group, out List<iConsole.Commands.ICommand>? group))
            {
                group.Add(contribution.Command);
            }
        }

        if (elevationService is not null)
        {
            groups["sys"].Add(new RestartAsAdministratorCommand(elevationService, notificationService));
            groups["sys"].Add(new RunAsAdministratorCommand(contentModelService, elevationService, notificationService));
        }

        // Related tools live in a submenu each — files, network, office, games, system — rather than in one
        // run of forty rows. The submenus follow the top-level entries, after a single separator.
        // The English titles are the source text; MenuItem.Localize translates them through Menu.<title>.
        Dictionary<string, string> groupTitles = new()
        {
            ["files"] = "Files",
            ["media"] = "Media",
            ["net"] = "Network",
            ["office"] = "Office",
            ["games"] = "Games",
            ["sys"] = "System",
        };
        List<MenuItem> submenus = [];
        foreach ((string key, List<iConsole.Commands.ICommand> group) in groups)
        {
            List<MenuItem> entries = [];
            // The theme chooser leads the System submenu. Its label keeps the "Theme Manager" wording the menu has
            // always shown, so the Menu.ThemeManager translations still apply.
            if (key == "sys")
            {
                entries.Add(new MenuItem("Theme Manager\tAlt+F6", dialogs.Command(DialogCommandKind.ThemeManagerDialog), [], themeService));
            }

            foreach (iConsole.Commands.ICommand command in group)
            {
                string label = string.IsNullOrEmpty(command.KeyDisplayText)
                    ? command.Title
                    : $"{command.Title}\t{command.KeyDisplayText}";
                entries.Add(new MenuItem(label, command, [], themeService));
            }

            if (entries.Count == 0)
            {
                continue;
            }

            submenus.Add(new MenuItem(groupTitles[key], null, entries, themeService));
        }

        if (submenus.Count > 0)
        {
            AddMenuItem(new MenuItem("-", null, [], themeService));
            foreach (MenuItem submenu in submenus)
            {
                AddMenuItem(submenu);
            }
        }
    }
}

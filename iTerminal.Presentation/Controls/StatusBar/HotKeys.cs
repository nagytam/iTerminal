using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Controls.StatusBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Interop;
using iConsole.Localization;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Dialogs.Git;
using iTerminal.Presentation.Dialogs.PackageManager;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Git;
using iTerminal.Application.Services.Remote;

namespace iTerminal.Presentation.Controls.StatusBar;

public class HotKeys : StatusBarItem
{
    protected bool IsShiftActive { get; set; }
    protected bool IsControlActive { get; set; }
    protected bool IsAltActive { get; set; }

    public HotKeys(
        TaskManagerDialog taskManagerDialog,
        ProcessManagerDialog processManagerDialog,
        FileViewerDialog fileViewerDialog,
        TextFileEditorDialog textFileEditorDialog,
        CreateFolderDialog createFolderDialog,
        CreateFileDialog createFileDialog,
        DeleteDialog deleteDialog,
        RenameDialog renameDialog,
        DiskManagerDialog diskManagerDialog,
        ThemeManagerDialog themeManagerDialog,
        CopyDialog copyDialog,
        HelpDialog helpDialog,
        TerminalDialog terminalDialog,
        AboutDialog aboutDialog,
        SystemInfoDialog systemInfoDialog,
        NetworkManagerDialog networkManagerDialog,
        IPhoneBrowserDialog iPhoneBrowserDialog,
        SettingsDialog settingsDialog,
        GitClientDialog gitClientDialog,
        iTerminal.Presentation.Dialogs.Calculator.CalculatorDialog calculatorDialog,
        iTerminal.Presentation.Dialogs.UnitConverter.UnitConverterDialog unitConverterDialog,
        PackageManagerDialog packageManagerDialog,
        iTerminal.Presentation.Dialogs.Documents.DocumentManagerDialog documentManagerDialog,
        IContentModelService contentModelService,
        FolderHistoryService folderHistoryService,
        DriveInfoModel driveInfoModel,
        FolderIndexModel folderIndexModel,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        ISettingsService settingsService,
        IFrequentExecutionGuardService frequentExecutionGuardService,
        IThemeService themeService,
        INetworkDiscoveryService networkDiscoveryService,
        INetworkProfileService networkProfileService,
        IRemoteConnectionService remoteConnectionService,
        IPasswordManager passwordManager,
        ISolutionDialogFactory? solutionDialogFactory = null,
        iTerminal.Presentation.Dialogs.Music.MusicFileViewerDialog? musicFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Video.VideoFileViewerDialog? videoFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Video.ImageFileViewerDialog? imageFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Web.WebBrowserDialog? webBrowserDialog = null,
        iConsole.Dialogs.XmlViewerDialog? xmlViewerDialog = null,
        iConsole.Dialogs.JsonViewerDialog? jsonViewerDialog = null,
        iConsole.Dialogs.CsvViewerDialog? csvViewerDialog = null,
        iTerminal.Presentation.Dialogs.Search.FindFilesDialog? findFilesDialog = null,
        CompressDialog? compressDialog = null,
        ExtractDialog? extractDialog = null,
        CommandPaletteDialog? commandPaletteDialog = null,
        CompareFoldersDialog? compareFoldersDialog = null,
        iTerminal.Application.Services.FileAssociations.FileAssociationRunner? fileAssociations = null,
        DiskUsageDialog? diskUsageDialog = null,
        iTerminal.Application.Services.Elevation.IElevationService? elevationService = null,
        INotificationService? notificationService = null,
        DuplicateFinderDialog? duplicateFinderDialog = null,
        SystemSettingsDialog? systemSettingsDialog = null,
        LanguageDialog? languageDialog = null,
        ILocalizer? localizer = null,
        iTerminal.Presentation.Dialogs.Torrents.TorrentManagerDialog? torrentManagerDialog = null,
        iTerminal.Presentation.Dialogs.Bluetooth.BluetoothDeviceManagerDialog? bluetoothDeviceManagerDialog = null,
        VirtualMachineManagerDialog? virtualMachineManagerDialog = null,
        iConsole.Dialogs.SqliteViewerDialog? sqliteViewerDialog = null,
        iConsole.Dialogs.HdfViewerDialog? hdfViewerDialog = null,
        iConsole.Dialogs.ExecutableAnalysisDialog? executableAnalysisDialog = null,
        iConsole.Dialogs.XpsViewerDialog? xpsViewerDialog = null,
        iConsole.Dialogs.CertificateViewerDialog? certificateViewerDialog = null,
        iConsole.Dialogs.HarViewerDialog? harViewerDialog = null,
        iConsole.Dialogs.ParquetViewerDialog? parquetViewerDialog = null,
        iConsole.Dialogs.MarkdownViewerDialog? markdownViewerDialog = null,
        iConsole.Dialogs.YamlViewerDialog? yamlViewerDialog = null,
        iConsole.Dialogs.TomlViewerDialog? tomlViewerDialog = null,
        iConsole.Dialogs.DbfViewerDialog? dbfViewerDialog = null,
        IGitService? gitService = null,
        iTerminal.Presentation.Dialogs.Git.GitSyncDialog? gitSyncDialog = null,
        iConsole.Tasks.TaskManager? taskManager = null,
        IPromptService? promptService = null,
        iConsole.Viewers.FileViewerRegistry? fileViewers = null,
        iConsole.Viewers.FileEditorRegistry? fileEditors = null,
        IEnumerable<IStatusBarHotKey>? extraHotKeys = null)
        : base(themeService)
    {
        ViewSize = new Size(1, 1);

        var helpDialogCommand = new HelpDialogCommand(helpDialog);
        var terminalDialogCommand = new TerminalDialogCommand(terminalDialog);
        var taskManagerDialogCommand = new TaskManagerDialogCommand(taskManagerDialog);
        var themeManagerDialogCommand = new ThemeManagerDialogCommand(themeManagerDialog);
        AddCommand(new ProcessManagerDialogCommand(processManagerDialog));
        if (bluetoothDeviceManagerDialog is not null)
        {
            AddCommand(new BluetoothDeviceManagerDialogCommand(bluetoothDeviceManagerDialog));
        }
        if (virtualMachineManagerDialog is not null && VirtualMachineManagerDialogCommand.IsSupported)
        {
            AddCommand(new VirtualMachineManagerDialogCommand(virtualMachineManagerDialog));
        }
        var screenManagerDialogCommand = new ScreenManagerDialogCommand(themeService);
        var viewTextFileCommand = new ViewFileDialogCommand(fileViewerDialog, contentModelService, solutionDialogFactory, musicFileViewerDialog, videoFileViewerDialog, imageFileViewerDialog, xmlViewerDialog, jsonViewerDialog, csvViewerDialog, webBrowserDialog, sqliteViewerDialog: sqliteViewerDialog, hdfViewerDialog: hdfViewerDialog, executableAnalysisDialog: executableAnalysisDialog, xpsViewerDialog: xpsViewerDialog, certificateViewerDialog: certificateViewerDialog, harViewerDialog: harViewerDialog, parquetViewerDialog: parquetViewerDialog, markdownViewerDialog: markdownViewerDialog, yamlViewerDialog: yamlViewerDialog, tomlViewerDialog: tomlViewerDialog, dbfViewerDialog: dbfViewerDialog, fileViewers: fileViewers);
        var editTextFileCommand = new EditTextFileDialogCommand(textFileEditorDialog, contentModelService, fileAssociations, fileEditors);
        var createFolderDialogCommand = new CreateFolderDialogCommand(createFolderDialog, contentModelService);
        var createFileDialogCommand = new CreateFileDialogCommand(createFileDialog, contentModelService);
        var deleteDialogCommand = new DeleteDialogCommand(deleteDialog, contentModelService, notificationService);
        var renameDialogCommand = new RenameDialogCommand(renameDialog, contentModelService, notificationService);
        AddCommand(new DiskManagerDialogCommand(diskManagerDialog));
        if (diskUsageDialog is not null)
        {
            AddCommand(new DiskUsageDialogCommand(diskUsageDialog, contentModelService));
        }

        if (duplicateFinderDialog is not null)
        {
            AddCommand(new DuplicateFinderDialogCommand(duplicateFinderDialog, contentModelService));
        }

        if (elevationService is not null)
        {
            AddCommand(new RestartAsAdministratorCommand(elevationService, notificationService));
            AddCommand(new RunAsAdministratorCommand(contentModelService, elevationService, notificationService));
        }
        AddCommand(new IPhoneBrowserDialogCommand(iPhoneBrowserDialog));
        AddCommand(new iTerminal.Presentation.Commands.Music.MusicPanelsCommand(contentModelService));
        var quitCommand = new QuitWithConfirmationCommand(taskManager, promptService);
        var copyDialogCommand = new CopyDialogCommand(copyDialog, contentModelService, notificationService);
        var aboutDialogCommand = new AboutDialogCommand(aboutDialog);
        var systemInfoDialogCommand = new SystemInfoDialogCommand(systemInfoDialog);
        AddCommand(systemInfoDialogCommand);
        var networkManagerDialogCommand = new NetworkManagerDialogCommand(networkManagerDialog);
        var settingsDialogCommand = new SettingsDialogCommand(settingsDialog);
        var driveSelectorDialogCommand = new FolderSelectorDialogCommand(
            contentModelService,
            folderHistoryService,
            driveInfoModel,
            folderIndexModel, 
            beepService,
            dateTimeProviderService,
            settingsService,
            frequentExecutionGuardService,
            themeService,
            networkDiscoveryService,
            networkProfileService,
            remoteConnectionService,
            passwordManager,
            promptService,
            helpDialog);

        // Names the area that has the focus when it is not a file panel (the AI chat, a shell, the terminal panel), so the
        // bar says why its file buttons are gone. Laid out first in the row by LayoutHotKeysRow.
        _focusKindLabel = new Label("", themeService) { IsBold = true, IsVisible = false };
        AddControl(_focusKindLabel);

        var helpDialogButton = new Button("F1-Help", helpDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(9, 1)
        };
        AddControl(helpDialogButton);
        if (commandPaletteDialog is not null)
        {
            var commandPaletteButton = new Button("Shift-F1-Commands", new CommandPaletteDialogCommand(commandPaletteDialog), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(18, 1),
                IsVisible = false,
            };
            AddControl(commandPaletteButton);
        }
        var terminalDialogButton = new Button("F2-Terminal", terminalDialogCommand, themeService)
        {
            Position = new Position(9, 0),
            ViewSize = new Size(13, 1)
        };
        AddControl(terminalDialogButton);
        // Tab completes on the terminal command line; the layout offers it only while that line has the focus.
        var tabCompleteButton = new Button("Tab-Complete", new TerminalCompleteCommand(), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(13, 1),
            IsVisible = false,
        };
        AddControl(tabCompleteButton);
        var viewTextFileButton = new Button("F3-View", viewTextFileCommand, themeService)
        {
            Position = new Position(22, 0),
            ViewSize = new Size(9, 1)
        };
        AddControl(viewTextFileButton);
        var editTextFileButton = new Button("F4-Edit", editTextFileCommand, themeService)
        {
            Position = new Position(31, 0),
            ViewSize = new Size(9, 1)
        };
        AddControl(editTextFileButton);
        var copyDialogButton = new Button("F5-Copy", copyDialogCommand, themeService)
        {
            Position = new Position(40, 0),
            ViewSize = new Size(9, 1)
        };
        AddControl(copyDialogButton);
        var renameDialogButton = new Button("F6-Rename", renameDialogCommand, themeService)
        {
            Position = new Position(49, 0),
            ViewSize = new Size(11, 1)
        };
        AddControl(renameDialogButton);
        var findFilesDialogButton = new Button("F7-Find", new FindFilesDialogCommand(findFilesDialog!), themeService)
        {
            Position = new Position(60, 0),
            ViewSize = new Size(9, 1)
        };
        AddControl(findFilesDialogButton);
        var deleteDialogButton = new Button("F8-Delete", deleteDialogCommand, themeService)
        {
            Position = new Position(71, 0),
            ViewSize = new Size(11, 1),
            IsDestructive = true
        };
        AddControl(deleteDialogButton);
        var taskManagerDialogButton = new Button("F9-Tasks", taskManagerDialogCommand, themeService)
        {
            Position = new Position(82, 0),
            ViewSize = new Size(10, 1)
        };
        AddControl(taskManagerDialogButton);
        var quitButton = new Button("F10-Quit", quitCommand, themeService)
        {
            Position = new Position(92, 0),
            ViewSize = new Size(10, 1)
        };
        AddControl(quitButton);
        var screenManagerDialogButton = new Button("F12-Screens", screenManagerDialogCommand, themeService)
        {
            Position = new Position(102, 0),
            ViewSize = new Size(13, 1)
        };
        AddControl(screenManagerDialogButton);

        var createFileDialogButton = new Button("Shift-F4-Create", createFileDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(14, 1),
            IsVisible = false,
        };
        AddControl(createFileDialogButton);

        if (compareFoldersDialog is not null)
        {
            var compareButton = new Button("Shift-F2-Compare", new CompareFoldersDialogCommand(compareFoldersDialog, contentModelService), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(17, 1),
                IsVisible = false,
            };
            AddControl(compareButton);
        }

        if (extractDialog is not null)
        {
            var extractDialogButton = new Button("Shift-F5-Unpack", new ExtractDialogCommand(extractDialog, contentModelService), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(16, 1),
                IsVisible = false,
            };
            AddControl(extractDialogButton);
        }

        var createFolderDialogButton = new Button("Shift-F7-Folder", createFolderDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(16, 1),
            IsVisible = false,
        };
        AddControl(createFolderDialogButton);

        var settingsDialogButton = new Button("Shift-F8-Settings", settingsDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(14, 1),
            IsVisible = false
        };
        AddControl(settingsDialogButton);

        var driveSelectorDialogButton = new Button("Ctrl-F1-Folders", driveSelectorDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(14, 1),
            IsVisible = false
        };
        AddControl(driveSelectorDialogButton);
        // The drives that open in a panel. Ctrl+F3 sits next to F3 (view) because it is the glance
        // that does not leave the listing.
        var previewButton = new Button("Ctrl-F3-Preview", new iTerminal.Presentation.Commands.Drives.TogglePreviewCommand(contentModelService), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(16, 1),
            IsVisible = false
        };
        AddControl(previewButton);
        var gitDriveButton = new Button("Ctrl-F6-History", new iTerminal.Presentation.Commands.Drives.GitDriveCommand(contentModelService), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(16, 1),
            IsVisible = false
        };
        AddControl(gitDriveButton);
        var dockerDriveButton = new Button("Ctrl-F9-Docker", new iTerminal.Presentation.Commands.Drives.DockerDriveCommand(contentModelService), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(15, 1),
            IsVisible = false
        };
        AddControl(dockerDriveButton);
        // The container keys: offered only while the cursor is on a container row (see the layout's gate below).
        var startStopContainerButton = new Button("Shift-F9-Start/stop", new iTerminal.Presentation.Commands.Docker.StartStopContainerCommand(null, contentModelService), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(20, 1),
            IsVisible = false
        };
        AddControl(startStopContainerButton);
        var restartContainerButton = new Button("Ctrl-Shift-F9-Restart", new iTerminal.Presentation.Commands.Docker.RestartContainerCommand(null, contentModelService), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(22, 1),
            IsVisible = false
        };
        AddControl(restartContainerButton);
        var recycleDriveButton = new Button("Ctrl-F8-Recycle", new iTerminal.Presentation.Commands.Drives.RecycleDriveCommand(contentModelService), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(16, 1),
            IsVisible = false
        };
        AddControl(recycleDriveButton);

        var networkManagerDialogButton = new Button("Ctrl-F5-Networks", networkManagerDialogCommand, themeService)
        {
            Position = new Position(28, 0),
            ViewSize = new Size(14, 1),
            IsVisible = false
        };
        AddControl(networkManagerDialogButton);

        var gitClientDialogButton = new Button("Ctrl-G-Git", new GitClientDialogCommand(gitClientDialog), themeService)
        {
            Position = new Position(56, 0),
            ViewSize = new Size(11, 1),
            IsVisible = false
        };
        AddControl(gitClientDialogButton);

        // Git sync: opens the sync dialog. Shown in the Ctrl layer only while the focused folder is in a working tree.
        if (gitSyncDialog is not null)
        {
            var gitSyncButton = new Button("Ctrl-Shift-G-Sync", new GitSyncCommand(gitSyncDialog, contentModelService), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(18, 1),
                IsVisible = false
            };
            AddControl(gitSyncButton);
        }

        var calculatorDialogButton = new Button("Ctrl-A-Calc", new CalculatorDialogCommand(calculatorDialog), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(12, 1),
            IsVisible = false
        };
        AddControl(calculatorDialogButton);

        var unitConverterDialogButton = new Button("Shift-Alt-F5-Convert", new UnitConverterDialogCommand(unitConverterDialog), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(21, 1),
            IsVisible = false
        };
        AddControl(unitConverterDialogButton);

        var packageManagerDialogButton = new Button("Alt-F8-Packages", new PackageManagerDialogCommand(packageManagerDialog), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(16, 1),
            IsVisible = false
        };
        AddControl(packageManagerDialogButton);

        var documentManagerDialogButton = new Button("Alt-F3-Documents", new DocumentManagerDialogCommand(documentManagerDialog), themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(18, 1),
            IsVisible = false
        };
        AddControl(documentManagerDialogButton);

        if (compressDialog is not null)
        {
            var compressDialogButton = new Button("Alt-F5-Pack", new CompressDialogCommand(compressDialog, contentModelService), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(13, 1),
                IsVisible = false
            };
            AddControl(compressDialogButton);
        }

        var themeManagerDialogButton = new Button("Alt-F6-Themes", themeManagerDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(14, 1),
            IsVisible = false
        };
        AddControl(themeManagerDialogButton);
        var aboutDialogButton = new Button("Shift-Ctrl-Alt-F1-About", aboutDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(14, 1),
            IsVisible = false
        };
        AddControl(aboutDialogButton);
        var systemInfoDialogButton = new Button("Ctrl-F11-SysInfo", systemInfoDialogCommand, themeService)
        {
            Position = new Position(0, 0),
            ViewSize = new Size(17, 1),
            IsVisible = false
        };
        AddControl(systemInfoDialogButton);

        if (systemSettingsDialog is not null)
        {
            var systemSettingsDialogButton = new Button("Shift-Ctrl-F10-SysSet", new SystemSettingsDialogCommand(systemSettingsDialog), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(17, 1),
                IsVisible = false
            };
            AddControl(systemSettingsDialogButton);
        }

        if (torrentManagerDialog is not null)
        {
            var torrentManagerDialogButton = new Button("Shift-Ctrl-F1-BitTorrent", new TorrentManagerDialogCommand(torrentManagerDialog), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(24, 1),
                IsVisible = false
            };
            AddControl(torrentManagerDialogButton);
        }

        if (languageDialog is not null)
        {
            var languageDialogButton = new Button("Shift-Ctrl-F3-Language", new LanguageDialogCommand(languageDialog), themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(22, 1),
                IsVisible = false
            };
            AddControl(languageDialogButton);
        }

        _localizer = localizer;
        // Hot keys that features outside this assembly add (the online information widgets), after the built-in row.
        foreach (IStatusBarHotKey hotKey in extraHotKeys ?? [])
        {
            var button = new Button(hotKey.Label, hotKey.Command, themeService)
            {
                Position = new Position(0, 0),
                ViewSize = new Size(hotKey.Width, 1),
                IsVisible = false
            };
            AddControl(button);
        }

        // A click on a hot key runs its command in the focused panel or dialog; it does not move the focus to the bar.
        foreach (Button button in Controls.AsSnapshot().OfType<Button>())
        {
            button.FocusesOnClick = false;
        }

        if (localizer is not null)
        {
            // The language can change on any thread; the idle pass re-reads the labels on the UI thread.
            localizer.LanguageChanged += (_, _) => _languageChanged = true;
            LocalizeButtons();
        }
    }

    private readonly ILocalizer? _localizer;
    private readonly Label _focusKindLabel;
    private volatile bool _languageChanged;

    /// <summary>The bracketed name of the focused non-panel area, "[AI chat]", or the English fallback when no translation exists.</summary>
    private string FocusKindTitle(string kind)
    {
        var (key, english) = kind switch
        {
            "AiChat" => ("HotKey.AiChat", "AI chat"),
            "Shell" => ("Menu.Shell", "Shell"),
            _ => ("Menu.Terminal", "Terminal"),
        };
        var text = _localizer is not null && _localizer.TryGet(key, out string translated) ? translated : english;
        return "[" + text + "]";
    }

    /// <summary>
    /// The keys the focused non-panel area answers to, shown after its name in place of the file-panel buttons: the command
    /// line, the shell pane or the AI chat. The English text is what a missing translation falls back to.
    /// </summary>
    private string FocusKindHints(string kind)
    {
        var (key, english) = kind switch
        {
            "AiChat" => ("HotKey.Hints.AiChat", "Enter:send  Up/Down:earlier questions  Esc:cancel  Alt-F1:voice  Ctrl-F2:model  Ctrl-B:next bar  Ctrl-Shift-F:switch"),
            "Shell" => ("HotKey.Hints.Shell", "Ctrl-Shift-P:back  Ctrl-Shift-PgUp/PgDn:shells  Shift-PgUp/PgDn:scroll  Ctrl-Shift-W:close ended  Ctrl-B:next bar  Ctrl-Shift-F:switch"),
            _ => ("HotKey.Hints.Terminal", "Enter:run  Tab:complete  Alt-P/Alt-N:history  Esc:clear or stop  Ctrl-W:delete word  Ctrl-B:next bar  Ctrl-Shift-F:switch"),
        };
        return _localizer is not null && _localizer.TryGet(key, out string translated) ? translated : english;
    }

    /// <summary>The dialog's title in brackets, the way the area names are shown.</summary>
    private static string DialogTitle(iConsole.Dialogs.Dialog dialog) => "[" + dialog.Title + "]";

    /// <summary>
    /// The keys every dialog answers (Esc closes it, Tab moves between its controls), then the dialog's own keys from
    /// <see cref="iConsole.Controls.Control.GetKeyHints"/>, the same list the F1 help shows. The row is cut from the right, so the
    /// common keys come first.
    /// </summary>
    private string DialogHints(iConsole.Dialogs.Dialog dialog)
    {
        var common = _localizer is not null && _localizer.TryGet("HotKey.Hints.Dialog", out string translated)
            ? translated
            : "Esc:close  Tab:next field  Shift-Tab:previous field";
        var own = dialog.GetKeyHints().Distinct().Select(hint => hint.Key + ":" + hint.Description);
        return string.Join("  ", [common, .. own]);
    }

    /// <summary>The English title each button was built with, "F5-Copy": what a missing translation falls back to.</summary>
    private readonly Dictionary<Button, string> _sourceTitles = [];

    /// <summary>
    /// Re-labels the buttons in the localizer's language. A title is the keys it stands for, a dash, and the
    /// label ("Shift-Ctrl-F3-Language"); only the label is translated, from <c>Footer.</c> and the label, and
    /// the row lays itself out again for the new widths the next time it is drawn.
    /// </summary>
    internal void LocalizeButtons()
    {
        if (_localizer is null)
        {
            return;
        }

        foreach (Button button in Controls.AsSnapshot().OfType<Button>())
        {
            if (!_sourceTitles.TryGetValue(button, out string? source))
            {
                source = button.Title;
                _sourceTitles[button] = source;
            }

            int dash = source.LastIndexOf('-');
            if (dash <= 0)
            {
                continue;
            }

            button.Title = _localizer.TryGet("Footer." + source[(dash + 1)..], out string label)
                ? source[..(dash + 1)] + label
                : source;
        }
    }

    /// <summary>
    /// Base layer (no physical modifiers): only bindings that use plain function keys.
    /// When Shift, Ctrl, and/or Alt are held: only bindings whose <see cref="Key"/> requires exactly that modifier set.
    /// </summary>
    private static bool CommandKeyMatchesModifierLayer(Key k, bool shiftHeld, bool controlHeld, bool altHeld)
    {
        if (!shiftHeld && !controlHeld && !altHeld)
            return !k.Shift && !k.Control && !k.Alt;
        return k.Shift == shiftHeld && k.Control == controlHeld && k.Alt == altHeld;
    }

    /// <summary>
    /// Chooses visible hotkey buttons for the current modifier layer, sizes each button to its label (with brackets),
    /// packs them horizontally, and fits the row to the parent width (truncation handled in <see cref="Button.Draw"/>).
    /// </summary>
    public void LayoutHotKeysRow()
    {
        // Room for the date button after the row (TerminalStatusBar.DateOpenButtonWidth).
        const uint reservedTrailing = (uint)TerminalStatusBar.DateOpenButtonWidth + 1;
        var budget = Parent is not null && Parent.ViewSize.Width > reservedTrailing
            ? (uint)((int)Parent.ViewSize.Width - (int)reservedTrailing)
            : uint.MaxValue;

        // With the AI chat, a shell or the terminal panel focused, the bar names that area first, and hides the file-panel buttons.
        var focusKind = FilePanelFocus.NonPanelFocusKind(this);
        // An open dialog that has the focus names itself and offers its own keys in the same place. The file-panel buttons
        // stay: a file command still acts on the last panel while a dialog is up, so their keys work and must be shown.
        var focusedDialog = focusKind is null ? FilePanelFocus.FocusedDialog(this) : null;
        var hasLabel = focusKind is not null || focusedDialog is not null;
        uint indicatorWidth = 0;
        if (hasLabel)
        {
            // The name, then the keys of that area, cut to the room the row has so the date button stays on the right.
            var full = focusKind is not null
                ? FocusKindTitle(focusKind) + "  " + FocusKindHints(focusKind)
                : DialogTitle(focusedDialog!) + "  " + DialogHints(focusedDialog!);
            var title = budget == uint.MaxValue || full.Length <= budget ? full : full[..(int)budget];
            indicatorWidth = (uint)title.Length;
            budget = budget > indicatorWidth ? budget - indicatorWidth : 0;
            if (_focusKindLabel.Text != title)
            {
                _focusKindLabel.Text = title;
            }
            if (_focusKindLabel.ViewSize != new Size(indicatorWidth, 1))
            {
                _focusKindLabel.ViewSize = new Size(indicatorWidth, 1);
            }
            if (_focusKindLabel.Position != new Position(0, 0))
            {
                _focusKindLabel.Position = new Position(0, 0);
            }
        }
        if (_focusKindLabel.IsVisible != hasLabel)
        {
            _focusKindLabel.IsVisible = hasLabel;
        }

        // Each button's visibility is decided first and set once. Setting it twice per layout —
        // shown for its layer, then hidden again when the row is too narrow for it — moved the
        // tree version on every pass, and every move repaints the whole screen from scratch, which
        // lays this row out again: below about 100 columns the renderer never went idle, so nothing
        // that waits for an idle pass ran at all (dialog lists stayed empty, progress windows open).
        var all = new List<Button>();
        var visible = new List<Button>();
        // With the embedded shell focused, a key the shell takes never reaches a command: offering it would advertise a key that does nothing.
        var shell = GetRootControl().GetFocusedControl() as EmbeddedTerminalPane;
        foreach (var control in Controls.AsArray())
        {
            if (control is not Button button)
                continue;
            all.Add(button);
            var command = button.Commands.FirstOrDefault();
            var match = command?.ActiveKey is Key k
                && CommandKeyMatchesModifierLayer(k, IsShiftActive, IsControlActive, IsAltActive);
            // The sync has nothing to do outside a working tree, so its key is not offered there.
            if (match && command is GitSyncCommand sync && !sync.CanExecute())
                match = false;
            // The container keys act on a container row of a docker panel only; elsewhere the bar would advertise a key that does nothing.
            if (match && command is iTerminal.Presentation.Commands.Docker.DockerContainerCommand container && !container.CanExecute())
                match = false;
            if (match && shell is not null && command?.ActiveKey is Key takenKey && shell.TakesKey(takenKey))
                match = false;
            // The file-panel commands act on no panel while the AI chat or a terminal has the focus: their buttons go.
            if (match && focusKind is not null && command is not null && FilePanelFocus.IsFilePanelCommand(command))
                match = false;
            // Tab completes only on the terminal command line; anywhere else it moves the focus, and the bar does not offer that.
            if (match && command is TerminalCompleteCommand && focusKind != "Terminal")
                match = false;
            if (match)
                visible.Add(button);
        }

        if (visible.Count == 0)
        {
            foreach (var button in all)
            {
                button.IsVisible = false;
            }
            ViewSize = new Size(Math.Max(1, indicatorWidth), 1);
            return;
        }

        var naturals = visible.Select(b => Math.Max(2, b.Title.Length + 2)).ToList();
        var sum = naturals.Sum();
        List<int> widths = (uint)sum <= budget
            ? naturals
            : FitTitlesToBudget(visible.Select(b => b.Title).ToList(), naturals, (int)budget);

        var shown = new HashSet<Button>();
        uint x = indicatorWidth;
        for (var i = 0; i < visible.Count; i++)
        {
            if (widths[i] <= 0)
            {
                // Left out to keep the others readable; the key itself still works.
                continue;
            }
            shown.Add(visible[i]);
            var w = (uint)widths[i];
            visible[i].ViewSize = new Size(w, 1);
            visible[i].Position = new Position(x, 0);
            x += w;
        }

        foreach (var button in all)
        {
            button.IsVisible = shown.Contains(button);
        }

        ViewSize = new Size(Math.Max(1, x), 1);
    }

    /// <summary>A word shorter than this reads as a typo ("Hel", "Ter"); below it, buttons go first.</summary>
    private const int ReadableWordLength = 4;

    /// <summary>
    /// The buttons that give way first when the row is too narrow, most expendable first: the screen
    /// list, the task list, the terminal (Ctrl+O opens a real shell anyway) and the editor. Each key still works;
    /// it is only not advertised. Anything else goes from the right — except <see cref="KeptLast"/>.
    /// </summary>
    private static readonly string[] ExpendableFirst = ["F12-", "F9-", "F11-", "F2-", "F4-"];

    /// <summary>Help and Quit: the two keys someone new to the app has to be able to find.</summary>
    private static readonly string[] KeptLast = ["F1-", "F10-"];

    /// <summary>
    /// Fits the labels into <paramref name="budget"/> the way a reader can still use them, in this
    /// order: cut only the longest words, to a common length, keeping short words whole and the key
    /// ("F2-", "Ctrl-F5-") always; once that would leave words shorter than
    /// <see cref="ReadableWordLength"/>, leave out the least important buttons instead (keeping at least two
    /// of them); and only on a screen too narrow even for that, cut the remaining words further.
    /// A width of 0 means the button is left out.
    ///
    /// <para>The bar used to scale every button by the same factor, which cut the short words as
    /// hard as the long ones — "[F1-Hel][F2-Termi][F3-Vie][F4-Edi]" at 100 columns — and, on a narrow
    /// screen, the keys themselves.</para>
    /// </summary>
    public static List<int> FitTitlesToBudget(
        IReadOnlyList<string> titles,
        IReadOnlyList<int> naturals,
        int budget,
        IReadOnlyList<string>? expendableFirst = null,
        IReadOnlyList<string>? keptLast = null)
    {
        expendableFirst ??= ExpendableFirst;
        keptLast ??= KeptLast;

        var parts = titles
            .Select(title =>
            {
                var dash = title.LastIndexOf('-');
                return dash < 0 || dash == title.Length - 1
                    ? (Key: title.Length, Word: 0)
                    : (Key: dash + 1, Word: title.Length - dash - 1);
            })
            .ToList();
        var longestWord = parts.Count == 0 ? 0 : parts.Max(p => p.Word);
        var readable = Math.Min(ReadableWordLength, longestWord);
        var included = Enumerable.Repeat(true, parts.Count).ToList();

        List<int> Widths(int wordLength) =>
            parts.Select((p, i) => included[i] ? 2 + p.Key + Math.Min(p.Word, wordLength) : 0).ToList();

        // 0. Whole words beat keys that are only a convenience. If leaving out the expendable buttons, in their order,
        // lets every word be shown whole, leave them out: "[F6-Rename]" is worth more than "[F4-Edit]", whose key still
        // works, and "[F6-Rena]" reads as a typo. If even that does not fit, nothing is left out and step 1 applies.
        if (Widths(longestWord).Sum() > budget)
        {
            var dropped = new List<int>();
            foreach (var index in DropOrder(titles, expendableFirst, keptLast).Where(i => included[i] && IsExpendable(titles[i], expendableFirst)))
            {
                included[index] = false;
                dropped.Add(index);
                if (Widths(longestWord).Sum() <= budget)
                {
                    return Widths(longestWord);
                }
            }

            foreach (var index in dropped)
            {
                included[index] = true;
            }
        }

        // 1. Shorten the longest words, never below a readable length.
        for (var wordLength = longestWord; wordLength >= readable; wordLength--)
        {
            if (Widths(wordLength).Sum() <= budget)
            {
                return Widths(wordLength);
            }
        }

        // 2. Leave buttons out, the expendable ones first, keeping at least two. Below a readable word length a button goes
        // before its word is cut further: at 60 columns seven keys with two-letter words ("[F5-Co][F6-Re][F7-Fi]") read as
        // nothing, where four with whole words do.
        foreach (var index in DropOrder(titles, expendableFirst, keptLast))
        {
            if (included.Count(i => i) <= 2)
            {
                break;
            }
            included[index] = false;
            if (Widths(readable).Sum() <= budget)
            {
                return Widths(readable);
            }
        }

        // 3. Too narrow even so: the buttons that are left, their words shortened as far as one letter.
        for (var wordLength = readable - 1; wordLength >= 1; wordLength--)
        {
            if (Widths(wordLength).Sum() <= budget)
            {
                return Widths(wordLength);
            }
        }

        // 4. Not even a letter each for the half that is left: keep leaving buttons out, the expendable first and never
        // the last two, rather than scale them all down until the keys themselves are cut ("[F][F][F]" at 40 columns).
        foreach (var index in DropOrder(titles, expendableFirst, keptLast))
        {
            if (!included[index])
            {
                continue;
            }

            if (included.Count(i => i) <= 2)
            {
                break;
            }

            included[index] = false;
            if (Widths(1).Sum() <= budget)
            {
                return Widths(1);
            }
        }

        return FitWidthsToBudget(naturals, budget);
    }

    private static bool IsExpendable(string title, IReadOnlyList<string> expendableFirst) =>
        expendableFirst.Any(prefix => title.StartsWith(prefix, StringComparison.Ordinal));

    private static List<int> DropOrder(IReadOnlyList<string> titles, IReadOnlyList<string> expendableFirst, IReadOnlyList<string> keptLast)
    {
        bool Starts(int i, string prefix) => titles[i].StartsWith(prefix, StringComparison.Ordinal);
        var order = new List<int>();
        foreach (var prefix in expendableFirst)
        {
            order.AddRange(Enumerable.Range(0, titles.Count).Where(i => !order.Contains(i) && Starts(i, prefix)));
        }
        order.AddRange(Enumerable.Range(0, titles.Count).Reverse()
            .Where(i => !order.Contains(i) && !keptLast.Any(prefix => Starts(i, prefix))));
        order.AddRange(Enumerable.Range(0, titles.Count).Reverse().Where(i => !order.Contains(i)));
        return order;
    }

    private static List<int> FitWidthsToBudget(IReadOnlyList<int> naturals, int budget)
    {
        var n = naturals.Count;
        var sum = naturals.Sum();
        var w = new List<int>(n);
        for (var i = 0; i < n; i++)
        {
            var scaled = (int)Math.Round(naturals[i] * (double)budget / sum);
            w.Add(Math.Max(1, scaled));
        }

        var total = w.Sum();
        for (var guard = 0; guard < 4096 && total != budget; guard++)
        {
            if (total > budget)
            {
                var j = -1;
                var maxW = -1;
                for (var i = 0; i < n; i++)
                {
                    if (w[i] <= 1)
                        continue;
                    if (w[i] > maxW)
                    {
                        maxW = w[i];
                        j = i;
                    }
                }

                if (j < 0)
                    break;
                w[j]--;
                total--;
            }
            else
            {
                w[^1]++;
                total++;
            }
        }

        return w;
    }

    public override void Draw(IBuffer buffer)
    {
        foreach (var control in Controls.AsSnapshot().Where(c => c.IsVisible))
            control.Draw(buffer);
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        LayoutHotKeysRow();
    }

    public override void OnIdle()
    {
        if (_languageChanged)
        {
            _languageChanged = false;
            LocalizeButtons();
            StateHasChanged();
        }

        RefreshModifierLayer();
        base.OnIdle();
    }

    /// <summary>
    /// The modifier keys the bar reads on each idle pass: the physical keyboard on Windows, and on other hosts the
    /// modifiers of the last key event, since a terminal reports no key for a modifier pressed on its own.
    /// </summary>
    protected virtual (bool Shift, bool Control, bool Alt) ReadModifierState() =>
        OperatingSystem.IsWindows()
            ? (WindowsPhysicalKeyboard.IsShiftHeld(), WindowsPhysicalKeyboard.IsControlHeld(), WindowsPhysicalKeyboard.IsAltHeld())
            : RecentKeyModifiers.Current;

    /// <summary>
    /// Takes the modifiers as they are now and, when one has changed, lays the row out again at once, so pressing or
    /// releasing Shift, Ctrl or Alt shows or hides that layer's keys without a key press.
    /// </summary>
    private void RefreshModifierLayer()
    {
        var (shift, control, alt) = ReadModifierState();
        if (shift == IsShiftActive && control == IsControlActive && alt == IsAltActive)
        {
            return;
        }

        IsShiftActive = shift;
        IsControlActive = control;
        IsAltActive = alt;
        LayoutHotKeysRow();
        StateHasChanged();
    }
}

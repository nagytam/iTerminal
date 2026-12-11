using iConsole.Controls.StatusBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Domain.Data;
using iTerminal.Domain.Data.Music;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services.Battery;
using iTerminal.Application.Services.Remote;

namespace iTerminal.Presentation.Controls.MenuBar;

public class TerminalMenuBar : iConsole.Controls.MenuBar
{
    private const int TaskIndicatorWidth = 10;
    private const int OnlineIndicatorWidth = 10;
    private const int BatteryIndicatorWidth = 10;
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm:ss";

    private ISettingsService _settingsService { get; set; }
    private iConsole.Controls.StatusBar.StatusBar _statusBarTopRight { get; set; }
    private iConsole.Controls.StatusBar.TaskStatus _taskStatus { get; set; }
    private OnlineIndicator _online { get; set; }
    private MusicIndicator? _music { get; set; }
    private IMusicPlayerService? _musicPlayer { get; set; }
    private BatteryIndicator? _battery { get; set; }
    private BatteryStatusService? _batteryStatus { get; set; }
    private AudioIndicator? _audio { get; set; }
    private bool _isBatteryAvailable;
    private Date _clock { get; set; }

    /// <summary>Whether music or radio was playing at the last layout or idle pass; a change lays the bar out again.</summary>
    private bool _isMusicPlaying;

    private bool _isOnlineIndicatorEnabled = true;
    private bool _isDateEnabled = true;
    private bool _isTimeEnabled = true;
    private bool _isBatteryEnabled = true;
    private bool _isAudioEnabled = true;
    private bool _isTaskEnabled = true;
    private bool _isMusicEnabled = true;
    private readonly ILocalizer? _localizer;
    private volatile bool _languageChanged;
    private readonly IReadOnlyList<IMenuBarIndicator> _indicators = [];
    private bool[] _indicatorStates = [];

    public TerminalMenuBar(
        IThemeService themeService,
        IContentModelService contentModelService,
        ISettingsService settingsService,
        TaskManager taskManager,
        // File
        FileViewerDialog fileViewerDialog,
        TextFileEditorDialog textFileEditorDialog,
        CreateFolderDialog createFolderDialog,
        CreateFileDialog createFileDialog,
        RenameDialog renameDialog,
        // Edit
        CopyDialog copyDialog,
        MoveDialog moveDialog,
        DeleteDialog deleteDialog,
        // Navigate
        FolderHistoryService folderHistoryService,
        DriveInfoModel driveInfoModel,
        FolderIndexModel folderIndexModel,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IFrequentExecutionGuardService frequentExecutionGuardService,
        INetworkDiscoveryService networkDiscoveryService,
        INetworkProfileService networkProfileService,
        IRemoteConnectionService remoteConnectionService,
        IPasswordManager passwordManager,
        IPromptService promptService,
        Content content,
        // Tools
        TerminalDialog terminalDialog,
        DiskManagerDialog diskManagerDialog,
        NetworkManagerDialog networkManagerDialog,
        IPhoneBrowserDialog iPhoneBrowserDialog,
        ThemeManagerDialog themeManagerDialog,
        SettingsDialog settingsDialog,
        TaskManagerDialog taskManagerDialog,
        ProcessManagerDialog processManagerDialog,
        SystemInfoDialog systemInfoDialog,
        // Help / About
        HelpDialog helpDialog,
        AboutDialog aboutDialog,
        iTerminal.Presentation.Dialogs.Music.MusicFileViewerDialog? musicFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Video.VideoFileViewerDialog? videoFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Video.ImageFileViewerDialog? imageFileViewerDialog = null,
        iConsole.Dialogs.XmlViewerDialog? xmlViewerDialog = null,
        iConsole.Dialogs.JsonViewerDialog? jsonViewerDialog = null,
        iConsole.Dialogs.CsvViewerDialog? csvViewerDialog = null,
        // Tools, the larger features (optional so the menu can be built without them)
        iTerminal.Presentation.Dialogs.Git.GitClientDialog? gitClientDialog = null,
        iTerminal.Presentation.Dialogs.Documents.DocumentManagerDialog? documentManagerDialog = null,
        NetworkBrowserDialog? networkBrowserDialog = null,
        iTerminal.Presentation.Dialogs.PackageManager.PackageManagerDialog? packageManagerDialog = null,
        iTerminal.Presentation.Dialogs.Calculator.CalculatorDialog? calculatorDialog = null,
        iTerminal.Presentation.Dialogs.UnitConverter.UnitConverterDialog? unitConverterDialog = null,
        iTerminal.Presentation.Dialogs.Calendar.CalendarDialog? calendarDialog = null,
        iTerminal.Presentation.Dialogs.Watch.WatchDialog? watchDialog = null,
        iTerminal.Presentation.Dialogs.ToDo.ToDoListDialog? toDoListDialog = null,
        iTerminal.Presentation.Dialogs.Mail.MailDialog? mailDialog = null,
        iTerminal.Presentation.Dialogs.PasswordManager.PasswordManagerDialog? passwordManagerDialog = null,
        iTerminal.Presentation.Dialogs.Search.FindFilesDialog? findFilesDialog = null,
        MarkPatternDialog? markPatternDialog = null,
        MarkPatternDialog? unmarkPatternDialog = null,
        CompressDialog? compressDialog = null,
        ExtractDialog? extractDialog = null,
        CommandPaletteDialog? commandPaletteDialog = null,
        CompareFoldersDialog? compareFoldersDialog = null,
        SynchronizeFoldersDialog? synchronizeFoldersDialog = null,
        StripMetadataDialog? stripMetadataDialog = null,
        FileLabelsDialog? fileLabelsDialog = null,
        LabelFilterDialog? labelFilterDialog = null,
        iTerminal.Presentation.Commands.InteractiveShellCommand? shellCommand = null,
        iTerminal.Presentation.Dialogs.RuntimeDependencyDialog? runtimeDependencyDialog = null,
        FileDiffDialog? fileDiffDialog = null,
        iTerminal.Presentation.Services.Clipboard.FileClipboardOperations? clipboardOperations = null,
        DiskUsageDialog? diskUsageDialog = null,
        iTerminal.Application.Services.Elevation.IElevationService? elevationService = null,
        iConsole.Services.INotificationService? notificationService = null,
        SecureWipeDialog? secureWipeDialog = null,
        SignatureDialog? signatureDialog = null,
        DuplicateFinderDialog? duplicateFinderDialog = null,
        iTerminal.Application.Services.Defender.IMalwareScanService? malwareScanService = null,
        SystemSettingsDialog? systemSettingsDialog = null,
        iTerminal.Presentation.Dialogs.Web.WebBrowserDialog? webBrowserDialog = null,
        iTerminal.Presentation.Dialogs.Remote.RemoteConnectionManagerDialog? remoteConnectionManagerDialog = null,
        iTerminal.Presentation.Dialogs.Workspaces.WorkspaceManagerDialog? workspaceManagerDialog = null,
        LanguageDialog? languageDialog = null,
        ILocalizer? localizer = null,
        iTerminal.Presentation.Dialogs.Torrents.TorrentManagerDialog? torrentManagerDialog = null,
        iTerminal.Presentation.Dialogs.Contacts.ContactManagerDialog? contactManagerDialog = null,
        iTerminal.Presentation.Dialogs.EnvVars.EnvironmentVariablesDialog? environmentVariablesDialog = null,
        iTerminal.Presentation.Dialogs.Benchmark.PerformanceBenchmarkDialog? performanceBenchmarkDialog = null,
        iTerminal.Presentation.Dialogs.Games.TicTacToeDialog? ticTacToeDialog = null,
        iTerminal.Presentation.Dialogs.Games.ChessDialog? chessDialog = null,
        iTerminal.Presentation.Dialogs.Games.GoDialog? goDialog = null,
        iTerminal.Presentation.Dialogs.Games.NineMensMorrisDialog? nineMensMorrisDialog = null,
        iTerminal.Presentation.Dialogs.Games.SnakeDialog? snakeDialog = null,
        iTerminal.Presentation.Dialogs.Games.TetrisDialog? tetrisDialog = null,
        iTerminal.Presentation.Dialogs.Games.RiskDialog? riskDialog = null,
        PrintDialog? printDialog = null,
        iTerminal.Presentation.Dialogs.Bluetooth.BluetoothDeviceManagerDialog? bluetoothDeviceManagerDialog = null,
        VirtualMachineManagerDialog? virtualMachineManagerDialog = null,
        MultiRenameDialog? multiRenameDialog = null,
        iTerminal.Application.Services.RenameUndoService? renameUndoService = null,
        HashManifestDialog? hashManifestDialog = null,
        iTerminal.Application.Services.FileSystemResolver? fileSystemResolver = null,
        iConsole.Dialogs.HdfViewerDialog? hdfViewerDialog = null,
        StreamsDialog? streamsDialog = null,
        iConsole.Dialogs.ExecutableAnalysisDialog? executableAnalysisDialog = null,
        FileEncryptionDialog? fileEncryptionDialog = null,
        iTerminal.Presentation.Dialogs.Games.JassDialog? jassDialog = null,
        iTerminal.Presentation.Dialogs.UsersAndGroups.UserGroupManagerDialog? userGroupManagerDialog = null,
        iTerminal.Presentation.Dialogs.Scanning.ScannerDialog? scannerDialog = null,
        iTerminal.Presentation.Dialogs.NetworkTools.NetworkToolsDialog? networkToolsDialog = null,
        iTerminal.Presentation.Dialogs.Plugins.PluginManagerDialog? pluginManagerDialog = null,
        iConsole.Dialogs.XpsViewerDialog? xpsViewerDialog = null,
        iConsole.Dialogs.CertificateViewerDialog? certificateViewerDialog = null,
        iConsole.Dialogs.HarViewerDialog? harViewerDialog = null,
        iConsole.Dialogs.ParquetViewerDialog? parquetViewerDialog = null,
        iConsole.Dialogs.MarkdownViewerDialog? markdownViewerDialog = null,
        iConsole.Dialogs.YamlViewerDialog? yamlViewerDialog = null,
        iConsole.Dialogs.TomlViewerDialog? tomlViewerDialog = null,
        iConsole.Dialogs.DbfViewerDialog? dbfViewerDialog = null,
        iTerminal.Presentation.Jobs.UpdateCheckJob? updateCheckJob = null,
        iTerminal.Presentation.Dialogs.SoftwareUpdates.SoftwareUpdatesDialog? softwareUpdatesDialog = null,
        iConsole.Viewers.FileViewerRegistry? fileViewers = null,
        iConsole.Viewers.FileEditorRegistry? fileEditors = null,
        InternetConnectivityService? connectivityService = null,
        IMusicPlayerService? musicPlayerService = null,
        BatteryStatusService? batteryStatusService = null,
        AudioMenuState? audioMenuState = null,
        iTerminal.Presentation.Dialogs.FileTransfer.FileTransferDialog? fileTransferDialog = null,
        IEnumerable<IMenuBarIndicator>? indicators = null,
        iTerminal.Presentation.Dialogs.Voice.VoiceRecorderDialog? voiceRecorderDialog = null,
        iTerminal.Presentation.Dialogs.Recipes.RecipeManagerDialog? recipeManagerDialog = null,
        IEnumerable<IToolsMenuContribution>? toolsMenuContributions = null,
        IEnumerable<IDevelopmentMenuContribution>? developmentMenuContributions = null
        )
        : base([], themeService)
    {
        _settingsService = settingsService;
        _indicators = [.. (indicators ?? []).OrderBy(indicator => indicator.Order)];

        Name = nameof(iConsole.Controls.MenuBar);

        AddMenuItem(new FileMenuItem(
            contentModelService,
            fileViewerDialog,
            textFileEditorDialog,
            createFolderDialog,
            createFileDialog,
            renameDialog,
            themeService,
            musicFileViewerDialog: musicFileViewerDialog,
            videoFileViewerDialog: videoFileViewerDialog,
            imageFileViewerDialog: imageFileViewerDialog,
            webBrowserDialog: webBrowserDialog,
            xmlViewerDialog: xmlViewerDialog,
            jsonViewerDialog: jsonViewerDialog,
            csvViewerDialog: csvViewerDialog,
            findFilesDialog: findFilesDialog,
            compressDialog: compressDialog,
            extractDialog: extractDialog,
            secureWipeDialog: secureWipeDialog,
            fileEncryptionDialog: fileEncryptionDialog,
            signatureDialog: signatureDialog,
            malwareScanService: malwareScanService,
            notificationService: notificationService,
            printDialog: printDialog,
            hashManifestDialog: hashManifestDialog,
            fileSystemResolver: fileSystemResolver,
            hdfViewerDialog: hdfViewerDialog,
            streamsDialog: streamsDialog,
            executableAnalysisDialog: executableAnalysisDialog,
            xpsViewerDialog: xpsViewerDialog,
            certificateViewerDialog: certificateViewerDialog,
            harViewerDialog: harViewerDialog,
            parquetViewerDialog: parquetViewerDialog,
            markdownViewerDialog: markdownViewerDialog,
            yamlViewerDialog: yamlViewerDialog,
            tomlViewerDialog: tomlViewerDialog,
            dbfViewerDialog: dbfViewerDialog,
            fileViewers: fileViewers,
            fileEditors: fileEditors));

        AddMenuItem(new EditMenuItem(
            contentModelService,
            copyDialog,
            moveDialog,
            renameDialog,
            deleteDialog,
            themeService,
            markPatternDialog,
            unmarkPatternDialog,
            compareFoldersDialog,
            fileDiffDialog,
            synchronizeFoldersDialog,
            stripMetadataDialog,
            fileLabelsDialog,
            labelFilterDialog,
            clipboardOperations,
            multiRenameDialog: multiRenameDialog,
            renameUndoService: renameUndoService,
            notificationService: notificationService));

        AddMenuItem(new NavigateMenuItem(
            contentModelService,
            folderHistoryService,
            driveInfoModel,
            folderIndexModel,
            beepService,
            dateTimeProviderService,
            settingsService,
            frequentExecutionGuardService,
            networkDiscoveryService,
            networkProfileService,
            remoteConnectionService,
            passwordManager,
            promptService,
            content,
            themeService,
            helpDialog,
            shellCommand));

        AddMenuItem(new ToolsMenuItem(
            terminalDialog,
            diskManagerDialog,
            networkManagerDialog,
            iPhoneBrowserDialog,
            contentModelService,
            themeManagerDialog,
            settingsDialog,
            taskManagerDialog,
            processManagerDialog,
            systemInfoDialog,
            themeService,
            documentManagerDialog,
            networkBrowserDialog,
            packageManagerDialog,
            calculatorDialog,
            unitConverterDialog,
            calendarDialog,
            watchDialog,
            toDoListDialog,
            mailDialog,
            passwordManagerDialog,
            settingsService,
            runtimeDependencyDialog,
            diskUsageDialog,
            elevationService,
            notificationService,
            duplicateFinderDialog,
            systemSettingsDialog,
            webBrowserDialog,
            remoteConnectionManagerDialog,
            workspaceManagerDialog,
            languageDialog,
            torrentManagerDialog,
            contactManagerDialog,
            environmentVariablesDialog,
            performanceBenchmarkDialog,
            ticTacToeDialog,
            chessDialog,
            goDialog,
            nineMensMorrisDialog,
            snakeDialog,
            tetrisDialog,
            riskDialog: riskDialog,
            bluetoothDeviceManagerDialog: bluetoothDeviceManagerDialog,
            jassDialog: jassDialog,
            userGroupManagerDialog: userGroupManagerDialog,
            scannerDialog: scannerDialog,
            networkToolsDialog: networkToolsDialog,
            pluginManagerDialog: pluginManagerDialog,
            fileTransferDialog: fileTransferDialog,
            voiceRecorderDialog: voiceRecorderDialog,
            recipeManagerDialog: recipeManagerDialog,
            widgetContributions: toolsMenuContributions,
            softwareUpdatesDialog: softwareUpdatesDialog));

        // Between Tools and Help. Left out when it has no entry: no Git client, no Docker drive, no studio and no hypervisor backend on this system.
        DevelopmentMenuItem developmentMenu = new(themeService, virtualMachineManagerDialog, developmentMenuContributions, gitClientDialog, contentModelService);
        if (developmentMenu.HasEntries)
        {
            AddMenuItem(developmentMenu);
        }

        AddMenuItem(new AboutMenuItem(helpDialog, aboutDialog, themeService, commandPaletteDialog, updateCheckJob));

        _localizer = localizer;
        if (localizer is not null)
        {
            // The language can change on any thread; the idle pass re-reads the labels on the UI thread.
            localizer.LanguageChanged += (_, _) => _languageChanged = true;
            LocalizeMenus();
        }

        _statusBarTopRight = new iConsole.Controls.StatusBar.StatusBar(themeService);
        _clock = new Date(themeService, dateTimeProviderService);
        _statusBarTopRight.AddControl(_clock);
        AddControl(_statusBarTopRight);

        _taskStatus = new iConsole.Controls.StatusBar.TaskStatus(taskManager, themeService);
        AddControl(_taskStatus);

        // The feature indicators (weather and quotes) come from the features that own them; the bar lays them out.
        foreach (IMenuBarIndicator indicator in _indicators)
        {
            foreach (MenuBarIndicatorPart part in indicator.Parts)
            {
                AddControl(part.Control);
            }
        }

        _online = new OnlineIndicator(connectivityService ?? new InternetConnectivityService(), themeService);
        AddControl(_online);

        // Hidden until the first read, and on a machine with no battery; the bar shows it only when a reading is there.
        if (batteryStatusService is not null)
        {
            _batteryStatus = batteryStatusService;
            _battery = new BatteryIndicator(batteryStatusService, themeService) { IsVisible = false };
            AddControl(_battery);
        }

        if (musicPlayerService is not null && audioMenuState is not null)
        {
            _audio = new AudioIndicator(musicPlayerService, audioMenuState, settingsService, themeService) { IsVisible = false };
            AddControl(_audio);
        }

        if (musicPlayerService is not null)
        {
            _musicPlayer = musicPlayerService;
            // Hidden until playback starts: the bar shows it from layout, not on its own.
            _music = new MusicIndicator(musicPlayerService, taskManager, themeService) { IsVisible = false };
            AddControl(_music);
        }
    }

    public override Task OnInitializeAsync()
    {
        ReadIndicatorSettings();
        return base.OnInitializeAsync();
    }

    /// <summary>Reads the widget switches; true when any changed.</summary>
    private bool ReadIndicatorSettings()
    {
        bool changed = false;
        changed |= Assign(ref _isOnlineIndicatorEnabled, ReadSwitch(Settings.IsOnlineIndicatorEnabled));
        changed |= Assign(ref _isDateEnabled, ReadSwitch(Settings.IsDateIndicatorEnabled));
        changed |= Assign(ref _isTimeEnabled, ReadSwitch(Settings.IsTimeIndicatorEnabled));
        changed |= Assign(ref _isBatteryEnabled, ReadSwitch(Settings.IsBatteryIndicatorEnabled));
        changed |= Assign(ref _isAudioEnabled, ReadSwitch(Settings.IsAudioIndicatorEnabled));
        changed |= Assign(ref _isTaskEnabled, ReadSwitch(Settings.IsTaskIndicatorEnabled));
        changed |= Assign(ref _isMusicEnabled, ReadSwitch(Settings.IsMusicIndicatorEnabled));

        // The feature indicators (weather, quotes) report their own switches.
        bool[] states = _indicators.Select(indicator => indicator.IsEnabled).ToArray();
        if (!_indicatorStates.SequenceEqual(states))
        {
            _indicatorStates = states;
            changed = true;
        }

        return changed;
    }

    private bool ReadSwitch(string key) => MenuBarIndicatorSettings.IsEnabled(_settingsService, key);

    private static bool Assign(ref bool field, bool value)
    {
        if (field == value)
        {
            return false;
        }

        field = value;
        return true;
    }

    /// <summary>
    /// Picks up the indicator switches as they are changed in the settings dialog. They were read
    /// once, at start-up, so turning an indicator off did nothing until the app was restarted.
    /// <see cref="ISettingsService"/> has no change notification, and reading it is a lookup in its
    /// in-memory cache, so polling here costs nothing.
    /// </summary>
    public override void OnIdle()
    {
        base.OnIdle();
        bool languageChanged = _languageChanged;
        if (languageChanged)
        {
            _languageChanged = false;
            LocalizeMenus();
        }

        // The widget and the budget depend on whether anything plays, so a change re-lays the bar out at once.
        bool musicChanged = IsMusicPlayingChanged();

        // The battery's reading arrives in the background, and a machine with a battery shows the widget only once it has.
        bool batteryChanged = _batteryStatus is not null && _isBatteryAvailable != _batteryStatus.IsAvailable;
        if (batteryChanged)
        {
            _isBatteryAvailable = _batteryStatus!.IsAvailable;
        }

        if (ReadIndicatorSettings() || languageChanged || musicChanged || batteryChanged)
        {
            OnInitializeLayout();
            GetRootControl()?.Refresh();
        }
    }

    /// <summary>True when playback started or stopped since the last call. The player has no event the bar can use from its pump thread, so this polls on the UI thread.</summary>
    private bool IsMusicPlayingChanged()
    {
        if (_musicPlayer is null)
        {
            return false;
        }

        bool isPlaying = _musicPlayer.State != PlaybackState.Stopped;
        if (isPlaying == _isMusicPlaying)
        {
            return false;
        }

        _isMusicPlaying = isPlaying;
        return true;
    }

    /// <summary>Shows every menu and entry in the localizer's language; the menu titles change width, so the bar lays out again.</summary>
    internal void LocalizeMenus()
    {
        if (_localizer is null)
        {
            return;
        }

        foreach (iConsole.Controls.MenuItem menuItem in MenuItems)
        {
            menuItem.Localize(_localizer);
        }
    }

    internal IReadOnlyList<IMenuBarIndicator> IndicatorsForTest => _indicators;
    internal bool IsOnlineIndicatorShownForTest => _online.IsVisible;
    internal bool IsMusicIndicatorShownForTest => _music?.IsVisible ?? false;
    internal bool IsBatteryIndicatorShownForTest => _battery?.IsVisible ?? false;
    internal bool IsAudioIndicatorShownForTest => _audio?.IsVisible ?? false;
    internal bool IsClockShownForTest => _statusBarTopRight.IsVisible;
    internal string ClockFormatForTest => _clock.Format;

    /// <summary>The clock's format for the Date and Time switches: both, one of them, or none (null: no clock).</summary>
    internal string? ClockFormat => (_isDateEnabled, _isTimeEnabled) switch
    {
        (true, true) => Date.DefaultFormat,
        (true, false) => DateFormat,
        (false, true) => TimeFormat,
        _ => null,
    };

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        long totalWidth = ViewSize.Width;
        long preferredMenuWidth = MenuItems.Any()
            ? MenuItems.Sum(item => item.Text.Length) + (MenuItems.Count - 1)
            : 1;

        // The clock is whatever the Date and Time switches leave: the date and the time, one of them, or no clock at all.
        string? clockFormat = ClockFormat;
        long clockWidth = clockFormat is null ? 0 : Math.Min(DateTime.UnixEpoch.ToString(clockFormat).Length, totalWidth);
        if (clockFormat is not null)
        {
            _clock.Format = clockFormat;
        }

        long remainingForOptionalIndicators = totalWidth - clockWidth - preferredMenuWidth;
        long rightCursor = totalWidth - clockWidth;

        _statusBarTopRight.IsVisible = clockWidth > 0;
        _statusBarTopRight.Position = new Position(Math.Max(totalWidth - clockWidth, 0), 0);
        _statusBarTopRight.ViewSize = new Size(clockWidth, 1);

        void PlaceIndicator(iConsole.Controls.Control indicator, long width)
        {
            rightCursor -= width;
            indicator.IsVisible = true;
            indicator.Position = new Position(Math.Max(rightCursor, 0), 0);
            indicator.ViewSize = new Size(width, 1);
            remainingForOptionalIndicators -= width;
        }

        // Each widget goes in when its switch is on and there is room; otherwise it is hidden and leaves its room to the others.
        void TryPlace(iConsole.Controls.Control? indicator, bool isWanted, long width)
        {
            if (indicator is null)
            {
                return;
            }

            if (isWanted && remainingForOptionalIndicators >= width)
            {
                PlaceIndicator(indicator, width);
            }
            else
            {
                indicator.IsVisible = false;
            }
        }

        // Placed right to left, next to the clock: the connection state reads with the time.
        TryPlace(_online, _isOnlineIndicatorEnabled, OnlineIndicatorWidth);
        TryPlace(_audio, _isAudioEnabled, AudioIndicator.Width);
        TryPlace(_battery, _isBatteryEnabled && (_batteryStatus?.IsAvailable ?? false), BatteryIndicatorWidth);
        TryPlace(_taskStatus, _isTaskEnabled, TaskIndicatorWidth);

        // Placed before Quotes and Weather, so when the bar is short those two give way first. Reserved only
        // while something plays: a Stopped player leaves its room to the quotes and weather.
        if (_music is not null)
        {
            if (_musicPlayer is not null)
            {
                _isMusicPlaying = _musicPlayer.State != PlaybackState.Stopped;
            }

            TryPlace(_music, _isMusicEnabled && _isMusicPlaying, MusicIndicator.Width);
        }

        // The feature indicators, in Order: each goes in whole, with all its parts, or not at all.
        foreach (IMenuBarIndicator indicator in _indicators)
        {
            long indicatorWidth = indicator.Parts.Sum(part => (long)part.Width);
            if (indicator.IsEnabled && remainingForOptionalIndicators >= indicatorWidth)
            {
                foreach (MenuBarIndicatorPart part in indicator.Parts)
                {
                    PlaceIndicator(part.Control, part.Width);
                }
            }
            else
            {
                foreach (MenuBarIndicatorPart part in indicator.Parts)
                {
                    part.Control.IsVisible = false;
                }
            }
        }

        ViewSize.Width = Math.Max(rightCursor, 1);
    }
}

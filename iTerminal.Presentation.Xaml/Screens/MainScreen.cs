using iConsole.Commands;
using iConsole.Drivers;
using iConsole.Interfaces;
using iConsole.Prompts;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Presentation.Commands.CommandLine;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Controls;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.ScreenSavers;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Screens;

/// <summary>
/// The main screen of iTerminal in markup: the menu bar, two panels, a status line and the key line. The layout and the bindings
/// are in <c>MainScreen.xaml</c>. This part supplies the view model and the commands; each command is one class, and the menu and
/// the keys both run the same instance.
/// </summary>
public sealed partial class MainScreen : XamlScreen
{
    public MainScreen(IConsoleDriver consoleDriver, IThemeService themeService, IServiceProvider services)
        : base(consoleDriver, themeService, services)
    {
        var start = services.GetRequiredService<IStartFolder>().Path;
        Prompts = services.GetRequiredService<IPromptService>();
        Services = services;
        ViewModel = new ShellViewModel(
            services.GetRequiredService<IDirectoryLister>(),
            services.GetRequiredService<IFileSystemService>(),
            start,
            start,
            useRecycleBin: services.GetRequiredService<IDeletePolicy>().UseRecycleBin);
        ViewModel.Options = iTerminal.Application.Panels.PanelViewOptionsSettings.Load(services.GetService<iTerminal.Application.Services.ISettingsService>());
        ViewModel.UseShell(services.GetService<iTerminal.Application.Services.Shell.ILocalShellSessionService>());
        ViewModel.UseDrives(XamlDrives.Create(services));
        ViewModel.UseConflicts(services.GetService<iConsole.Services.IConflictPromptService>());
        ViewModel.UsePrompts(services.GetService<iConsole.Services.IErrorPromptService>());
        ViewModel.UseAi(services.GetService<iTerminal.Application.AI.IAiChatService>(),
            services.GetService<iTerminal.Application.Speech.ISpeechToTextService>());
        services.GetService<iTerminal.Presentation.Xaml.Application.XamlWorkspaceLayoutService>()?.Attach(this);

        // Created before the markup: the menu items bind to these commands by name.
        Open = new OpenCommand(this);
        Up = new GoUpCommand(this);
        Location = new LocationCommand(this);
        NetworkHosts = new NetworkBrowserCommand(this);
        ToDo = new ToDoCommand(this);
        Environment = new EnvironmentCommand(this);
        Contacts = new ContactsCommand(this);
        Recipes = new RecipesCommand(this);
        Passwords = new PasswordsCommand(this);
        YubiKey = new YubiKeyCommand(this);
        Workspaces = new WorkspacesCommand(this);
        Plugins = new PluginsCommand(this);
        NetworkTools = new NetworkToolsCommand(this);
        Benchmark = new BenchmarkCommand(this);
        Metadata = new MetadataCommand(this);
        FileTransfer = new FileTransferCommand(this);
        Print = new PrintCommand(this);
        SystemSettings = new SystemSettingsCommand(this);
        AiModels = new AiModelsCommand(this, info: false);
        _moreKeys =
        [
            new AiModelsCommand(this, info: true),
            new InsertNameCommand(this, CommandLineInsert.FileName) { Key = new iConsole.Data.Key(ConsoleKey.Enter, false, true, false) },
            new InsertNameCommand(this, CommandLineInsert.FileName) { Key = new iConsole.Data.Key(ConsoleKey.Enter, false, false, true) },
            new InsertNameCommand(this, CommandLineInsert.Marked) { Key = new iConsole.Data.Key(ConsoleKey.Enter, true, false, false) },
            new InsertNameCommand(this, CommandLineInsert.FolderPath) { Key = new iConsole.Data.Key(ConsoleKey.Enter, true, false, true) },
            new ClipboardFilesCommand(this, cut: false) { Key = new iConsole.Data.Key(ConsoleKey.Insert, false, false, true) },
            new PasteFilesCommand(this) { Key = new iConsole.Data.Key(ConsoleKey.Insert, true, false, false) },
            new DateTimeCommand(this),
        ];
        FolderSelector = new FolderSelectorCommand(this);
        Bluetooth = new BluetoothCommand(this);
        UsersAndGroups = new UsersAndGroupsCommand(this);
        Calendar = new CalendarCommand(this);
        Packages = new PackagesCommand(this);
        Torrents = new TorrentsCommand(this);
        Scanner = new ScannerCommand(this);
        GitSync = new GitSyncCommand(this);
        Connections = new ConnectionsCommand(this);
        VoiceRecorder = new VoiceRecorderCommand(this);
        Documents = new DocumentsCommand(this);
        GitClient = new GitCommand(this);
        Mail = new MailCommand(this);
        Browser = new BrowserCommand(this);
        TicTacToeCommand = new GameCommand(this, "Tic-Tac-Toe", () => new iTerminal.Application.Games.TicTacToeGame());
        ChessCommand = new GameCommand(this, "Chess", () => new iTerminal.Application.Games.ChessGame());
        GoCommand = new GameCommand(this, "Go", () => new iTerminal.Application.Games.GoGame());
        MorrisCommand = new GameCommand(this, "Nine Men's Morris", () => new iTerminal.Application.Games.NineMensMorrisGame());
        SnakeCommand = new GameCommand(this, "Snake", () => new iTerminal.Application.Games.SnakeGame());
        TetrisCommand = new GameCommand(this, "Tetris", () => new iTerminal.Application.Games.TetrisGame());
        JassCommand = new GameCommand(this, "Swiss Jass", () => new iTerminal.Application.Games.JassGame());
        RiskCommand = new GameCommand(this, "Risk", () => new iTerminal.Application.Games.RiskGame());
        SoftwareUpdates = new SoftwareUpdatesCommand(this);
        Copy = new CopyCommand(this);
        Move = new MoveCommand(this);
        NewFolder = new MakeFolderCommand(this);
        NewFile = new MakeFileCommand(this);
        Delete = new DeleteCommand(this);
        Rename = new RenameCommand(this);
        Sort = new SortCommand(this);
        Watch = new WatchCommand(this);
        RunElevated = new RunElevatedCommand(this);
        RestartElevated = new RestartElevatedCommand(this);
        MalwareScan = new MalwareScanCommand(this);
        EmbeddedShell = new EmbeddedShellCommand(this);
        Shell = new ShellCommand(this);
        QuickView = new SideViewCommand(this, Models.SideViewMode.QuickView);
        InfoListing = new SideViewCommand(this, Models.SideViewMode.Info);
        LongListing = new LongListingCommand(this);
        CycleBar = new CycleBottomBarCommand(this);
        SwitchBar = new SwitchBottomBarCommand(this);
        CommandLog = new CommandLogCommand(this);
        BriefListing = new BriefListingCommand(this);
        OpenEvidence = new OpenEvidenceCommand(this);
        AddEvidence = new AddEvidenceCommand(this);
        VerifyEvidence = new VerifyEvidenceCommand(this);
        StartStopContainer = new ContainerCommand(this, restart: false);
        RestartContainer = new ContainerCommand(this, restart: true);
        _music = MusicCommand.All(this);
        HiddenFiles = new HiddenFilesCommand(this);
        SameFolder = new SameFolderCommand(this);
        ZoomPanel = new ZoomPanelCommand(this);
        FolderSize = new FolderSizeCommand(this);
        CopyName = new CopyTextCommand(this, path: false);
        CopyPath = new CopyTextCommand(this, path: true);
        ClipboardCopy = new ClipboardFilesCommand(this, cut: false);
        ClipboardCut = new ClipboardFilesCommand(this, cut: true);
        ClipboardPaste = new PasteFilesCommand(this);
        UndoRename = new UndoRenameCommand(this);
        FindFiles = new FindFilesCommand(this);
        InvertMarks = new InvertMarksCommand(this);
        MarkPattern = new MarkPatternCommand(this, marking: true);
        UnmarkPattern = new MarkPatternCommand(this, marking: false);
        Quit = new QuitCommand();
        ViewFile = new ViewCommand(this);
        Edit = new EditCommand(this);
        Help = new HelpCommand(this);
        About = new AboutCommand(this);
        Properties = new PropertiesCommand(this);
        Tools = new ToolsCommand(this);
        Palette = new CommandPaletteCommand(this);
        OpenContextMenu = new ContextMenuCommand(this);
        UserMenu = new UserMenuCommand(this);
        DiskUsage = new DiskUsageCommand(this);
        Language = new LanguageCommand(this);
        Theme = new ThemeCommand(this);
        Tasks = new TaskManagerCommand(this);
        CreateLink = new CreateLinkCommand(this);
        Labels = new LabelsCommand(this);
        MultiRename = new MultiRenameCommand(this);
        Synchronize = new SyncCommand(this);
        Compare = new CompareCommand(this);
        Compress = new CompressCommand(this);
        Extract = new ExtractCommand(this);
        Checksum = new ChecksumCommand(this);
        DiffFiles = new DiffFilesCommand(this);
        DiffMerge = new DiffMergeCommand(this);
        Duplicates = new DuplicatesCommand(this);
        Encrypt = new EncryptCommand(this);
        Wipe = new WipeCommand(this);
        SystemInfo = new SystemInfoCommand(this);
        Processes = new ProcessesCommand(this);
        Settings = new SettingsCommand(this);
        Manifest = new ManifestCommand(this);
        EditLink = new EditLinkCommand(this);
        StripMetadata = new StripMetadataCommand(this);
        OpenWith = new OpenWithCommand(this);
        Permissions = new PermissionsCommand(this);
        Signatures = new SignatureCommand(this);
        Streams = new StreamsCommand(this);
        Screens = new ScreensCommand(this);
        Dependencies = new DependenciesCommand(this);
        DiskImage = new DiskImageCommand(this);
        DiskManager = new DiskManagerCommand(this);
        Terminal = new TerminalCommand(this);
        VirtualMachines = new VirtualMachinesCommand(this);
        Network = new NetworkCommand(this);
        LabelFilter = new LabelFilterCommand(this);
        _navigation = NavigationCommands.All(this);
        _tools = services.GetServices<IXamlTool>().Select(tool => new ToolCommand(this, tool)).ToDictionary(command => command.Tool.Id);
        SwitchPanels = Navigation("Swap panels");
        GitHistory = Navigation("Git history");
        RecycleBin = Navigation("Recycle bin");
        Docker = Navigation("Docker containers");
        EditWith = new OpenWithCommand(this, edit: true);
        FindLarge = new FindFilesCommand(this, "Find Large Files", largerMegabytes: "100");
        FindOld = new FindFilesCommand(this, "Find Old Files", olderDays: "365");
        Mark = new MarkCommand(this);
        MarkAll = new MarkAllCommand(this, mark: true);
        UnmarkAll = new MarkAllCommand(this, mark: false);
        MusicPanels = new MusicPanelsCommand(this);
        CheckForUpdates = services.GetService<iTerminal.Presentation.Jobs.UpdateCheckJob>() is { } updates
            ? new iTerminal.Presentation.Commands.CheckForUpdatesCommand(updates)
            : null;
        InitializeComponent(services, ViewModel);
        Menu.Attach(services);
        AttachSearchMenus();
        // The start-up splash, where the screen adds it: over the panels, under the toasts. It closes itself after its
        // display time, or at once on Esc.
        AddControl(new Dialogs.SplashDialog(ThemeService, services, iTerminal.Application.Hosting.ApplicationInfo.Version));
        // The overlays go over the page, in the order the application attaches them: toasts, tooltips, hover panels.
        _toasts = services.GetService<iConsole.Controls.ToastHost>();
        foreach (var overlay in new iConsole.Controls.IControl?[] { _toasts, services.GetService<iConsole.Controls.ToolTipHost>(), services.GetService<iConsole.Controls.HoverPanelHost>() })
        {
            if (overlay is not null)
            {
                AddControl(overlay);
            }
        }
        AiBar.Attach(ViewModel, services.GetRequiredService<IDateTimeProviderService>(), services.GetService<iTerminal.Application.Speech.ISpeechToTextService>());
        _dateTime = new DateTimePopUp(ThemeService, services);
        _dateTime.Dismissed += (_, _) => CloseDateTimePopUp();
        LeftPanel.RowMenuRequested = at => ShowFileMenuAsync(at);
        RightPanel.RowMenuRequested = at => ShowFileMenuAsync(at);
        Keys.Area = () => Log.IsFocused ? "Terminal" : AiBar.IsFocused ? "AiChat" : _shellPane is { IsFocused: true } ? "Shell" : null;
        Keys.Press = key => HandleKeyEventAsync(new iConsole.Data.KeyEvent('\0', key.ConsoleKey, key.Shift, key.Alt, key.Control));
        Keys.CanPress = key => Commands.AsSnapshot().FirstOrDefault(command => command.ActiveKey == key)?.CanExecute() ?? true;
        // Last of all: the screen saver covers everything, and while it runs it is the control that
        // takes the keys and the clicks. Its settings and its idle clock are the application's, so it is built from those.
        AddScreenSaver(services);
    }

    private void AddScreenSaver(IServiceProvider services)
    {
        var settings = services.GetService<iTerminal.Application.Services.ISettingsService>();
        var activity = services.GetService<iConsole.Services.IUserActivityService>();
        var time = services.GetService<iConsole.Services.ITimeProvider>();
        if (settings is null || activity is null || time is null)
        {
            return;
        }

        AddControl(new ScreenSaverOverlay(ThemeService, settings, activity, time, services.GetService<iConsole.Services.ConsoleOwnership>()));
    }

    public ShellViewModel ViewModel { get; }

    private readonly DateTimePopUp _dateTime;

    /// <summary>Whether the date pop-up is on the screen.</summary>
    public bool IsDateTimePopUpShown => _dateTime.IsShown;

    /// <summary>Shift+Alt+F1 and the bar's [Calendar]: puts the date pop-up over the panels, which keep the keyboard.</summary>
    public void ShowDateTimePopUp()
    {
        if (_dateTime.IsShown)
        {
            return;
        }
        _dateTime.IsShown = true;
        _dateTime.IsVisible = true;
        AddControl(_dateTime);
        // Adding a control does not lay it out or raise it: the pop-up is placed and put above the panels here.
        _dateTime.OnInitializeZOrder();
        _dateTime.OnInitializeLayout();
    }

    /// <summary>Takes the date pop-up off the screen; the panels beneath it are drawn again.</summary>
    public void CloseDateTimePopUp()
    {
        if (!_dateTime.IsShown)
        {
            return;
        }
        _dateTime.IsShown = false;
        _dateTime.IsVisible = false;
        RemoveControl(_dateTime);
        GetRootControl().Refresh(0);
    }

    private readonly iConsole.Controls.ToastHost? _toasts;

    /// <summary>A click on a toast or on the date pop-up goes to it, not to the panel under it.</summary>
    public override async Task<bool> HandleMouseEventAsync(iConsole.Data.MouseEvent mouseEvent) =>
        _menu is { IsShown: true } && await _menu.HandleMouseEventAsync(mouseEvent)
        || _toasts is not null && await _toasts.HandleMouseEventAsync(mouseEvent)
        || _dateTime.IsShown && await _dateTime.HandleMouseEventAsync(mouseEvent)
        || await base.HandleMouseEventAsync(mouseEvent);

    /// <summary>The application's services, for the dialogs the screen opens.</summary>
    public IServiceProvider Services { get; }

    /// <summary>The prompts of the screen: the name of a new folder, the confirmation of a delete.</summary>
    public IPromptService Prompts { get; }

    public ICommand Open { get; }

    public ICommand Up { get; }

    public ICommand Location { get; }

    public ICommand NetworkHosts { get; }

    public ICommand ToDo { get; }

    public ICommand Environment { get; }

    public ICommand Contacts { get; }

    public ICommand Recipes { get; }

    public ICommand Passwords { get; }

    public ICommand YubiKey { get; }

    public ICommand Workspaces { get; }

    public ICommand Plugins { get; }

    public ICommand NetworkTools { get; }

    public ICommand Benchmark { get; }

    public ICommand Metadata { get; }

    public ICommand FileTransfer { get; }

    public ICommand Print { get; }

    public ICommand SystemSettings { get; }

    public ICommand AiModels { get; }

    public ICommand FolderSelector { get; }

    public ICommand Bluetooth { get; }

    public ICommand UsersAndGroups { get; }

    public ICommand Calendar { get; }

    public ICommand Packages { get; }

    public ICommand Torrents { get; }

    public ICommand Scanner { get; }

    public ICommand GitSync { get; }

    public ICommand Connections { get; }

    public ICommand VoiceRecorder { get; }

    public ICommand Documents { get; }

    public ICommand GitClient { get; }

    public ICommand Mail { get; }

    public ICommand Browser { get; }

    public ICommand TicTacToeCommand { get; }

    public ICommand ChessCommand { get; }

    public ICommand GoCommand { get; }

    public ICommand MorrisCommand { get; }

    public ICommand SnakeCommand { get; }

    public ICommand TetrisCommand { get; }

    public ICommand JassCommand { get; }

    public ICommand RiskCommand { get; }

    public ICommand SoftwareUpdates { get; }

    public ICommand Copy { get; }

    public ICommand Move { get; }

    public ICommand NewFolder { get; }

    public ICommand Delete { get; }

    /// <summary>Shift+F4: a new, empty file.</summary>
    public ICommand NewFile { get; }

    /// <summary>Shift+F6: renames the active row.</summary>
    public ICommand Rename { get; }

    /// <summary>Shift+F11: the active panel's order.</summary>
    public ICommand Sort { get; }

    public ICommand Watch { get; }

    public ICommand RunElevated { get; }

    public ICommand RestartElevated { get; }

    public ICommand MalwareScan { get; }

    public ICommand EmbeddedShell { get; }

    public ICommand Shell { get; }

    public ICommand QuickView { get; }

    public ICommand InfoListing { get; }

    public ICommand LongListing { get; }

    /// <summary>Ctrl+B: the next bottom bar.</summary>
    public ICommand CycleBar { get; }

    /// <summary>Ctrl+Shift+F: the bottom bar menu.</summary>
    public ICommand SwitchBar { get; }

    /// <summary>Ctrl+Shift+O: the full-screen command log.</summary>
    public ICommand CommandLog { get; }

    /// <summary>Alt+Shift+F11: the Brief listing.</summary>
    public ICommand BriefListing { get; }

    public ICommand OpenEvidence { get; }

    public ICommand AddEvidence { get; }

    public ICommand VerifyEvidence { get; }

    private Models.SideViewMode _sideView;
    private (Models.SideViewMode, string, bool) _sideShown;
    private Task<IReadOnlyList<string>>? _sideReading;

    public void ToggleSideView(Models.SideViewMode mode)
    {
        _sideView = _sideView == mode ? Models.SideViewMode.None : mode;
        _sideShown = default;
        ApplyLayout(ActiveSide);
    }

    /// <summary>Reads what the side view shows when the cursor has moved; the lines land on a later idle pass.</summary>
    private void TickSideView()
    {
        if (_sideView == Models.SideViewMode.None || !IsPanelFocused)
        {
            return;
        }
        ApplyLayout(ActiveSide);
        var view = ActiveSide == PanelSide.Left ? RightView : LeftView;
        if (_sideReading is { IsCompleted: true } read)
        {
            _sideReading = null;
            view.Lines = read.Result;
        }
        var entry = ActivePanel.CurrentEntry;
        var path = entry is null || entry.Name == ".." || ViewModel.IsOnDrive(ActiveSide)
            ? string.Empty
            : Path.Combine(ViewModel.FolderOf(ActiveSide), entry.Name);
        var wanted = (_sideView, path, ActiveSide == PanelSide.Left);
        if (wanted == _sideShown || _sideReading is not null)
        {
            return;
        }
        _sideShown = wanted;
        var mode = _sideView;
        var isFolder = entry?.IsFolder ?? false;
        if (path.Length == 0)
        {
            view.Lines = [mode == Models.SideViewMode.Info ? "Info" : "Quick view", ViewModel.IsOnDrive(ActiveSide) ? "Local folders only." : "Nothing to show."];
            return;
        }
        _sideReading = Task.Run(() => Models.SideView.Read(mode, path, isFolder));
    }

    private readonly IReadOnlyList<PanelCommand> _navigation;

    private readonly IReadOnlyDictionary<string, ToolCommand> _tools;

    private PanelCommand Navigation(string title) => _navigation.First(command => command.Title == title);

    public ICommand SwitchPanels { get; }

    public ICommand GitHistory { get; }

    public ICommand RecycleBin { get; }

    public ICommand Docker { get; }

    public ICommand EditWith { get; }

    public ICommand FindLarge { get; }

    public ICommand FindOld { get; }

    public ICommand Mark { get; }

    public ICommand MarkAll { get; }

    public ICommand UnmarkAll { get; }

    public ICommand MusicPanels { get; }

    public ICommand? Calculator => _tools.GetValueOrDefault("Calculator");

    public ICommand? UnitConverter => _tools.GetValueOrDefault("UnitConverter");

    public ICommand? Stocks => _tools.GetValueOrDefault("Stocks");

    public ICommand? MarketTerminal => _tools.GetValueOrDefault("MarketTerminal");

    public ICommand? Map => _tools.GetValueOrDefault("Map");

    public ICommand? Translator => _tools.GetValueOrDefault("Translator");

    public ICommand? Currency => _tools.GetValueOrDefault("Currency");

    public ICommand? Weather => _tools.GetValueOrDefault("Weather");

    public ICommand? Encyclopedia => _tools.GetValueOrDefault("Encyclopedia");

    public ICommand? Timetables => _tools.GetValueOrDefault("Timetables");

    public ICommand? YouTube => _tools.GetValueOrDefault("YouTube");

    public ICommand? Radio => _tools.GetValueOrDefault("Radio");

    public ICommand? Studio => _tools.GetValueOrDefault("Studio");

    /// <summary>Help > Check for Updates; null where the application has no update check.</summary>
    public ICommand? CheckForUpdates { get; }

    public ICommand StartStopContainer { get; }

    public ICommand RestartContainer { get; }

    private readonly IReadOnlyList<MusicCommand> _music;
    private readonly IReadOnlyList<iConsole.Commands.Command> _moreKeys;

    public ICommand HiddenFiles { get; }

    public ICommand SameFolder { get; }

    public ICommand ZoomPanel { get; }

    public ICommand FolderSize { get; }

    public ICommand CopyName { get; }

    public ICommand CopyPath { get; }

    public ICommand ClipboardCopy { get; }

    public ICommand ClipboardCut { get; }

    public ICommand ClipboardPaste { get; }

    public ICommand UndoRename { get; }

    public bool IsPanelFocused => LeftPanel.IsFocused || RightPanel.IsFocused;

    private bool _zoomed;
    private readonly System.Collections.Concurrent.ConcurrentQueue<(PanelSide Side, string Folder, string Name, string Text)> _sizes = new();

    public void ToggleZoom()
    {
        _zoomed = !_zoomed;
        ApplyLayout(ActiveSide);
    }

    /// <summary>A folder's size, from any thread: the next idle pass puts it in the panel, if that still shows the folder.</summary>
    public void ShowSize(PanelSide side, string folder, string name, string text) => _sizes.Enqueue((side, folder, name, text));

    /// <summary>Which of the two panels and the two side views are up, with <paramref name="shown"/> the active side.</summary>
    private void ApplyLayout(PanelSide shown)
    {
        var viewing = _sideView != Models.SideViewMode.None;
        var left = viewing || _zoomed ? shown == PanelSide.Left : true;
        var right = viewing || _zoomed ? shown == PanelSide.Right : true;
        var leftView = viewing && !left;
        var rightView = viewing && !right;
        if (LeftPanel.IsVisible == left && RightPanel.IsVisible == right && LeftView.IsVisible == leftView && RightView.IsVisible == rightView)
        {
            return;
        }
        LeftPanel.IsVisible = left;
        RightPanel.IsVisible = right;
        LeftView.IsVisible = leftView;
        RightView.IsVisible = rightView;
        OnInitializeLayout();
    }

    /// <summary>Alt+F7: finds files by name and content.</summary>
    public ICommand FindFiles { get; }

    /// <summary>Num*: inverts the marks.</summary>
    public ICommand InvertMarks { get; }

    /// <summary>Num+: marks the rows matching a pattern.</summary>
    public ICommand MarkPattern { get; }

    /// <summary>Num-: unmarks the rows matching a pattern.</summary>
    public ICommand UnmarkPattern { get; }

    public ICommand Quit { get; }

    public ICommand ViewFile { get; }

    public ICommand Edit { get; }

    public ICommand Help { get; }

    public ICommand About { get; }

    public ICommand Properties { get; }

    public ICommand Tools { get; }

    /// <summary>Shift+F1: the command palette.</summary>
    public ICommand Palette { get; }

    /// <summary>The Menu key: the menu of the row under the cursor.</summary>
    public ICommand OpenContextMenu { get; }

    /// <summary>Shift+F10: the user menu.</summary>
    public ICommand UserMenu { get; }

    /// <summary>Ctrl+Shift+F12: disk usage.</summary>
    public ICommand DiskUsage { get; }

    /// <summary>Ctrl+Shift+F3: the language of the interface.</summary>
    public ICommand Language { get; }

    /// <summary>Tools > Theme: the colour scheme.</summary>
    public ICommand Theme { get; }

    /// <summary>Tools > Tasks: the background tasks.</summary>
    public ICommand Tasks { get; }

    /// <summary>Ctrl+L: a link to the entry under the cursor.</summary>
    public ICommand CreateLink { get; }

    /// <summary>File > Labels: a colour and tags.</summary>
    public ICommand Labels { get; }

    /// <summary>File > Multi-rename.</summary>
    public ICommand MultiRename { get; }

    /// <summary>File > Synchronize folders.</summary>
    public ICommand Synchronize { get; }

    /// <summary>Shift+F2: compare folders.</summary>
    public ICommand Compare { get; }

    /// <summary>Alt+F5: compress.</summary>
    public ICommand Compress { get; }

    /// <summary>Shift+F5: extract.</summary>
    public ICommand Extract { get; }

    /// <summary>Shift+F12: checksums.</summary>
    public ICommand Checksum { get; }

    /// <summary>Command > Compare files.</summary>
    public ICommand DiffFiles { get; }

    /// <summary>Ctrl+F9: Diff/Merge files, the two files compared and merged.</summary>
    public ICommand DiffMerge { get; }

    /// <summary>Ctrl+Shift+F6: find duplicate files.</summary>
    public ICommand Duplicates { get; }

    /// <summary>Ctrl+Shift+E: encrypt or decrypt.</summary>
    public ICommand Encrypt { get; }

    /// <summary>Ctrl+Shift+F8: secure wipe.</summary>
    public ICommand Wipe { get; }

    /// <summary>Ctrl+F11: system information.</summary>
    public ICommand SystemInfo { get; }

    /// <summary>Alt+F12: processes.</summary>
    public ICommand Processes { get; }

    /// <summary>Tools > Settings.</summary>
    public ICommand Settings { get; }

    /// <summary>Shift+Alt+F3: hash manifest.</summary>
    public ICommand Manifest { get; }

    /// <summary>Ctrl+Shift+L: edit link.</summary>
    public ICommand EditLink { get; }

    /// <summary>Security > Strip metadata.</summary>
    public ICommand StripMetadata { get; }

    /// <summary>Shift+F3: open with.</summary>
    public ICommand OpenWith { get; }

    /// <summary>Security > Permissions.</summary>
    public ICommand Permissions { get; }

    /// <summary>Ctrl+Shift+F7: signatures.</summary>
    public ICommand Signatures { get; }

    /// <summary>Security > Streams.</summary>
    public ICommand Streams { get; }

    /// <summary>Tools > Screens.</summary>
    public ICommand Screens { get; }

    /// <summary>Help > Runtime dependencies.</summary>
    public ICommand Dependencies { get; }

    /// <summary>Command > Mount image.</summary>
    public ICommand DiskImage { get; }

    /// <summary>Alt+F9: the disk manager.</summary>
    public ICommand DiskManager { get; }

    /// <summary>F2: the commands the command line ran, and their output.</summary>
    public ICommand Terminal { get; }

    /// <summary>Shift+Alt+F9: the virtual machines.</summary>
    public ICommand VirtualMachines { get; }

    /// <summary>Ctrl+F5: the network interfaces.</summary>
    public ICommand Network { get; }

    /// <summary>File > Filter by label.</summary>
    public ICommand LabelFilter { get; }

    /// <summary>Tells the user that an operation failed: the message dialog over the screen, with the reason.</summary>
    public async Task ShowErrorAsync(string title, string reason)
    {
        var theme = Services.GetRequiredService<iConsole.Services.IThemeService>();
        await ShowDialogAsync(new Dialogs.MessageDialog(theme, Services, title, reason));
    }

    /// <summary>
    /// Runs a file operation on a worker thread, and logs and shows the reason when it fails, whatever the exception's type, so a failed
    /// copy or delete is never silent. A cancellation is the user's own and says nothing.
    /// </summary>
    internal async Task RunReportingAsync(Func<Task> operation, string title)
    {
        try
        {
            await operation();
        }
        catch (Exception exception) when (!IsCancellation(exception))
        {
            Services.GetService<Serilog.ILogger>()?.Error(exception, "{Operation} failed", title);
            await ShowErrorAsync(title, exception.Message);
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>A cancellation, and not a time-out, which an HTTP client also reports as one.</summary>
    private static bool IsCancellation(Exception exception) =>
        exception is OperationCanceledException && exception.InnerException is not TimeoutException;

    /// <summary>The side whose panel has the focus.</summary>
    public PanelSide ActiveSide => RightPanel.IsFocused ? PanelSide.Right : PanelSide.Left;

    /// <summary>The panel of the active side.</summary>
    public FilePanel ActivePanel => ActiveSide == PanelSide.Right ? RightPanel : LeftPanel;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Open);
        AddCommand(Up);
        AddCommand(Location);
        AddCommand(NetworkHosts);
        AddCommand(ToDo);
        AddCommand(Environment);
        AddCommand(Contacts);
        AddCommand(Recipes);
        AddCommand(Passwords);
        AddCommand(YubiKey);
        AddCommand(Workspaces);
        AddCommand(Plugins);
        AddCommand(NetworkTools);
        AddCommand(Benchmark);
        AddCommand(Metadata);
        AddCommand(FileTransfer);
        AddCommand(Print);
        AddCommand(SystemSettings);
        AddCommand(AiModels);
        AddCommand(FolderSelector);
        AddCommand(Bluetooth);
        AddCommand(UsersAndGroups);
        AddCommand(Calendar);
        AddCommand(Packages);
        AddCommand(Torrents);
        AddCommand(Scanner);
        AddCommand(GitSync);
        AddCommand(Connections);
        AddCommand(VoiceRecorder);
        AddCommand(Documents);
        AddCommand(GitClient);
        AddCommand(Mail);
        AddCommand(Browser);
        AddCommand(TicTacToeCommand);
        AddCommand(ChessCommand);
        AddCommand(GoCommand);
        AddCommand(MorrisCommand);
        AddCommand(SnakeCommand);
        AddCommand(TetrisCommand);
        AddCommand(JassCommand);
        AddCommand(RiskCommand);
        AddCommand(SoftwareUpdates);
        AddCommand(Copy);
        AddCommand(Move);
        AddCommand(NewFolder);
        AddCommand(NewFile);
        AddCommand(Delete);
        AddCommand(Rename);
        AddCommand(Sort);
        AddCommand(FindFiles);
        AddCommand(InvertMarks);
        AddCommand(MarkPattern);
        AddCommand(UnmarkPattern);
        AddCommand(Quit);
        foreach (var command in (ICommand[])[HiddenFiles, SameFolder, ZoomPanel, FolderSize, CopyName, CopyPath, ClipboardPaste, UndoRename, StartStopContainer, RestartContainer, QuickView, OpenEvidence, AddEvidence, Shell, RunElevated, RestartElevated, Properties, .. _music])
        {
            AddCommand(command);
        }
        AddCommand(ViewFile);
        AddCommand(Edit);
        AddCommand(Help);
        AddCommand(About);
        AddCommand(Properties);
        AddCommand(Tools);
        AddCommand(Palette);
        AddCommand(UserMenu);
        AddCommand(OpenContextMenu);
        AddCommand(CycleBar);
        AddCommand(SwitchBar);
        AddCommand(CommandLog);
        AddCommand(DiskUsage);
        AddCommand(Language);
        AddCommand(Theme);
        AddCommand(Tasks);
        AddCommand(CreateLink);
        AddCommand(Labels);
        AddCommand(MultiRename);
        AddCommand(Synchronize);
        AddCommand(Compare);
        AddCommand(Compress);
        AddCommand(Extract);
        AddCommand(Checksum);
        AddCommand(DiffFiles);
        AddCommand(DiffMerge);
        AddCommand(Duplicates);
        AddCommand(Encrypt);
        AddCommand(Wipe);
        AddCommand(SystemInfo);
        AddCommand(Processes);
        AddCommand(Settings);
        AddCommand(Manifest);
        AddCommand(EditLink);
        AddCommand(StripMetadata);
        AddCommand(OpenWith);
        AddCommand(Permissions);
        AddCommand(Signatures);
        AddCommand(Streams);
        AddCommand(Screens);
        AddCommand(Dependencies);
        AddCommand(DiskImage);
        AddCommand(DiskManager);
        AddCommand(Terminal);
        AddCommand(VirtualMachines);
        AddCommand(Network);
        AddCommand(LabelFilter);
        foreach (var command in (ICommand[])[.. _navigation, .. _tools.Values, EditWith, FindLarge, FindOld, Mark, MarkAll, UnmarkAll, MusicPanels,
            InfoListing, LongListing, BriefListing, VerifyEvidence, MalwareScan, Watch, EmbeddedShell, .. _moreKeys])
        {
            AddCommand(command);
        }
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        // The panels keep the order they were given, as the application's do.
        if (Services.GetService<iTerminal.Application.Services.ISettingsService>() is { } settings)
        {
            foreach (var side in new[] { PanelSide.Left, PanelSide.Right })
            {
                if (settings.Get(iTerminal.Domain.Model.PanelSort.SettingsKey(side.ToString())) is { Length: > 0 } saved)
                {
                    ViewModel.SetOrder(side, PanelOrder.From(iTerminal.Domain.Model.PanelSort.Parse(saved)));
                }
            }
        }
        if (Services.GetService<iConsole.Localization.ILocalizer>() is { } localizer)
        {
            _localizer = localizer;
            // The language can change on any thread; the idle pass re-reads the labels on the UI thread.
            localizer.LanguageChanged += (_, _) => _languageChanged = true;
            LocalizeMenu();
        }
        ApplyLayout(PanelSide.Left);
        ShellSlot.IsVisible = false;
        Log.IsVisible = false;
        Log.Attach(ViewModel, Services.GetService<iTerminal.Application.Services.IDirectoryLister>(), () => ActiveSide);
        LeftPanel.PanelKeys = HandlePanelKeyAsync;
        RightPanel.PanelKeys = HandlePanelKeyAsync;
        LeftPanel.Activate();
    }

    private int _startupDialogsShown;

    private iConsole.Localization.ILocalizer? _localizer;
    private volatile bool _languageChanged;

    /// <summary>The menu titles and entries in the chosen language; their widths change, so the screen is laid out again.</summary>
    private void LocalizeMenu()
    {
        if (_localizer is null)
        {
            return;
        }
        foreach (var item in Menu.Controls.OfType<iConsole.Controls.MenuItem>().ToList())
        {
            item.Localize(_localizer);
        }
        OnInitializeLayout();
    }

    /// <summary>
    /// The start-up dialogs open on the first idle pass, once the screen is up and its panel has the focus: opened while the screen was
    /// still initializing, a dialog lost the focus to the panel and its list did not take the arrow keys.
    /// </summary>
    /// <summary>
    /// For an operation that only knows local folders: on a panel that shows a drive it says so in the status line, and returns true.
    /// </summary>
    public bool RefuseOnDrive(string operation)
    {
        if (!ViewModel.IsOnDrive(ActiveSide))
        {
            return false;
        }
        ViewModel.Status = $"{operation} works on local folders; this panel shows a drive. Copy the files out with F5 first.";
        return true;
    }

    /// <summary>F3 on a local file: the viewer for its kind.</summary>
    public Task ShowViewerAsync(string path, bool isCopy = false)
    {
        var name = Path.GetFileName(path);
        // A solution opens in the Development studio, scoped to it, when the studio is in the application.
        if (Path.GetExtension(path) is ".sln" or ".slnx" && File.Exists(path)
            && Services.GetService<iTerminal.Application.Extensions.ISolutionDialogFactory>() is { } solutions)
        {
            return ShowDialogAsync(solutions.Create(path));
        }
        if (iTerminal.Application.Media.Video.ImageFileTypes.IsImageFile(path))
        {
            return ShowDialogAsync(new Dialogs.PictureDialog(ThemeService, Services,
                new Models.PictureModel(Services.GetRequiredService<iTerminal.Application.Media.Video.IVideoDecoderFactory>(), path), name));
        }
        if (iTerminal.Application.Media.Video.VideoFileTypes.IsVideoFile(path))
        {
            var devices = Services.GetService<iTerminal.Application.Services.Music.IAudioDeviceService>();
            return ShowDialogAsync(new Dialogs.VideoDialog(ThemeService, Services,
                new Models.VideoModel(Services.GetRequiredService<iTerminal.Application.Media.Video.IVideoDecoderFactory>(), path,
                    Services.GetService<iTerminal.Application.Services.Music.IMusicPlayerService>(),
                    devices is null ? null : () => new iTerminal.Application.Media.Video.VideoSoundtrack(
                        () => new iTerminal.Application.Media.Audio.Decoders.FfmpegAudioDecoder(path), devices.CreateSink)), name));
        }
        if (iTerminal.Application.Media.Audio.AudioDecoderFactory.IsAudioFile(path))
        {
            return ShowDialogAsync(new Dialogs.MusicViewerDialog(ThemeService, Services, new Models.MusicViewerModel(
                Services.GetRequiredService<iTerminal.Application.Services.Music.IMusicPlayerService>(),
                Services.GetRequiredService<iTerminal.Application.Services.Music.IMusicMetadataService>(), path), name));
        }
        Func<Task<IReadOnlyList<Models.FormatSection>>>? format;
        try
        {
            format = Models.FormatDocument.For(Services, path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            format = null;
        }
        return format is null
            ? ShowDialogAsync(new Dialogs.ViewerDialog(ThemeService, Services, path))
            : ShowDialogAsync(new Dialogs.FormatViewerDialog(ThemeService, Services, new Models.FormatViewerModel(format), name)
            {
                // A drive's file is shown from a temporary copy: an export beside it would be lost.
                Path = path,
                CanExport = !isCopy,
            });
    }

    private string? _pendingView;

    /// <summary>F3 on a drive: the file is read through the drive into a temporary copy, off the key handler; the viewer opens on the next idle pass.</summary>
    public void ViewFromDrive(Models.FileEntry entry)
    {
        var drive = ViewModel.DriveOf(ActiveSide);
        if (drive is null || entry.Url is not { } url)
        {
            return;
        }
        ViewModel.Status = $"Reading {entry.Name}…";
        _ = Task.Run(async () =>
        {
            try
            {
                var bytes = (await drive.ReadFileAsync(url))?.Content;
                if (bytes is null)
                {
                    ViewModel.Status = $"{entry.Name} could not be read.";
                    return;
                }
                var folder = Directory.CreateTempSubdirectory("ixview");
                var path = Path.Combine(folder.FullName, entry.Name);
                await File.WriteAllBytesAsync(path, bytes);
                Volatile.Write(ref _pendingView, path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
            {
                ViewModel.Status = $"{entry.Name} could not be read: {exception.Message}";
            }
        });
    }

    /// <summary>A folder a panel has moved to goes to the top of the history the folder selector lists.</summary>
    private void RememberFolders()
    {
        foreach (var side in (PanelSide[])[PanelSide.Left, PanelSide.Right])
        {
            var folder = ViewModel.FolderOf(side);
            if (_shownFolders.TryGetValue(side, out var shown) && shown == folder)
            {
                continue;
            }
            _shownFolders[side] = folder;
            Services.GetService<iTerminal.Application.Services.FolderHistoryService>()?.Add(new iConsole.Data.Url(folder));
        }
    }

    private readonly Dictionary<PanelSide, string> _shownFolders = [];

    public override void OnIdle()
    {
        RunPosted();
        ShowQueuedTransferProgress();
        // A local folder another program changed is read again here, on the UI thread; its watcher only marks it.
        ViewModel.TakeLocalChanges();
        ViewModel.RecheckAi();
        ViewModel.TickAi();
        LayoutBottomRows();
        base.OnIdle();
        if (_searchMenusChanged)
        {
            _searchMenusChanged = false;
            FillSearchMenus();
        }
        if (_languageChanged)
        {
            _languageChanged = false;
            LocalizeMenu();
            GetRootControl()?.Refresh();
        }
        if (Interlocked.Exchange(ref _pendingView, null) is { } view)
        {
            ViewModel.Status = string.Empty;
            _ = ShowViewerAsync(view, isCopy: true);
        }
        ViewModel.PromptFor(ActiveSide);
        while (_sizes.TryDequeue(out var size))
        {
            if (ViewModel.FolderOf(size.Side) == size.Folder)
            {
                (size.Side == PanelSide.Left ? LeftPanel : RightPanel).ViewModel.SetSizeText(size.Name, size.Text);
            }
        }
        // Showing the screen makes every child visible, so the zoom is set again on each pass.
        if (IsPanelFocused || (!_zoomed && _sideView == Models.SideViewMode.None))
        {
            ApplyLayout(ActiveSide);
        }
        TickSideView();
        RememberFolders();
        if (Interlocked.Exchange(ref _startupDialogsShown, 1) == 0)
        {
            _ = ShowStartupWarningsAsync();
        }
    }

    /// <summary>
    /// The start-up warnings, over the panels once they are up. An instance running in memory because another one holds the database
    /// is offered to stop that one.
    /// </summary>
    private async Task ShowStartupWarningsAsync()
    {
        // First the runtime dependencies, when one is due to be offered, then the warnings.
        var dependencies = Services.GetService<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService>();
        if (dependencies is { ShouldOfferAtStartup: true })
        {
            await ShowDialogAsync(new Dialogs.DependenciesDialog(ThemeService, Services, new Models.DependenciesModel(dependencies)));
            dependencies.DismissStartupOffer();
        }
        var warnings = Services.GetService<iTerminal.Application.Services.StartupWarningService>()?.Warnings;
        if (warnings is not { Count: > 0 })
        {
            return;
        }
        var location = Services.GetService<iTerminal.Application.Hosting.IDatabaseLocation>();
        Func<string?>? stop = location is { IsInMemory: true } ? location.StopOtherInstance : null;
        await ShowDialogAsync(new Dialogs.StartupWarningDialog(ThemeService, Services, [.. warnings], stop));
    }

    /// <summary>
    /// The command line takes what is typed while a panel has the focus. Enter, Backspace and Esc are the command line's while it holds
    /// text, and the panel's otherwise; so are the keypad's + - * (the mark keys) and Space.
    /// </summary>
    /// <summary>The panel keys, which a panel offers here before its list sees them.</summary>
    private async Task<bool> HandlePanelKeyAsync(iConsole.Data.KeyEvent keyEvent)
    {
        // Before the panel's list, which takes Space and Insert whatever is held with them; with something to take, Ctrl+C
        // copies rather than quits.
        foreach (var command in (ICommand[])[HiddenFiles, SameFolder, ZoomPanel, FolderSize, CopyName, CopyPath, Up, ClipboardCopy,
            ClipboardCut, ClipboardPaste, UndoRename, StartStopContainer, RestartContainer, QuickView, InfoListing, LongListing, BriefListing, CycleBar, SwitchBar, CommandLog, OpenEvidence, AddEvidence, VerifyEvidence, Shell, EmbeddedShell, RunElevated, RestartElevated, MalwareScan, Watch, .. _music, .. _navigation, .. _moreKeys])
        {
            // The key the command answers to now, which the user's key map may have changed.
            if (command.ActiveKey is { } key && key.ConsoleKey == keyEvent.ConsoleKey && key.Shift == keyEvent.Shift && key.Alt == keyEvent.Alt
                && key.Control == keyEvent.Control && command.CanExecute())
            {
                await command.RunAsync(null);
                return true;
            }
        }
        if (keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift && keyEvent.ConsoleKey is ConsoleKey.P or ConsoleKey.N
            && ViewModel.RecallCommand(keyEvent.ConsoleKey == ConsoleKey.P ? -1 : 1))
        {
            return true;
        }
        if (_sideView != Models.SideViewMode.None && keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.CommandText.Length == 0)
        {
            ToggleSideView(_sideView);
            return true;
        }
        if ((_zoomed || _sideView != Models.SideViewMode.None) && keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
        {
            var other = ActiveSide == PanelSide.Left ? PanelSide.Right : PanelSide.Left;
            _sideShown = default;
            ApplyLayout(other);
            (other == PanelSide.Left ? LeftPanel : RightPanel).Activate();
            return true;
        }
        return false;
    }

    public override async Task<bool> HandleKeyEventAsync(iConsole.Data.KeyEvent keyEvent)
    {
        // A context menu is modal: it takes the keys it answers, and the Ctrl and Alt chords it leaves go on to the screen.
        if (_menu is { IsShown: true } menu && await menu.HandleKeyEventAsync(keyEvent))
        {
            return true;
        }
        // The date pop-up is moved and resized with Ctrl+F7 and Ctrl+F8; while it is moved or resized, its keys are its own.
        if (_dateTime.IsShown && _dateTime.HandleWindowKey(keyEvent))
        {
            return true;
        }
        // The date pop-up closes on Esc or Enter, and they do not reach the panels while it is up.
        if (_dateTime.IsShown && keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift
            && keyEvent.ConsoleKey is ConsoleKey.Escape or ConsoleKey.Enter)
        {
            CloseDateTimePopUp();
            return true;
        }
        // Ctrl+F10 is Compare files while it can run. The File menu's Quit takes F10 with any Ctrl and would otherwise quit first;
        // where Compare files cannot run, the key still quits.
        if (keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.F10 && keyEvent.Control && !keyEvent.Shift && !keyEvent.Alt
            && DiffFiles.CanExecute())
        {
            return await DiffFiles.RunAsync(null);
        }
        // The one key the embedded shell does not get.
        if (keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.P && keyEvent.Shift && keyEvent.Control && !keyEvent.Alt)
        {
            ToggleEmbeddedShell();
            return true;
        }
        if (_shellPane is { IsFocused: true } pane && keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down
            && pane.TakesKey(new iConsole.Data.Key(keyEvent.ConsoleKey, keyEvent.Shift, keyEvent.Alt, keyEvent.Control)))
        {
            return await pane.HandleKeyEventAsync(keyEvent);
        }
        // The list keys belong to the active panel's list, whichever of the panel or the bottom command line holds the focus
        // (the command log scrolls with them only when it fills the screen). A panel can hold the focus while its list does not,
        // as it does after the start-up dialog closes, so the list is taken first.
        if (!_fullLog && (IsPanelFocused || (_bar == BottomBar.CommandLine && Log.IsFocused)) && keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down
            && !keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            ActivePanel.Activate();
            return await ActivePanel.List.HandleKeyEventAsync(keyEvent);
        }
        if (IsPanelFocused)
        {
            _chatReturnSide = ActiveSide;
        }
        if (Log.HandleLogKey(keyEvent) || await AiBar.HandleAiKeyAsync(keyEvent))
        {
            return true;
        }
        // The AI bar declines Esc when there is nothing to cancel or clear: then Esc leaves it for the panel.
        if (AiBar.IsFocused && keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Escape
            && !keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt)
        {
            LeaveAiBar();
            return true;
        }
        if (keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && (LeftPanel.IsFocused || RightPanel.IsFocused) && !keyEvent.Control && !keyEvent.Alt)
        {
            var text = ViewModel.CommandText;
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter when text.Length > 0 && !keyEvent.Shift:
                    ViewModel.RunCommandLine(ActiveSide);
                    return true;
                case ConsoleKey.Backspace when text.Length > 0:
                    ViewModel.CommandText = text[..^1];
                    return true;
                case ConsoleKey.Escape when text.Length > 0:
                    ViewModel.CommandText = string.Empty;
                    return true;
                case ConsoleKey.Add or ConsoleKey.Subtract or ConsoleKey.Multiply or ConsoleKey.Spacebar when text.Length == 0:
                    break;
                default:
                    if (keyEvent.KeyChar != '\0' && !char.IsControl(keyEvent.KeyChar))
                    {
                        ViewModel.CommandText = text + keyEvent.KeyChar;
                        return true;
                    }
                    break;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The drives the XAML panels open through the application's content models, each panel under its own name.</summary>
internal static class XamlDrives
{
    public static Models.IDriveHost? Create(IServiceProvider services)
    {
        if (services.GetService<IContentModelService>() is not { } contentModels)
        {
            return null;
        }
        foreach (var name in new[] { "XamlLeftPanel", "XamlRightPanel" })
        {
            if (contentModels.ContentBrowsers.All(browser => browser.Name != name))
            {
                contentModels.AddContentBrowser(name, new PanelBrowser(name));
            }
        }
        return new Models.ContentModelDriveHost(contentModels);
    }

    /// <summary>The panel as the content models see it: the XAML panel re-reads the model itself, so a model change needs nothing here.</summary>
    private sealed class PanelBrowser(string name) : IContentBrowser
    {
        public bool IsFocused => false;

        public string Name => name;

        public Task ChangeModelAsync(string name) => Task.CompletedTask;
    }
}

using iTerminal.Infrastructure.Services;
using iTerminal.Domain.Model.Remote;
using iTerminal.Domain.Model.Passwords;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model.Network;
using iTerminal.Application.Services.Remote;
using iTerminal.Application.Services;
using iConsole.Data;
using iConsole.Display;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Core.Model;
using iTerminal.Core.Model.Network;
using iTerminal.Core.Services;
using Moq;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>
/// The services the folder selector and its pages need, wired once. Everything the dialog does that
/// is worth asserting ends at <see cref="IContentModelService.SetUrlAsync(Url)"/>, so both overloads
/// are recorded into <see cref="Navigations"/> and the tests read that rather than reaching into a
/// content model that does not exist here.
/// </summary>
internal sealed class FolderSelectorTestHarness
{
    /// <summary>The name the fake "last content model" answers to — the left panel, as in the app.</summary>
    public const string PanelName = "LeftPanel";

    public FolderSelectorTestHarness(ISettingsService? settingsService = null)
    {
        ThemeService = CreateThemeService();
        SettingsService = settingsService ?? new SettingsService();
        FolderHistoryService = new FolderHistoryService(SettingsService);
        DriveInfoModel = new DriveInfoModel();
        FolderIndexModel = new FolderIndexModel();

        var contentModel = new Mock<IContentModel>();
        contentModel.SetupGet(m => m.Name).Returns(PanelName);
        // A panel is always showing *something*; "Add to favourites" reads this off the active
        // model, and a fake without it throws where the real thing cannot.
        contentModel.SetupGet(m => m.Url).Returns(new Url(Path.GetTempPath()));
        ContentModel = contentModel.Object;

        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(m => m.GetLastContentModel()).Returns(ContentModel);
        contentModelService.Setup(m => m.GetFocusedModel()).Returns(ContentModel);
        contentModelService.SetupGet(m => m.Url).Returns(new Url(Path.GetTempPath()));
        contentModelService
            .Setup(m => m.SetUrlAsync(It.IsAny<Url>()))
            .Callback<Url>(url => Navigations.Add(url.FullUrl))
            .Returns(Task.CompletedTask);
        contentModelService
            .Setup(m => m.SetUrlAsync(It.IsAny<string>(), It.IsAny<Url>()))
            .Callback<string, Url>((_, url) => Navigations.Add(url.FullUrl))
            .Returns(Task.CompletedTask);
        ContentModelServiceMock = contentModelService;

        var beepService = new Mock<IBeepService>();
        BeepService = beepService.Object;

        var dateTimeProviderService = new Mock<IDateTimeProviderService>();
        dateTimeProviderService.SetupGet(m => m.Now).Returns(() => DateTime.Now);
        dateTimeProviderService.SetupGet(m => m.UtcNow).Returns(() => DateTime.UtcNow);
        DateTimeProviderService = dateTimeProviderService.Object;

        var frequentExecutionGuardService = new Mock<IFrequentExecutionGuardService>();
        frequentExecutionGuardService.Setup(g => g.Execute(It.IsAny<Action>())).Callback<Action>(a => a());
        FrequentExecutionGuardService = frequentExecutionGuardService.Object;

        // The network services answer with nothing unless a test gives them something: the scan finds no
        // hosts and there are no saved connections.
        var networkDiscoveryService = new Mock<INetworkDiscoveryService>();
        networkDiscoveryService.Setup(s => s.ScanAsync(It.IsAny<CancellationToken>())).Returns(NoHosts());
        NetworkDiscoveryServiceMock = networkDiscoveryService;

        var networkProfileService = new Mock<INetworkProfileService>();
        networkProfileService.Setup(s => s.GetAll()).Returns(new List<NetworkConnectionProfile>());
        NetworkProfileServiceMock = networkProfileService;

        // The 8-FTP/SFTP page lists the saved connections; none are saved unless a test says so.
        var remoteConnectionService = new Mock<IRemoteConnectionService>();
        remoteConnectionService.Setup(s => s.GetAll()).Returns(new List<RemoteConnection>());
        RemoteConnectionServiceMock = remoteConnectionService;

        PasswordManagerMock = new Mock<IPasswordManager>();
        PasswordManagerMock.Setup(p => p.List()).Returns(new List<PasswordEntry>());
        PromptServiceMock = new Mock<IPromptService>();
    }

    private static async IAsyncEnumerable<DiscoveredHost> NoHosts()
    {
        await Task.CompletedTask;
        yield break;
    }

    public Mock<INetworkDiscoveryService> NetworkDiscoveryServiceMock { get; }
    public Mock<INetworkProfileService> NetworkProfileServiceMock { get; }
    public INetworkDiscoveryService NetworkDiscoveryService => NetworkDiscoveryServiceMock.Object;
    public INetworkProfileService NetworkProfileService => NetworkProfileServiceMock.Object;
    public Mock<IRemoteConnectionService> RemoteConnectionServiceMock { get; }

    /// <summary>A network profile service with nothing saved. A bare mock answers <c>GetAll</c> with null, which the 8-FTP/SFTP page cannot list.</summary>
    public static INetworkProfileService EmptyNetworkProfiles()
    {
        var mock = new Mock<INetworkProfileService>();
        mock.Setup(s => s.GetAll()).Returns(new List<NetworkConnectionProfile>());
        return mock.Object;
    }

    /// <summary>A remote connection service with nothing saved, for a test that builds a dialog but never reads the list.</summary>
    public static IRemoteConnectionService EmptyRemoteConnections()
    {
        var mock = new Mock<IRemoteConnectionService>();
        mock.Setup(s => s.GetAll()).Returns(new List<RemoteConnection>());
        return mock.Object;
    }

    public IRemoteConnectionService RemoteConnectionService => RemoteConnectionServiceMock.Object;

    /// <summary>The password safe the 7-SMB page keeps a typed login in. Empty mock: nothing is saved unless a test sets it up.</summary>
    public Mock<IPasswordManager> PasswordManagerMock { get; }
    public IPasswordManager PasswordManager => PasswordManagerMock.Object;

    /// <summary>The prompt the 7-SMB page asks for a username and password with.</summary>
    public Mock<IPromptService> PromptServiceMock { get; }
    public IPromptService PromptService => PromptServiceMock.Object;

    public IThemeService ThemeService { get; }
    public ISettingsService SettingsService { get; }
    public FolderHistoryService FolderHistoryService { get; }
    public DriveInfoModel DriveInfoModel { get; }
    public FolderIndexModel FolderIndexModel { get; }
    public IContentModel ContentModel { get; }
    public Mock<IContentModelService> ContentModelServiceMock { get; }
    public IContentModelService ContentModelService => ContentModelServiceMock.Object;
    public IBeepService BeepService { get; }
    public IDateTimeProviderService DateTimeProviderService { get; }
    public IFrequentExecutionGuardService FrequentExecutionGuardService { get; }

    /// <summary>Every URL the selector asked a panel to go to, in order.</summary>
    public List<string> Navigations { get; } = [];

    public static IThemeService CreateThemeService()
    {
        var mock = new Mock<IThemeService>();
        mock.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return mock.Object;
    }

    public static KeyEvent Key(ConsoleKey consoleKey, bool control = false, bool shift = false, bool alt = false) =>
        new('\0', consoleKey, shift, alt, control);

    /// <summary>
    /// Stands in for the screen a dialog is really shown on. Dialogs and pop-ups both attach
    /// themselves to the root rather than to whoever opened them, so a test that shows the selector
    /// on a bare control cannot see either of the two things worth asserting: which control the
    /// keys are routed to, and what is left behind once the dialog closes.
    /// </summary>
    internal sealed class TestRoot : iConsole.Controls.Control
    {
        public TestRoot(IThemeService themeService) : base(themeService)
        {
            IsVisible = true;
            IsEnabled = true;
            ViewSize = new Size(120, 40);
        }
    }

    /// <summary>
    /// Presses a key the way <c>KeyboardEventConsumerJob</c> does — into the topmost modal control,
    /// not into the dialog the test happens to hold a reference to.
    /// </summary>
    public static async Task<bool> PressAsync(TestRoot root, KeyEvent keyEvent)
    {
        var modalControl = root.GetModalChildControl() ?? root;
        return await modalControl.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Left-clicks a screen cell, the way <c>TerminalInputConsumerJob</c> does.</summary>
    public static async Task<bool> ClickAsync(TestRoot root, int x, int y)
    {
        var modalControl = root.GetModalChildControl() ?? root;
        return await modalControl.HandleMouseEventAsync(
            new MouseEvent { Position = new Position(x, y), LeftClicked = true });
    }
}

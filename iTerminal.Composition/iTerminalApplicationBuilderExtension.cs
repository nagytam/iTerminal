using Microsoft.Extensions.DependencyInjection.Extensions;
using iTerminal.Application.Extensions;
using iTerminal.Infrastructure.Logger;
using iTerminal.Infrastructure.Hosting;
using iTerminal.Application.Hosting;
using iConsole.Dialogs;
using iTerminal.Application.Formats.Application;
using iConsole.Interfaces;
using iConsole.Jobs;
using iConsole.Services;
using iTerminal.Application.AI;
using iTerminal.Presentation.AI;
using iTerminal.Infrastructure.AI;
using iTerminal.Application.Media.Audio;
using iTerminal.Application.Media.Speech;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Controls.Lenses;
using iTerminal.Presentation.Controls.MenuBar;
using iTerminal.Presentation.Controls.StatusBar;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Domain.Data;
using iTerminal.Infrastructure.Data;
using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Jobs;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Cache;
using iTerminal.Application.Services.Documents;
using iTerminal.Infrastructure.Services.Documents;
using iTerminal.Application.Services.Labels;
using iTerminal.Infrastructure.Services.Labels;
using iTerminal.Presentation.Services.Labels;
using iTerminal.Infrastructure.Services.RuntimeDependencies;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Infrastructure.Services.Sdk;
using iTerminal.Application.Services.Sdk;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using iTerminal.Presentation.Tasks;

namespace iTerminal.Composition;

#pragma warning disable S101 // The name is the product's own naming (iTerminal, iPhone) or the Win32 name the structure mirrors; renaming it would hide the link.
public static class iTerminalApplicationBuilderExtension
#pragma warning restore S101
{
    /// <summary>
    /// Configuration key naming the folder that holds the database. Unset in production, where the
    /// database lives under <c>%APPDATA%/iTerminal</c>; the end-to-end tests point it at a temporary
    /// folder so a test run never reads or rewrites the user's own settings.
    /// </summary>
    public const string DataDirectoryKey = iTerminal.Presentation.Hosting.DataDirectory.ConfigurationKey;

/// <summary>The data folder: the <see cref="DataDirectoryKey"/> setting when it is set, otherwise the user's iTerminal folder. Every AddXxx that stores files reads it.</summary>
    public static string ResolveDataDirectory(IConfiguration? configuration) => iTerminal.Presentation.Hosting.DataDirectory.Resolve(configuration);

    public static IServiceCollection AddiTerminal(this IServiceCollection services, IConfiguration? configuration = null)
    {
        // The file-format services (converter, YAML/TOML parser, executable disassembler) come from iTerminal.Application.Formats.
        services.AddFileFormats();
        string databaseDirectory = ResolveDataDirectory(configuration);
        Directory.CreateDirectory(databaseDirectory);

        string databasePath = Path.Combine(databaseDirectory, "iTerminal.sqlite");
        services.AddSingleton(new iTerminal.Infrastructure.Services.KeyBindings.KeyMapLocation(
            Path.Combine(databaseDirectory, iTerminal.Application.Services.KeyBindings.KeyMapFile.FileName)));

        // Bind FileInformationRefreshOptions from configuration if available.
        // This is optional; consumers may register configuration under
        // "FileInformationRefresh" to override defaults.
        if (configuration is not null)
        {
            services.Configure<FileInformationRefreshOptions>(configuration.GetSection("FileInformationRefresh"));
            services.Configure<AiOptions>(configuration.GetSection("AI"));
            services.Configure<iTerminal.Application.Services.Cloud.CloudOptions>(configuration.GetSection("Cloud"));
        }

        services.AddOptions<FileInformationRefreshOptions>();
        services.AddOptions<AiOptions>();
        services.AddOptions<iTerminal.Application.Services.Cloud.CloudOptions>();

        // The AI key is looked up once, on first use, and shared by the chat client and the document embedder.
        // Not Lazy<T>: that keeps a lookup that threw (a locked password store), and every later request would fail until
        // restart. Here a failure is not kept, so the next request asks again.
        services.AddSingleton<Func<string?>>(sp =>
        {
            var aiOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            Lock gate = new();
            string? key = null;
            bool resolved = false;
            return () =>
            {
                lock (gate)
                {
                    if (!resolved)
                    {
                        key = ResolveAiApiKey(sp, aiOptions);
                        resolved = true;
                    }

                    return key;
                }
            };
        });

        // The chat client can be swapped: the AI model dialog picks the model, and AiModelSelection rebuilds the client on it.
        // The model the person chose last is restored here, so the first request already goes to it.
        services.AddSingleton(sp =>
        {
            var aiOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            var choice = iTerminal.Infrastructure.AI.AiModelSelection.InitialChoice(aiOptions, sp.GetRequiredService<ISettingsService>());
            return new iTerminal.Infrastructure.AI.SwitchableChatClient(CreateChatClient(sp, choice));
        });
        services.AddSingleton<IChatClient>(sp => sp.GetRequiredService<iTerminal.Infrastructure.AI.SwitchableChatClient>());
        services.AddSingleton<iTerminal.Application.AI.IAiModelSelection>(sp => new iTerminal.Infrastructure.AI.AiModelSelection(
            sp.GetRequiredService<IOptions<AiOptions>>().Value,
            sp.GetRequiredService<ISettingsService>(),
            sp.GetRequiredService<iTerminal.Infrastructure.AI.SwitchableChatClient>(),
            choice => CreateChatClient(sp, choice)));

        // Meaning search: the embedding model the AI section names, on the endpoint the chat model uses. Without one named,
        // nothing is sent and the document manager says meaning search is off.
        services.AddSingleton<IDocumentEmbedder>(sp =>
        {
            var aiOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;

            // Checked before the key is read: with no model named, the password store is not asked for a key nothing uses.
            if (string.IsNullOrWhiteSpace(aiOptions.EmbeddingModelId))
            {
                return NullDocumentEmbedder.Instance;
            }

            IEmbeddingGenerator<string, Embedding<float>>? generator =
                AiChatClientFactory.CreateEmbeddingGenerator(aiOptions, sp.GetRequiredService<Func<string?>>()());

            return generator is null
                ? NullDocumentEmbedder.Instance
                : new DocumentEmbedder(generator, aiOptions.EmbeddingModelId);
        });

        services.AddSingleton<AiChatModel>();
        // The screen saver: the terminal screen adds it last, and the idle check runs from its idle pass.
        services.AddSingleton<iTerminal.Presentation.ScreenSavers.ScreenSaverOverlay>();
        services.AddSingleton<AiPanelTools>();
        services.AddSingleton<AiCommandTools>();
        services.AddSingleton<IAiChatService, AiChatService>();
        services.AddSingleton<iConsole.Tabular.IGridQueryAssistant, iTerminal.Presentation.AI.GridQueryAssistant>();
        services.AddTransient<AiPromptBar>();
        // The bar the content lays out (one instance, as the content is a singleton) and the chat service's warm-up.
        services.AddSingleton<iTerminal.Application.Extensions.IBottomBarContribution, AiBottomBarContribution>();
        services.AddSingleton<iTerminal.Application.Extensions.IStartupWarmUpContribution, iTerminal.Presentation.AI.AiWarmUpContribution>();

        services.AddSingleton<StartupWarningService>();

        // Ctrl+Shift+F3: the language of the interface. The strings are .resx files; the choice is a setting.
        services.AddSingleton<iConsole.Localization.ILocalizationSource>(_ => new iConsole.Localization.ResourceLocalizationSource(
            new System.Resources.ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly)));
        services.AddSingleton<iConsole.Localization.ILanguageStore, iTerminal.Application.Services.SettingsLanguageStore>();

        // The first instance uses the database file; a second one finds it locked and gets an in-memory database.
        services.AddSingleton(provider => new DatabaseLocation(databasePath, provider.GetRequiredService<StartupWarningService>()));
        services.AddSingleton<IDatabaseLocation>(provider => provider.GetRequiredService<DatabaseLocation>());
        services.AddSingleton<IFolderIndexCache, FolderIndexCache>();
        // The key map binds commands by name, so the Presentation assembly must be scanned (the commands are in the presentation layer).
        services.AddSingleton<ICommandAssemblyContribution>(new PresentationCommandAssembly(typeof(iTerminal.Presentation.Services.ContentModelService).Assembly));
        services.AddSingleton<IFolderContentsCache, FolderContentsCache>();
        // The assistant's UI actions and the file paste are the XAML host's to provide; these inert defaults apply when it does not.
        services.TryAddSingleton<iTerminal.Presentation.AI.IUiService, iTerminal.Presentation.AI.InertUiService>();
        services.TryAddSingleton<iTerminal.Presentation.Services.Clipboard.IFilePasteRunner, iTerminal.Presentation.Services.Clipboard.InertFilePasteRunner>();
        // The XAML host wraps this factory: a kind with a XAML page opens it, and any other kind gives an inert command.
        services.AddSingleton<iTerminal.Presentation.Services.DialogCommands.IDialogCommandFactory>(iTerminal.Presentation.Services.DialogCommands.InertDialogCommandFactory.Instance);
        services.AddDbContextFactory<iTerminalDbContext>((provider, options) =>
            options.UseSqlite(provider.GetRequiredService<DatabaseLocation>().ConnectionString));
        services.AddSingleton<iTerminal.Application.Services.Development.IBreakpointRepository, DevelopmentBreakpointRepository>();
        services.AddScoped<ICacheService, CacheService>();
        services.AddHostedService<DatabaseInitializationHostedService>();
        services.AddHostedService<iTerminal.Presentation.Commands.DialogRefreshHostedService>();
        services.AddHostedService<iTerminal.Infrastructure.Services.Plugins.PluginStartupHostedService>();
        services.AddHostedService<iTerminal.Infrastructure.Services.KeyBindings.KeyMapStartupHostedService>();
        services.AddTransient<TerminalMenuBar>();
        services.AddSingleton<Content>();
        services.AddSingleton<iTerminal.Application.Services.RenameUndoService>();
        services.AddSingleton<FilePanelFactory>();
        services.AddTransient<HotKeys>();
        services.AddTransient<ContentBrowser>();
        services.AddSingleton<iTerminal.Application.Services.Git.IGitService, iTerminal.Infrastructure.Services.Git.GitService>();
        services.AddSingleton<IContentLens, GitLens>();
        services.AddSingleton<IContentLens, FileLabelLens>();
        services.AddSingleton<IContentLens, DockerStateLens>();
        services.AddSingleton<IFileLabelService, FileLabelService>();
        services.AddSingleton<iTerminal.Application.Services.Security.FileDisguiseChecker>();
        services.AddSingleton<iTerminal.Presentation.Model.Calendar.MeetingStore>();
        services.AddSingleton<iTerminal.Application.Services.NetworkTime.INetworkTimeService, iTerminal.Infrastructure.Services.NetworkTime.UdpNtpService>();
        services.AddSingleton<iTerminal.Application.Services.Watch.WatchStore>();
        services.AddSingleton<iTerminal.Application.Services.Watch.WatchTimers>();
        services.AddSingleton<iTerminal.Domain.Model.Watch.WatchStopwatch>();
        services.AddSingleton<iTerminal.Application.Services.ToDo.ToDoStore>();
        services.AddSingleton<iTerminal.Application.Services.ToDo.ToDoReminderService>();
        services.AddSingleton<iTerminal.Presentation.Model.Contacts.ContactStore>();
        services.AddSingleton<iTerminal.Application.Services.Recipes.IRecipeService, iTerminal.Infrastructure.Services.Recipes.RecipeService>();
        services.AddSingleton<iTerminal.Application.Services.SystemSettings.ISessionEnvironment, iTerminal.Application.Services.SystemSettings.SessionEnvironment>();
        services.AddSingleton<iTerminal.Application.Services.Mail.MailAccountStore>();
        services.AddSingleton<iTerminal.Application.Services.Mail.IMailService, iTerminal.Infrastructure.Services.Mail.MailService>();
        services.AddSingleton<iTerminal.Application.Services.Web.IWebFetcher, iTerminal.Application.Services.Web.WebFetcher>();
        services.AddSingleton<iTerminal.Application.Services.Web.WebBrowserStore>();
        // Alt+F2: saved SSH and PowerShell remoting connections, each a keypress from a live session on the lent terminal.
        services.AddSingleton<iTerminal.Application.Services.Remote.IRemoteConnectionService, iTerminal.Application.Services.Remote.RemoteConnectionService>();
        services.AddSingleton<iTerminal.Application.Services.Workspaces.IWorkspaceLayoutService, iTerminal.Presentation.Services.Workspaces.WorkspaceLayoutService>();
        services.AddSingleton<iTerminal.Application.Services.Workspaces.IWorkspaceService, iTerminal.Infrastructure.Services.Workspaces.WorkspaceService>();
        services.AddTransient<ItemInformation>();
        services.AddTransient<TerminalStatusBar>();
        services.AddSingleton<iTerminal.Application.Services.UsersAndGroups.IUserGroupService>(provider =>
        {
            iTerminal.Application.Services.Processes.IExternalProcessRunner runner =
                provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>();
            return OperatingSystem.IsWindows()
                ? new iTerminal.Application.Services.UsersAndGroups.WindowsUserGroupService(runner)
                : new iTerminal.Application.Services.UsersAndGroups.LinuxUserGroupService(runner);
        });
        services.AddSingleton<ProcessService>();
        services.AddTransient<FileViewerDialog>();
        // Viewer and editor plug-ins. Any IFileViewer or IFileEditor registered in the container is offered F3 and F4 files
        // ahead of the built-in viewers and the text editor; the registries order them by Priority. Registering one here
        // (or in another extension) is all a plug-in needs.
        services.AddSingleton<iConsole.Viewers.FileViewerRegistry>();
        services.AddSingleton<iConsole.Viewers.FileEditorRegistry>();
        // The plug-ins in this folder are loaded and unloaded by the plug-in manager (Tools > Plugin manager), and the ones the
        // user loaded are loaded again at start-up by PluginStartupHostedService.
        services.AddSingleton(new iTerminal.Application.Services.Plugins.PluginLocation(Path.Combine(databaseDirectory, "plugins")));
        services.AddSingleton<iTerminal.Application.Services.Plugins.IPluginManagerService, iTerminal.Application.Services.Plugins.PluginManagerService>();
        services.AddSingleton<iTerminal.Application.Services.Dotnet.IDotnetSolutionService, iTerminal.Infrastructure.Services.Dotnet.DotnetSolutionService>();
        services.AddSingleton<iTerminal.Application.Services.SoftwareUpdates.ISoftwareUpdateService>(sp =>
            OperatingSystem.IsWindows()
                ? new iTerminal.Infrastructure.Services.SoftwareUpdates.WindowsSoftwareUpdateService()
                : new iTerminal.Infrastructure.Services.SoftwareUpdates.LinuxSoftwareUpdateService(sp.GetRequiredService<iConsole.Services.ConsoleOwnership>()));
        services.AddSingleton<iTerminal.Application.Services.PackageManager.IPackageManagerService>(_ =>
            OperatingSystem.IsWindows()
                ? new iTerminal.Infrastructure.Services.PackageManager.WinGetPackageManagerService()
                : new iTerminal.Infrastructure.Services.PackageManager.AptPackageManagerService());

        // Music player. Every output backend is registered; AudioDeviceService probes them at
        // runtime and keeps the first that works on this machine (see IAudioOutputBackend).
        services.AddSingleton<IAudioOutputBackend, iTerminal.Application.Media.Audio.Sinks.WinMmAudioOutputBackend>();
        services.AddSingleton<IAudioOutputBackend, iTerminal.Application.Media.Audio.Sinks.PulseAudioOutputBackend>();
        services.AddSingleton<IAudioOutputBackend, iTerminal.Application.Media.Audio.Sinks.CoreAudioOutputBackend>();
        services.AddSingleton<IAudioOutputBackend, iTerminal.Application.Media.Audio.Sinks.AplayAudioOutputBackend>();
        services.AddSingleton<iTerminal.Application.Services.Music.IAudioDeviceService, iTerminal.Infrastructure.Services.Music.AudioDeviceService>();
        services.AddSingleton<iTerminal.Application.Services.Music.IAudioInputDeviceService, iTerminal.Infrastructure.Services.Music.AudioInputDeviceService>();
        services.AddSingleton<iTerminal.Application.Services.Music.IPlaylistService>(_ =>
            new iTerminal.Infrastructure.Services.Music.PlaylistService(Path.Combine(databaseDirectory, "playlists")));
        // The playing queue is session state, so it goes in the database next to the music index —
        // unlike a saved .m3u8, which is a document and stays a file.
        services.AddSingleton<iTerminal.Application.Services.Music.IMusicPlaylistStore, iTerminal.Infrastructure.Services.Music.MusicPlaylistStore>();
        // The player is a singleton so music keeps playing after the dialog closes; its pump thread
        // is owned by the service, not by any control.
        services.AddSingleton<iTerminal.Application.Services.Music.IMusicPlayerService>(serviceProvider =>
            new iTerminal.Infrastructure.Services.Music.MusicPlayerService(
                serviceProvider.GetRequiredService<iTerminal.Application.Services.Music.IAudioDeviceService>(),
                serviceProvider.GetService<Serilog.ILogger>()));
        // Restoring the saved session is a singleton of its own because the playlist panel may be
        // built before the jobs start, and then it — not the job — is what has to put the queue back.
        services.AddSingleton<iTerminal.Application.Services.Music.IMusicSessionRestoreService, iTerminal.Application.Services.Music.MusicSessionRestoreService>();
        services.AddSingleton<IJob, MusicSessionJob>();
        // Tag/format reading for the F3 music viewer. Stateless, so a singleton costs nothing.
        services.AddSingleton<iTerminal.Application.Services.Music.IMusicMetadataService, iTerminal.Infrastructure.Services.Music.MusicMetadataService>();
        // F3 on a video or a picture. Both decode through ffmpeg; the factory holds no state.
        services.AddSingleton<iTerminal.Application.Media.Video.FfmpegVideoDecoderFactory>();
        services.AddSingleton<iTerminal.Application.Media.Video.IVideoDecoderFactory, iTerminal.Application.Media.Video.PictureVideoDecoderFactory>();
        // The HAR viewer reads a network log through the file system; it holds no state of its own.
        // Markdown, YAML, TOML and dBase viewers: each reads its file through the file system and holds no state of its own.
        // The library index is a singleton so the in-memory copy of the table is shared by the
        // indexing job and every dialog that searches it.
        services.AddSingleton<iTerminal.Application.Services.Music.IMusicLibraryService, iTerminal.Infrastructure.Services.Music.MusicLibraryService>();
        services.AddSingleton<IJob, MusicLibraryIndexJob>();

        // Document index. The OCR engine is registered behind the settings gate so the extractors
        // only ever have to ask "can this run", never "does the user want it to".
        services.AddSingleton<iTerminal.Application.Documents.IOcrEngine>(serviceProvider =>
            new iTerminal.Infrastructure.Documents.SettingsGatedOcrEngine(
                new iTerminal.Infrastructure.Documents.TesseractOcrEngine(),
                serviceProvider.GetRequiredService<ISettingsService>()));
        // Built explicitly rather than by constructor selection: the factory has two constructors
        // and only this one — the production set of extractors — is meant for the container.
        services.AddSingleton(serviceProvider =>
            new iTerminal.Infrastructure.Documents.DocumentTextExtractorFactory(
                serviceProvider.GetRequiredService<iTerminal.Application.Documents.IOcrEngine>()));
        // A singleton for the same reason the music library is one: the in-memory copy of the
        // metadata table is shared by the indexing job and the dialog that searches it.
        services.AddSingleton<iTerminal.Application.Services.Documents.IDocumentLibraryService>(serviceProvider =>
            new iTerminal.Infrastructure.Services.Documents.DocumentLibraryService(
                serviceProvider.GetRequiredService<IDbContextFactory<iTerminalDbContext>>(),
                serviceProvider.GetRequiredService<ISettingsService>(),
                serviceProvider.GetRequiredService<iTerminal.Application.Documents.IOcrEngine>(),
                serviceProvider.GetRequiredService<iTerminal.Infrastructure.Documents.DocumentTextExtractorFactory>(),
                serviceProvider.GetService<Serilog.ILogger>(),
                serviceProvider.GetRequiredService<iTerminal.Application.Services.BackgroundStart.IBackgroundStartService>(),
                serviceProvider.GetRequiredService<iTerminal.Application.Services.Documents.IDocumentEmbedder>()));
        services.AddSingleton<IJob, DocumentLibraryIndexJob>();
        services.AddTransient<TextFileEditorDialog>();
        // Unsaved text is backed up beside the database, so a test that moves DataDirectory also moves the backups.
        services.AddSingleton(new iConsole.Services.EditorBackupStore(Path.Combine(databaseDirectory, "backups")));
        services.AddSingleton<iTerminal.Application.Services.Duplicates.IDuplicateFinderService, iTerminal.Application.Services.Duplicates.DuplicateFinderService>();
        services.AddSingleton<iTerminal.Application.Services.DiskUsage.IDiskUsageService, iTerminal.Application.Services.DiskUsage.DiskUsageService>();
        services.AddSingleton<iTerminal.Application.Services.Elevation.IElevationService, iTerminal.Application.Services.Elevation.ElevationService>();
        services.AddSingleton<iTerminal.Application.Services.Drives.IDriveActionsService, iTerminal.Application.Services.Drives.DriveActionsService>();
        services.AddSingleton<FolderHistoryService>();
        services.AddSingleton<IDirectoryLister, DirectoryLister>();
        services.AddSingleton<IContentModelService, ContentModelService>();

        // The tool-backed drives (docker://, git://), the F7 search behind search:// and the
        // quick-view panel behind preview://. Singletons: each holds state the panels share —
        // the remembered repositories, the last search's results.
        services.AddSingleton<iTerminal.Application.Services.Processes.IExternalProcessRunner, iTerminal.Application.Services.Processes.ExternalProcessRunner>();
        // The Virtual Machine Manager lists every hypervisor installed here (libvirt, GNOME Boxes, Hyper-V, VirtualBox).
        services.AddSingleton<iTerminal.Application.Services.VirtualMachines.IVirtualMachineService>(provider =>
            new iTerminal.Application.Services.VirtualMachines.CombinedVirtualMachineService(
                iTerminal.Application.Services.VirtualMachines.VirtualMachineBackends.ForThisComputer(
                    provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>())));
        services.AddSingleton<iTerminal.Application.Services.Git.IGitDriveService, iTerminal.Application.Services.Git.GitDriveService>();
        services.AddSingleton<iTerminal.Application.Services.Docker.IDockerDriveService, iTerminal.Infrastructure.Services.Docker.DockerDriveService>();
        services.AddSingleton<iTerminal.Application.Services.Search.IFileSearchService, iTerminal.Application.Services.Search.FileSearchService>();
        services.AddSingleton<iTerminal.Application.Services.Search.ISavedSearchService, iTerminal.Application.Services.Search.SavedSearchService>();
        services.AddSingleton<iTerminal.Application.Services.Archives.IArchiveCompressionService, iTerminal.Infrastructure.Services.Archives.ArchiveCompressionService>();
        services.AddSingleton<iTerminal.Application.Services.Archives.IArchiveExtractionService, iTerminal.Infrastructure.Services.Archives.ArchiveExtractionService>();
        // Ctrl+L: symbolic and hard links on the local disk.
        services.AddSingleton<iTerminal.Application.Services.Links.ILinkService, iTerminal.Application.Services.Links.LinkService>();
        // Shift+F11: the order of a panel's rows.
        services.AddSingleton<iTerminal.Application.Services.UserMenu.IUserMenuService>(sp =>
            new iTerminal.Application.Services.UserMenu.UserMenuService(
                Path.Combine(databaseDirectory, iTerminal.Application.Services.UserMenu.UserMenuService.FileName),
                sp.GetRequiredService<iTerminal.Application.Services.Shell.IInteractiveShellService>(),
                sp.GetRequiredService<iConsole.Interfaces.IContentModelService>()));
        // Ctrl+F8: the recycle bin as a drive. The store is the operating system's way of keeping
        // deleted files; a test registers one built in a folder of its own.
        services.AddSingleton<iTerminal.Application.Services.Recycle.IRecycleBinStore>(_ => iTerminal.Application.Services.Recycle.RecycleBinService.CreateStore());
        services.AddSingleton<iTerminal.Application.Services.Recycle.IRecycleBinService, iTerminal.Application.Services.Recycle.RecycleBinService>();

        // Ctrl+Shift+Q: the evidence notebook as a drive. One instance holds the open notebook folder for the run.
        services.AddSingleton<iTerminal.Application.Services.Timestamps.ITimestampAuthority, iTerminal.Application.Services.Timestamps.Rfc3161TimestampAuthority>();
        services.AddSingleton<iTerminal.Application.Services.Evidence.IEvidenceNotebookService, iTerminal.Application.Services.Evidence.EvidenceNotebookService>();
        // Ctrl+Shift+B: the performance benchmark. Its probes are registered in the order a run measures them; each one only reads or computes.
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.CpuSingleThreadProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.CpuMultiThreadProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.MemoryCopyProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.MemoryAllocationProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.DiskSequentialReadProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.DiskRandomReadProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.DiskListingProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Infrastructure.Services.Benchmark.NetworkLoopbackProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Infrastructure.Services.Benchmark.NetworkLatencyProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Infrastructure.Services.Benchmark.NetworkDownloadProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IBenchmarkProbe, iTerminal.Application.Services.Benchmark.TimerWakeupProbe>();
        services.AddSingleton<iTerminal.Application.Services.Benchmark.IPerformanceBenchmarkService, iTerminal.Application.Services.Benchmark.PerformanceBenchmarkService>();
        // The voice recorder has no hot key; Tools > Media opens it. The recordings go to Documents\iTerminal recordings; the Whisper model is optional (the AI transcription option).
        services.AddSingleton<iTerminal.Application.Services.Voice.IVoiceRecorderService>(sp => new iTerminal.Infrastructure.Services.Voice.VoiceRecorderService(
            sp.GetRequiredService<iTerminal.Application.Media.Speech.IMicrophoneCaptureFactory>(),
            sp.GetRequiredService<iTerminal.Application.Media.Speech.ISpeechRecognizer>(),
            () => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "iTerminal recordings")));
        // Tools > Network tools: ping, traceroute, DNS, whois, a port check and web headers. Each one contacts only the target the user typed.
        services.AddSingleton<iTerminal.Application.Services.NetworkTools.INetworkToolService, iTerminal.Infrastructure.Services.NetworkTools.NetworkToolService>();
        services.AddSingleton<iTerminal.Application.Services.Sharing.IFileShareAddressSource, iTerminal.Application.Services.Sharing.NetworkInterfaceAddressSource>();
        services.AddSingleton<iTerminal.Application.Services.Sharing.IFileShareService, iTerminal.Application.Services.Sharing.FileShareService>();
        // Ctrl+Shift+F1: the BitTorrent manager. The engine starts on first use, so a run that never adds a torrent opens no sockets.
        services.AddSingleton<iTerminal.Application.Services.Torrents.ITorrentService>(provider => new iTerminal.Infrastructure.Services.Torrents.TorrentService(
            provider.GetRequiredService<ISettingsService>(), databaseDirectory));
        // Tools menu: every game opens in a dialog of its own.
        // Ctrl+F12 properties, Shift+F12 checksums.
        services.AddSingleton<iTerminal.Application.Services.Properties.IFilePropertiesService, iTerminal.Application.Services.Properties.FilePropertiesService>();
        services.AddSingleton<iTerminal.Application.Services.Checksums.IChecksumService, iTerminal.Application.Services.Checksums.ChecksumService>();
        // F4 in the checksum dialog: the SHA-256 (never the file) is looked up on VirusTotal, on request only.
        services.AddSingleton<iTerminal.Application.Services.Reputation.IHashReputationService>(_ => new iTerminal.Application.Services.Reputation.VirusTotalReputationService(
            new HttpClient { Timeout = TimeSpan.FromSeconds(15) }));
        services.AddSingleton<iTerminal.Application.Services.Origin.IFileOriginService>(provider =>
            new iTerminal.Application.Services.Origin.FileOriginService(
                provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>(),
                provider.GetService<Serilog.ILogger>()));
        services.AddSingleton<iTerminal.Application.Services.AccessControl.IAccessControlService>(provider =>
            OperatingSystem.IsWindows()
                ? new iTerminal.Application.Services.AccessControl.WindowsAccessControlService()
                : new iTerminal.Application.Services.AccessControl.UnixAccessControlService(
                    provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>()));
        // Ctrl+Shift+F8 secure wipe, Ctrl+Shift+F7 signatures, Ctrl+Shift+F6 duplicates (sign and verify).
        services.AddSingleton<iTerminal.Application.Services.Wipe.ISecureWipeService, iTerminal.Application.Services.Wipe.SecureWipeService>();
        services.AddSingleton<iTerminal.Application.Services.Signing.ISignatureService, iTerminal.Application.Services.Signing.SignatureService>();
        services.AddSingleton<iTerminal.Application.Services.Checksums.IPublisherSignatureService, iTerminal.Application.Services.Checksums.PublisherSignatureService>();
        // Scan with Microsoft Defender (Windows): the file panel's context menu and the File menu.
        services.AddSingleton<iTerminal.Application.Services.Defender.IMalwareScanService, iTerminal.Application.Services.Defender.DefenderScanService>();
        // Ctrl+Shift+E: encrypt and decrypt files with a passphrase (AES-256-GCM, PBKDF2).
        services.AddSingleton<iTerminal.Application.Services.Encryption.IFileEncryptionService, iTerminal.Application.Services.Encryption.FileEncryptionService>();
        // Ctrl+P: print the file under the cursor and manage the print queue.
        services.AddSingleton<iTerminal.Application.Services.Printing.IPrintService, iTerminal.Application.Services.Printing.PrintService>();
        // Ctrl+Shift+I: scan a page or the document feeder, preview it and save it. TWAIN on Windows, SANE elsewhere.
        services.AddSingleton<iTerminal.Application.Services.Scanning.IScanService>(provider =>
            new iTerminal.Infrastructure.Services.Scanning.ScanService(
                iTerminal.Infrastructure.Services.Scanning.ScannerBackends.Create(
                    provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>())));
        // Streams and attributes: NTFS alternate data streams (Windows) or extended attributes (Linux, macOS) of the entry under the cursor.
        services.AddSingleton<iTerminal.Application.Services.Streams.IStreamAttributeService, iTerminal.Application.Services.Streams.StreamAttributeService>();
        // File associations: Enter and F4 open a file with the program chosen for it; Shift+F3 and
        // Ctrl+F4 choose. The dialogs are handed out by a factory because one consumer needs two —
        // "Open with" and "Edit with" are separate controls.
        services.AddSingleton<iTerminal.Application.Services.FileAssociations.IFileAssociationService, iTerminal.Application.Services.FileAssociations.FileAssociationService>();
        services.AddSingleton<iTerminal.Application.Services.FileAssociations.IFileLauncher, iTerminal.Application.Services.FileAssociations.FileLauncher>();
        services.AddSingleton<iTerminal.Application.Services.FileAssociations.FileAssociationRunner>();
        services.AddSingleton<FileSystemResolver>();
        // Ctrl+O: the terminal handed to an interactive shell. One per control it is attached to (the
        // content and the Navigate menu); the service, which knows whether a shell is running, is one.
        services.AddSingleton<iTerminal.Application.Services.Shell.IInteractiveShellService, iTerminal.Application.Services.Shell.InteractiveShellService>();
        services.AddTransient<iTerminal.Presentation.Commands.InteractiveShellCommand>();
        services.AddSingleton<iTerminal.Application.Services.Archives.IArchiveDriveService, iTerminal.Infrastructure.Services.Archives.ArchiveDriveService>();
        services.AddSingleton<IJob, DriveInfoJob>();
        // macOS only: the once-only notice that Alt chords need Option as Meta in Terminal.app.
        services.AddSingleton<IJob, OptionMetaHintJob>();
        services.AddSingleton<IJob, NetworkInfoJob>();
        services.AddSingleton<IJob, SettingsSynchronizationJob>();
        services.AddSingleton<IJob, MemoryDriveSynchronizationJob>();
        services.AddSingleton<IJob, FolderIndexJob>();
        services.AddSingleton<iTerminal.Application.Services.InternetConnectivityService>();
        services.AddSingleton<IJob, iTerminal.Presentation.Jobs.InternetConnectivityJob>();
        // The menu bar's battery and audio widgets: each job keeps a stored state the bar reads on its idle pass.
        services.AddSingleton<iTerminal.Application.Services.Battery.BatteryStatusService>();
        services.AddSingleton<IJob, iTerminal.Presentation.Jobs.BatteryJob>();
        services.AddSingleton<iTerminal.Application.Services.Music.AudioMenuState>();
        services.AddSingleton<IJob, iTerminal.Presentation.Jobs.AudioDeviceJob>();
        services.AddSingleton<IJob, iTerminal.Presentation.Jobs.ToDoReminderJob>();
        services.AddSingleton<IJob, iTerminal.Presentation.Jobs.CalendarIdentityJob>();
        services.AddSingleton<IJob, iTerminal.Presentation.Jobs.WatchAlarmJob>();
        services.AddSingleton<DriveInfoModel>();
        services.AddSingleton<iTerminal.Application.Services.SystemInfo.ISystemProbeFactory, iTerminal.Application.Services.SystemInfo.SystemProbeFactory>();
        services.AddSingleton<iTerminal.Application.Services.SystemInfo.ISampleClock, iTerminal.Application.Services.SystemInfo.SystemSampleClock>();
        services.AddSingleton<iTerminal.Application.Services.SystemInfo.ISystemSampler, iTerminal.Application.Services.SystemInfo.SystemSampler>();
        services.AddSingleton<iTerminal.Application.Services.SystemSettings.ISystemSettingsService, iTerminal.Application.Services.SystemSettings.SystemSettingsService>();
        services.AddSingleton<iTerminal.Application.Services.Bluetooth.IBluetoothService, iTerminal.Application.Services.Bluetooth.BluetoothService>();
        services.AddSingleton<NetworkInfoModel>();
        services.AddSingleton<ProgressWindowFactory>();
        // The system clipboard, for Ctrl+C/X/V on files; the in-process one answers where it cannot be reached.
        services.AddSingleton<iTerminal.Application.Services.Clipboard.IFileClipboardService>(provider =>
        {
            iTerminal.Application.Services.Clipboard.IFileClipboardService system;
            if (OperatingSystem.IsWindows()) system = new iTerminal.Application.Services.Clipboard.WindowsFileClipboardService();
            else if (OperatingSystem.IsLinux()) system = new iTerminal.Application.Services.Clipboard.LinuxFileClipboardService(
                provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>());
            else if (OperatingSystem.IsMacOS()) system = new iTerminal.Application.Services.Clipboard.MacFileClipboardService();
            else system = new iTerminal.Application.Services.Clipboard.InProcessFileClipboardService();
            return new iTerminal.Application.Services.Clipboard.FallbackFileClipboardService(
                system, new iTerminal.Application.Services.Clipboard.InProcessFileClipboardService());
        });
        // The text clipboard of the text boxes and the editor (Ctrl+C/X/V/A, Ctrl+Insert, Shift+Delete/Insert); a hosted
        // service hands it to the controls, which otherwise copy to an in-process one.
        services.AddSingleton<iConsole.Services.ITextClipboardService>(provider =>
        {
            iConsole.Services.ITextClipboardService system = OperatingSystem.IsWindows()
                ? new iTerminal.Infrastructure.Services.Clipboard.WindowsTextClipboardService()
                : new iTerminal.Infrastructure.Services.Clipboard.ProcessTextClipboardService(
                    provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>());
            // OSC 52 asks the terminal to set the clipboard: the fallback when no system clipboard works, and the first choice
            // over SSH. The terminal's clipboard cannot be read, so paste uses the system one and then the application's own copy.
            iConsole.Services.ITextClipboardService terminal = new iConsole.Services.Osc52TextClipboardService(
                () => Console.Out, provider.GetRequiredService<iConsole.Services.ConsoleOwnership>());
            return new iTerminal.Application.Services.Clipboard.LayeredTextClipboardService(
                system,
                terminal,
                new iConsole.Services.InProcessTextClipboardService(),
                iTerminal.Application.Services.Clipboard.LayeredTextClipboardService.IsRemoteSession());
        });
        services.AddHostedService<iTerminal.Infrastructure.Services.Clipboard.TextClipboardHostedService>();
        // Stalls of the main loop (a key handler or render pass past its 200 ms budget) go to the log.
        services.AddHostedService<iTerminal.Infrastructure.Services.Diagnostics.MainLoopWatchDogLoggingHostedService>();
        // The taskbar's progress indicator: Windows drives the taskbar button, everywhere else it is a no-op; Windows Terminal also
        // shows it in its tab through OSC 9;4. A job keeps it in step with the background tasks.
        services.AddSingleton<iTerminal.Application.Services.Taskbar.ITaskbarProgress>(provider => new iTerminal.Application.Services.Taskbar.CompositeTaskbarProgress(
            OperatingSystem.IsWindows()
                ? new iTerminal.Application.Services.Taskbar.WindowsTaskbarProgress()
                : iTerminal.Application.Services.Taskbar.NullTaskbarProgress.Instance,
            new iTerminal.Application.Services.Taskbar.TerminalTaskbarProgress(provider.GetRequiredService<iConsole.Services.ITerminalProgressService>())));
        services.AddSingleton<iConsole.Jobs.IJob, iTerminal.Application.Services.Taskbar.TaskbarProgressJob>();
        // The terminal's title follows the folder of the focused panel and is put back when the application stops.
        services.AddSingleton<iConsole.Jobs.IJob, iTerminal.Application.Services.Terminal.TerminalTitleJob>();
        services.AddSingleton<iTerminal.Presentation.Services.Clipboard.FileClipboardOperations>();
        services.AddSingleton<ISettingsService, SettingsService>();
        // The logs the F3 viewer showed lately, for Ctrl+PageUp and Ctrl+PageDown; one list for the whole run.
        services.AddSingleton<iConsole.Services.ILogFileHistory, iTerminal.Application.Services.LogFileHistoryService>();
        // Each configurable background service's start mode (BackgroundStart.<service>, default on demand).
        services.AddSingleton<iTerminal.Application.Services.BackgroundStart.IBackgroundStartService, iTerminal.Application.Services.BackgroundStart.BackgroundStartService>();
        // Where a local delete with the bin ticked goes: the freedesktop Trash on Linux (home or per-volume), the Trash Finder shows on macOS.
        services.AddSingleton<iTerminal.Application.Services.Recycle.ITrashService>(_ => OperatingSystem.IsMacOS()
            ? new iTerminal.Application.Services.Recycle.MacOsTrash()
            : new iTerminal.Application.Services.Recycle.FreedesktopTrash());
        services.AddTransient<IFileSystemService, FileSystemService>();
        services.AddSingleton<IMemoryDriveService, MemoryDriveService>();
        // SSH host keys and FTPS certificates seen so far: trusted on first use, refused when they change.
        services.AddSingleton<ITrustedHostStore>(new TrustedHostStore(Path.Combine(databaseDirectory, "known_hosts.json")));
        services.AddTransient<ISshFileSystemService, SshFileSystemService>();
        services.AddTransient<ISmbFileSystemService, SmbFileSystemService>();
        // One connection for the run: both panels may be on the same FTP server.
        services.AddSingleton<IFtpFileSystemService, FtpFileSystemService>();
        // Likewise for WebDAV (dav:// and davs://): one HttpClient, replaced when the host or user changes.
        services.AddSingleton<IWebDavFileSystemService, WebDavFileSystemService>();
        // mtp://: phones and cameras, through the platform's own stack — GVfs's gio on Linux, the
        // shell namespace on Windows. A test registers a backend of its own.
        services.AddSingleton<iTerminal.Application.Services.Mtp.IMtpBackend>(provider =>
        {
            var runner = provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>();
            if (OperatingSystem.IsWindows())
            {
                return new iTerminal.Infrastructure.Services.Mtp.ShellMtpBackend(runner);
            }

            return OperatingSystem.IsLinux()
                ? new iTerminal.Infrastructure.Services.Mtp.GioMtpBackend(runner)
                : new iTerminal.Application.Services.Mtp.UnavailableMtpBackend("MTP devices cannot be browsed on this system.");
        });
        services.AddSingleton<iTerminal.Application.Services.Mtp.IMtpDriveService, iTerminal.Application.Services.Mtp.MtpDriveService>();
        // nfs://: NFSv3 exports through NfsSharp.Client (managed, so every platform). One mount per export for the run,
        // shared by both panels; the factory is the only thing that names the library, and a test replaces it.
        services.AddSingleton<iTerminal.Application.Services.Nfs.INfsMountFactory, iTerminal.Infrastructure.Services.Nfs.NfsV3MountFactory>();
        services.AddSingleton<iTerminal.Application.Services.Nfs.INfsDriveService, iTerminal.Infrastructure.Services.Nfs.NfsDriveService>();
        // The cloud drives: s3://, onedrive:// and gdrive://. One client for the run each; the OAuth
        // ones sign in through the device flow and keep their refresh token in the password manager.
        services.AddSingleton<iTerminal.Application.Services.Cloud.IS3FileSystemService>(provider =>
            new iTerminal.Infrastructure.Services.Cloud.S3FileSystemService(provider.GetService<Serilog.ILogger>()));
        services.AddSingleton<iTerminal.Application.Services.Cloud.IOneDriveFileSystemService>(provider =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<iTerminal.Application.Services.Cloud.CloudOptions>>().Value;
            var tokens = new iTerminal.Infrastructure.Services.Cloud.OAuthTokenProvider(
                iTerminal.Infrastructure.Services.Cloud.OAuthTokenProvider.OneDrive(options.OneDrive),
                provider.GetService<IPasswordManager>(),
                provider.GetService<iConsole.Services.INotificationService>(),
                provider.GetService<Serilog.ILogger>());
            return new iTerminal.Infrastructure.Services.Cloud.OneDriveFileSystemService(tokens, provider.GetService<Serilog.ILogger>());
        });
        services.AddSingleton<iTerminal.Application.Services.Cloud.IGoogleDriveFileSystemService>(provider =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<iTerminal.Application.Services.Cloud.CloudOptions>>().Value;
            var tokens = new iTerminal.Infrastructure.Services.Cloud.OAuthTokenProvider(
                iTerminal.Infrastructure.Services.Cloud.OAuthTokenProvider.GoogleDrive(options.GoogleDrive),
                provider.GetService<IPasswordManager>(),
                provider.GetService<iConsole.Services.INotificationService>(),
                provider.GetService<Serilog.ILogger>());
            return new iTerminal.Infrastructure.Services.Cloud.GoogleDriveFileSystemService(tokens, provider.GetService<Serilog.ILogger>());
        });
        // Dropbox and Azure Blob Storage: dropbox:// and azblob://. Each request names its account, so one client serves them all.
        services.AddSingleton<iTerminal.Application.Services.Cloud.IDropboxFileSystemService>(provider =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<iTerminal.Application.Services.Cloud.CloudOptions>>().Value;
            var tokens = new iTerminal.Infrastructure.Services.Cloud.DropboxTokenProvider(
                options.Dropbox,
                provider.GetService<IPasswordManager>(),
                provider.GetService<Serilog.ILogger>());
            return new iTerminal.Infrastructure.Services.Cloud.DropboxFileSystemService(tokens, provider.GetService<Serilog.ILogger>());
        });
        services.AddSingleton<iTerminal.Application.Services.Cloud.IAzureBlobFileSystemService>(provider =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<iTerminal.Application.Services.Cloud.CloudOptions>>().Value;
            var passwords = provider.GetService<IPasswordManager>();
            return new iTerminal.Infrastructure.Services.Cloud.AzureBlobFileSystemService(
                account => iTerminal.Application.Services.Cloud.AzureBlobCredentialResolver.Resolve(account, passwords, options.AzureBlob),
                provider.GetService<Serilog.ILogger>());
        });
        // Bluetooth file transfer (obex://): BlueZ's obexd on Linux. Windows and macOS say so in the drive's footer.
        services.AddSingleton<iTerminal.Application.Services.Obex.IObexBackend>(provider =>
        {
            if (OperatingSystem.IsLinux())
            {
                return new iTerminal.Application.Services.Obex.BlueZObexBackend(provider.GetRequiredService<iTerminal.Application.Services.Processes.IExternalProcessRunner>());
            }

            return new iTerminal.Application.Services.Obex.UnavailableObexBackend("Bluetooth file transfer can only be browsed on Linux (BlueZ).");
        });
        services.AddSingleton<iTerminal.Application.Services.Obex.IObexDriveService, iTerminal.Application.Services.Obex.ObexDriveService>();
        services.AddSingleton<IIPhoneFileSystemService, IPhoneFileSystemService>();
        services.AddSingleton<IIPhoneDeviceService, IPhoneDeviceService>();
        services.AddTransient<IArchiveFileSystemService, ArchiveFileSystemService>();
        services.AddSingleton<IPasswordManager>(serviceProvider => new PasswordManager(
            Path.Combine(databaseDirectory, "passwords.sqlite"),
            Path.Combine(databaseDirectory, "keys"),
            serviceProvider.GetRequiredService<IDbContextFactory<iTerminalDbContext>>()));
        // YubiKey: the ykman command is the only path to the key; the features take the key's answer through the service, and the password store's protection is built on it.
        services.AddSingleton<iTerminal.Application.Services.YubiKey.IYubiKeyService, iTerminal.Infrastructure.Services.YubiKey.YkmanYubiKeyService>();
        services.AddSingleton<iTerminal.Application.Services.YubiKey.YubiKeyPasswordProtection>();
        services.AddSingleton<INetworkProfileService, NetworkProfileService>();
        services.AddSingleton<INetworkDiscoveryService, NetworkDiscoveryService>();
        // Components downloaded into the data folder instead of shipped (see RuntimeDependencyService). The
        // Chrome or Chromium the quote indicator drives is what the quote indicator needs; the list is one entry per component.
        string runtimesDirectory = Path.Combine(databaseDirectory, "runtimes");
        services.AddSingleton<IRuntimeDependency>(_ => new ChromiumRuntimeDependency(runtimesDirectory));

        // git is not downloaded into the data folder: when it is missing the system's package manager installs it.
        services.AddSingleton<IRuntimeDependency, GitRuntimeDependency>();

        // Likewise ffmpeg and ffprobe, for the video and picture viewers and the audio formats without a managed decoder.
        services.AddSingleton<IRuntimeDependency, FfmpegRuntimeDependency>();
        services.AddSingleton<IRuntimeDependency, iTerminal.Infrastructure.Services.RuntimeDependencies.RarRuntimeDependency>();
        services.AddSingleton<IRuntimeDependency, iTerminal.Infrastructure.Services.RuntimeDependencies.UnrarRuntimeDependency>();

        // PowerShell 7 for remote PowerShell sessions and Ctrl+O on Windows, downloaded from its GitHub release. A
        // PowerShell that is installed already is used as it is.
        services.AddSingleton<IRuntimeDependency>(_ => new PowerShellRuntimeDependency(Path.Combine(runtimesDirectory, "powershell")));

        // The .NET SDKs and JDKs the Development studio's SDK manager downloads (dotnet/ and jdk/ under the runtimes folder).
        // Each archive is checked against the digest its publisher lists. The download can be long, so the client has no timeout.
        services.AddSingleton<ISdkManager>(provider => new SdkManager(
            new HttpClient { Timeout = Timeout.InfiniteTimeSpan },
            runtimesDirectory,
            provider.GetRequiredService<ISettingsService>()));

        // The local AI platforms run through TNagy.AIRuntime: Ollama everywhere, MLX (mlx-lm) on Apple silicon Macs. Building the
        // runtime starts nothing; the servers start when a platform is installed and used (the jobs below, or a chat).
        // The configured value is read here, once, because registration cannot be skipped from inside a factory.
        AiOptions ai = new();
        configuration?.GetSection("AI").Bind(ai);
        services.AddSingleton(_ => iTerminal.Infrastructure.AI.LocalAiRuntimeFactory.Create(ai, runtimesDirectory));
        services.AddSingleton<iTerminal.Infrastructure.AI.OllamaServer>();
        services.AddSingleton<iTerminal.Application.AI.IOllamaAiServer>(sp => sp.GetRequiredService<iTerminal.Infrastructure.AI.OllamaServer>());
        // The Ollama model source is listed whatever the chat provider is; the remote endpoints of AI:Sources follow it.
        services.AddSingleton<iTerminal.Application.AI.IAiModelSource, iTerminal.Infrastructure.AI.OllamaModelSource>();
        foreach (iTerminal.Application.AI.AiRemoteSourceOptions remote in ai.Sources)
        {
            iTerminal.Application.AI.AiRemoteSourceOptions source = remote;
            services.AddSingleton<iTerminal.Application.AI.IAiModelSource>(sp => new iTerminal.Infrastructure.AI.OpenAiModelSource(
                source.Name,
                source.BaseUrl,
                source.ApiKeyEnvVar,
                () => ResolveEndpointKey(sp, source.ApiKeyEnvVar, "ai:source:" + source.Name),
                new HttpClient()));
        }

        if (ai.Provider == AiProvider.Ollama)
        {
            services.AddSingleton<IJob, iTerminal.Presentation.Jobs.OllamaServerJob>();
        }

        // MLX, the default chat model on a Mac (see AiModelSelection.DefaultChoice). Registered on macOS only.
        if (OperatingSystem.IsMacOS())
        {
            services.AddSingleton<iTerminal.Infrastructure.AI.MlxServer>();
            services.AddSingleton<iTerminal.Application.AI.IMlxAiServer>(sp => sp.GetRequiredService<iTerminal.Infrastructure.AI.MlxServer>());
            services.AddSingleton<iTerminal.Application.AI.IAiModelSource, iTerminal.Infrastructure.AI.MlxModelSource>();
            services.AddSingleton<IJob, iTerminal.Presentation.Jobs.MlxServerJob>();
        }

        // llama.cpp, the server for the llama.cpp models in the AI model dialog. Registered on every provider and on every platform
        // but macOS (no build of this version is carried for it). Offered at start-up only while a llama.cpp model is wanted.
        if (!OperatingSystem.IsMacOS())
        {
            string llamaModels = Path.Combine(runtimesDirectory, "llamacpp", "models");
            services.AddSingleton(_ => new iTerminal.Infrastructure.AI.LlamaCppServer(new Uri(ai.LlamaCppBaseUrl)));
            services.AddSingleton<iTerminal.Application.AI.ILlamaCppServer>(sp => sp.GetRequiredService<iTerminal.Infrastructure.AI.LlamaCppServer>());
            // Not a runtime dependency either: the AI model dialog installs and starts llama.cpp (IAiProviderInstaller).
            services.AddSingleton<ILlamaCppRuntimeDependency>(sp => new iTerminal.Infrastructure.Services.RuntimeDependencies.LlamaCppRuntimeDependency(
                Path.Combine(runtimesDirectory, "llamacpp"),
                () => IsActiveLlamaCpp(sp) || iTerminal.Infrastructure.AI.LlamaCppModelCatalog.Models.Any(model => File.Exists(Path.Combine(llamaModels, model.FileName)))));
            // Registered by its type, so the end-to-end host can take this one out and put its sandbox source in its place.
            services.AddSingleton<iTerminal.Application.AI.IAiModelSource, iTerminal.Infrastructure.AI.LlamaCppModelSource>();
            services.AddSingleton<IJob, iTerminal.Presentation.Jobs.LlamaCppServerJob>();
        }

        // The installer behind the AI model dialog's I key: installs a local provider and starts its server. macOS has no llama.cpp
        // registration, so its llama.cpp parameters are null there.
        services.AddSingleton<iTerminal.Application.AI.IAiProviderInstaller, iTerminal.Infrastructure.AI.AiProviderInstaller>();

        // The Whisper speech model for voice input in the AI bar. The engine ships with the application; the model is
        // offered at start-up like Ollama until it is installed or skipped.
        services.AddSingleton(_ => new WhisperRuntimeDependency(Path.Combine(runtimesDirectory, "whisper")));
        services.AddSingleton<IRuntimeDependency>(sp => sp.GetRequiredService<WhisperRuntimeDependency>());
        services.AddSingleton<IWhisperModelLocator>(sp => sp.GetRequiredService<WhisperRuntimeDependency>());
        services.AddSingleton<iTerminal.Application.Media.Speech.ISpeechRecognizer, iTerminal.Application.Media.Speech.WhisperRecognizer>();
        // The microphone the user chose in the Audio settings tab; read on each recording, so a change applies to the next one.
        services.AddSingleton<iTerminal.Application.Media.Speech.IMicrophoneCaptureFactory>(sp => new iTerminal.Application.Media.Speech.MicrophoneCaptureFactory(
            GitRuntimeDependency.FindOnPath,
            () => sp.GetRequiredService<ISettingsService>().Get(Settings.MicrophoneInputDeviceId)));
        services.AddSingleton<iTerminal.Application.Speech.ISpeechToTextService, iTerminal.Infrastructure.Speech.SpeechToTextService>();

        services.AddSingleton<IRuntimeDependencyService, RuntimeDependencyService>();
        services.AddSingleton<IJob, RuntimeDependencyCheckJob>();
        services.AddSingleton<iTerminal.Application.Services.Updates.IAuthenticodeVerifier, iTerminal.Application.Services.Updates.WinVerifyTrustAuthenticodeVerifier>();
        services.AddSingleton<iTerminal.Application.Services.Updates.IUpdateService, iTerminal.Infrastructure.Services.Updates.UpdateService>();
        // Also resolved as itself: the Help menu asks it to check now (Check for Updates).
        services.AddSingleton<UpdateCheckJob>();
        services.AddSingleton<IJob>(sp => sp.GetRequiredService<UpdateCheckJob>());
        services.AddSingleton<FolderIndexModel>();
        services.AddTransient<TerminalWindow>();
        services.AddTransient<TerminalPanel>();
        services.AddSingleton<iConsole.Pty.IPseudoTerminalService, iConsole.Pty.PseudoTerminalService>();
        services.AddSingleton<EmbeddedTerminalPane>();
        services.AddSingleton<TerminalModel>();
        // The command log's shell session (sh or bash, one process at a time). Disposed with the host.
        services.AddSingleton<iTerminal.Application.Services.Shell.ILocalShellSessionService, iTerminal.Application.Services.Shell.LocalShellSessionService>();
        // The sandboxes the shell session can be confined in (the "sandbox" line picks one). A new one is one more registration here.
        services.AddSingleton<iTerminal.Application.Services.Shell.ISessionSandbox, iTerminal.Application.Services.Shell.NoSandbox>();
        services.AddSingleton<iTerminal.Application.Services.Shell.ISessionSandbox, iTerminal.Application.Services.Shell.BubblewrapSandbox>();
        services.AddSingleton<iTerminal.Application.Services.Shell.ISessionSandbox, iTerminal.Application.Services.Shell.BubblewrapOfflineSandbox>();
        services.AddSingleton<iTerminal.Application.Services.Shell.ISessionSandbox, iTerminal.Infrastructure.Services.Shell.ProcessContainerSandbox>();
        services.AddSingleton<Serilog.ILogger>(provider =>
            new iTerminal.Infrastructure.Logger.Logger(provider.GetRequiredService<ISettingsService>(), databaseDirectory));
        services.AddSingleton<IMemoryCacheService, MemoryCacheService>();
        return services;
    }

    /// <summary>
    /// The key for the AI endpoint: the environment variable first, then the password store. Null when AI is off, so the
    /// store is not asked for a key nothing will use.
    /// </summary>
    private static string? ResolveAiApiKey(IServiceProvider sp, AiOptions aiOptions)
    {
        if (aiOptions.Provider == AiProvider.None)
        {
            return null;
        }

        return ResolveEndpointKey(sp, aiOptions.ApiKeyEnvVar, AiOptions.ApiKeyPasswordId);
    }

    /// <summary>An endpoint's key: the environment variable when it is set, otherwise the password store entry under <paramref name="passwordId"/>.</summary>
    private static string? ResolveEndpointKey(IServiceProvider sp, string apiKeyEnvVar, string passwordId)
    {
        string? apiKey = string.IsNullOrEmpty(apiKeyEnvVar) ? null : Environment.GetEnvironmentVariable(apiKeyEnvVar);
        if (string.IsNullOrEmpty(apiKey))
        {
            apiKey = sp.GetRequiredService<IPasswordManager>().GetSecret(passwordId);
        }

        return apiKey;
    }

    /// <summary>
    /// Whether the active choice is the local llama.cpp server: its source name and its base URL together, as the start-up job
    /// tests them, so a remote endpoint that is only called llama.cpp does not count.
    /// </summary>
    private static bool IsActiveLlamaCpp(IServiceProvider sp)
    {
        iTerminal.Application.AI.AiModelChoice active = sp.GetRequiredService<IAiModelSelection>().Active;
        return active.SourceName == iTerminal.Application.AI.LlamaCppSource.Name
            && active.BaseUrl == sp.GetRequiredService<iTerminal.Application.AI.ILlamaCppServer>().BaseUrl;
    }

    /// <summary>
    /// The chat client for one choice of model. The key is the default endpoint's when the choice is the configured endpoint,
    /// and the source's own otherwise.
    /// </summary>
    private static IChatClient CreateChatClient(IServiceProvider sp, iTerminal.Application.AI.AiModelChoice choice)
    {
        AiOptions baseOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;
        AiOptions effective = choice.ApplyTo(baseOptions);

        // MLX: the library's own chat client. Its server listens on an address the library chooses and is started (or switched to
        // the model) on each request, so the OpenAI client below cannot reach it on its own.
        if (choice.SourceName == iTerminal.Application.AI.LocalAiSources.Mlx
            && sp.GetService<iTerminal.Infrastructure.AI.MlxServer>() is { } mlx)
        {
            var mlxOptions = new TNagy.AIRuntime.ChatClientOptions { ReasoningEffort = baseOptions.DisableThinking ? ReasoningEffort.None : null };
            return mlx.Provider.CreateChatClient(choice.ModelId, mlxOptions).AsBuilder().UseFunctionInvocation().Build();
        }

        bool configuredEndpoint = choice.Provider == AiProvider.None
            || (choice.BaseUrl == baseOptions.ApiBaseUrl && choice.ApiKeyEnvVar == baseOptions.ApiKeyEnvVar);
        string? key = choice.Provider == AiProvider.None
            ? null
            : configuredEndpoint
                ? ResolveAiApiKey(sp, baseOptions)
                : ResolveEndpointKey(sp, choice.ApiKeyEnvVar, "ai:source:" + choice.SourceName);
        return AiChatClientFactory.Create(effective, key);
    }
}

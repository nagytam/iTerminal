using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;
using System.Collections.Concurrent;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Services;

public sealed class ContentModelService(
    TaskManager taskManager,
    ISettingsService settingsService,
    IFileSystemService fileSystemService,
    IMemoryDriveService memoryDriveService,
    ISshFileSystemService sshFileSystemService,
    ISmbFileSystemService smbFileSystemService,
    IIPhoneFileSystemService iPhoneFileSystemService,
    INetworkProfileService networkProfileService,
    IPasswordManager passwordManager,
    IArchiveFileSystemService archiveFileSystemService,
    FolderHistoryService folderHistoryService,
    IFrequentExecutionGuardService frequentExecutionGuardService,
    IMemoryCacheService memoryCacheService,
    Serilog.ILogger logger,
    Microsoft.EntityFrameworkCore.IDbContextFactory<iTerminal.Infrastructure.Data.iTerminalDbContext>? dbContextFactory = null,
    IStopwatchFactory? stopwatchFactory = null,
    iTerminal.Application.Services.Music.IMusicPlayerService? musicPlayerService = null,
    iTerminal.Application.Services.Music.IMusicLibraryService? musicLibraryService = null,
    iTerminal.Application.Services.Music.IAudioDeviceService? audioDeviceService = null,
    iTerminal.Application.Services.Music.IMusicSessionRestoreService? musicSessionRestoreService = null,
    iTerminal.Application.Services.Music.IPlaylistService? musicPlaylistService = null,
    iTerminal.Application.Services.Git.IGitDriveService? gitDriveService = null,
    iTerminal.Application.Services.Docker.IDockerDriveService? dockerDriveService = null,
    iTerminal.Application.Services.Search.IFileSearchService? fileSearchService = null,
    iTerminal.Application.Services.Preview.IFilePreviewService? filePreviewService = null,
    iTerminal.Application.Services.Archives.IArchiveDriveService? archiveDriveService = null,
    iTerminal.Application.Services.Recycle.IRecycleBinService? recycleBinService = null,
    IFtpFileSystemService? ftpFileSystemService = null,
    IWebDavFileSystemService? webDavFileSystemService = null,
    iTerminal.Application.Services.Mtp.IMtpDriveService? mtpDriveService = null,
    iTerminal.Application.Services.Cloud.IS3FileSystemService? s3FileSystemService = null,
    iTerminal.Application.Services.Cloud.IOneDriveFileSystemService? oneDriveFileSystemService = null,
    iTerminal.Application.Services.Cloud.IGoogleDriveFileSystemService? googleDriveFileSystemService = null,
    iTerminal.Application.Services.Cloud.IDropboxFileSystemService? dropboxFileSystemService = null,
    iTerminal.Application.Services.Cloud.IAzureBlobFileSystemService? azureBlobFileSystemService = null,
    iTerminal.Application.Services.Obex.IObexDriveService? obexDriveService = null,
    Microsoft.Extensions.Options.IOptions<iTerminal.Application.Services.Cloud.CloudOptions>? cloudOptions = null,
    iTerminal.Application.Services.Evidence.IEvidenceNotebookService? evidenceNotebookService = null,
    iTerminal.Application.Services.Nfs.INfsDriveService? nfsDriveService = null)
    : IContentModelService, IDisposable
{
    /// <summary>The singletons the music drives are views over, resolved together.</summary>
    private sealed record MusicServices(
        iTerminal.Application.Services.Music.IAudioDeviceService Devices,
        iTerminal.Application.Services.Music.IMusicPlayerService Player,
        iTerminal.Application.Services.Music.IMusicLibraryService Library,
        iTerminal.Application.Services.Music.IMusicSessionRestoreService SessionRestore,
        iTerminal.Application.Services.Music.IPlaylistService? Playlists);

    /// <summary>
    /// Resolved lazily and only substituted when the container did not supply them: building a
    /// player eagerly would start its pump thread in every test that happens to construct a
    /// <see cref="ContentModelService"/>, and almost none of them ever open a music panel.
    /// </summary>
    private readonly Lazy<MusicServices> _musicServices = new(() =>
    {
        var devices = audioDeviceService ?? new iTerminal.Infrastructure.Services.Music.AudioDeviceService([]);
        var player = musicPlayerService ?? new iTerminal.Infrastructure.Services.Music.MusicPlayerService(devices, logger);
        return new MusicServices(
            devices,
            player,
            musicLibraryService ?? new iTerminal.Infrastructure.Services.Music.MusicLibraryService(dbContextFactory, settingsService, logger),
            // The substitute reads the queue table and nothing else: importing the pre-database
            // queue file is the app's start-up path, and a fallback built here — in a test, or in a
            // run with no database — has no business reaching into the user's playlists folder.
            musicSessionRestoreService ?? new iTerminal.Application.Services.Music.MusicSessionRestoreService(
                player,
                new iTerminal.Infrastructure.Services.Music.MusicPlaylistStore(dbContextFactory, logger),
                playlistService: null,
                settingsService),
            // Not substituted: a saved playlist lives in the user's folder, so without the service the
            // playlists folder stays empty rather than being pointed at a default location.
            musicPlaylistService);
    });

    /// <summary>Substituted only when the container did not supply them, as the music services are.</summary>
    private readonly Lazy<iTerminal.Application.Services.Git.IGitDriveService> _gitDriveService = new(() =>
        gitDriveService ?? new iTerminal.Application.Services.Git.GitDriveService(new iTerminal.Application.Services.Processes.ExternalProcessRunner(), settingsService));

    private readonly Lazy<iTerminal.Application.Services.Docker.IDockerDriveService> _dockerDriveService = new(() =>
        dockerDriveService ?? new iTerminal.Infrastructure.Services.Docker.DockerDriveService(new iTerminal.Application.Services.Processes.ExternalProcessRunner()));

    private readonly Lazy<iTerminal.Application.Services.Recycle.IRecycleBinService> _recycleBinService = new(() =>
        recycleBinService ?? new iTerminal.Application.Services.Recycle.RecycleBinService(iTerminal.Application.Services.Recycle.RecycleBinService.CreateStore()));

    private readonly Lazy<iTerminal.Application.Services.Evidence.IEvidenceNotebookService> _evidenceNotebook = new(() =>
        evidenceNotebookService ?? new iTerminal.Infrastructure.Services.Evidence.EvidenceNotebookService());

    private readonly Lazy<iTerminal.Application.Services.Archives.IArchiveDriveService> _archiveDriveService = new(() =>
        archiveDriveService ?? new iTerminal.Infrastructure.Services.Archives.ArchiveDriveService(new iTerminal.Application.Services.Processes.ExternalProcessRunner()));

    private readonly Lazy<iTerminal.Application.Services.Search.IFileSearchService> _fileSearchService = new(() =>
        fileSearchService ?? new iTerminal.Application.Services.Search.FileSearchService(logger));

    private readonly Lazy<iTerminal.Application.Services.Preview.IFilePreviewService> _filePreviewService = new(() =>
        filePreviewService ?? new iTerminal.Application.Services.Preview.FilePreviewService());

    public ConcurrentList<IContentModel> ContentModels { get; private set; } = [];

    /// <summary>
    /// Disposes the models still on screen when the application stops. A file panel's folder watcher is an
    /// operating-system handle — on Linux an inotify instance, of which a user has 128 — and nothing else
    /// releases it: the service is a singleton, so the models outlived the application's host and the
    /// instances piled up across every run in one process until new watchers could not be created.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
    }

    private void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        foreach (IContentModel contentModel in ContentModels.ToList())
        {
            (contentModel as IDisposable)?.Dispose();
        }
    }
    public ConcurrentList<IContentBrowser> ContentBrowsers { get; private set; } = [];
    public ConcurrentDictionary<string, long> CursorPositions { get; private set; } = [];
    public string FocusedPanel { get; set; } = string.Empty;
    public string LastFocusedPanel { get; set; } = string.Empty;

    public event EventHandler? ModelChanged;

    private void OnModelChanged(EventArgs e)
    {
        ModelChanged?.Invoke(this, e);
    }

    public IContentModel? AddContentModel(string name, Url url)
    {
        IContentModel? contentModel = null;

        switch (url.ContainerType)
        {
            case ContainerType.FileSystem:
                {
                contentModel = new ContentModelFileSystem(
                    name,
                    taskManager,
                    settingsService,
                    folderHistoryService,
                    fileSystemService,
                    frequentExecutionGuardService,
                    memoryCacheService,
                    logger,
                    dbContextFactory,
                    stopwatchFactory);
                    break;
                }
            case ContainerType.FileSystemArchive:
                {
                    contentModel = new ContentModelFileSystemArchive(name, taskManager, settingsService, folderHistoryService, frequentExecutionGuardService, archiveFileSystemService);
                    break;
                }
            case ContainerType.MemoryDrive:
                {
                    contentModel = new ContentModelMemoryDrive(name, settingsService, memoryDriveService, folderHistoryService, frequentExecutionGuardService);
                    break;
                }
            case ContainerType.SshFileSystem:
                {
                    contentModel = new ContentModelSshDrive(name, settingsService, sshFileSystemService, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger, networkProfileService, passwordManager);
                    break;
                }
            case ContainerType.SmbFileSystem:
                {
                    contentModel = new ContentModelSmbDrive(name, settingsService, smbFileSystemService, networkProfileService, passwordManager, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger);
                    break;
                }
            case ContainerType.FtpFileSystem when ftpFileSystemService is not null:
                {
                    contentModel = new ContentModelFtpDrive(name, settingsService, ftpFileSystemService, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger, networkProfileService, passwordManager);
                    break;
                }
            case ContainerType.WebDav when webDavFileSystemService is not null:
                {
                    contentModel = new ContentModelWebDavDrive(name, settingsService, webDavFileSystemService, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger, networkProfileService, passwordManager);
                    break;
                }
            case ContainerType.S3 when s3FileSystemService is not null:
                {
                    contentModel = new ContentModelS3Drive(name, settingsService, s3FileSystemService, folderHistoryService, frequentExecutionGuardService, logger, passwordManager, cloudOptions?.Value.S3);
                    break;
                }
            case ContainerType.OneDrive when oneDriveFileSystemService is not null:
                {
                    contentModel = new ContentModelOneDriveDrive(name, settingsService, oneDriveFileSystemService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.GoogleDrive when googleDriveFileSystemService is not null:
                {
                    contentModel = new ContentModelGoogleDriveDrive(name, settingsService, googleDriveFileSystemService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Dropbox when dropboxFileSystemService is not null:
                {
                    contentModel = new ContentModelDropboxDrive(name, settingsService, dropboxFileSystemService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.AzureBlob when azureBlobFileSystemService is not null:
                {
                    contentModel = new ContentModelAzureBlobDrive(name, settingsService, azureBlobFileSystemService, passwordManager, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Obex when obexDriveService is not null:
                {
                    contentModel = new ContentModelObexDrive(name, settingsService, obexDriveService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.IPhoneFileSystem:
                {
                    contentModel = new ContentModelIPhoneDrive(name, settingsService, iPhoneFileSystemService, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger);
                    break;
                }
            case ContainerType.MusicPlaylist:
                {
                    contentModel = new ContentModelMusicPlaylist(
                        name,
                        settingsService,
                        _musicServices.Value.Player,
                        _musicServices.Value.Devices,
                        folderHistoryService,
                        frequentExecutionGuardService,
                        _musicServices.Value.SessionRestore,
                        _musicServices.Value.Playlists);
                    break;
                }
            case ContainerType.MusicCatalog:
                {
                    // The catalog is what asks for the music library to be scanned (see BackgroundStart.MusicLibrary).
                    _musicServices.Value.Library.RequestIndexing();
                    contentModel = new ContentModelMusicCatalog(
                        name,
                        settingsService,
                        _musicServices.Value.Library,
                        _musicServices.Value.Player,
                        folderHistoryService,
                        frequentExecutionGuardService);
                    break;
                }
            case ContainerType.Git:
                {
                    contentModel = new ContentModelGitDrive(name, settingsService, _gitDriveService.Value, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Docker:
                {
                    contentModel = new ContentModelDockerDrive(name, settingsService, _dockerDriveService.Value, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Archive:
                {
                    contentModel = new ContentModelArchiveDrive(name, settingsService, _archiveDriveService.Value, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Mtp when mtpDriveService is not null:
                {
                    contentModel = new ContentModelMtpDrive(name, settingsService, mtpDriveService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Nfs when nfsDriveService is not null:
                {
                    contentModel = new ContentModelNfsDrive(name, settingsService, nfsDriveService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Recycle:
                {
                    contentModel = new ContentModelRecycleDrive(name, settingsService, _recycleBinService.Value, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.EvidenceNotebook:
                {
                    contentModel = new ContentModelEvidenceNotebook(name, settingsService, _evidenceNotebook.Value, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.SearchResults:
                {
                    contentModel = new ContentModelSearchResults(name, settingsService, _fileSearchService.Value, fileSystemService, folderHistoryService, frequentExecutionGuardService, logger);
                    break;
                }
            case ContainerType.Preview:
                {
                    contentModel = new ContentModelPreview(name, settingsService, this, _filePreviewService.Value, frequentExecutionGuardService);
                    break;
                }
        }
        if (contentModel is not null)
        {
            var oldContentModel = ContentModels.FirstOrDefault(m => m.Name == contentModel.Name);
            if (oldContentModel is not null)
            {
                ContentModels.Remove(oldContentModel);
                oldContentModel.Entries.CollectionChanged -= OnEntriesCollectionChanged;
                oldContentModel.CursorPosition.PropertyChanged -= OnCursorPositionPropertyChanged;
                // A replaced model is dead, but a music model has subscribed to the player's and the
                // library's events, which would otherwise keep it alive and repainting for the rest
                // of the session. Everything else here ignores the call.
                (oldContentModel as IDisposable)?.Dispose();
            }
            ContentModels.Add(contentModel);
        }
        var currentContentModel = GetFocusedModel();
        if (currentContentModel?.Url?.FullUrl is not null)
        {
            CursorPositions[currentContentModel.Url.FullUrl] = currentContentModel.CursorPosition.Y;
        }
        var contentBrowser = ContentBrowsers.FirstOrDefault(b => b.Name == name);
        contentModel!.ContentBrowser = contentBrowser!;

        // The sort is the panel's, not the drive's: a navigation that crosses drive kinds makes a
        // new model, and it starts in the order the panel was in.
        if (contentModel is iTerminal.Domain.Model.ISortableContentModel sortable)
        {
            sortable.SetSort(iTerminal.Domain.Model.PanelSort.Parse(settingsService?.Get(iTerminal.Domain.Model.PanelSort.SettingsKey(name))));
            sortable.SetViewOptions(iTerminal.Application.Panels.PanelViewOptionsSettings.Load(settingsService));
        }

        contentModel.SetUrl(url);
        contentModel.Entries.CollectionChanged += OnEntriesCollectionChanged;
        contentModel.CursorPosition.PropertyChanged += OnCursorPositionPropertyChanged;
        OnModelChanged(new EventArgs());
        if (CursorPositions.TryGetValue(contentModel.Url.FullUrl, out var cursorPositionY))
        {
            contentModel.CursorPosition.Y = cursorPositionY.Range(0, Math.Max(0, contentModel.ScrollableSize.Height - 1));
        }
        return contentModel;
    }

    private void OnEntriesCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        logger.Debug($"{nameof(ContentModelService)} {nameof(OnEntriesCollectionChanged)}");
        OnModelChanged(new EventArgs());
    }

    private void OnCursorPositionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        logger.Debug($"{nameof(ContentModelService)} {nameof(OnCursorPositionPropertyChanged)}");
        OnModelChanged(new EventArgs());
    }

    public IContentModel? GetModel(string name)
    {
        var contentModel = ContentModels.FirstOrDefault(m => m.Name == name);
        return contentModel;
    }

    public IContentModel? GetLastContentModel()
    {
        var contentModel = ContentModels.FirstOrDefault(m => m.Name == LastFocusedPanel);
        return contentModel;
    }

    public IContentModel? GetFocusedModel()
    {
        var contentModel = ContentModels.FirstOrDefault(m => m.Name == FocusedPanel);
        return contentModel;
    }

    public void AddContentBrowser(string name, IContentBrowser contentBrowser)
    {
        ContentBrowsers.Add(contentBrowser);
    }

    public async Task SetUrlAsync(Url selectedDrivePath)
    {
        var contentModel = GetLastContentModel();
        if (contentModel is not null)
        {
            var left = contentModel.Url;
            if (contentModel.Url?.FullUrl is not null)
            {
                CursorPositions[contentModel.Url.FullUrl] = contentModel.CursorPosition.Y;
            }
            if (selectedDrivePath.ContainerType != left.ContainerType)
            {
                ContentModelAsyncDrive.RememberReturnUrl(settingsService, contentModel.Name, contentModel.Url, selectedDrivePath);
                contentModel = AddContentModel(contentModel.Name, selectedDrivePath);
                if (contentModel is not null)
                {
                    await contentModel.ContentBrowser.ChangeModelAsync(contentModel.Name);
                    LandOnTheArchiveLeft(contentModel, left);
                }
            }
            else
            {
                contentModel?.SetUrl(selectedDrivePath);
                ReturnToRememberedRow(contentModel, left);
            }
        }
    }

    public async Task SetUrlAsync(string name, Url selectedDrivePath)
    {
        var contentModel = GetModel(name);
        if (contentModel is not null)
        {
            var left = contentModel.Url;
            if (contentModel.Url?.FullUrl is not null)
            {
                CursorPositions[contentModel.Url.FullUrl] = contentModel.CursorPosition.Y;
            }
            if (selectedDrivePath.ContainerType != left.ContainerType)
            {
                ContentModelAsyncDrive.RememberReturnUrl(settingsService, name, contentModel.Url, selectedDrivePath);
                contentModel = AddContentModel(name, selectedDrivePath);
                if (contentModel is not null)
                {
                    await contentModel.ContentBrowser.ChangeModelAsync(name);
                    LandOnTheArchiveLeft(contentModel, left);
                }
            }
            else
            {
                contentModel?.SetUrl(selectedDrivePath);
                ReturnToRememberedRow(contentModel, left);
            }
        }
    }

    /// <summary>
    /// Going up puts the cursor on the folder that was just left — the row the user came out of,
    /// which is what makes going in and out of folders with the keyboard cheap. Enter on ".." did
    /// this only by luck, Ctrl+PgUp not at all: the position was remembered as a row index keyed by
    /// the URL string, which a folder still being listed cannot honour (it has one row), and which
    /// Ctrl+PgUp's <c>Url.ParentUrl</c> — written with a trailing separator — never matched. The
    /// restore is handed to the model instead, which holds it until the listing that has the row
    /// arrives, and finds the row by URL.
    /// </summary>
    /// <summary>
    /// After a navigation within one drive: back to the row this folder was left on (by index, from
    /// <see cref="CursorPositions"/>) — or, going up, to the folder just left (by URL). Both are handed
    /// to the model as a restore rather than written into the cursor: the folder has not been listed
    /// yet, so an index written now is clamped against the ".." row — and it used to be written as
    /// <c>ScrollableSize.Height - 1</c>, which is -1 while the listing is momentarily empty. That
    /// tripped <see cref="Position"/>'s assertion, which ended the key handler before the restore
    /// below was ever asked for: Ctrl+PgUp then left the cursor on "..".
    /// </summary>
    private void ReturnToRememberedRow(IContentModel? contentModel, Url? left)
    {
        if (contentModel?.Url?.FullUrl is null)
        {
            return;
        }

        CursorPositions.TryGetValue(contentModel.Url.FullUrl, out var rememberedY);
        if (!LandOnTheFolderLeft(contentModel, left, rememberedY) && rememberedY > 0)
        {
            contentModel.RestoreNavigation(null, rememberedY, 0);
        }
    }

    /// <summary>
    /// Leaving an archive (its top level's <c>..</c>) for the folder it is in puts the cursor on the
    /// archive — the same courtesy as going up out of a folder.
    /// </summary>
    internal static void LandOnTheArchiveLeft(IContentModel contentModel, Url? left)
    {
        if (left?.ContainerType != ContainerType.Archive || contentModel.Url?.ContainerType != ContainerType.FileSystem)
        {
            return;
        }

        var (archivePath, _) = iTerminal.Application.Services.Archives.ArchiveDriveUrl.Parse(left);
        var folder = Path.GetDirectoryName(archivePath);
        if (!string.IsNullOrEmpty(folder)
            && string.Equals(folder.TrimEnd(Path.DirectorySeparatorChar), contentModel.Url.FullName.TrimEnd(Path.DirectorySeparatorChar, '/'), StringComparison.OrdinalIgnoreCase))
        {
            contentModel.RestoreNavigation(new Url(archivePath).FullUrl, 0, 0);
        }
    }

    internal static bool LandOnTheFolderLeft(IContentModel? contentModel, Url? left, long fallbackCursorY)
    {
        var arrived = contentModel?.Url?.FullUrl?.TrimEnd('/', '\\');
        var leftUrl = left?.FullUrl?.TrimEnd('/', '\\');
        if (contentModel is null || string.IsNullOrEmpty(arrived) || string.IsNullOrEmpty(leftUrl)
            || leftUrl.Length <= arrived.Length + 1
            || !leftUrl.StartsWith(arrived, StringComparison.Ordinal)
            || leftUrl[arrived.Length] is not ('/' or '\\'))
        {
            return false;
        }

        // The child of the folder arrived in that lies on the way to the one left.
        var next = leftUrl.IndexOfAny(['/', '\\'], arrived.Length + 1);
        var child = next < 0 ? leftUrl : leftUrl[..next];
        contentModel.RestoreNavigation(child, fallbackCursorY, 0);
        return true;
    }

    public const string Left = "LeftPanel";
    public const string Right = "RightPanel";

    public Url Url
    {
        get
        {
            var leftModel = ContentModels.FirstOrDefault(m => m.Name == Left);
            var rightModel = ContentModels.FirstOrDefault(m => m.Name == Right);
            if (leftModel is not null && leftModel.ContentBrowser.IsFocused)
            {
                return leftModel.Url;
            }
            else if (rightModel is not null)
            {
                return rightModel.Url;
            }
            return new Url(Directory.GetCurrentDirectory());
        }
    }

    public Url? FocusedFileUrl
    {
        get
        {
            Url? filePath;
            var leftModel = ContentModels.FirstOrDefault(m => m.Name == Left);
            var rightModel = ContentModels.FirstOrDefault(m => m.Name == Right);
            try
            {
                if (leftModel!.ContentBrowser.IsFocused && leftModel.CursorPosition.Y < leftModel.FilteredEntries.Count)
                {
                    filePath = leftModel.GetFocusedEntry()?.Url;
                }
                else if (rightModel!.ContentBrowser.IsFocused && rightModel.CursorPosition.Y < rightModel.FilteredEntries.Count)
                {
                    filePath = rightModel.GetFocusedEntry()?.Url;
                }
                else
                {
                    filePath = null;
                }
            }
            catch
            {
                filePath = null;
            }
            return filePath;
        }
    }
    public Url? NonFocusedFolderUrl
    {
        get
        {
            Url? filePath;
            var leftModel = ContentModels.FirstOrDefault(m => m.Name == Left);
            var rightModel = ContentModels.FirstOrDefault(m => m.Name == Right);
            try
            {
                if (leftModel!.ContentBrowser.IsFocused)
                {
                    filePath = rightModel!.Url;
                }
                else if (rightModel!.ContentBrowser.IsFocused)
                {
                    filePath = leftModel.Url;
                }
                else
                {
                    filePath = null;
                }
            }
            catch
            {
                filePath = null;
            }
            return filePath;
        }
    }
}

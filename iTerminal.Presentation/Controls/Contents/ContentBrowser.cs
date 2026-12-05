using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iTerminal.Application.Extensions;
using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Commands.Marks;
using iTerminal.Presentation.Commands.Music;
using iTerminal.Presentation.Controls.Lenses;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Controls.Contents;

public class ContentBrowser : iConsole.Controls.Control, IContentBrowser
{
    private TerminalModel _terminalModel { get; set; }
    private TaskManager _taskManager { get; set; }
    public IContentModelService ContentModelService { get; set; }
    public IContentModel? ContentModel { get; set; }
    private ScrollBar ScrollBar { get; set; }
    private IReadOnlyList<IContentLens> _contentLenses { get; set; }
    private CreateFolderDialog? _createFolderDialog { get; set; }
    private CopyDialog? _copyDialog { get; set; }
    private DeleteDialog? _deleteDialog { get; set; }
    private MoveDialog? _moveDialog { get; set; }
    private TextFileEditorDialog? _textFileEditorDialog { get; set; }
    private HelpDialog? _helpDialog { get; set; }
    private FileViewerDialog? _fileViewerDialog { get; set; }
    private iTerminal.Application.Extensions.ISolutionDialogFactory? _solutionDialogFactory { get; set; }
    private iTerminal.Presentation.Dialogs.Music.MusicFileViewerDialog? _musicFileViewerDialog { get; set; }
    private iTerminal.Presentation.Dialogs.Video.VideoFileViewerDialog? _videoFileViewerDialog { get; set; }
    private iTerminal.Presentation.Dialogs.Video.ImageFileViewerDialog? _imageFileViewerDialog { get; set; }
    private XmlViewerDialog? _xmlViewerDialog { get; set; }
    private JsonViewerDialog? _jsonViewerDialog { get; set; }
    private CsvViewerDialog? _csvViewerDialog { get; set; }
    private SqliteViewerDialog? _sqliteViewerDialog { get; set; }
    private iConsole.Dialogs.HdfViewerDialog? _hdfViewerDialog { get; set; }
    private iConsole.Dialogs.ExecutableAnalysisDialog? _executableAnalysisDialog { get; set; }
    private iConsole.Dialogs.XpsViewerDialog? _xpsViewerDialog { get; set; }
    private iConsole.Dialogs.CertificateViewerDialog? _certificateViewerDialog { get; set; }
    private iConsole.Dialogs.HarViewerDialog? _harViewerDialog { get; set; }
    private iConsole.Dialogs.ParquetViewerDialog? _parquetViewerDialog { get; set; }
    private iConsole.Dialogs.MarkdownViewerDialog? _markdownViewerDialog { get; set; }
    private iConsole.Dialogs.YamlViewerDialog? _yamlViewerDialog { get; set; }
    private iConsole.Dialogs.TomlViewerDialog? _tomlViewerDialog { get; set; }
    private iConsole.Dialogs.DbfViewerDialog? _dbfViewerDialog { get; set; }
    private iTerminal.Presentation.Dialogs.Web.WebBrowserDialog? _webBrowserDialog { get; set; }
    private MarkPatternDialog? _markPatternDialog { get; set; }
    private MarkPatternDialog? _unmarkPatternDialog { get; set; }
    private CompressDialog? _compressDialog { get; set; }
    private ExtractDialog? _extractDialog { get; set; }
    private iTerminal.Application.Services.FileAssociations.FileAssociationRunner? _fileAssociations { get; set; }
    private TerminalDialog? _terminalDialog { get; set; }
    private OpenWithDialog? _openWithDialog { get; set; }
    private OpenWithDialog? _editWithDialog { get; set; }
    private CreateLinkDialog? _createLinkDialog { get; set; }
    private EditLinkDialog? _editLinkDialog { get; set; }
    private PropertiesDialog? _propertiesDialog { get; set; }
    private ChecksumDialog? _checksumDialog { get; set; }
    private FileSystemResolver? _fileSystemResolver { get; set; }
    private SortDialog? _sortDialog { get; set; }
    private UserMenuDialog? _userMenuDialog { get; set; }
    private FileDiffDialog? _fileDiffDialog { get; set; }
    private iTerminal.Presentation.Services.Clipboard.FileClipboardOperations? _clipboard { get; set; }
    private readonly iTerminal.Application.Services.RenameUndoService? _renameUndo;
    private DiskImageDialog? _diskImageDialog { get; set; }
    private SecureWipeDialog? _secureWipeDialog { get; set; }
    private FileEncryptionDialog? _fileEncryptionDialog { get; set; }
    private SignatureDialog? _signatureDialog { get; set; }
    private HashManifestDialog? _hashManifestDialog { get; set; }
    private PrintDialog? _printDialog { get; set; }
    private StreamsDialog? _streamsDialog { get; set; }
    private iTerminal.Application.Services.Defender.IMalwareScanService? _malwareScanService { get; set; }
    private INotificationService? _notificationService { get; set; }
    private iTerminal.Application.Services.Evidence.IEvidenceNotebookService? _evidenceNotebookService { get; set; }
    private iTerminal.Application.Services.ISettingsService? _evidenceSettingsService { get; set; }
    private iConsole.Services.IPromptService? _promptService { get; set; }
    private iConsole.Services.ITextClipboardService? _textClipboard { get; set; }
    private iConsole.Media.Speech.IMicrophoneCaptureFactory? _microphoneCaptureFactory { get; set; }
    private IPopoverService? _popoverService { get; set; }
    private Serilog.ILogger? _focusLogger { get; set; }
    private iTerminal.Application.Services.Git.IGitService? _gitService { get; set; }
    private iTerminal.Presentation.Dialogs.Git.GitSyncDialog? _gitSyncDialog { get; set; }
    private readonly iConsole.Viewers.FileViewerRegistry? _fileViewers;
    private readonly iConsole.Viewers.FileEditorRegistry? _fileEditors;

    public ContentBrowser(
        string name,
        IContentModelService contentModelService,
        TerminalModel terminalModel,
        TaskManager taskManager,
        IThemeService themeService,
        CreateFolderDialog? createFolderDialog = null,
        CopyDialog? copyDialog = null,
        DeleteDialog? deleteDialog = null,
        MoveDialog? moveDialog = null,
        TextFileEditorDialog? textFileEditorDialog = null,
        HelpDialog? helpDialog = null,
        FileViewerDialog? fileViewerDialog = null,
        iTerminal.Application.Extensions.ISolutionDialogFactory? solutionDialogFactory = null,
        IEnumerable<IContentLens>? contentLenses = null,
        iTerminal.Presentation.Dialogs.Music.MusicFileViewerDialog? musicFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Video.VideoFileViewerDialog? videoFileViewerDialog = null,
        iTerminal.Presentation.Dialogs.Video.ImageFileViewerDialog? imageFileViewerDialog = null,
        XmlViewerDialog? xmlViewerDialog = null,
        JsonViewerDialog? jsonViewerDialog = null,
        MarkPatternDialog? markPatternDialog = null,
        MarkPatternDialog? unmarkPatternDialog = null,
        CompressDialog? compressDialog = null,
        ExtractDialog? extractDialog = null,
        iTerminal.Application.Services.FileAssociations.FileAssociationRunner? fileAssociations = null,
        OpenWithDialog? openWithDialog = null,
        OpenWithDialog? editWithDialog = null,
        TerminalDialog? terminalDialog = null,
        CreateLinkDialog? createLinkDialog = null,
        PropertiesDialog? propertiesDialog = null,
        ChecksumDialog? checksumDialog = null,
        FileSystemResolver? fileSystemResolver = null,
        SortDialog? sortDialog = null,
        UserMenuDialog? userMenuDialog = null,
        FileDiffDialog? fileDiffDialog = null,
        iTerminal.Presentation.Services.Clipboard.FileClipboardOperations? clipboardOperations = null,
        DiskImageDialog? diskImageDialog = null,
        SecureWipeDialog? secureWipeDialog = null,
        SignatureDialog? signatureDialog = null,
        iTerminal.Application.Services.Defender.IMalwareScanService? malwareScanService = null,
        INotificationService? notificationService = null,
        EditLinkDialog? editLinkDialog = null,
        iTerminal.Application.Services.Git.IGitService? gitService = null,
        CsvViewerDialog? csvViewerDialog = null,
        iTerminal.Presentation.Dialogs.Web.WebBrowserDialog? webBrowserDialog = null,
        PrintDialog? printDialog = null,
        SqliteViewerDialog? sqliteViewerDialog = null,
        HashManifestDialog? hashManifestDialog = null,
        iConsole.Dialogs.HdfViewerDialog? hdfViewerDialog = null,
        StreamsDialog? streamsDialog = null,
        iConsole.Dialogs.ExecutableAnalysisDialog? executableAnalysisDialog = null,
        FileEncryptionDialog? fileEncryptionDialog = null,
        iConsole.Dialogs.XpsViewerDialog? xpsViewerDialog = null,
        iConsole.Dialogs.CertificateViewerDialog? certificateViewerDialog = null,
        iConsole.Dialogs.HarViewerDialog? harViewerDialog = null,
        iConsole.Dialogs.ParquetViewerDialog? parquetViewerDialog = null,
        iConsole.Dialogs.MarkdownViewerDialog? markdownViewerDialog = null,
        iConsole.Dialogs.YamlViewerDialog? yamlViewerDialog = null,
        iConsole.Dialogs.TomlViewerDialog? tomlViewerDialog = null,
        iConsole.Dialogs.DbfViewerDialog? dbfViewerDialog = null,
        iTerminal.Presentation.Dialogs.Git.GitSyncDialog? gitSyncDialog = null,
        iTerminal.Application.Services.RenameUndoService? renameUndoService = null,
        iConsole.Viewers.FileViewerRegistry? fileViewers = null,
        iConsole.Viewers.FileEditorRegistry? fileEditors = null,
        iTerminal.Application.Services.Evidence.IEvidenceNotebookService? evidenceNotebookService = null,
        iTerminal.Application.Services.ISettingsService? evidenceSettingsService = null,
        iConsole.Services.IPromptService? promptService = null,
        iConsole.Services.ITextClipboardService? textClipboard = null,
        iConsole.Media.Speech.IMicrophoneCaptureFactory? microphoneCaptureFactory = null,
        IPopoverService? popoverService = null,
        Serilog.ILogger? focusLogger = null)
        : base(themeService)
    {
        _popoverService = popoverService;
        _focusLogger = focusLogger;
        _evidenceNotebookService = evidenceNotebookService;
        _evidenceSettingsService = evidenceSettingsService;
        _promptService = promptService;
        _textClipboard = textClipboard;
        _microphoneCaptureFactory = microphoneCaptureFactory;
        _fileViewers = fileViewers;
        _fileEditors = fileEditors;
        _webBrowserDialog = webBrowserDialog;
        _gitService = gitService;
        _gitSyncDialog = gitSyncDialog;
        _csvViewerDialog = csvViewerDialog;
        _sqliteViewerDialog = sqliteViewerDialog;
        _hdfViewerDialog = hdfViewerDialog;
        _executableAnalysisDialog = executableAnalysisDialog;
        _xpsViewerDialog = xpsViewerDialog;
        _certificateViewerDialog = certificateViewerDialog;
        _harViewerDialog = harViewerDialog;
        _parquetViewerDialog = parquetViewerDialog;
        _markdownViewerDialog = markdownViewerDialog;
        _yamlViewerDialog = yamlViewerDialog;
        _tomlViewerDialog = tomlViewerDialog;
        _dbfViewerDialog = dbfViewerDialog;
        _editLinkDialog = editLinkDialog;
        _malwareScanService = malwareScanService;
        _notificationService = notificationService;
        _diskImageDialog = diskImageDialog;
        _secureWipeDialog = secureWipeDialog;
        _fileEncryptionDialog = fileEncryptionDialog;
        _signatureDialog = signatureDialog;
        _hashManifestDialog = hashManifestDialog;
        _printDialog = printDialog;
        _streamsDialog = streamsDialog;
        _clipboard = clipboardOperations;
        _renameUndo = renameUndoService;
        _fileDiffDialog = fileDiffDialog;
        Name = name;
        _sortDialog = sortDialog;
        _userMenuDialog = userMenuDialog;
        _propertiesDialog = propertiesDialog;
        _checksumDialog = checksumDialog;
        _fileSystemResolver = fileSystemResolver;
        _createLinkDialog = createLinkDialog;
        _fileAssociations = fileAssociations;
        _openWithDialog = openWithDialog;
        _editWithDialog = editWithDialog;
        _terminalDialog = terminalDialog;
        ContentModelService = contentModelService ?? NullContentModelService.Instance;
        ContentModelService.ModelChanged += OnContentModelServiceModelChanged;
        _terminalModel = terminalModel ?? new TerminalModel(new iConsole.Tasks.TaskManager(), NullContentModelService.Instance);
        _taskManager = taskManager ?? new TaskManager();
        _contentLenses = contentLenses?.ToArray() ?? [];
        _createFolderDialog = createFolderDialog;
        _copyDialog = copyDialog;
        _deleteDialog = deleteDialog;
        _moveDialog = moveDialog;
        _textFileEditorDialog = textFileEditorDialog;
        _helpDialog = helpDialog;
        _fileViewerDialog = fileViewerDialog;
        _solutionDialogFactory = solutionDialogFactory;
        _musicFileViewerDialog = musicFileViewerDialog;
        _videoFileViewerDialog = videoFileViewerDialog;
        _imageFileViewerDialog = imageFileViewerDialog;
        _xmlViewerDialog = xmlViewerDialog;
        _jsonViewerDialog = jsonViewerDialog;
        _markPatternDialog = markPatternDialog;
        _unmarkPatternDialog = unmarkPatternDialog;
        _compressDialog = compressDialog;
        _extractDialog = extractDialog;
        ViewSize = new Size(0, 0);
        CanFocus = true;
        ScrollBar = new ScrollBar(themeService);
        AddControl(ScrollBar);
    }

    private void OnContentModelServiceModelChanged(object? sender, EventArgs e)
    {
        StateHasChanged();
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        if (ContentModel is not null)
        {
            // -= first: this runs again on every model change, and a second subscription repainted
            // the panel twice for every change of the model.
            ContentModel.PropertyChanged -= OnContentModelChanged;
            ContentModel.PropertyChanged += OnContentModelChanged;
            ScrollBar.ScrollableModel = ContentModel;
        }
    }

    public override void OnInitializeCommands()
    {
        ArgumentNullException.ThrowIfNull(ContentModel);
        ArgumentNullException.ThrowIfNull(ContentModelService);

        base.OnInitializeCommands();

        // The music commands go first so Enter, F5 and Delete mean the music thing on a music drive.
        // Each is inert unless this browser's model is the focused music model, so on every other
        // drive the file-system commands below behave exactly as they always have.
        AddCommand(new ActivateMusicEntryCommand(ContentModel, ContentModelService));
        AddCommand(new ToggleMusicSelectionCommand(ContentModel, ContentModelService));
        AddCommand(new AddToMusicPlaylistCommand(ContentModel, ContentModelService));
        AddCommand(new RemoveFromMusicPlaylistCommand(ContentModel, ContentModelService));
        AddCommand(new MoveInMusicPlaylistCommand(ContentModel, ContentModelService, -1));
        AddCommand(new MoveInMusicPlaylistCommand(ContentModel, ContentModelService, 1));
        AddCommand(new MusicPlayPauseCommand(ContentModel, ContentModelService));
        AddCommand(new MusicVolumeUpCommand(ContentModel, ContentModelService));
        AddCommand(new MusicVolumeDownCommand(ContentModel, ContentModelService));
        AddCommand(new NextTrackCommand(ContentModel, ContentModelService));
        AddCommand(new PreviousTrackCommand(ContentModel, ContentModelService));
        AddCommand(new StopPlaybackCommand(ContentModel, ContentModelService));
        AddCommand(new RewindCommand(ContentModel, ContentModelService));
        AddCommand(new ForwardCommand(ContentModel, ContentModelService));
        AddCommand(new CycleRepeatCommand(ContentModel, ContentModelService));
        AddCommand(new ToggleShuffleCommand(ContentModel, ContentModelService));

        // Enter runs what is on the command line before it opens anything; Alt+Enter, Ctrl+Enter,
        // Shift+Enter and Ctrl+Shift+Enter copy names to it. Ctrl+X T/P of mc is not available:
        // the password manager has Ctrl+X.
        AddCommand(new iTerminal.Presentation.Commands.CommandLine.RunCommandLineCommand(ContentModel, ContentModelService, _terminalModel, IsCommandLineVisible, ShowTerminalDialogAsync));
        void Reveal() => FindContent()?.RevealCommandLine();
        AddCommand(new iTerminal.Presentation.Commands.CommandLine.InsertIntoCommandLineCommand(
            iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.FileName, new Key(ConsoleKey.Enter, false, true, false),
            ContentModel, ContentModelService, _terminalModel, Reveal));
        AddCommand(new iTerminal.Presentation.Commands.CommandLine.InsertIntoCommandLineCommand(
            iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.FileName, new Key(ConsoleKey.Enter, false, false, true),
            ContentModel, ContentModelService, _terminalModel, Reveal));
        AddCommand(new iTerminal.Presentation.Commands.CommandLine.InsertIntoCommandLineCommand(
            iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.Marked, new Key(ConsoleKey.Enter, true, false, false),
            ContentModel, ContentModelService, _terminalModel, Reveal));
        AddCommand(new iTerminal.Presentation.Commands.CommandLine.InsertIntoCommandLineCommand(
            iTerminal.Presentation.Commands.CommandLine.CommandLineInsert.FolderPath, new Key(ConsoleKey.Enter, true, false, true),
            ContentModel, ContentModelService, _terminalModel, Reveal));

        // Operating a container from its row on the docker:// root; inert anywhere else.
        AddCommand(new Commands.Docker.StartStopContainerCommand(ContentModel, ContentModelService));
        AddCommand(new Commands.Docker.RestartContainerCommand(ContentModel, ContentModelService));

        // Marking rows. After the music commands, so Insert on the catalog keeps marking albums
        // there; each is inert unless this browser's model is the focused one.
        AddCommand(new ToggleMarkCommand(ContentModelService, ContentModel));
        AddCommand(new MarkAndMoveCommand(ContentModelService, 1, ContentModel));
        AddCommand(new MarkAndMoveCommand(ContentModelService, -1, ContentModel));
        AddCommand(new iTerminal.Presentation.Commands.Listing.ToggleListingModeCommand(ContentModelService, this));
        AddCommand(new iTerminal.Presentation.Commands.Listing.ListingModeLeftCommand(this));
        AddCommand(new iTerminal.Presentation.Commands.Listing.ListingModeRightCommand(this));
        AddCommand(new iTerminal.Presentation.Commands.Listing.ToggleLongListingCommand(ContentModelService, this));
        AddCommand(new iTerminal.Presentation.Commands.Listing.ToggleInfoListingCommand(ContentModelService, this));
        AddCommand(new InvertMarksCommand(ContentModelService, ContentModel));
        if (_markPatternDialog is not null)
        {
            AddCommand(new MarkByPatternDialogCommand(_markPatternDialog, ContentModelService, marking: true, ContentModel));
        }
        if (_unmarkPatternDialog is not null)
        {
            AddCommand(new MarkByPatternDialogCommand(_unmarkPatternDialog, ContentModelService, marking: false, ContentModel));
        }

        // The system clipboard: Ctrl+C/X/V as in Explorer, with the CUA twins for a terminal that keeps
        // one of them for itself. Each declines on ".." and where there is nothing to act on, which
        // leaves Ctrl+C to quit and Ctrl+X to the password manager there.
        if (_clipboard is not null)
        {
            AddCommand(new Commands.Clipboard.ClipboardCopyCommand(_clipboard, ContentModelService, ContentModel));
            AddCommand(new Commands.Clipboard.ClipboardCopyCommand(_clipboard, ContentModelService, ContentModel, new Key(ConsoleKey.Insert, false, false, true)));
            AddCommand(new Commands.Clipboard.ClipboardCutCommand(_clipboard, ContentModelService, ContentModel));
            AddCommand(new Commands.Clipboard.ClipboardCutCommand(_clipboard, ContentModelService, ContentModel, new Key(ConsoleKey.Delete, true, false, false)));
            AddCommand(new Commands.Clipboard.ClipboardPasteCommand(_clipboard, ContentModelService, ContentModel));
            AddCommand(new Commands.Clipboard.ClipboardPasteCommand(_clipboard, ContentModelService, ContentModel, new Key(ConsoleKey.Insert, true, false, false)));
        }

        if (_renameUndo is not null)
        {
            AddCommand(new Commands.UndoRenameCommand(_renameUndo, _notificationService));
        }

        AddCommand(new Commands.CopyPathCommand(ContentModelService, _notificationService));
        AddCommand(new Commands.CopyNameCommand(ContentModelService, _notificationService));

        // Enter on the recycle drive restores; inert anywhere else, and on that drive's ".." row.
        AddCommand(new Commands.Drives.RestoreRecycledCommand(ContentModelService));

        // Ctrl+Shift+Q opens the evidence notebook here; Ctrl+Shift+Delete adds to it. Both need every service they use.
        if (_evidenceNotebookService is not null && _promptService is not null && _evidenceSettingsService is not null)
        {
            AddCommand(new Commands.Evidence.OpenEvidenceNotebookCommand(ContentModelService, _evidenceNotebookService, _promptService, _evidenceSettingsService, _notificationService));
            AddCommand(new Commands.Evidence.VerifyEvidenceNotebookCommand(_evidenceNotebookService, _notificationService));
            if (_textClipboard is not null && _microphoneCaptureFactory is not null && _fileSystemResolver is not null)
            {
                AddCommand(new Commands.Evidence.AddEvidenceCommand(ContentModelService, _evidenceNotebookService, _promptService, _evidenceSettingsService, _textClipboard, _microphoneCaptureFactory, _fileSystemResolver, _notificationService));
            }
        }

        AddCommand(new NavigateToParentFolderCommand(ContentModel, ContentModelService));
        CommandHelper.AddVerticalScrollingCommands(this, ContentModel, true);
        AddCommand(new NavigateToFolderCommand(ContentModel, ContentModelService));
        AddCommand(new RefreshCommand(ContentModel));
        AddCommand(new CalculateFolderSizeCommand(ContentModelService, ContentModel));
        AddCommand(new NavigateToRootFolderCommand(ContentModel));
        // Ahead of the other things Enter does to a file — open an archive as a folder, run it in
        // the command log: a program the user chose for the file is what they meant by Enter.
        if (_fileAssociations is not null)
        {
            AddCommand(new OpenAssociatedFileCommand(ContentModelService, _fileAssociations));
        }
        AddCommand(new NavigateToArchiveCommand(ContentModelService));
        AddCommand(new TabForwardCommand());
        AddCommand(new TabBackwardCommand());
        AddCommand(new ExecuteCommand(ContentModel, _terminalModel, ShowTerminalDialogAsync));
        // Any other file, with no program chosen: the system's default program, outside the application.
        if (_fileAssociations is not null)
        {
            AddCommand(new OpenWithSystemDefaultCommand(ContentModelService, _fileAssociations));
        }
        if (_createFolderDialog is not null)
        {
            AddCommand(new CreateFolderDialogCommand(_createFolderDialog, ContentModelService));
        }
        if (_copyDialog is not null)
        {
            AddCommand(new CopyDialogCommand(_copyDialog, ContentModelService, _notificationService));
        }
        if (_createLinkDialog is not null)
        {
            AddCommand(new CreateLinkDialogCommand(_createLinkDialog, ContentModelService));
        }
        if (_editLinkDialog is not null)
        {
            AddCommand(new EditLinkDialogCommand(_editLinkDialog, ContentModelService));
        }
        if (_diskImageDialog is not null)
        {
            AddCommand(new MountDiskImageDialogCommand(_diskImageDialog, ContentModelService));
        }
        if (_userMenuDialog is not null)
        {
            AddCommand(new UserMenuDialogCommand(_userMenuDialog, ContentModelService));
        }

        if (_sortDialog is not null)
        {
            AddCommand(new SortDialogCommand(_sortDialog, ContentModelService));
        }
        if (_propertiesDialog is not null)
        {
            AddCommand(new PropertiesDialogCommand(_propertiesDialog, ContentModelService));
        }

        if (_popoverService is not null)
        {
            // The Menu key: what the right mouse button does, for a keyboard.
            AddCommand(new PanelContextMenuCommand(ContentModelService, this));
        }
        if (_checksumDialog is not null)
        {
            AddCommand(new ChecksumDialogCommand(_checksumDialog, ContentModelService, _fileSystemResolver));
        }
        if (_secureWipeDialog is not null)
        {
            AddCommand(new SecureWipeDialogCommand(_secureWipeDialog, ContentModelService));
        }
        if (_fileEncryptionDialog is not null)
        {
            AddCommand(new FileEncryptionDialogCommand(_fileEncryptionDialog, ContentModelService));
        }
        if (_malwareScanService is { IsAvailable: true })
        {
            AddCommand(new ScanWithDefenderCommand(ContentModelService, _malwareScanService, _notificationService));
        }
        if (_hashManifestDialog is not null)
        {
            AddCommand(new HashManifestDialogCommand(_hashManifestDialog, ContentModelService, _fileSystemResolver));
        }
        if (_signatureDialog is not null)
        {
            AddCommand(new SignatureDialogCommand(_signatureDialog, ContentModelService));
        }
        if (_printDialog is not null)
        {
            AddCommand(new PrintDialogCommand(_printDialog, ContentModelService));
        }
        if (_streamsDialog is not null)
        {
            AddCommand(new StreamsDialogCommand(_streamsDialog, ContentModelService));
        }
        if (_gitService is not null)
        {
            AddCommand(new GitPullRebaseCommand(ContentModelService, _gitService, _notificationService));
            if (_gitSyncDialog is not null)
            {
                AddCommand(new GitSyncCommand(_gitSyncDialog, ContentModelService));
            }
        }
        if (_fileDiffDialog is not null)
        {
            AddCommand(new DiffFilesDialogCommand(_fileDiffDialog, ContentModelService, _fileSystemResolver));
        }
        if (_deleteDialog is not null)
        {
            AddCommand(new DeleteDialogCommand(_deleteDialog, ContentModelService, _notificationService));
        }
        if (_moveDialog is not null)
        {
            AddCommand(new MoveDialogCommand(_moveDialog, ContentModelService, _notificationService));
        }
        if (_compressDialog is not null)
        {
            AddCommand(new CompressDialogCommand(_compressDialog, ContentModelService));
        }
        if (_extractDialog is not null)
        {
            AddCommand(new ExtractDialogCommand(_extractDialog, ContentModelService));
        }
        if (_fileViewerDialog is not null)
        {
            AddCommand(new ViewFileDialogCommand(_fileViewerDialog, ContentModelService, _solutionDialogFactory, _musicFileViewerDialog, _videoFileViewerDialog, _imageFileViewerDialog, _xmlViewerDialog, _jsonViewerDialog, _csvViewerDialog, _webBrowserDialog, sqliteViewerDialog: _sqliteViewerDialog, hdfViewerDialog: _hdfViewerDialog, executableAnalysisDialog: _executableAnalysisDialog, xpsViewerDialog: _xpsViewerDialog, certificateViewerDialog: _certificateViewerDialog, harViewerDialog: _harViewerDialog, parquetViewerDialog: _parquetViewerDialog, markdownViewerDialog: _markdownViewerDialog, yamlViewerDialog: _yamlViewerDialog, tomlViewerDialog: _tomlViewerDialog, dbfViewerDialog: _dbfViewerDialog, fileViewers: _fileViewers));
        }
        if (_textFileEditorDialog is not null)
        {
            AddCommand(new EditTextFileDialogCommand(_textFileEditorDialog, ContentModelService, _fileAssociations, _fileEditors));
        }
        if (_openWithDialog is not null)
        {
            AddCommand(new OpenWithDialogCommand(_openWithDialog, ContentModelService, iTerminal.Application.Services.FileAssociations.FileAssociationKind.Open));
        }
        if (_editWithDialog is not null)
        {
            AddCommand(new OpenWithDialogCommand(_editWithDialog, ContentModelService, iTerminal.Application.Services.FileAssociations.FileAssociationKind.Edit, _textFileEditorDialog));
        }
        if (_helpDialog is not null)
        {
            AddCommand(new HelpDialogCommand(_helpDialog));
        }
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (Parent is not null && ContentModel is not null)
        {
            var contentWidth = Math.Max(0, ViewSize.Width - 2);
            var contentHeight = Math.Max(0, ViewSize.Height - 2);
            ContentModel.ViewSize = new Size(contentWidth, contentHeight);
            ApplyListingLayout();
        }

        ScrollBar.Position = new Position(Position.X + ViewSize.Width - 1, Position.Y + 1);
        ScrollBar.ViewSize = new Size(1, Math.Max(0, ViewSize.Height - 2));
    }

    private void OnContentModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        StateHasChanged();
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var visualState = GetVisualState();
        var contentModel = ContentModel;

        string header = Name;
        var footer = string.Empty;
        if (contentModel is not null)
        {
            header = contentModel.GetHeader((int)ViewSize.Width - 3);

            // Shrunk to the border it is drawn into, because a footer that does not fit is not
            // truncated by the border — it is dropped whole (AlignCenter only writes a title
            // shorter than the line), and a panel silently loses its counts and its key hints.
            // GetFooter has no width to work with; the control that draws it does.
            footer = contentModel.GetFooter().Shrink((int)ViewSize.Width - 3) ?? string.Empty;
            header = BuildHeaderWithLensIndicators(contentModel, header);
        }

        DrawBorder(buffer, ZOrder, AbsolutePosition, ViewSize, header, footer, colorScheme, visualState,
            highlightFocus: true);
        base.Draw(buffer);

        if (contentModel is not null && IsInfoListing)
        {
            DrawInfoRows(buffer, colorScheme);
            return;
        }

        if (contentModel is not null)
        {
            var columns = ScrollableModel.ColumnCountOf(contentModel);
            if (columns > 1)
            {
                DrawBriefRows(buffer, contentModel, columns, colorScheme, visualState);
                ScrollBar.Draw(buffer);
                return;
            }

            var filteredEntries = contentModel.FilteredEntries;
            var width = Math.Max(0, (int)ViewSize.Width);
            var rowCount = Math.Max(0, (int)ViewSize.Height - 2);
            var size = new Size(Math.Max(0, width - 2), 1);
            var positionX = AbsolutePosition.X + 1;
            var positionY = AbsolutePosition.Y + 1;
            var scrollPositionY = (int)contentModel.ScrollPosition.Y;
            var cursorPositionY = (int)contentModel.CursorPosition.Y;
            var visibleEntryCount = Math.Min(rowCount, Math.Max(0, filteredEntries.Count - scrollPositionY));

            for (var y = 0; y < visibleEntryCount; y++)
            {
                var entryIndex = scrollPositionY + y;
                var entry = filteredEntries[entryIndex];
                var isCursor = entryIndex == cursorPositionY;
                var text = IsLongListing
                    ? contentModel.FormatLongItemName(entry, width, isCursor, colorScheme, visualState)
                    : contentModel.FormatItemName(entry, width, isCursor, colorScheme, visualState);
                DecorateRow(contentModel, entry, text, isCursor, colorScheme, visualState);
                if (contentModel is IMarkableContentModel marks && marks.IsMarked(entry))
                {
                    PaintMarked(text, isCursor);
                }
                PadRow(text, (int)size.Width, colorScheme);
                buffer.Write(ZOrder,
                    new Position(positionX, positionY + y),
                    size,
                    text);
            }

            for (var y = visibleEntryCount; y < rowCount; y++)
            {
                var text = IsLongListing
                    ? contentModel.FormatLongItemName(null, width, false, colorScheme, visualState)
                    : contentModel.FormatItemName(null, width, false, colorScheme, visualState);
                DecorateRow(contentModel, null, text, false, colorScheme, visualState);
                if (y == 0 && filteredEntries.Count == 0)
                {
                    // An empty listing used to be a blank panel; say so, and why nothing is listed.
                    text = EmptyListingText(colorScheme);
                    PadRow(text, (int)size.Width, colorScheme);
                }
                buffer.Write(ZOrder,
                    new Position(positionX, positionY + y),
                    size,
                    text);
            }

            ScrollBar.Draw(buffer);
        }
    }

    /// <summary>
    /// A row shorter than the panel would leave the previous frame's cells beside it — the layer is
    /// never cleared between frames — so whatever an entry formats, the row is padded to the full
    /// width, in the colours of its last cell so a cursor row stays one bar.
    /// </summary>
    /// <summary>
    /// The one line a panel shows when its listing has no entries (a memory drive starts empty, and a '..' row
    /// is not always there). The quick filter moves the cursor and never hides entries, so it is not a reason here.
    /// </summary>
    private static ConxelString EmptyListingText(ColorScheme colorScheme) =>
        new(UiText.Get("Panel.Empty", " (empty)"), colorScheme.Foreground, colorScheme.Background);

    internal static void PadRow(ConxelString row, int width, ColorScheme colorScheme)
    {
        if (row.Count >= width)
        {
            return;
        }

        var foreground = row.Count > 0 ? row.String[^1].ForegroundColor : colorScheme.Foreground;
        var background = row.Count > 0 ? row.String[^1].BackgroundColor : colorScheme.Background;
        row.Expand(width, foreground, background);
    }

    private string BuildHeaderWithLensIndicators(IContentModel contentModel, string header)
    {
        if (_contentLenses.Count == 0)
        {
            return header;
        }

        List<string> indicators = [];
        foreach (var lens in _contentLenses)
        {
            var indicator = lens.GetHeaderIndicator(contentModel);
            if (!string.IsNullOrWhiteSpace(indicator))
            {
                indicators.Add(indicator);
            }
        }

        if (indicators.Count == 0)
        {
            return header;
        }

        return string.Join(' ', indicators) + " " + header;
    }

    /// <summary>
    /// A marked row is drawn in yellow — the colour every commander marks with — and, under the
    /// cursor, whose background is yellow already, in dark red. Painted after the lenses so a git
    /// status colour cannot hide a mark: the mark is what the next F5 or F8 will act on.
    /// </summary>
    /// <summary>The narrowest name column a Brief listing will draw; the column count is the inner width over this.</summary>
    internal const int MinimumBriefCellWidth = 16;

    /// <summary>
    /// The listing a file panel shows. Full is the one-column row (name, size, date, time). Brief is names in
    /// columns (Alt+Shift+F11). Long is the one-column row with an attributes column and no size (palette). Info shows
    /// the other panel's cursor entry as label/value rows and is read-only here (palette; Esc leaves it).
    /// </summary>
    public enum PanelListingMode
    {
        Full,
        Brief,
        Long,
        Info,
    }

    /// <summary>The mode lives on this control, so it survives a model swap (except onto Preview).</summary>
    public PanelListingMode ListingMode { get; private set; } = PanelListingMode.Full;

    public bool IsBriefListing => ListingMode == PanelListingMode.Brief;

    public bool IsLongListing => ListingMode == PanelListingMode.Long;

    public bool IsInfoListing => ListingMode == PanelListingMode.Info;

    /// <summary>Toggles Brief. The Preview panel does not offer it: its entries are text lines.</summary>
    public void ToggleBriefListing() => ToggleListingMode(PanelListingMode.Brief);

    /// <summary>Toggles Long. The Preview panel does not offer it.</summary>
    public void ToggleLongListing() => ToggleListingMode(PanelListingMode.Long);

    /// <summary>Toggles Info. The Preview panel does not offer it.</summary>
    public void ToggleInfoListing() => ToggleListingMode(PanelListingMode.Info);

    private void ToggleListingMode(PanelListingMode mode)
    {
        if (ContentModel is null || ContentModel is ContentModelPreview)
        {
            return;
        }

        ListingMode = ListingMode == mode ? PanelListingMode.Full : mode;
        ApplyListingLayout();
        RefreshInfoRows();
        ContentModel.Update();
        StateHasChanged();
    }

    /// <summary>
    /// Sets the model's column count from the mode and the control's width, and keeps the cursor in view on
    /// the line grid. Called from the layout pass, the toggle and a model swap, never from <see cref="Draw"/>.
    /// With one column nothing is written to the scroll position, so Long mode is unchanged.
    /// </summary>
    internal void ApplyListingLayout()
    {
        if (ContentModel is not IColumnScrollableModel model)
        {
            return;
        }

        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        var columns = IsBriefListing ? Math.Max(1, innerWidth / MinimumBriefCellWidth) : 1;
        model.ColumnCount = columns;
        if (columns > 1)
        {
            model.AlignScroll();
        }

        // Every mode change, not only Brief: leaving Brief for one column must still bring the cursor into view.
        ScrollableModel.ScrollLinesToVisible(model);
    }

    /// <summary>Left or Right inside the line of the cursor (−1 / +1). Stays put at the line's ends.</summary>
    public void MoveWithinLine(int step)
    {
        var model = ContentModel;
        if (model is null || ScrollableModel.ColumnCountOf(model) <= 1)
        {
            return;
        }

        var columns = ScrollableModel.ColumnCountOf(model);
        var count = model.FilteredEntries.Count;
        if (count <= 0)
        {
            return;
        }

        var cursor = (int)model.CursorPosition.Y;
        var target = Math.Clamp(cursor + step, 0, count - 1);
        if (target == cursor || target / columns != cursor / columns)
        {
            return;
        }

        model.CursorPosition.Y = target;
        ScrollableModel.ScrollLinesToVisible(model);
        model.Update();
        StateHasChanged();
    }

    private IReadOnlyList<ListingInfoRow> _infoRows = [];

    /// <summary>
    /// Polled from the UI thread: the Info rows follow the other panel's cursor. The read is a plain index into its
    /// in-memory list; a bad index is treated as no entry. The rows are only redrawn when a field changed.
    /// </summary>
    public override void OnIdle()
    {
        base.OnIdle();
        if (IsInfoListing)
        {
            RefreshInfoRows();
        }
    }

    private void RefreshInfoRows()
    {
        if (!IsInfoListing)
        {
            return;
        }

        var ownName = ContentModel?.Name;
        var otherName = ownName == Services.ContentModelService.Left ? Services.ContentModelService.Right : Services.ContentModelService.Left;
        IContentModel? other = ContentModelService.ContentModels?.SingleOrDefault(m => m.Name == otherName);
        IEntry? entry = null;
        try
        {
            if (other is not null)
            {
                var index = (int)other.CursorPosition.Y;
                IList<IEntry> entries = other.FilteredEntries;
                if (index >= 0 && index < entries.Count)
                {
                    entry = entries[index];
                }
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            entry = null;
        }

        // Rebuild only when the entry or a field the rows show has changed; the rows are cheap to keep and not to rebuild.
        var size = entry?.Url.FileSize;
        var date = entry?.Url.Date;
        var time = entry?.Url.Time;
        if (_infoBuilt && ReferenceEquals(entry, _infoEntry) && size == _infoSize && date == _infoDate && time == _infoTime)
        {
            return;
        }

        _infoBuilt = true;
        _infoEntry = entry;
        _infoSize = size;
        _infoDate = date;
        _infoTime = time;
        _infoRows = ListingInfo.Describe(entry, key => UiText.Get(key, key));
        StateHasChanged();
    }

    private bool _infoBuilt;
    private IEntry? _infoEntry;
    private string? _infoSize;
    private string? _infoDate;
    private string? _infoTime;

    /// <summary>Draws the Info rows: a label column, then the value, one row per line. Every row is written in full.</summary>
    private void DrawInfoRows(IBuffer buffer, ColorScheme colorScheme)
    {
        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        var rows = Math.Max(0, (int)ViewSize.Height - 2);
        var longestLabel = _infoRows.Count == 0 ? 0 : _infoRows.Max(row => row.Label.Length);
        var labelWidth = Math.Min(longestLabel + 1, innerWidth / 2);
        var positionX = AbsolutePosition.X + 1;
        var positionY = AbsolutePosition.Y + 1;

        for (var y = 0; y < rows; y++)
        {
            var text = new ConxelString();
            if (y < _infoRows.Count)
            {
                var row = _infoRows[y];
                var line = row.Label.PadRight(labelWidth) + row.Value;
                if (line.Length > innerWidth)
                {
                    line = line[..innerWidth];
                }

                text.Append(line, colorScheme.Foreground, colorScheme.Background);
            }

            PadRow(text, innerWidth, colorScheme);
            buffer.Write(ZOrder, new Position(positionX, positionY + y), new Size(innerWidth, 1), text);
        }
    }

    /// <summary>
    /// Draws the Brief cells: <paramref name="columns"/> cells per row, row-major, the last column absorbing the
    /// width left over. Every cell is written in full, so nothing from the previous frame shows through.
    /// </summary>
    private void DrawBriefRows(IBuffer buffer, IContentModel contentModel, int columns, ColorScheme colorScheme, VisualState visualState)
    {
        var filteredEntries = contentModel.FilteredEntries;
        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        var rows = Math.Max(0, (int)ViewSize.Height - 2);
        var cellWidth = innerWidth / columns;
        // The read is floored: a scroll position that is not on a line start is drawn from its line.
        var firstLine = (int)contentModel.ScrollPosition.Y / columns;
        var cursor = (int)contentModel.CursorPosition.Y;
        var count = filteredEntries.Count;
        var positionX = AbsolutePosition.X + 1;
        var positionY = AbsolutePosition.Y + 1;

        for (var row = 0; row < rows; row++)
        {
            var x = 0;
            for (var column = 0; column < columns; column++)
            {
                var isLast = column == columns - 1;
                var width = isLast ? innerWidth - cellWidth * (columns - 1) : cellWidth;
                var index = (firstLine + row) * columns + column;
                var entry = index < count ? filteredEntries[index] : null;
                var isCursor = entry is not null && index == cursor;

                // The separator is part of the cell's width, so the name gets one column less than the cell.
                var text = contentModel.FormatBriefItemName(entry, isLast ? width : width - 1, isCursor, colorScheme, visualState);
                DecorateRow(contentModel, entry, text, isCursor, colorScheme, visualState);
                if (entry is not null && contentModel is IMarkableContentModel marks && marks.IsMarked(entry))
                {
                    PaintMarked(text, isCursor);
                }

                if (!isLast)
                {
                    text.Append(Border.VerticalSingle, colorScheme.Foreground, colorScheme.Background);
                }

                PadRow(text, width, colorScheme);
                buffer.Write(ZOrder,
                    new Position(positionX + x, positionY + row),
                    new Size(width, 1),
                    text);
                x += width;
            }
        }
    }

    /// <summary>
    /// The entry under a point of the list, in the current layout. In Brief it is the cell's entry, which may be
    /// past the last entry; in Long it is the row's entry.
    /// </summary>
    private int IndexAtListPoint(int lx, int row)
    {
        var model = ContentModel!;
        var columns = ScrollableModel.ColumnCountOf(model);
        if (columns <= 1)
        {
            return (int)(model.ScrollPosition.Y + row);
        }

        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        var cellWidth = Math.Max(1, innerWidth / columns);
        var column = Math.Min((lx - 1) / cellWidth, columns - 1);
        var firstLine = (int)model.ScrollPosition.Y / columns;
        return (firstLine + row) * columns + column;
    }

    /// <summary>A wheel notch scrolls one line of Brief: the cursor and the view move together.</summary>
    private void ScrollByWheelLines(int wheelDelta, int columns, int itemCount)
    {
        var model = ContentModel!;
        var step = wheelDelta * columns;
        var targetCursor = Math.Clamp((int)model.CursorPosition.Y - step, 0, itemCount - 1);
        var lines = (itemCount + columns - 1) / columns;
        var viewHeight = Math.Max(0, (int)model.ViewSize.Height);
        var maxScroll = Math.Max(0, lines - viewHeight) * columns;
        var targetScroll = Math.Clamp((int)model.ScrollPosition.Y - step, 0, maxScroll);

        model.ScrollPosition = new Position(model.ScrollPosition.X, targetScroll);
        model.CursorPosition = new Position(model.CursorPosition.X, targetCursor);
        ScrollableModel.ScrollLinesToVisible(model);
        model.Update();
    }

    internal static void PaintMarked(ConxelString row, bool isCursor)
    {
        var color = isCursor ? Color.DarkRed : Color.Yellow;
        for (var i = 0; i < row.Count; i++)
        {
            var cell = row.String[i];
            cell.ForegroundColor = color;
            cell.IsBold = true;
            row.String[i] = cell;
        }
    }

    private void DecorateRow(
        IContentModel contentModel,
        IEntry? entry,
        ConxelString row,
        bool isCursor,
        ColorScheme colorScheme,
        VisualState visualState)
    {
        foreach (var lens in _contentLenses)
        {
            lens.DecorateRow(contentModel, entry, row, isCursor, colorScheme, visualState);
        }
    }

    public override void OnHandleTabForward()
    {
        var parentPanel = Parent?.Parent;
        if (parentPanel != null)
        {
            var focusableControls = parentPanel.Controls.Where(c => (c is FilePanel || c is TerminalWindow || c is IBottomBar || c is TerminalPanel) && c.IsVisible).ToList();
            var index = focusableControls.IndexOf(Parent!);
            var nextIndex = (index + 1) % focusableControls.Count;
            var nextPanel = focusableControls[nextIndex];
            if (nextPanel != null)
            {
                nextPanel?.SetFocus();
            }

            // Diagnostic: records every Tab decided on a panel, so a Tab that does not move focus can be traced.
            _focusLogger?.Information("Tab from panel {Panel} (index {Index} of {Count}) moved focus to {Next}, focused now {Focused}",
                Name, index, focusableControls.Count, nextPanel?.Name, nextPanel?.IsFocused);
        }
    }

    public override void OnHandleTabBackward()
    {
        var parentPanel = Parent?.Parent;
        if (parentPanel != null)
        {
            var focusableControls = parentPanel.Controls.Where(c => (c is FilePanel || c is TerminalWindow || c is IBottomBar || c is TerminalPanel) && c.IsVisible).ToList();
            var index = focusableControls.IndexOf(Parent!);
            var nextIndex = (index - 1 + focusableControls.Count) % focusableControls.Count;
            var nextPanel = focusableControls[nextIndex];
            nextPanel?.SetFocus();
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (ContentModel is null)
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }

        var hasAction = mouseEvent.WheelDelta != 0
            || mouseEvent.LeftClicked
            || mouseEvent.RightClicked;
        if (!hasAction || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }

        var lx = (int)mouseEvent.Position.X - (int)AbsolutePosition.X;
        var ly = (int)mouseEvent.Position.Y - (int)AbsolutePosition.Y;

        if (IsInfoListing)
        {
            // Info shows another panel's entry: a click or the wheel here changes nothing, and the hidden cursor stays put.
            SetFocus();
            return true;
        }

        if (mouseEvent.WheelDelta != 0)
        {
            SetFocus();
            ScrollByWheelDelta(mouseEvent.WheelDelta);
            StateHasChanged();
            return true;
        }

        SetFocus();

        if (IsScrollBarHit(lx, ly))
        {
            await HandleScrollBarClickAsync(lx, ly);
            StateHasChanged();
            return true;
        }

        if (IsListHit(lx, ly))
        {
            var row = ly - 1;
            var filteredCount = ContentModel.FilteredEntries.Count;
            var openEntry = false;
            if (filteredCount > 0)
            {
                var index = IndexAtListPoint(lx, row);
                // In Brief a click on an empty cell selects nothing; Long clamps to the last row.
                var isBriefEmptyCell = ScrollableModel.ColumnCountOf(ContentModel) > 1 && index >= filteredCount;
                if (!isBriefEmptyCell)
                {
                    index = Math.Clamp(index, 0, filteredCount - 1);
                    openEntry = mouseEvent.LeftClicked && IsDoubleClick(index);
                    ContentModel.CursorPosition.Y = (uint)index;
                    ContentModel.ScrollToVisible();
                    ContentModel.Update();
                }
            }

            StateHasChanged();

            if (mouseEvent.RightClicked && filteredCount > 0)
            {
                // The row is under the cursor now, so every command the menu offers acts on it.
                await ShowContextMenuAsync(mouseEvent.Position);
                return true;
            }

            if (openEntry)
            {
                // A second click on the same row opens it — exactly what Enter does on that row,
                // so a folder is entered, an archive opened, a file executed.
                await HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));
            }

            return true;
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    /// <summary>
    /// The right-click menu: what the panel can do with the row under the cursor, as a list that opens
    /// at the pointer. Choosing a row runs the command after the menu has closed and handed focus
    /// back, so the command finds the panel focused as it would for its key.
    /// </summary>
    internal async Task ShowContextMenuAsync(Position position)
    {
        if (_popoverService is null)
        {
            return;
        }

        var items = FileContextMenu.Build(
            ContentModel,
            Commands.AsSnapshot(),
            _fileAssociations,
            () => HandleKeyEventAsync(new KeyEvent((char)13, ConsoleKey.Enter, false, false, false)));
        if (items.Count == 0)
        {
            return;
        }

        // Not this control's own ContextMenu: its entries depend on the row, and Shift+F10 is the user menu.
        var menu = new iConsole.Controls.ContextMenu(_popoverService, ThemeService);
        foreach (var item in items)
        {
            menu.Items.Add(item);
        }

        await menu.OpenAtAsync(this, position);
    }

    /// <summary>
    /// Opens the menu from the keyboard, at the row under the cursor — the Menu key, the palette and the Edit menu
    /// come here. Does nothing without a row.
    /// </summary>
    internal Task ShowContextMenuAtCursorAsync() => ShowContextMenuAsync(CursorRowPoint());

    /// <summary>
    /// The screen cell just inside the cursor row's name, in the current layout: where a menu opened by a key
    /// should appear, as a click on that row would have put it.
    /// </summary>
    internal Position CursorRowPoint()
    {
        var model = ContentModel;
        if (model is null)
        {
            return new Position(AbsolutePosition.X + 1, AbsolutePosition.Y + 1);
        }

        var columns = ScrollableModel.ColumnCountOf(model);
        var cursor = (int)model.CursorPosition.Y;
        var scroll = (int)model.ScrollPosition.Y;
        if (columns <= 1)
        {
            var row = Math.Max(0, cursor - scroll);
            return new Position(AbsolutePosition.X + 1, AbsolutePosition.Y + 1 + row);
        }

        var innerWidth = Math.Max(0, (int)ViewSize.Width - 2);
        var cellWidth = Math.Max(1, innerWidth / columns);
        var line = Math.Max(0, cursor / columns - scroll / columns);
        return new Position(AbsolutePosition.X + 1 + cursor % columns * cellWidth, AbsolutePosition.Y + 1 + line);
    }

    /// <summary>Two clicks on one row within this long are a double-click.</summary>
    internal static readonly TimeSpan DoubleClickInterval = TimeSpan.FromMilliseconds(500);

    /// <summary>Clock for double-click detection, in milliseconds; replaceable so a test need not race it.</summary>
    internal Func<long> TickSource { get; set; } = () => Environment.TickCount64;

    private long _lastClickTick = long.MinValue;
    private int _lastClickIndex = -1;

    private bool IsDoubleClick(int index)
    {
        var now = TickSource();
        var isDouble = index == _lastClickIndex
            && _lastClickTick != long.MinValue
            && now - _lastClickTick <= (long)DoubleClickInterval.TotalMilliseconds;

        // A double-click consumes both clicks, so a third click starts a new pair rather than
        // opening the entry that was just opened a second time.
        _lastClickTick = isDouble ? long.MinValue : now;
        _lastClickIndex = isDouble ? -1 : index;
        return isDouble;
    }

    private void ScrollByWheelDelta(int wheelDelta)
    {
        if (ContentModel is null || wheelDelta == 0)
        {
            return;
        }

        var itemCount = ContentModel.FilteredEntries.Count;
        if (itemCount <= 0)
        {
            ContentModel.ScrollPosition = new Position(0, 0);
            ContentModel.CursorPosition = new Position(0, 0);
            ContentModel.Update();
            return;
        }

        var columns = ScrollableModel.ColumnCountOf(ContentModel);
        if (columns > 1)
        {
            ScrollByWheelLines(wheelDelta, columns, itemCount);
            return;
        }

        var maxIndex = itemCount - 1;
        var targetCursor = Math.Clamp(
            (int)ContentModel.CursorPosition.Y - wheelDelta,
            0,
            maxIndex);

        var viewHeight = Math.Max(1, (int)ContentModel.ViewSize.Height);
        var targetScroll = (int)ContentModel.ScrollPosition.Y;
        if (targetCursor < targetScroll)
        {
            targetScroll = targetCursor;
        }
        else if (targetCursor > targetScroll + viewHeight - 1)
        {
            targetScroll = targetCursor - viewHeight + 1;
        }

        targetScroll = Math.Clamp(targetScroll, 0, Math.Max(0, itemCount - viewHeight));

        ContentModel.ScrollPosition = new Position(ContentModel.ScrollPosition.X, targetScroll);
        ContentModel.CursorPosition = new Position(ContentModel.CursorPosition.X, targetCursor);
        ContentModel.Update();
    }

    private bool IsScrollBarHit(int lx, int ly) =>
        lx == (int)ViewSize.Width - 1
        && ly >= 1
        && ly <= (int)ViewSize.Height - 2;

    private bool IsListHit(int lx, int ly) =>
        lx >= 1
        && lx <= (int)ViewSize.Width - 2
        && ly >= 1
        && ly <= (int)ViewSize.Height - 2;

    private async Task HandleScrollBarClickAsync(int lx, int ly)
    {
        _ = lx;
        var sbH = (int)ViewSize.Height - 2;
        if (sbH < 1 || ContentModel is null)
        {
            return;
        }

        var sy = ly - 1;
        if (sy < 0 || sy >= sbH)
        {
            return;
        }

        if (sbH < 3)
        {
            await new ScrollDownCommand(ContentModel).RunAsync(null);
            return;
        }

        if (sy == 0)
        {
            await new ScrollUpCommand(ContentModel).RunAsync(null);
            return;
        }

        if (sy == sbH - 1)
        {
            await new ScrollDownCommand(ContentModel).RunAsync(null);
            return;
        }

        var trackH = sbH - 2;
        if (trackH <= 0)
        {
            return;
        }

        var rel = (sy - 1) / (double)trackH;
        var max = Math.Max(0, (int)ContentModel.ScrollableSize.Height - 1);
        var target = (int)Math.Round(rel * max);
        target = Math.Clamp(target, 0, max);
        ContentModel.CursorPosition.Y = (uint)target;
        ContentModel.ScrollToVisible();
        ContentModel.Update();
    }

    /// <summary>The <see cref="Content"/> this panel is shown in, or null in a test that built the panel alone.</summary>
    private Content? FindContent()
    {
        IControl? control = Parent;
        while (control is not null && control is not Content)
        {
            control = control.Parent;
        }

        return control as Content;
    }

    private bool IsCommandLineVisible() => FindContent()?.IsCommandLineVisible ?? false;

    /// <summary>
    /// Opens the terminal dialog on the command a panel has just started. A fresh dialog each time, as the other
    /// dialog commands get one: the instance this panel was built with would keep the language it had at start-up.
    /// </summary>
    private Task ShowTerminalDialogAsync()
    {
        var dialog = DialogRefresh.Services?.GetService<TerminalDialog>() ?? _terminalDialog;
        return dialog is null ? Task.CompletedTask : ShowDialogAsync(dialog);
    }

    /// <summary>The keys that still work while Info is on: navigation without modifiers, Tab, F1, F10, the Brief toggle and the menu hot keys.</summary>
    private static bool IsInfoPassThroughKey(KeyEvent keyEvent)
    {
        if (keyEvent.ConsoleKey is ConsoleKey.Tab or ConsoleKey.F1 or ConsoleKey.F10)
        {
            return true;
        }

        // The Brief toggle (Alt+Shift+F11) and the menus' Ctrl+letter hot keys: the menus take no action on the hidden cursor
        // themselves, and what they run is the user's own choice.
        if (keyEvent.Alt && keyEvent.Shift && !keyEvent.Control && keyEvent.ConsoleKey == ConsoleKey.F11)
        {
            return true;
        }

        var unmodified = !keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt;
        if (unmodified && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.LeftArrow or ConsoleKey.RightArrow
            or ConsoleKey.Home or ConsoleKey.End or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return true;
        }

        return keyEvent.Control && !keyEvent.Shift && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.F or ConsoleKey.E or ConsoleKey.N or ConsoleKey.T or ConsoleKey.H;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Info shows another panel's entry, so keys that would act on this panel's hidden cursor are swallowed here.
        // Tab, the menus and the navigation keys still work, and Esc gives the list back.
        if (IsInfoListing)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
            {
                ListingMode = PanelListingMode.Full;
                ApplyListingLayout();
                StateHasChanged();
                return true;
            }

            // Only keys that move the hidden cursor, switch panels, toggle Brief or open a menu pass. Everything else would
            // act on the hidden entry or its marks: Shift+arrows, Space, Insert, Ctrl+Space, F3 to F8, '*', '+', '-', Alt+letter.
            if (!IsInfoPassThroughKey(keyEvent))
            {
                return true;
            }
        }

        // Alt+P / Alt+N walk the command history, as in mc, where Alt+letter is not a search
        // either. They come before the search below, so a search cannot be started with P or N
        // (any other letter, or a search already running, is unaffected).
        if (keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift
            && keyEvent.ConsoleKey is ConsoleKey.P or ConsoleKey.N
            && ContentModel is not null && ContentModel.Filter is null)
        {
            var handled = keyEvent.ConsoleKey == ConsoleKey.P
                ? _terminalModel.RecallPrevious()
                : _terminalModel.RecallNext();
            if (handled)
            {
                FindContent()?.RevealCommandLine();
                return true;
            }
        }

        // ALT + printable character starts a new search (first key requires ALT).
        if (ContentModel is not null && ContentModel.Filter is null
            && keyEvent.Alt && IsFilterCharacter(keyEvent))
        {
            UpdateFilter(_ => string.Empty + keyEvent.KeyChar);
            return true;
        }

        // While a search is active subsequent printable keys extend the pattern (no ALT required).
        if (ContentModel?.Filter is not null && !keyEvent.Alt
            && IsFilterCharacter(keyEvent))
        {
            UpdateFilter(filter => (filter ?? string.Empty) + keyEvent.KeyChar);
            return true;
        }

        if (ContentModel?.Filter is not null && keyEvent.ConsoleKey == ConsoleKey.Backspace)
        {
            UpdateFilter(filter => string.IsNullOrEmpty(filter) ? null : filter[..^1]);
            return true;
        }

        if (ContentModel?.Filter is not null && keyEvent.ConsoleKey == ConsoleKey.Escape)
        {
            UpdateFilter(_ => null);
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    private static bool IsFilterCharacter(KeyEvent keyEvent) =>
        keyEvent.ConsoleKey != 0
        && (keyEvent.ConsoleKey < ConsoleKey.F1 || keyEvent.ConsoleKey > ConsoleKey.F12)
        && !char.IsControl(keyEvent.KeyChar);

    private void UpdateFilter(Func<string?, string?> updateFilter)
    {
        ArgumentNullException.ThrowIfNull(ContentModel);

        var contentModel = ContentModel;
        var filterableContentModel = contentModel as ContentModelBase;

        if (filterableContentModel is not null)
        {
            filterableContentModel.RememberFocusedEntry();
            filterableContentModel.RememberFilterRestoreEntry();
        }

        contentModel.Filter = updateFilter(contentModel.Filter);

        if (filterableContentModel is not null)
        {
            if (contentModel.Filter is not null)
            {
                var firstMatchingIndex = filterableContentModel.GetFirstMatchingIndex();
                if (firstMatchingIndex >= 0)
                {
                    contentModel.CursorPosition.Y = firstMatchingIndex;
                    contentModel.ScrollToVisible();
                }
            }
            else
            {
                filterableContentModel.RestoreFocusedEntry();
            }
        }
        else if (contentModel.Filter is not null)
        {
            contentModel.ScrollPosition.Y = 0;
            contentModel.CursorPosition.Y = 0;
            contentModel.ScrollToVisible();
        }

        contentModel.Update();
        StateHasChanged();
    }

    public async Task ChangeModelAsync(string name)
    {
        // The old model outlives this browser's interest in it; left subscribed, every change to it
        // kept repainting this panel. OnInitializeAsync below subscribes to the new one.
        if (ContentModel is not null)
        {
            ContentModel.PropertyChanged -= OnContentModelChanged;
        }

        ContentModel = ContentModelService.ContentModels.SingleOrDefault(m => m.Name == name);
        if (ContentModel is ContentModelPreview)
        {
            // The Preview panel offers no listing mode; a panel that becomes Preview goes back to Full.
            ListingMode = PanelListingMode.Full;
        }

        ApplyListingLayout();
        Commands.Clear();
        await OnInitializeAsync();
    }
}

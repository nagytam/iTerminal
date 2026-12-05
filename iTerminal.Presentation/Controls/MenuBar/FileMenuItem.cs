using iConsole.Commands;
using iConsole.Controls;
using iConsole.Dialogs;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Extensions;

namespace iTerminal.Presentation.Controls.MenuBar;

public class FileMenuItem : MenuItem
{
    public FileMenuItem(
        IContentModelService contentModelService,
        FileViewerDialog fileViewerDialog,
        TextFileEditorDialog textFileEditorDialog,
        CreateFolderDialog createFolderDialog,
        CreateFileDialog createFileDialog,
        RenameDialog renameDialog,
        IThemeService themeService,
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
        iTerminal.Application.Services.FileAssociations.FileAssociationRunner? fileAssociations = null,
        Func<OpenWithDialog>? openWithDialogFactory = null,
        CreateLinkDialog? createLinkDialog = null,
        PropertiesDialog? propertiesDialog = null,
        ChecksumDialog? checksumDialog = null,
        iTerminal.Application.Services.FileSystemResolver? fileSystemResolver = null,
        SecureWipeDialog? secureWipeDialog = null,
        SignatureDialog? signatureDialog = null,
        iTerminal.Application.Services.Defender.IMalwareScanService? malwareScanService = null,
        INotificationService? notificationService = null,
        EditLinkDialog? editLinkDialog = null,
        PrintDialog? printDialog = null,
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
        iConsole.Tasks.TaskManager? taskManager = null,
        iConsole.Services.IPromptService? promptService = null,
        iConsole.Viewers.FileViewerRegistry? fileViewers = null,
        iConsole.Viewers.FileEditorRegistry? fileEditors = null)
    : base("File", null, [], themeService)
    {
        HotKeyChar = 'F';

        AddMenuItem(new MenuItem("View\tF3",   new ViewFileDialogCommand(fileViewerDialog, contentModelService, solutionDialogFactory, musicFileViewerDialog, videoFileViewerDialog, imageFileViewerDialog, xmlViewerDialog, jsonViewerDialog, csvViewerDialog, webBrowserDialog, hdfViewerDialog: hdfViewerDialog, executableAnalysisDialog: executableAnalysisDialog, xpsViewerDialog: xpsViewerDialog, certificateViewerDialog: certificateViewerDialog, harViewerDialog: harViewerDialog, parquetViewerDialog: parquetViewerDialog, markdownViewerDialog: markdownViewerDialog, yamlViewerDialog: yamlViewerDialog, tomlViewerDialog: tomlViewerDialog, dbfViewerDialog: dbfViewerDialog, fileViewers: fileViewers), [], themeService));
        AddMenuItem(new MenuItem("Quick View\tCtrl+F3", new iTerminal.Presentation.Commands.Drives.TogglePreviewCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Edit\tF4",   new EditTextFileDialogCommand(textFileEditorDialog, contentModelService, fileAssociations, fileEditors), [], themeService));
        if (openWithDialogFactory is not null)
        {
            AddMenuItem(new MenuItem("Open With…\tShift+F3", new OpenWithDialogCommand(openWithDialogFactory(), contentModelService, iTerminal.Application.Services.FileAssociations.FileAssociationKind.Open), [], themeService));
            AddMenuItem(new MenuItem("Edit With…\tCtrl+F4", new OpenWithDialogCommand(openWithDialogFactory(), contentModelService, iTerminal.Application.Services.FileAssociations.FileAssociationKind.Edit, textFileEditorDialog), [], themeService));
        }
        AddMenuItem(new MenuItem("Find Files\tF7", new FindFilesDialogCommand(findFilesDialog!), [], themeService));
        AddMenuItem(new MenuItem("Find Large Files", new FindLargeFilesCommand(findFilesDialog!), [], themeService));
        AddMenuItem(new MenuItem("Find Old Files", new FindOldFilesCommand(findFilesDialog!), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Create Folder\tShift+F7", new CreateFolderDialogCommand(createFolderDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Create File\tShift+F4", new CreateFileDialogCommand(createFileDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Rename\tF6", new RenameDialogCommand(renameDialog, contentModelService), [], themeService));
        if (createLinkDialog is not null)
        {
            AddMenuItem(new MenuItem("Create Link\tCtrl+L", new CreateLinkDialogCommand(createLinkDialog, contentModelService), [], themeService));
        }
        if (editLinkDialog is not null)
        {
            AddMenuItem(new MenuItem("Edit Link\tCtrl+Shift+L", new EditLinkDialogCommand(editLinkDialog, contentModelService), [], themeService));
        }
        if (compressDialog is not null)
        {
            AddMenuItem(new MenuItem("Compress\tAlt+F5", new CompressDialogCommand(compressDialog, contentModelService), [], themeService));
        }
        if (extractDialog is not null)
        {
            AddMenuItem(new MenuItem("Extract\tShift+F5", new ExtractDialogCommand(extractDialog, contentModelService), [], themeService));
        }
        if (checksumDialog is not null)
        {
            AddMenuItem(new MenuItem("Checksums\tShift+F12", new ChecksumDialogCommand(checksumDialog, contentModelService, fileSystemResolver), [], themeService));
        }
        if (hashManifestDialog is not null)
        {
            AddMenuItem(new MenuItem(UiText.Get("Menu.HashManifestItem", "Hash Manifest…") + "\tShift+Alt+F3", new HashManifestDialogCommand(hashManifestDialog, contentModelService, fileSystemResolver), [], themeService));
        }
        if (signatureDialog is not null)
        {
            AddMenuItem(new MenuItem("Signatures\tCtrl+Shift+F7", new SignatureDialogCommand(signatureDialog, contentModelService), [], themeService));
        }
        if (printDialog is not null)
        {
            AddMenuItem(new MenuItem(UiText.Get("Menu.PrintItem", "Print…") + "\tCtrl+P", new PrintDialogCommand(printDialog, contentModelService), [], themeService));
        }
        if (secureWipeDialog is not null)
        {
            AddMenuItem(new MenuItem("Secure Wipe\tCtrl+Shift+F8", new SecureWipeDialogCommand(secureWipeDialog, contentModelService), [], themeService));
        }
        if (fileEncryptionDialog is not null)
        {
            AddMenuItem(new MenuItem(UiText.Get("Menu.EncryptFiles", "Encrypt / Decrypt…") + "\tCtrl+Shift+E", new FileEncryptionDialogCommand(fileEncryptionDialog, contentModelService), [], themeService));
        }
        if (malwareScanService is { IsAvailable: true })
        {
            AddMenuItem(new MenuItem("Scan with Microsoft Defender", new ScanWithDefenderCommand(contentModelService, malwareScanService, notificationService), [], themeService));
        }
        if (streamsDialog is not null)
        {
            AddMenuItem(new MenuItem(UiText.Get("Menu.StreamsItem", "Streams and Attributes…"), new StreamsDialogCommand(streamsDialog, contentModelService), [], themeService));
        }
        if (propertiesDialog is not null)
        {
            AddMenuItem(new MenuItem("Properties\tCtrl+F12", new PropertiesDialogCommand(propertiesDialog, contentModelService), [], themeService));
        }
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Quit\tF10",  new iTerminal.Presentation.Commands.QuitWithConfirmationCommand(taskManager, promptService), [], themeService));
    }
}


using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Dialogs;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Controls.Lenses;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using Serilog;

namespace iTerminal.Presentation.Factories;

public class FilePanelFactory(IDialogCommandFactory dialogCommands, TaskManager taskManager, IContentModelService contentModelService, TerminalModel terminalModel, IMemoryCacheService memoryCacheService, ISettingsService settingsService, ILogger logger, IThemeService themeService, FileViewerDialog? fileViewerDialog = null, TextFileEditorDialog? textFileEditorDialog = null, HelpDialog? helpDialog = null, iTerminal.Application.Extensions.ISolutionDialogFactory? solutionDialogFactory = null, IEnumerable<IContentLens>? contentLenses = null, iTerminal.Application.Services.FileAssociations.FileAssociationRunner? fileAssociations = null, FileSystemResolver? fileSystemResolver = null, Services.Clipboard.FileClipboardOperations? clipboardOperations = null, iTerminal.Application.Services.Defender.IMalwareScanService? malwareScanService = null, INotificationService? notificationService = null, iTerminal.Application.Services.Git.IGitService? gitService = null, iTerminal.Application.Services.RenameUndoService? renameUndoService = null, iConsole.Viewers.FileViewerRegistry? fileViewers = null, iConsole.Viewers.FileEditorRegistry? fileEditors = null, iTerminal.Application.Services.Evidence.IEvidenceNotebookService? evidenceNotebookService = null, iConsole.Services.IPromptService? promptService = null, iConsole.Services.ITextClipboardService? textClipboard = null, iTerminal.Application.Media.Speech.IMicrophoneCaptureFactory? microphoneCaptureFactory = null, iConsole.Services.IPopoverService? popoverService = null)
{
    private TaskManager _taskManager { get; set; } = taskManager;

    public FilePanel Create(string name)
    {
        var contentBrowser = new ContentBrowser(dialogCommands, name, contentModelService, terminalModel, _taskManager, themeService, textFileEditorDialog: textFileEditorDialog, helpDialog: helpDialog, fileViewerDialog: fileViewerDialog, fileViewers: fileViewers, fileEditors: fileEditors, evidenceNotebookService: evidenceNotebookService, evidenceSettingsService: settingsService, promptService: promptService, textClipboard: textClipboard, microphoneCaptureFactory: microphoneCaptureFactory, popoverService: popoverService, focusLogger: logger, solutionDialogFactory: solutionDialogFactory, contentLenses: contentLenses, fileAssociations: fileAssociations, fileSystemResolver: fileSystemResolver, clipboardOperations: clipboardOperations, renameUndoService: renameUndoService, malwareScanService: malwareScanService, notificationService: notificationService, gitService: gitService);
        contentModelService.AddContentBrowser(name, contentBrowser);
        return new FilePanel(
            name,
            contentBrowser,
            new ItemInformation(contentModelService, _taskManager, memoryCacheService, themeService, logger),
            contentModelService,
            settingsService,
            themeService);
    }
}

using iTerminal.Presentation.Services.DialogCommands;
﻿using iConsole.Commands;
using iConsole.Controls;
using iConsole.Dialogs;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Extensions;

namespace iTerminal.Presentation.Controls.MenuBar;

public class FileMenuItem : MenuItem
{
    public FileMenuItem(IDialogCommandScope dialogs, IContentModelService contentModelService, FileViewerDialog fileViewerDialog, TextFileEditorDialog textFileEditorDialog, IThemeService themeService, ISolutionDialogFactory? solutionDialogFactory = null, iTerminal.Application.Services.FileAssociations.FileAssociationRunner? fileAssociations = null, iTerminal.Application.Services.FileSystemResolver? fileSystemResolver = null, iTerminal.Application.Services.Defender.IMalwareScanService? malwareScanService = null, INotificationService? notificationService = null, iConsole.Tasks.TaskManager? taskManager = null, iConsole.Services.IPromptService? promptService = null, iConsole.Viewers.FileViewerRegistry? fileViewers = null, iConsole.Viewers.FileEditorRegistry? fileEditors = null)
    : base("File", null, [], themeService)
    {
        HotKeyChar = 'F';

        AddMenuItem(new MenuItem("View\tF3",   dialogs.Command(DialogCommandKind.ViewFileDialog, fileViewerDialog, contentModelService, solutionDialogFactory, fileViewers), [], themeService));
        AddMenuItem(new MenuItem("Quick View\tCtrl+F3", new iTerminal.Presentation.Commands.Drives.TogglePreviewCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Edit\tF4",   new EditTextFileDialogCommand(textFileEditorDialog, contentModelService, fileAssociations, fileEditors), [], themeService));
        if (dialogs.Supports(DialogCommandKind.OpenWithDialog))
        {
            AddMenuItem(new MenuItem("Open With…\tShift+F3", dialogs.Command(DialogCommandKind.OpenWithDialog, contentModelService, iTerminal.Application.Services.FileAssociations.FileAssociationKind.Open), [], themeService));
            AddMenuItem(new MenuItem("Edit With…\tCtrl+F4", dialogs.Command(DialogCommandKind.OpenWithDialog, contentModelService, iTerminal.Application.Services.FileAssociations.FileAssociationKind.Edit, textFileEditorDialog), [], themeService));
        }
        AddMenuItem(new MenuItem("Find Files\tF7", dialogs.Command(DialogCommandKind.FindFilesDialog), [], themeService));
        AddMenuItem(new MenuItem("Find Large Files", dialogs.Command(DialogCommandKind.FindLargeFiles), [], themeService));
        AddMenuItem(new MenuItem("Find Old Files", dialogs.Command(DialogCommandKind.FindOldFiles), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Create Folder\tShift+F7", dialogs.Command(DialogCommandKind.CreateFolderDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Create File\tShift+F4", dialogs.Command(DialogCommandKind.CreateFileDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Rename\tF6", dialogs.Command(DialogCommandKind.RenameDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Create Link\tCtrl+L", dialogs.Command(DialogCommandKind.CreateLinkDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Edit Link\tCtrl+Shift+L", dialogs.Command(DialogCommandKind.EditLinkDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Compress\tAlt+F5", dialogs.Command(DialogCommandKind.CompressDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Extract\tShift+F5", dialogs.Command(DialogCommandKind.ExtractDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Checksums\tShift+F12", dialogs.Command(DialogCommandKind.ChecksumDialog, contentModelService, fileSystemResolver), [], themeService));
        AddMenuItem(new MenuItem(UiText.Get("Menu.HashManifestItem", "Hash Manifest…") + "\tShift+Alt+F3", dialogs.Command(DialogCommandKind.HashManifestDialog, contentModelService, fileSystemResolver), [], themeService));
        AddMenuItem(new MenuItem("Signatures\tCtrl+Shift+F7", dialogs.Command(DialogCommandKind.SignatureDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem(UiText.Get("Menu.PrintItem", "Print…") + "\tCtrl+P", dialogs.Command(DialogCommandKind.PrintDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Secure Wipe\tCtrl+Shift+F8", dialogs.Command(DialogCommandKind.SecureWipeDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem(UiText.Get("Menu.EncryptFiles", "Encrypt / Decrypt…") + "\tCtrl+Shift+E", dialogs.Command(DialogCommandKind.FileEncryptionDialog, contentModelService), [], themeService));
        if (malwareScanService is { IsAvailable: true })
        {
            AddMenuItem(new MenuItem("Scan with Microsoft Defender", new ScanWithDefenderCommand(contentModelService, malwareScanService, notificationService), [], themeService));
        }
        AddMenuItem(new MenuItem(UiText.Get("Menu.StreamsItem", "Streams and Attributes…"), dialogs.Command(DialogCommandKind.StreamsDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Properties\tCtrl+F12", dialogs.Command(DialogCommandKind.PropertiesDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Quit\tF10",  new iTerminal.Presentation.Commands.QuitWithConfirmationCommand(taskManager, promptService), [], themeService));
    }
}


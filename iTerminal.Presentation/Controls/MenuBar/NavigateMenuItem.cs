using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Controls;
using iConsole.Dialogs;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Remote;

namespace iTerminal.Presentation.Controls.MenuBar;

public class NavigateMenuItem : MenuItem
{
    public NavigateMenuItem(IDialogCommandScope dialogs, IContentModelService contentModelService, FolderHistoryService folderHistoryService, DriveInfoModel driveInfoModel, FolderIndexModel folderIndexModel, IBeepService beepService, IDateTimeProviderService dateTimeProviderService, ISettingsService settingsService, IFrequentExecutionGuardService frequentExecutionGuardService, INetworkDiscoveryService networkDiscoveryService, INetworkProfileService networkProfileService, IRemoteConnectionService remoteConnectionService, IPasswordManager passwordManager, IPromptService promptService, Content content, IThemeService themeService, HelpDialog? helpDialog = null, InteractiveShellCommand? shellCommand = null)
        : base("Navigate", null, [], themeService)
    {
        HotKeyChar = 'N';

        var folderSelectorCommand = dialogs.Command(DialogCommandKind.FolderSelectorDialog, 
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

        AddMenuItem(new MenuItem("Go To Folder\tCtrl+F1",  folderSelectorCommand, [], themeService));
        AddMenuItem(new MenuItem("Switch Panels\tCtrl+U",  new SwitchPanelsCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Zoom Panel\tCtrl+Shift+Z", new iTerminal.Presentation.Commands.TogglePanelZoomCommand(content), [], themeService));
        AddMenuItem(new MenuItem("Same Folder in Other Panel\tCtrl+Shift+D", new iTerminal.Presentation.Commands.SameFolderInOtherPanelCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Show Hidden Files\tCtrl+Shift+S", new iTerminal.Presentation.Commands.ToggleHiddenFilesCommand(contentModelService, settingsService), [], themeService));
        AddMenuItem(new MenuItem("Sort By…\tShift+F11", dialogs.Command(DialogCommandKind.SortDialog, contentModelService), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        AddMenuItem(new MenuItem("Git History\tCtrl+F6", new iTerminal.Presentation.Commands.Drives.GitDriveCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("Recycle Bin\tCtrl+F8", new iTerminal.Presentation.Commands.Drives.RecycleDriveCommand(contentModelService), [], themeService));
        AddMenuItem(new MenuItem("-", null, [], themeService));
        if (shellCommand is not null)
        {
            AddMenuItem(new MenuItem("Shell\tCtrl+O", shellCommand, [], themeService));
        }
        AddMenuItem(new MenuItem("Command Log\tCtrl+Shift+O", new ToggleTerminalCommand(content), [], themeService));
    }
}

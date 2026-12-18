using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Archives;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Presentation.Xaml.Controls;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Screens;

/// <summary>
/// The menu of a panel row: Enter, the programs chosen for this type of file, and the screen's commands that can run on the row,
/// each with its key, in the original's order. Nothing here is a feature of its own.
/// </summary>
public sealed partial class MainScreen
{
    /// <summary>How many programs of each kind are listed by name; the "… with…" dialog has the rest.</summary>
    private const int MaxPrograms = 3;

    /// <summary>The context menu on the screen, or null; <see cref="ShowContextMenu"/> puts one there.</summary>
    private ContextMenuPopUp? _menu;

    /// <summary>The control that had the focus before the context menu opened; it gets the focus back when the menu closes.</summary>
    private IControl? _menuFocus;

    /// <summary>The entries for the row under the cursor; none on the ".." row or a music drive.</summary>
    public IReadOnlyList<ContextMenuItem> FileMenuItems()
    {
        var panel = ActiveSide == Models.PanelSide.Left ? LeftPanel : RightPanel;
        if (panel.CurrentEntry is not { Name: not ".." } entry
            || ViewModel.DriveOf(ActiveSide) is iTerminal.Presentation.Model.ContentModels.ContentModelMusicBase)
        {
            return [];
        }

        var items = new List<ContextMenuItem>();
        void Add(string title, string key, Func<Task> run) =>
            items.Add(new ContextMenuItem(title.Replace("&", "&&", StringComparison.Ordinal)) { Shortcut = key, Execute = run });
        void Command(ICommand command, string key, string english)
        {
            if (command.CanExecute())
            {
                Add(UiText.Get(key, english), command.KeyDisplayText, () => command.RunAsync(null));
            }
        }

        Add(UiText.Get("Ctx.Open", "Open"), "Enter", () => HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false)));
        var path = entry.Url is { } url ? FileAssociationRunner.LocalFilePath(url)
            : entry.IsFolder ? null : Path.Combine(ViewModel.FolderOf(ActiveSide), entry.Name);
        if (path is not null && Services.GetService<FileAssociationRunner>() is { } associations)
        {
            var name = Path.GetFileName(path);
            foreach (var (kind, key, english) in new[] { (FileAssociationKind.Open, "Ctx.OpenWith", "Open with {0}"), (FileAssociationKind.Edit, "Ctx.EditWith", "Edit with {0}") })
            {
                foreach (var program in associations.Associations.GetFor(name, kind).Take(MaxPrograms))
                {
                    Add(string.Format(UiText.Get(key, english), program.Name), string.Empty, () => associations.Start(program, path));
                }
            }
        }

        // In the order a person scans a menu: look at it, change it, move it, pack it, know about it. A command that would only
        // say it cannot act on this row is not offered, as in the original.
        var isFile = !entry.IsFolder;
        if (isFile)
        {
            Command(ViewFile, "Ctx.View", "View");
            Command(Edit, "Ctx.Edit", "Edit");
            Add(UiText.Title("Open with…"), OpenWith.KeyDisplayText, () => OpenWith.RunAsync(null));
            Add(UiText.Title("Edit with…"), EditWith.KeyDisplayText, () => EditWith.RunAsync(null));
            if (CanCompareFiles())
            {
                Command(DiffFiles, "Ctx.CompareFiles", "Compare files");
            }
        }
        Command(Copy, "Ctx.Copy", "Copy");
        Command(Move, "Ctx.Move", "Move");
        Command(Delete, "Ctx.Delete", "Delete");
        Command(Compress, "Ctx.Compress", "Compress");
        if (isFile && Services.GetService<IArchiveExtractionService>()?.IsArchive(entry.Name) == true)
        {
            Command(Extract, "Ctx.Extract", "Extract");
        }
        Command(CreateLink, "Ctx.CreateLink", "Create link");
        if (isFile)
        {
            Command(EditLink, "Ctx.EditLink", "Edit link");
            Command(Checksum, "Ctx.Checksums", "Checksums");
        }
        Command(Manifest, "Ctx.HashManifest", "Hash manifest");
        if (isFile)
        {
            Command(Signatures, "Ctx.Signatures", "Signatures");
            if (path is not null)
            {
                Command(Print, "Menu.Print", "Print");
            }
        }
        Command(Encrypt, "Ctx.EncryptDecrypt", "Encrypt / decrypt");
        Command(Wipe, "Ctx.SecureWipe", "Secure wipe");
        Command(Streams, "Ctx.StreamsAndAttributes", "Streams and attributes");
        Command(MalwareScan, "Ctx.ScanWithMicrosoftDefender", "Scan with Microsoft Defender");
        if (InWorkingTree(ViewModel.FolderOf(ActiveSide)))
        {
            Command(GitSync, "Menu.GitSync", "Git sync");
        }
        Command(Properties, "Ctx.Properties", "Properties");
        return items;
    }

    /// <summary>Two marked files, or a file under the cursor of each panel.</summary>
    private bool CanCompareFiles() =>
        ActivePanel.ViewModel.Entries.Count(row => row.IsMarked && !row.IsFolder) == 2
        || (LeftPanel.ViewModel.Current is { IsFolder: false } && RightPanel.ViewModel.Current is { IsFolder: false });

    private static bool InWorkingTree(string folder)
    {
        for (var directory = folder; !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
        {
            if (Directory.Exists(Path.Combine(directory, ".git")) || File.Exists(Path.Combine(directory, ".git")))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Opens the menu at <paramref name="at"/>, or at the row under the cursor.</summary>
    public Task ShowFileMenuAsync(Position? at = null)
    {
        var items = FileMenuItems();
        if (items.Count == 0)
        {
            return Task.CompletedTask;
        }

        var panel = ActiveSide == Models.PanelSide.Left ? LeftPanel : RightPanel;
        ShowContextMenu(items, at ?? panel.CursorRowPoint());
        return Task.CompletedTask;
    }

    /// <summary>
    /// Puts a context menu over the screen with its corner at <paramref name="point"/>, moved where it fits, and gives it the keyboard.
    /// A menu already open is taken off first.
    /// </summary>
    private void ShowContextMenu(IReadOnlyList<ContextMenuItem> items, Position point)
    {
        RemoveContextMenu();
        var menu = new ContextMenuPopUp(ThemeService, Services, new ContextMenuModel(items, ViewSize)) { Finished = FinishContextMenuAsync };
        _menuFocus = GetFocusedControl();
        menu.PlaceAt(point, ViewSize);
        menu.IsVisible = true;
        menu.IsShown = true;
        _menu = menu;
        AddControl(menu);
        // Adding a control does not lay it out or raise it: the menu is put above the panels here, as the date pop-up is.
        menu.OnInitializeZOrder();
        menu.OnInitializeLayout();
        menu.SetFocus();
    }

    /// <summary>Whether a context menu is on the screen.</summary>
    public bool IsContextMenuShown => _menu is { IsShown: true };

    /// <summary>Takes the menu off the screen and gives the focus back to where it was. The menu's entry runs after this.</summary>
    private void RemoveContextMenu()
    {
        if (_menu is not { IsShown: true } menu)
        {
            return;
        }

        menu.IsShown = false;
        menu.IsVisible = false;
        RemoveControl(menu);
        _menu = null;
        var focus = _menuFocus;
        _menuFocus = null;
        focus?.SetFocus();
        GetRootControl().Refresh(0);
    }

    /// <summary>A choice closes the menu first and then runs the entry, which may open a dialog; a dismissal just closes it.</summary>
    private async Task FinishContextMenuAsync(ContextMenuItem? item)
    {
        RemoveContextMenu();
        if (item?.Execute is { } execute)
        {
            await execute();
        }
    }
}

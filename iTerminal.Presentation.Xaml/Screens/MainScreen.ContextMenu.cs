using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Archives;
using iTerminal.Application.Services.FileAssociations;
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
    public async Task ShowFileMenuAsync(Position? at = null)
    {
        var items = FileMenuItems();
        if (items.Count == 0 || Services.GetService<IPopoverService>() is not { } popovers)
        {
            return;
        }

        var menu = new ContextMenu(popovers, ThemeService);
        foreach (var item in items)
        {
            menu.Items.Add(item);
        }
        var panel = ActiveSide == Models.PanelSide.Left ? LeftPanel : RightPanel;
        await menu.OpenAtAsync(panel, at ?? panel.CursorRowPoint());
    }
}

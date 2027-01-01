using iConsole.Commands;
using iConsole.Data;
using iConsole.Prompts;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>
/// The file operations of the function keys. A key handler returns within its budget, so the work and any prompt run on a
/// background task; a second key while one is running is ignored, so two operations never interleave.
/// </summary>
public abstract class FileCommand(MainScreen screen) : Command
{
    private int _running;

    protected MainScreen Screen => screen;

    protected IThemeService Theme => screen.Services.GetRequiredService<IThemeService>();

    /// <summary>The active row, or null when the panel is empty or the row is the "..".</summary>
    protected FileEntry? ActiveOperableEntry()
    {
        var entry = screen.ActivePanel.CurrentEntry;
        return entry is not null && ShellViewModel.IsOperable(entry) ? entry : null;
    }

    /// <summary>What an operation acts on: the marked rows of the active panel, or else the row under the cursor.</summary>
    protected IReadOnlyList<FileEntry> ActiveSelection()
    {
        var marked = screen.ActivePanel.ViewModel.MarkedRows();
        if (marked.Count > 0)
        {
            return marked;
        }
        return ActiveOperableEntry() is { } entry ? [entry] : [];
    }

    /// <summary>
    /// Whether the operation works on a panel that shows a drive (an archive, the memory drive, a phone). Most act on local paths, and on
    /// a drive say so instead; copy and move go through the drive, and the system dialogs do not look at the panel.
    /// </summary>
    protected virtual bool WorksOnDrives => false;

    /// <summary>Opens the operation's dialog, on the UI thread: a dialog changes the control tree. Nothing opens while one is running.</summary>
    public override Task ExecuteAsync(object? args)
    {
        if (!WorksOnDrives && screen.RefuseOnDrive(Title))
        {
            return Task.CompletedTask;
        }
        return Volatile.Read(ref _running) == 0 ? OpenAsync() : Task.CompletedTask;
    }

    /// <summary>Asks for what the operation needs; its dialog's Enter calls <see cref="Begin"/>.</summary>
    protected abstract Task OpenAsync();

    /// <summary>Runs the operation off the key handler; a second one while it runs is dropped, so two never interleave. False when it was dropped.</summary>
    protected bool Begin(Func<Task> work, string title)
    {
        if (Interlocked.Exchange(ref _running, 1) != 0)
        {
            return false;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                await Screen.RunReportingAsync(work, title);
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        });
        return true;
    }
}

/// <summary>F5 and F6: the transfer dialog on the active row, then the copy or move into the folder it names.</summary>
public abstract class TransferCommand(MainScreen screen, bool move) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => move ? "Move" : "Copy";

    protected override async Task OpenAsync()
    {
        var entries = ActiveSelection();
        if (entries.Count == 0)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var folderTo = Screen.ViewModel.TargetOf(side);
        var one = entries.Count == 1;
        var settings = Screen.Services.GetService<iTerminal.Application.Services.ISettingsService>();
        // One row's box holds the whole path it gets there, so a new name can be typed; several rows' the folder they go into.
        var model = new TransferModel(Title, ShellViewModel.Describe(entries), one ? TransferModel.Under(folderTo, entries[0].Name) : folderTo,
            [.. entries.Select(entry => entry.Name)])
        {
            SourceFolder = Screen.ViewModel.FolderOf(side),
            IsFolderRow = one && entries[0].IsFolder,
            Verify = settings?.GetAsBool(iTerminal.Domain.Data.Settings.TransferVerifyAfterCopy) ?? false,
        };
        await Screen.ShowDialogAsync(new Dialogs.TransferDialog(Theme, Screen.Services, model, Screen.ViewModel.FolderOf(side),
            (folder, newName, overwrite) =>
            {
                var verify = model.Verify;
                settings?.Set(iTerminal.Domain.Data.Settings.TransferVerifyAfterCopy, verify.ToString());
                var progress = new TransferProgressModel(Title, move ? "Moving" : "Copying");
                if (Begin(async () =>
                    {
                        try
                        {
                            await Screen.ViewModel.TransferAsync(side, entries, folder, overwrite, move, newName, verify, progress);
                        }
                        finally
                        {
                            progress?.Finish();
                        }
                    }, Title) && progress is not null)
                {
                    // The dialog that asked is still closing; the window opens from the screen's next idle pass.
                    Screen.ShowTransferProgressOnIdle(progress);
                }
            }));
    }
}

/// <summary>F5: copies the active row, to the other panel's folder unless another is typed.</summary>
public sealed class CopyCommand(MainScreen screen) : TransferCommand(screen, move: false)
{
    public override string Description => "Copy the marked files and folders, or the one under the cursor, to the other panel's folder.";
    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, false);
}

/// <summary>F6: moves the active row, to the other panel's folder unless another is typed.</summary>
public sealed class MoveCommand(MainScreen screen) : TransferCommand(screen, move: true)
{
    public override string Description => "Move the marked files and folders, or the one under the cursor, to the other panel's folder.";
    public override Key? Key { get; init; } = new(ConsoleKey.F6, true, false, false);
}

/// <summary>Shift+F6: the rename dialog on the active row, then the rename in its folder.</summary>
public sealed class RenameCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Rename";

    public override string Description => "Rename the selected file or folder.";

    public override Key? Key { get; init; } = new(ConsoleKey.F6, false, false, false);

    protected override async Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { } entry)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var model = new RenameModel(Screen.ViewModel.FolderOf(side), entry.Name, entry.IsFolder);
        await Screen.ShowDialogAsync(new Dialogs.RenameDialog(Theme, Screen.Services, model,
            (name, overwrite) => Begin(() => Screen.ViewModel.RenameAsync(side, entry, name, overwrite), Title)));
    }
}

/// <summary>Shift+F11: the Sort dialog for the active panel.</summary>
public sealed class SortCommand(MainScreen screen) : Command
{
    public override string Title => "Sort by…";

    public override string Description => "Order the panel's rows by name, extension, size or date, either way.";

    public override Key? Key { get; init; } = new(ConsoleKey.F11, true, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        var side = screen.ActiveSide;
        var theme = screen.Services.GetRequiredService<IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.SortDialog(theme, screen.Services, new SortModel(screen.ViewModel.OrderOf(side)),
            order =>
            {
                screen.ViewModel.SetOrder(side, order);
                screen.Services.GetService<iTerminal.Application.Services.ISettingsService>()
                    ?.Set(iTerminal.Domain.Model.PanelSort.SettingsKey(side.ToString()), order.ToSetting());
            }));
    }
}

/// <summary>Num*: inverts the marks of the active panel.</summary>
public sealed class InvertMarksCommand(MainScreen screen) : Command
{
    public override string Title => "Invert marks";

    public override string Description => "Mark every unmarked file and unmark every marked one.";

    public override Key? Key { get; init; } = new(ConsoleKey.Multiply, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        screen.ActivePanel.ViewModel.InvertMarks();
        return Task.CompletedTask;
    }
}

/// <summary>Num+ and Num-: the Mark or Unmark dialog for the active panel; the last pattern is offered again.</summary>
public sealed class MarkPatternCommand(MainScreen screen, bool marking) : Command
{
    private string _lastPattern = "*";

    public override string Title => marking ? "Mark by pattern" : "Unmark by pattern";
    public override string Description => "Mark or unmark the rows whose names match a pattern.";

    public override Key? Key { get; init; } = new(marking ? ConsoleKey.Add : ConsoleKey.Subtract, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        var panel = screen.ActivePanel.ViewModel;
        var theme = screen.Services.GetRequiredService<IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.MarkPatternDialog(theme, screen.Services, new MarkPatternModel(marking, _lastPattern), model =>
        {
            _lastPattern = model.Pattern.Trim();
            return panel.SetMarks(model.Matches, marking);
        }));
    }
}

/// <summary>Alt+F7: the Find files dialog, starting in the active panel's folder; a result chosen there is shown in that panel.</summary>
public sealed class FindFilesCommand(MainScreen screen, string title = "Find files", string largerMegabytes = "", string olderDays = "") : Command
{
    public override string Title => title;
    public override string Description => "Find files by name, size, date and content.";

    // The large and old file finders are Find files with its size or age filled in, and have no key of their own.
    public override Key? Key { get; init; } = largerMegabytes.Length + olderDays.Length > 0 ? null : new(ConsoleKey.F7, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        var side = screen.ActiveSide;
        // A results panel stands for the folder that was searched, so a new search starts there; other drives have no folder to search.
        var results = screen.ViewModel.DriveOf(side) as iTerminal.Presentation.Model.ContentModels.ContentModelSearchResults;
        if (results is null && screen.RefuseOnDrive(Title))
        {
            return;
        }
        var folder = results is null ? screen.ViewModel.FolderOf(side) : results.StartFolder ?? screen.ViewModel.LocalFolderOf(side);
        var theme = screen.Services.GetRequiredService<IThemeService>();
        var dialog = new Dialogs.FindFilesDialog(theme, screen.Services, folder, toPanel: id => screen.OpenSearchResults(side, id), goTo: hit =>
        {
            var hitFolder = Path.GetDirectoryName(hit.Path);
            if (hitFolder is null)
            {
                return;
            }
            screen.ViewModel.NavigateTo(side, hitFolder);
            var panel = side == PanelSide.Left ? screen.LeftPanel : screen.RightPanel;
            var name = Path.GetFileName(hit.Path);
            panel.ViewModel.Current = panel.ViewModel.Entries.FirstOrDefault(entry => entry.Name == name) ?? panel.ViewModel.Current;
        });
        dialog.ViewModel.LargerMegabytes = largerMegabytes;
        dialog.ViewModel.OlderDays = olderDays;
        await screen.ShowDialogAsync(dialog);
    }
}

/// <summary>F7: asks for a name and creates a folder in the active panel.</summary>
public sealed class MakeFolderCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Create folder";
    public override string Description => "Create a folder in the active panel.";

    public override Key? Key { get; init; } = new(ConsoleKey.F7, true, false, false);

    protected override async Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        await Screen.ShowDialogAsync(new Dialogs.NewFolderDialog(Theme, Screen.Services, new NewFolderModel(Screen.ViewModel.FolderOf(side)),
            name => Begin(() => Screen.ViewModel.MakeFolderAsync(side, name), Title)));
    }
}

/// <summary>Shift+F4: a new, empty file in the active panel's folder.</summary>
public sealed class MakeFileCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Create file";
    public override string Description => "Create an empty file in the active panel.";

    public override Key? Key { get; init; } = new(ConsoleKey.F4, true, false, false);

    protected override async Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        await Screen.ShowDialogAsync(new Dialogs.NewFileDialog(Theme, Screen.Services, new NewFolderModel(Screen.ViewModel.FolderOf(side), isFile: true),
            name => Begin(() => Screen.ViewModel.MakeFileAsync(side, name), Title)));
    }
}

/// <summary>F8: the delete dialog on the active row; nothing goes until its Enter.</summary>
public sealed class DeleteCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Delete";

    public override string Description => "Delete the marked files and folders, or the one under the cursor.";

    public override Key? Key { get; init; } = new(ConsoleKey.F8, false, false, false);

    protected override async Task OpenAsync()
    {
        var entries = ActiveSelection();
        if (entries.Count == 0)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var folder = Screen.ViewModel.FolderOf(side);
        var model = entries.Count == 1
            ? new DeleteModel(Path.Combine(folder, entries[0].Name), entries[0].IsFolder, Screen.ViewModel.CanRecycle)
            : new DeleteModel(folder, [.. entries.Select(entry => (entry.Name, entry.IsFolder))], Screen.ViewModel.CanRecycle);
        await Screen.ShowDialogAsync(new Dialogs.DeleteDialog(Theme, Screen.Services, model,
            recycle => Begin(() => Screen.ViewModel.DeleteAsync(side, entries, recycle), Title)));
    }
}

/// <summary>F3: shows the active file in the viewer. A folder has nothing to view, so it does nothing.</summary>
public sealed class ViewCommand(MainScreen screen) : Command
{
    public override string Title => "View";

    public override string Description => "Open the selected file in the viewer.";

    public override Key? Key { get; init; } = new(ConsoleKey.F3, false, false, false);

    /// <summary>Shown here, not from a background task: opening a dialog changes the control tree.</summary>
    public override async Task ExecuteAsync(object? args)
    {
        var entry = screen.ActivePanel.CurrentEntry;
        if (entry is null || entry.IsFolder || !ShellViewModel.IsOperable(entry))
        {
            return;
        }
        if (screen.ViewModel.IsOnDrive(screen.ActiveSide))
        {
            // Read through the drive off the key handler, into a temporary copy the viewer opens on the next idle pass.
            screen.ViewFromDrive(entry);
            return;
        }
        var path = Path.Combine(screen.ViewModel.FolderOf(screen.ActiveSide), entry.Name);
        await screen.ShowViewerAsync(path);
    }
}

/// <summary>Ctrl+S in the editor: writes the text to the file.</summary>
public sealed class SaveTextCommand(Dialogs.EditorDialog dialog) : Command
{
    public override string Title => "Save";
    public override string Description => "Save the text being edited.";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, false, false, false);

    public override async Task ExecuteAsync(object? args) => await dialog.SaveAsync();
}

/// <summary>Ctrl+S: the same save as F2, which the editor also takes.</summary>
public sealed class SaveTextShortcutCommand(Dialogs.EditorDialog dialog) : Command
{
    public override string Title => "Save";
    public override string Description => "Save the text being edited (Ctrl+S, the same as F2).";

    public override Key? Key { get; init; } = new(ConsoleKey.S, false, false, true);

    public override async Task ExecuteAsync(object? args) => await dialog.SaveAsync();
}

/// <summary>F4: opens the active file in the editor. A folder cannot be edited, so it does nothing.</summary>
public sealed class EditCommand(MainScreen screen) : Command
{
    public override string Title => "Edit";

    public override string Description => "Open the selected file in the editor; a binary opens in its hex view.";

    public override Key? Key { get; init; } = new(ConsoleKey.F4, false, false, false);

    /// <summary>Shown here, not from a background task: opening a dialog changes the control tree.</summary>
    public override async Task ExecuteAsync(object? args)
    {
        if (screen.RefuseOnDrive(Title))
        {
            return;
        }
        var entry = screen.ActivePanel.CurrentEntry;
        if (entry is null || entry.IsFolder || !ShellViewModel.IsOperable(entry))
        {
            return;
        }
        var path = Path.Combine(screen.ViewModel.FolderOf(screen.ActiveSide), entry.Name);
        var theme = screen.Services.GetRequiredService<iConsole.Services.IThemeService>();
        if (iTerminal.Application.Formats.Office.OfficeDocuments.KindOf(path) is not null)
        {
            // A Word, Excel or PowerPoint file is edited as its text, and saved as the same kind of package.
            await screen.ShowDialogAsync(new Dialogs.OfficeEditorDialog(theme, screen.Services, new Models.OfficeEditorModel(path), entry.Name));
            return;
        }
        await screen.ShowDialogAsync(new Dialogs.EditorDialog(theme, screen.Services, path, openAsHex: OpensAsHex(path)));
    }

    /// <summary>
    /// A file the text editor does not take (a binary, by its extension) opens as its bytes; a file too large to
    /// hold in the hex view stays a text, as before.
    /// </summary>
    internal static bool OpensAsHex(string path)
    {
        if (iTerminal.Presentation.Commands.EditTextFileDialogCommand.SupportedExtensions.Contains(Path.GetExtension(path).TrimStart('.')))
        {
            return false;
        }

        try
        {
            return File.Exists(path) && new FileInfo(path).Length <= iConsole.Dialogs.TextFileEditorDialog.MaxHexBytes;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}

/// <summary>F4 in the editor: switches between the text and the hex view of the file's bytes.</summary>
public sealed class EditorHexCommand(Dialogs.EditorDialog editor) : Command
{
    public override string Title => "Hex view";
    public override string Description => "Switch the editor between the text and the hex view of the file's bytes.";

    public override Key? Key { get; init; } = new(ConsoleKey.F4, false, false, false);

    public override Task ExecuteAsync(object? args) => editor.ToggleHexModeAsync();
}

/// <summary>F1: the help of the main screen.</summary>
public sealed class HelpCommand(MainScreen screen) : Command
{
    public override string Title => "Help";

    public override string Description => "Show the commands available in the current context.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        // The commands that run here and now, then every command. The focus is taken now, while the panel still has the keyboard.
        iConsole.Controls.IControl focused = screen.IsPanelFocused ? screen.ActivePanel : screen.GetRootControl().GetFocusedControl() ?? screen;
        var services = screen.Services;
        await screen.ShowDialogAsync(new Dialogs.HelpDialog(services.GetRequiredService<IThemeService>(), services,
            new HelpModel(screen.GetRootControl(), focused)));
    }
}

/// <summary>About: the product name and the version.</summary>
public sealed class AboutCommand(MainScreen screen) : Command
{
    public override string Title => "About";

    public override string Description => "Show application information and version details.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, true, true, true);

    public override async Task ExecuteAsync(object? args)
    {
        var theme = screen.Services.GetRequiredService<iConsole.Services.IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.AboutDialog(theme, screen.Services));
    }
}

/// <summary>Ctrl+F12: the properties of the active row.</summary>
public sealed class PropertiesCommand(MainScreen screen) : Command
{
    public override string Title => "Properties";

    public override string Description => "Show the selected entry's size, dates and link target, and change its attributes or permissions.";

    public override Key? Key { get; init; } = new(ConsoleKey.F12, false, false, true);

    public override async Task ExecuteAsync(object? args)
    {
        if (screen.RefuseOnDrive(Title))
        {
            return;
        }
        var entry = screen.ActivePanel.CurrentEntry;
        if (entry is null || !ShellViewModel.IsOperable(entry))
        {
            return;
        }
        var path = Path.Combine(screen.ViewModel.FolderOf(screen.ActiveSide), entry.Name);
        var theme = screen.Services.GetRequiredService<iConsole.Services.IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.PropertiesDialog(theme, screen.Services, path, () => screen.ViewModel.Relist($"Properties of {entry.Name} saved.")));
    }
}

/// <summary>Enter in the Go to line dialog: moves the editor to the line.</summary>
public sealed class GoCommand(Dialogs.GoToLineDialog dialog) : Command
{
    public override string Title => "Go";
    public override string Description => "Go to the folder, drive or URL typed in the location box.";


    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.Apply();
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+G in the editor: opens the Go to line dialog over it.</summary>
public sealed class GoToLineCommand(Dialogs.EditorDialog editor) : Command
{
    public override string Title => "Go to line";
    public override string Description => "Go to a line number in the viewer or the editor.";

    public override Key? Key { get; init; } = new(ConsoleKey.G, false, false, true);

    public override async Task ExecuteAsync(object? args)
    {
        var theme = editor.Services.GetRequiredService<iConsole.Services.IThemeService>();
        await editor.ShowDialogAsync(new Dialogs.GoToLineDialog(theme, editor.Services, editor.Text));
    }
}

/// <summary>Enter in the search dialog: runs the search.</summary>
public sealed class RunSearchCommand(Dialogs.SearchDialog dialog) : Command
{
    public override string Title => "Search";
    public override string Description => "Run the search in the search panel.";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.Apply();
        return Task.CompletedTask;
    }
}

/// <summary>F7 in the viewer and the editor: opens the search dialog over the text.</summary>
public sealed class OpenSearchCommand(iConsole.Controls.IControl owner, IServiceProvider services, iConsole.Controls.Viewers.TextViewerControl text) : Command
{
    public override string Title => "Search";
    public override string Description => "Open the search panel.";

    public override Key? Key { get; init; } = new(ConsoleKey.F7, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        var theme = services.GetRequiredService<iConsole.Services.IThemeService>();
        await owner.ShowDialogAsync(new Dialogs.SearchDialog(theme, services, text));
    }
}

/// <summary>F5 in the viewer: asks for a byte offset and goes to it, the line it falls on in the text or the byte in the hex dump.</summary>
public sealed class GoToOffsetCommand(Dialogs.ViewerDialog viewer) : Command
{
    public override string Title => "Go to offset";
    public override string Description => "Go to a byte offset in the file.";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, false);

    public override Task ExecuteAsync(object? args) => viewer.ShowGoToOffsetAsync();
}

/// <summary>F4 in the viewer: switches between the text and the hex dump of the file's bytes.</summary>
public sealed class ViewerHexCommand(Dialogs.ViewerDialog viewer) : Command
{
    public override string Title => "Hex view";
    public override string Description => "Switch the viewer between the text and the hex dump of the file's bytes.";

    public override Key? Key { get; init; } = new(ConsoleKey.F4, false, false, false);

    public override Task ExecuteAsync(object? args) => viewer.ToggleHexModeAsync();
}

/// <summary>Ctrl+R in the editor: the replace dialog, over the editor's text.</summary>
public sealed class ReplaceTextCommand(Dialogs.EditorDialog dialog, IServiceProvider services) : Command
{
    public override string Title => "Replace";
    public override string Description => "Replace text in the file being edited.";

    public override Key? Key { get; init; } = new(ConsoleKey.R, false, false, true);

    public override Task ExecuteAsync(object? args) =>
        dialog.ShowDialogAsync(new Dialogs.ReplaceTextDialog(services.GetRequiredService<iConsole.Services.IThemeService>(), services, dialog.Text));
}

/// <summary>Enter on a row of the Tools dialog: closes the list and opens the tool over the screen.</summary>
public sealed class LaunchToolCommand(Dialogs.ToolsDialog tools, iConsole.Controls.IControl screen, IServiceProvider services) : Command
{
    public override string Title => "Open";
    public override string Description => "Open the file or folder with the tool it is associated with.";

    public override async Task ExecuteAsync(object? args)
    {
        if (args is not ToolEntry entry)
        {
            return;
        }
        tools.Close();
        await screen.ShowDialogAsync(entry.Tool.Create(services));
    }
}

/// <summary>Tools > Widgets on the menu bar: the list of installed tools.</summary>
public sealed class ToolsCommand(MainScreen screen) : Command
{
    public override string Title => "Tools";
    public override string Description => "Open the list of tools.";

    public override async Task ExecuteAsync(object? args)
    {
        var theme = screen.Services.GetRequiredService<iConsole.Services.IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.ToolsDialog(theme, screen.Services, screen));
    }
}

/// <summary>Ctrl+Shift+F3: the language of the interface.</summary>
public sealed class LanguageCommand(MainScreen screen) : Command
{
    public override string Title => "Language…";

    public override string Description => "Choose the language of the menus, hints and dialogs: English, Deutsch, Français, Español, Italiano or Magyar.";

    public override Key? Key { get; init; } = new(ConsoleKey.F3, true, false, true);

    public override async Task ExecuteAsync(object? args)
    {
        var services = screen.Services;
        await screen.ShowDialogAsync(new Dialogs.LanguageDialog(services.GetRequiredService<IThemeService>(), services,
            services.GetRequiredService<iConsole.Localization.ILocalizer>(), services.GetService<INotificationService>()));
    }
}

/// <summary>Ctrl+L: the Create link dialog for the entry under the cursor.</summary>
public sealed class CreateLinkCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Create link";

    public override string Description => "Make a symbolic or hard link to the selected file or folder.";

    public override Key? Key { get; init; } = new(ConsoleKey.L, false, false, true);

    protected override async Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { } entry)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var target = Path.Combine(Screen.ViewModel.FolderOf(side), entry.Name);
        var model = new CreateLinkModel(target, entry.IsFolder, Screen.ViewModel.TargetOf(side));
        var links = Screen.Services.GetRequiredService<iTerminal.Application.Services.Links.ILinkService>();
        await Screen.ShowDialogAsync(new Dialogs.CreateLinkDialog(Theme, Screen.Services, model,
            (link, hard, relative) => Begin(() => Screen.ViewModel.CreateLinkAsync(links, link, target, hard, relative), Title)));
    }
}

/// <summary>Tools > Theme: the theme manager.</summary>
public sealed class ThemeCommand(MainScreen screen) : Command
{
    public override string Title => "Themes";
    public override string Description => "Choose the colour theme.";

    public override Key? Key { get; init; } = new(ConsoleKey.F6, false, true, false);

    public override async Task ExecuteAsync(object? args)
    {
        var services = screen.Services;
        await screen.ShowDialogAsync(new Dialogs.ThemeDialog(services.GetRequiredService<IThemeService>(), services,
            services.GetService<iTerminal.Application.Services.ISettingsService>()));
    }
}

/// <summary>Tools > Tasks: the background tasks.</summary>
public sealed class TaskManagerCommand(MainScreen screen) : Command
{
    public override string Title => "Task manager";
    public override string Description => "Show the running tasks and their progress.";

    public override Key? Key { get; init; } = new(ConsoleKey.F9, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        var services = screen.Services;
        await screen.ShowDialogAsync(new Dialogs.TaskManagerDialog(services.GetRequiredService<IThemeService>(), services,
            services.GetRequiredService<iConsole.Tasks.TaskManager>()));
    }
}

/// <summary>File > Labels: a colour and tags for the marked items, or the one under the cursor.</summary>
public sealed class LabelsCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Colour Labels and Tags";
    public override string Description => "Set colour labels and tags on the marked rows.";

    protected override async Task OpenAsync()
    {
        var rows = ActiveSelection();
        if (rows.Count == 0)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var labels = Screen.Services.GetRequiredService<iTerminal.Application.Services.Labels.IFileLabelService>();
        await labels.WhenLoadedAsync();
        var model = new FileLabelsModel(labels, [.. rows.Select(row => Path.Combine(Screen.ViewModel.FolderOf(side), row.Name))]);
        await Screen.ShowDialogAsync(new Dialogs.FileLabelsDialog(Theme, Screen.Services, model,
            change => Begin(() => Screen.ViewModel.LabelAsync(labels, side, rows, change), Title)));
    }
}

/// <summary>File > Filter by label: the active panel shows only the files with a colour and/or a tag.</summary>
public sealed class LabelFilterCommand(MainScreen screen) : Command
{
    public override string Title => "Filter by Label";

    public override string Description => "Show only the files with a colour or a tag in the panel. Any colour and a blank tag show everything.";

    public override async Task ExecuteAsync(object? args)
    {
        var side = screen.ActiveSide;
        var labels = screen.Services.GetRequiredService<iTerminal.Application.Services.Labels.IFileLabelService>();
        await labels.WhenLoadedAsync();
        await screen.ShowDialogAsync(new Dialogs.LabelFilterDialog(screen.Services.GetRequiredService<IThemeService>(), screen.Services, new LabelFilterModel(),
            filter => screen.ViewModel.SetFilter(side, filter.IsEmpty ? null : new PanelFilter(path => filter.Matches(labels.Get(path)), filter.Describe()))));
    }
}

/// <summary>File > Multi-rename: renames the marked rows, or the one under the cursor, by a pattern.</summary>
public sealed class MultiRenameCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Multi-rename";

    public override string Description => "Rename the marked files and folders, or the one under the cursor, by a pattern.";

    protected override async Task OpenAsync()
    {
        var rows = ActiveSelection();
        if (rows.Count == 0)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var model = new MultiRenameModel(rows, Screen.ViewModel.NamesIn(side));
        await Screen.ShowDialogAsync(new Dialogs.MultiRenameDialog(Theme, Screen.Services, model,
            renames => Begin(() => Screen.ViewModel.MultiRenameAsync(side, renames), Title)));
    }
}

/// <summary>Shift+F1: the command palette, over the commands the screen can run now.</summary>
public sealed class CommandPaletteCommand(MainScreen screen) : Command
{
    public override string Title => "Command palette";

    public override string Description => "Find any command by name and run it; its key is shown beside it.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, true, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        // Gathered now, while the panel still has the keyboard: its commands ask whether their panel is the focused one.
        var entries = iTerminal.Application.Services.CommandPalette.CommandCatalog.Collect(screen, command => ReferenceEquals(command, this));
        var services = screen.Services;
        await screen.ShowDialogAsync(new Dialogs.CommandPaletteDialog(services.GetRequiredService<IThemeService>(), services,
            new CommandPaletteModel(entries, services.GetService<iTerminal.Application.Services.ISettingsService>())));
    }
}

/// <summary>Shift+F10: the user menu, for the file under the cursor and the marked files.</summary>
public sealed class UserMenuCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "User menu";

    public override string Description => "Run one of your own commands on the file under the cursor (the F2 menu of mc).";

    public override Key? Key { get; init; } = new(ConsoleKey.F10, true, false, false);

    protected override async Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var folder = Screen.ViewModel.FolderOf(side);
        var current = Screen.ActivePanel.CurrentEntry is { } entry && ShellViewModel.IsOperable(entry) ? Path.Combine(folder, entry.Name) : string.Empty;
        var marked = Screen.ActivePanel.ViewModel.MarkedRows().Select(row => Path.Combine(folder, row.Name)).ToList();
        var context = new iTerminal.Application.Services.UserMenu.UserMenuContext(current, folder, Screen.ViewModel.TargetOf(side), marked);
        var menu = Screen.Services.GetRequiredService<iTerminal.Application.Services.UserMenu.IUserMenuService>();
        var items = menu.GetItems(current.Length == 0 ? null : Path.GetFileName(current));
        await Screen.ShowDialogAsync(new Dialogs.UserMenuDialog(Theme, Screen.Services, items, menu.FilePath,
            item => Begin(async () =>
            {
                var failure = await menu.RunAsync(item, context);
                if (failure is not null)
                {
                    throw new IOException(failure);
                }
                Screen.ViewModel.Relist($"Ran {item.Title}.");
            }, item.Title),
            () => _ = Screen.ShowDialogAsync(new Dialogs.EditorDialog(Theme, Screen.Services, menu.FilePath))));
    }
}

/// <summary>Ctrl+Shift+F12: where the space went under the active panel's folder.</summary>
public sealed class DiskUsageCommand(MainScreen screen) : Command
{
    public override string Title => "Disk usage";

    public override string Description => "Show where the space went under this folder: every level by size, with bars.";

    public override Key? Key { get; init; } = new(ConsoleKey.F12, true, false, true);

    public override async Task ExecuteAsync(object? args)
    {
        if (screen.RefuseOnDrive(Title))
        {
            return;
        }
        var services = screen.Services;
        var side = screen.ActiveSide;
        var dialog = new Dialogs.DiskUsageDialog(services.GetRequiredService<IThemeService>(), services,
            services.GetRequiredService<iTerminal.Application.Services.DiskUsage.IDiskUsageService>(),
            folder =>
            {
                screen.ViewModel.NavigateTo(side, folder);
                return Task.CompletedTask;
            });
        // The folder under the cursor when there is one, else the one the panel shows.
        var panel = side == PanelSide.Left ? screen.LeftPanel : screen.RightPanel;
        var shown = screen.ViewModel.FolderOf(side);
        dialog.Load(panel.ViewModel.Current is { IsFolder: true } row && row.Name != ".." ? Path.Combine(shown, row.Name) : shown);
        await screen.ShowDialogAsync(dialog);
    }
}

/// <summary>File > Synchronize folders: the two panels' folders, made the same.</summary>
public sealed class SyncCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Synchronise folders";
    public override string Description => "Synchronise the two panels' folders.";

    protected override async Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var model = new SyncModel(shell.Files, shell.FolderOf(PanelSide.Left), shell.FolderOf(PanelSide.Right));
        await Screen.ShowDialogAsync(new Dialogs.SyncDialog(Theme, Screen.Services, model, plan => Begin(() => shell.SynchronizeAsync(plan), Title)));
    }
}

/// <summary>Shift+F2: compares the panels' folders and marks what each side has newer.</summary>
public sealed class CompareCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Compare folders";

    public override string Description => "Compare the two panels' folders, list the differences and mark what to copy across.";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, true, false, false);

    protected override async Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        await Screen.ShowDialogAsync(new Dialogs.CompareDialog(Theme, Screen.Services, shell.FolderOf(PanelSide.Left), shell.FolderOf(PanelSide.Right),
            shell.Files,
            result => (Mark(Screen.LeftPanel.ViewModel, NewerOn(result, leftSide: true)), Mark(Screen.RightPanel.ViewModel, NewerOn(result, leftSide: false))),
            shell.SynchronizeAsync));
    }

    /// <summary>Marks exactly <paramref name="names"/> in the panel: the marks it had are cleared first.</summary>
    private static int Mark(PanelModel panel, IReadOnlySet<string> names)
    {
        panel.SetMarks(_ => true, mark: false);
        panel.SetMarks(row => names.Contains(row.Name), mark: true);
        return names.Count;
    }

    /// <summary>Which rows of a panel are marked: the top-level names this side has and the other lacks or holds older.</summary>
    private static IReadOnlySet<string> NewerOn(iTerminal.Presentation.Services.Compare.CompareResult result, bool leftSide) =>
        result.Items.Where(item => item.IsTopLevel && (leftSide
                ? item.Kind is iTerminal.Presentation.Services.Compare.DiffKind.LeftOnly or iTerminal.Presentation.Services.Compare.DiffKind.LeftNewer
                : item.Kind is iTerminal.Presentation.Services.Compare.DiffKind.RightOnly or iTerminal.Presentation.Services.Compare.DiffKind.RightNewer))
            .Select(item => item.Name).ToHashSet(StringComparer.Ordinal);
}

/// <summary>Alt+F5: packs the marked rows, or the one under the cursor, into an archive.</summary>
public sealed class CompressCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Compress";

    public override string Description => "Pack the marked files and folders, or the one under the cursor, into a new or existing archive.";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, true, false);

    protected override async Task OpenAsync()
    {
        var rows = ActiveSelection();
        if (rows.Count == 0)
        {
            return;
        }
        var side = Screen.ActiveSide;
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Archives.IArchiveCompressionService>();
        var model = new CompressModel(service, Screen.ViewModel.FolderOf(side), rows, Screen.ViewModel.TargetOf(side));
        await Screen.ShowDialogAsync(new Dialogs.CompressDialog(Theme, Screen.Services, model,
            (path, options) => Begin(() => Screen.ViewModel.CompressAsync(service, side, rows, path, options), Title)));
    }
}

/// <summary>Shift+F5: unpacks the marked archives, or the one under the cursor.</summary>
public sealed class ExtractCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Extract";

    public override string Description => "Unpack the marked archives, or the one under the cursor, into a folder.";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, true, false, false);

    protected override async Task OpenAsync()
    {
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Archives.IArchiveExtractionService>();
        var side = Screen.ActiveSide;
        var archives = ActiveSelection().Where(row => !row.IsFolder && service.IsArchive(row.Name))
            .Select(row => Path.Combine(Screen.ViewModel.FolderOf(side), row.Name)).ToList();
        if (archives.Count == 0)
        {
            Screen.ViewModel.Status = "Not an archive: mark archives, or put the cursor on one.";
            return;
        }
        var model = new ExtractModel(service, archives, Path.TrimEndingDirectorySeparator(Screen.ViewModel.TargetOf(side)) + Path.DirectorySeparatorChar);
        await Screen.ShowDialogAsync(new Dialogs.ExtractDialog(Theme, Screen.Services, model,
            (plan, overwrite) => Begin(() => Screen.ViewModel.ExtractAsync(service, plan, overwrite, model.Password), Title)));
    }
}

/// <summary>Shift+F12: the checksums of the file under the cursor.</summary>
public sealed class ChecksumCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Checksums";

    public override string Description => "Compute the selected file's MD5, SHA-1, SHA-256 and SHA-512, and compare them with a checksum.";

    public override Key? Key { get; init; } = new(ConsoleKey.F12, true, false, false);

    protected override async Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { IsFolder: false } row)
        {
            Screen.ViewModel.Status = "Checksums are of a file: put the cursor on one.";
            return;
        }
        var services = Screen.Services;
        var path = Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), row.Name);
        var dialog = new Dialogs.ChecksumDialog(Theme, services,
            services.GetRequiredService<iTerminal.Application.Services.Checksums.IChecksumService>(),
            services.GetRequiredService<iTerminal.Application.Services.Reputation.IHashReputationService>(),
            services.GetRequiredService<iTerminal.Application.Services.IPasswordManager>(),
            services.GetRequiredService<iTerminal.Application.Services.FileAssociations.IFileLauncher>(),
            services.GetService<iTerminal.Application.Services.Checksums.IPublisherSignatureService>());
        dialog.Load(new iConsole.Data.Url(path), Screen.ViewModel.Files);
        // A saved .sha256 file shows up in the panel once the dialog is gone.
        dialog.Dismissed = () => Screen.ViewModel.Relist(string.Empty);
        await Screen.ShowDialogAsync(dialog);
    }
}

/// <summary>
/// The commands that compare two files: the two marked in the active panel, or the one under the cursor in each panel. They have no
/// hot key of their own where Ctrl+F10 (iConsole's Quit) is taken.
/// </summary>
public abstract class TwoFilesCommand(MainScreen screen) : FileCommand(screen)
{
    /// <summary>Two marked files, or a file under the cursor in each panel.</summary>
    public override bool CanExecute() =>
        Screen.ActivePanel.ViewModel.Entries.Count(row => row.IsMarked && !row.IsFolder) == 2
        || (Screen.LeftPanel.ViewModel.Current is { IsFolder: false } && Screen.RightPanel.ViewModel.Current is { IsFolder: false });

    /// <summary>The two files the command works on; when there are not two, the status line says how to pick them and the result is false.</summary>
    protected bool TryPickTwoFiles(string verb, out string left, out string right)
    {
        var shell = Screen.ViewModel;
        var side = Screen.ActiveSide;
        var marked = Screen.ActivePanel.ViewModel.Entries.Where(row => row.IsMarked && !row.IsFolder).ToList();
        if (marked.Count == 2)
        {
            left = Path.Combine(shell.FolderOf(side), marked[0].Name);
            right = Path.Combine(shell.FolderOf(side), marked[1].Name);
            return true;
        }
        if (Screen.LeftPanel.ViewModel.Current is { IsFolder: false } l && Screen.RightPanel.ViewModel.Current is { IsFolder: false } r)
        {
            left = Path.Combine(shell.FolderOf(PanelSide.Left), l.Name);
            right = Path.Combine(shell.FolderOf(PanelSide.Right), r.Name);
            return true;
        }
        shell.Status = $"{verb}: mark two files, or put each panel's cursor on a file.";
        left = string.Empty;
        right = string.Empty;
        return false;
    }
}

/// <summary>
/// Command > Compare files: two files side by side. Ctrl+F10 is iConsole's Quit, which takes F10 with any Ctrl, so the key is the
/// one Quit takes while Compare files cannot run.
/// </summary>
public sealed class DiffFilesCommand(MainScreen screen) : TwoFilesCommand(screen)
{
    public override string Title => "Compare files";

    public override string Description => "Show two files side by side with their differences: the cursor file against the other panel's, or two marked files.";

    public override Key? Key { get; init; } = new(ConsoleKey.F10, false, false, true);

    protected override async Task OpenAsync()
    {
        if (!TryPickTwoFiles("Compare files", out var left, out var right))
        {
            return;
        }
        await Screen.ShowDialogAsync(new Dialogs.FileDiffDialog(Theme, Screen.Services, left, right));
    }
}

/// <summary>Command > Diff/Merge files: two text files side by side, with the differences copied from one to the other and written back.</summary>
public sealed class DiffMergeCommand(MainScreen screen) : TwoFilesCommand(screen)
{
    public override string Title => "Diff/Merge files";

    public override string Description => "Compare two text files and copy the differences between them, then write the merged text back to either file.";

    public override Key? Key { get; init; } = new(ConsoleKey.F9, false, false, true);

    protected override async Task OpenAsync()
    {
        if (!TryPickTwoFiles("Diff/Merge files", out var left, out var right))
        {
            return;
        }
        await Screen.ShowDialogAsync(new Dialogs.DiffMergeDialog(Theme, Screen.Services, left, right));
    }
}

/// <summary>Ctrl+Shift+F6: the duplicate files under the active panel's folder.</summary>
public sealed class DuplicatesCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Find duplicate files";

    public override string Description => "Find files with identical content under this folder, then mark and delete the extra copies.";

    public override Key? Key { get; init; } = new(ConsoleKey.F6, true, false, true);

    protected override async Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var side = Screen.ActiveSide;
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Duplicates.IDuplicateFinderService>();
        var services = Screen.Services;
        var dialog = new Dialogs.DuplicatesDialog(Theme, services, service,
            folder =>
            {
                shell.NavigateTo(side, folder);
                return Task.CompletedTask;
            },
            services.GetRequiredService<iTerminal.Application.Services.IFileSystemService>())
        {
            // What was deleted is gone from the panels once the dialog is.
            Dismissed = () => shell.Relist(string.Empty),
        };
        // The folder under the cursor when there is one, else the one the panel shows.
        var panel = side == PanelSide.Left ? Screen.LeftPanel : Screen.RightPanel;
        var shown = shell.FolderOf(side);
        dialog.Load(panel.ViewModel.Current is { IsFolder: true } row && row.Name != ".." ? Path.Combine(shown, row.Name) : shown);
        await Screen.ShowDialogAsync(dialog);
    }
}

/// <summary>Ctrl+Shift+E: encrypts the marked files (or the one under the cursor) to .enc files, or decrypts .enc files back.</summary>
public sealed class EncryptCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Encrypt / Decrypt Files";
    public override string Description => "Encrypt or decrypt the marked files with a password.";

    public override Key? Key { get; init; } = new(ConsoleKey.E, true, false, true);

    protected override async Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var side = Screen.ActiveSide;
        var paths = ActiveSelection().Where(row => !row.IsFolder).Select(row => Path.Combine(shell.FolderOf(side), row.Name)).ToList();
        if (paths.Count == 0)
        {
            shell.Status = "Encryption is of files: mark files, or put the cursor on one.";
            return;
        }
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Encryption.IFileEncryptionService>();
        var wipe = Screen.Services.GetRequiredService<iTerminal.Application.Services.Wipe.ISecureWipeService>();
        await Screen.ShowDialogAsync(new Dialogs.EncryptionDialog(Theme, Screen.Services, new EncryptionModel(service, paths, shell.CanRecycle, Screen.Services.GetService<iTerminal.Application.Services.YubiKey.IYubiKeyService>()),
            async originals =>
            {
                // The recycle bin where the policy has one; otherwise the originals are overwritten, not just unlinked.
                if (shell.CanRecycle)
                {
                    await shell.DeleteFilesAsync(originals);
                }
                else
                {
                    await wipe.WipeAsync(originals, iTerminal.Application.Services.Wipe.WipePattern.Random);
                    shell.Relist("The originals are wiped.");
                }
            },
            shell.Relist));
    }
}

/// <summary>Ctrl+Shift+F8: overwrites the marked files and folders (or the one under the cursor) and deletes them.</summary>
public sealed class WipeCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Secure Wipe";

    public override string Description => "Overwrite the marked files and folders (or the one under the cursor) and delete them so they cannot be recovered.";

    public override Key? Key { get; init; } = new(ConsoleKey.F8, true, false, true);

    protected override async Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var side = Screen.ActiveSide;
        var paths = ActiveSelection().Select(row => Path.Combine(shell.FolderOf(side), row.Name)).ToList();
        if (paths.Count == 0)
        {
            return;
        }
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Wipe.ISecureWipeService>();
        await Screen.ShowDialogAsync(new Dialogs.WipeDialog(Theme, Screen.Services, new WipeModel(service, paths), shell.Relist));
    }
}

/// <summary>Ctrl+F11: the system report.</summary>
public sealed class SystemInfoCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "System information";

    public override string Description => "Show system information for the current machine.";

    public override Key? Key { get; init; } = new(ConsoleKey.F11, false, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.SystemInfoDialog(Theme, Screen.Services, Screen.Services.GetRequiredService<iTerminal.Application.Services.SystemInfo.ISystemSampler>(),
            Screen.Services.GetRequiredService<iConsole.Localization.ILocalizer>()));
}

/// <summary>Alt+F12: the process manager.</summary>
public sealed class ProcessesCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Process manager";
    public override string Description => "List the running processes and end one.";

    public override Key? Key { get; init; } = new(ConsoleKey.F12, false, true, false);

    protected override Task OpenAsync()
    {
        var service = Screen.Services.GetRequiredService<ProcessService>();
        return Screen.ShowDialogAsync(new Dialogs.ProcessesDialog(Theme, Screen.Services, service,
            Screen.Services.GetRequiredService<iConsole.Services.ITimeProvider>()));
    }
}

/// <summary>Tools > Settings.</summary>
public sealed class SettingsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Settings";

    public override string Description => "Open application settings.";

    public override Key? Key { get; init; } = new(ConsoleKey.F8, true, false, false);

    protected override Task OpenAsync()
    {
        var settings = Screen.Services.GetRequiredService<iTerminal.Application.Services.ISettingsService>();
        var model = new SettingsModel(settings, options => Screen.ViewModel.Options = options);
        model.UseDevices(Screen.Services.GetService<iTerminal.Application.Services.Music.IMusicPlayerService>(),
            Screen.Services.GetService<iTerminal.Application.Services.Music.IAudioDeviceService>(),
            Screen.Services.GetService<iTerminal.Application.Services.Music.IAudioInputDeviceService>(),
            (side, sort) => Screen.ViewModel.SetOrder(side, PanelOrder.From(sort)));
        return Screen.ShowDialogAsync(new Dialogs.SettingsDialog(Theme, Screen.Services, model));
    }
}

/// <summary>Shift+Alt+F3: a hash manifest of the marked rows or the whole folder, or a check against one.</summary>
public sealed class ManifestCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Hash manifest";

    public override string Description => "Create a SHA256SUMS-style manifest for the marked rows or the whole folder, or verify the folder against one.";

    public override Key? Key { get; init; } = new(ConsoleKey.F3, true, true, false);

    protected override Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var folder = shell.FolderOf(Screen.ActiveSide);
        var marked = Screen.ActivePanel.ViewModel.MarkedRows();
        var cursor = ActiveOperableEntry();
        var manifest = cursor is { IsFolder: false } file && iTerminal.Presentation.Services.Checksums.HashManifest.IsManifestName(file.Name)
            ? Path.Combine(folder, file.Name)
            : null;
        var model = new ManifestModel(shell.Files, folder, [.. marked.Select(row => Path.Combine(folder, row.Name))], manifest, Theme);
        return Screen.ShowDialogAsync(new Dialogs.ManifestDialog(Theme, Screen.Services, model, shell.Relist));
    }
}

/// <summary>Ctrl+Shift+L: changes where the link under the cursor leads.</summary>
public sealed class EditLinkCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Edit link";

    public override string Description => "Change the target of the selected symbolic or hard link.";

    public override Key? Key { get; init; } = new(ConsoleKey.L, true, false, true);

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { } row)
        {
            return Task.CompletedTask;
        }
        var shell = Screen.ViewModel;
        var path = Path.Combine(shell.FolderOf(Screen.ActiveSide), row.Name);
        var links = Screen.Services.GetRequiredService<iTerminal.Application.Services.Links.ILinkService>();
        return Screen.ShowDialogAsync(new Dialogs.EditLinkDialog(Theme, Screen.Services, new EditLinkModel(links, path),
            save => Begin(async () =>
            {
                await save();
                shell.Relist($"{row.Name} now leads elsewhere.");
            }, Title)));
    }
}

/// <summary>Security > Strip metadata: of the marked pictures, or the one under the cursor.</summary>
public sealed class StripMetadataCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Strip Metadata";

    public override string Description => "Remove the camera, GPS, author and comment text from the marked JPEG and PNG files (or the one under the cursor). The files are overwritten.";

    protected override Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var folder = shell.FolderOf(Screen.ActiveSide);
        var paths = ActiveSelection().Where(row => !row.IsFolder).Select(row => Path.Combine(folder, row.Name)).ToList();
        if (paths.Count == 0)
        {
            return Task.CompletedTask;
        }
        return Screen.ShowDialogAsync(new Dialogs.StripMetadataDialog(Theme, Screen.Services, new StripMetadataModel(paths), shell.Relist));
    }
}

/// <summary>Shift+F3: the programs the file under the cursor can be opened with.</summary>
public sealed class OpenWithCommand(MainScreen screen, bool edit = false) : FileCommand(screen)
{
    public override string Title => edit ? "Edit with…" : "Open with…";
    public override string Description => "Open the file with a program chosen from the list.";

    public override Key? Key { get; init; } = edit ? new(ConsoleKey.F4, false, false, true) : new(ConsoleKey.F3, true, false, false);

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { IsFolder: false } row)
        {
            return Task.CompletedTask;
        }
        var shell = Screen.ViewModel;
        var path = Path.Combine(shell.FolderOf(Screen.ActiveSide), row.Name);
        var associations = Screen.Services.GetRequiredService<iTerminal.Application.Services.FileAssociations.IFileAssociationService>();
        var launcher = Screen.Services.GetRequiredService<iTerminal.Application.Services.FileAssociations.IFileLauncher>();
        return Screen.ShowDialogAsync(new Dialogs.OpenWithDialog(Theme, Screen.Services, associations, path, dialog => Screen.ShowDialogAsync(dialog),
            program =>
            {
                // "The built-in editor" of Edit with is the entry without a program.
                if (program is null && edit)
                {
                    _ = Screen.Edit.RunAsync(null);
                    return;
                }
                _ = Task.Run(async () =>
                {
                    var outcome = program is null ? await launcher.OpenWithSystemDefaultAsync(path) : await launcher.LaunchAsync(program, path);
                    shell.Relist(outcome.Started
                        ? $"Opened {row.Name} with {program?.Name ?? "the system's program"}."
                        : $"Could not open {row.Name}: {outcome.Failure}");
                });
            },
            edit ? iTerminal.Application.Services.FileAssociations.FileAssociationKind.Edit : iTerminal.Application.Services.FileAssociations.FileAssociationKind.Open));
    }
}

/// <summary>Security > Permissions: the access control list of the file or folder under the cursor.</summary>
public sealed class PermissionsCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Permissions";

    public override string Description => "Edit the access control list and the owner of this entry.";

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { } row)
        {
            return Task.CompletedTask;
        }
        var path = Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), row.Name);
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.AccessControl.IAccessControlService>();
        var dialog = new Dialogs.PermissionsDialog(Theme, Screen.Services, service);
        dialog.Load(path);
        return Screen.ShowDialogAsync(dialog);
    }
}

/// <summary>Ctrl+Shift+F7: the signatures of the file under the cursor.</summary>
public sealed class SignatureCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Signatures";

    public override string Description => "Check the signatures of the file under the cursor (OpenPGP, Authenticode, key file) and sign it.";

    public override Key? Key { get; init; } = new(ConsoleKey.F7, true, false, true);

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { IsFolder: false } row)
        {
            return Task.CompletedTask;
        }
        var shell = Screen.ViewModel;
        var path = Path.Combine(shell.FolderOf(Screen.ActiveSide), row.Name);
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Signing.ISignatureService>();
        return Screen.ShowDialogAsync(new Dialogs.SignatureDialog(Theme, Screen.Services, new SignatureModel(service, path), shell.Relist));
    }
}

/// <summary>Security > Streams: the alternate data streams or extended attributes of the entry under the cursor.</summary>
public sealed class StreamsCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Streams and Attributes";
    public override string Description => "Show the alternate data streams and the attributes of a file.";

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { } row)
        {
            return Task.CompletedTask;
        }
        var path = Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), row.Name);
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.Streams.IStreamAttributeService>();
        return Screen.ShowDialogAsync(new Dialogs.StreamsDialog(Theme, Screen.Services, new StreamsModel(service, path)));
    }
}

/// <summary>Tools > Screens: the desktop's open screens.</summary>
public sealed class ScreensCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Screen manager";
    public override string Description => "List the open screens and switch between them.";

    public override Key? Key { get; init; } = new(ConsoleKey.F12, false, false, false);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.ScreensDialog(Theme, Screen.Services, new ScreensModel(Screen)));
}

/// <summary>Help > Runtime dependencies: the components iTerminal downloads, while any is missing or has a newer version.</summary>
public sealed class DependenciesCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Runtime dependencies";

    public override string Description => "Install or update the components iTerminal downloads (the Chromium browser).";

    protected override Task OpenAsync()
    {
        var service = Screen.Services.GetRequiredService<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService>();
        if (!DependenciesModel.HasWork(service))
        {
            Screen.ViewModel.Relist(service.IsReady ? "Every runtime dependency is installed and up to date." : "The runtime dependencies are still being checked.");
            return Task.CompletedTask;
        }
        return Screen.ShowDialogAsync(new Dialogs.DependenciesDialog(Theme, Screen.Services, new DependenciesModel(service)));
    }
}

/// <summary>Command > Mount image: mounts or unmounts the disk image under the cursor; on any other file it does nothing.</summary>
public sealed class DiskImageCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Mount image";
    public override string Description => "Mount a disk image as a drive.";

    public override Key? Key { get; init; } = new(ConsoleKey.F11, true, false, true);

    protected override Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var path = ActiveOperableEntry() is { IsFolder: false } row && iTerminal.Application.Services.Drives.DriveActionsService.IsImage(row.Name)
            ? Path.Combine(shell.FolderOf(Screen.ActiveSide), row.Name)
            : string.Empty;
        // Only an image under the cursor is mounted: on any other file the command does nothing.
        if (path.Length == 0)
        {
            return Task.CompletedTask;
        }
        var drives = Screen.Services.GetRequiredService<iTerminal.Application.Services.Drives.IDriveActionsService>();
        return Screen.ShowDialogAsync(new Dialogs.DiskImageDialog(Theme, Screen.Services, new DiskImageModel(drives, path), shell.Relist));
    }
}

/// <summary>Alt+F9: the disk manager.</summary>
public sealed class DiskManagerCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Disk manager";

    public override string Description => "Show available disks and disk details.";

    public override Key? Key { get; init; } = new(ConsoleKey.F9, false, true, false);

    protected override Task OpenAsync()
    {
        var shell = Screen.ViewModel;
        var side = Screen.ActiveSide;
        var drives = Screen.Services.GetRequiredService<iTerminal.Application.Services.Drives.IDriveActionsService>();
        DiskManagerModel? model = null;
        model = new DiskManagerModel(Screen.Services.GetRequiredService<IDiskList>(), drives,
            () => [shell.FolderOf(PanelSide.Left), shell.FolderOf(PanelSide.Right)]);
        return Screen.ShowDialogAsync(new Dialogs.DiskManagerDialog(Theme, Screen.Services, model,
            root => shell.NavigateTo(side, root),
            () => new Dialogs.DiskImageDialog(Theme, Screen.Services, new DiskImageModel(drives, string.Empty), message => model.Report(message))));
    }
}

/// <summary>F2: the commands the command line ran, with their output and errors.</summary>
public sealed class TerminalCommand(MainScreen screen) : Command
{
    public override string Title => "Terminal";

    public override string Description => "Open the terminal dialog.";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, false, false, false);

    public override Task ExecuteAsync(object? args) =>
        screen.ShowDialogAsync(new Dialogs.TerminalDialog(screen.ThemeService, screen.Services, new TerminalModel(screen.ViewModel)));
}

/// <summary>Shift+Alt+F9: the virtual machines, where a hypervisor backend exists (Linux and Windows).</summary>
public sealed class VirtualMachinesCommand(MainScreen screen) : Command
{
    public override string Title => "Virtual machine manager";
    public override string Description => "Start, stop and open the virtual machines.";

    public override Key? Key { get; init; } = new(ConsoleKey.F9, true, true, false);

    public override bool CanExecute() => (OperatingSystem.IsLinux() || OperatingSystem.IsWindows()) && base.CanExecute();

    public override Task ExecuteAsync(object? args)
    {
        var service = screen.Services.GetRequiredService<iTerminal.Application.Services.VirtualMachines.IVirtualMachineService>();
        return screen.ShowDialogAsync(new Dialogs.VirtualMachinesDialog(screen.ThemeService, screen.Services, new VirtualMachinesModel(service, () => DateTime.UtcNow)));
    }
}

/// <summary>Ctrl+F5: the network interfaces.</summary>
public sealed class NetworkCommand(MainScreen screen) : Command
{
    public override string Title => "Network manager";
    public override string Description => "Show the network interfaces with their addresses, speed and traffic.";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, true);

    public override Task ExecuteAsync(object? args) =>
        screen.ShowDialogAsync(new Dialogs.NetworkDialog(screen.ThemeService, screen.Services,
            screen.Services.GetRequiredService<iTerminal.Presentation.Model.NetworkInfoModel>(),
            screen.Services.GetRequiredService<INetworkInterfaceSource>(),
            screen.Services.GetService<iTerminal.Application.Services.BackgroundStart.IBackgroundStartService>()));
}

/// <summary>Go > Location: shows a folder or a drive's URL (<c>memdrive://</c>, an archive, a remote share) in the active panel.</summary>
public sealed class LocationCommand(MainScreen screen) : Command
{
    public override string Title => "Location";
    public override string Description => "Show the current location, and go to another one.";

    public override async Task ExecuteAsync(object? args)
    {
        var side = screen.ActiveSide;
        var theme = screen.Services.GetRequiredService<IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.LocationDialog(theme, screen.Services, new LocationModel(screen.ViewModel.FolderOf(side)),
            url => screen.ViewModel.OpenUrl(side, url)));
    }
}

/// <summary>Alt+F11: the iOS devices on USB; the chosen one opens as a drive in the active panel.</summary>
public sealed class IPhoneBrowserCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "iPhone Browser";

    public override string Description => "Browse a connected iPhone / iPad and mount it as a drive.";

    // Alt+F11: Alt+I would be the panel's type-to-search, and Ctrl+I arrives as Tab.
    public override Key? Key { get; init; } = new(ConsoleKey.F11, false, true, false);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var devices = Screen.Services.GetRequiredService<iTerminal.Application.Services.IIPhoneDeviceService>();
        return Screen.ShowDialogAsync(new Dialogs.IPhoneBrowserDialog(Theme, Screen.Services, new IPhoneBrowserModel(devices),
            url => Screen.ViewModel.OpenUrl(side, url)));
    }
}

/// <summary>Shift+Alt+F8: the SSH and SMB hosts on the local network and the saved connections; the chosen one opens in the active panel.</summary>
public sealed class NetworkBrowserCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Network Browser";
    public override string Description => "Browse the network for hosts and shares.";

    public override Key? Key { get; init; } = new(ConsoleKey.F8, true, true, false);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var services = Screen.Services;
        var model = new NetworkBrowserModel(
            services.GetRequiredService<iTerminal.Application.Services.INetworkDiscoveryService>(),
            services.GetRequiredService<iTerminal.Application.Services.INetworkProfileService>(),
            services.GetRequiredService<iTerminal.Application.Services.IPasswordManager>());
        return Screen.ShowDialogAsync(new Dialogs.NetworkBrowserDialog(Theme, services, model, url => Screen.ViewModel.OpenUrl(side, url)));
    }
}

/// <summary>Ctrl+Y: the task list.</summary>
public sealed class ToDoCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "To-do list";

    public override string Description => "Open the task list: subjects, due dates and priorities, with done tasks kept below.";

    public override Key? Key { get; init; } = new(ConsoleKey.Y, false, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.ToDoDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<IDateTimeProviderService>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.ToDo.ToDoStore>()));
}

/// <summary>Ctrl+Shift+H: the environment variables of this session, the user and the machine.</summary>
public sealed class EnvironmentCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Environment variables";

    public override string Description => "View, add, change and delete environment variables for this session, the user or the machine.";

    public override Key? Key { get; init; } = new(ConsoleKey.H, true, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.EnvironmentDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.SystemSettings.ISystemSettingsService>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.SystemSettings.ISessionEnvironment>()));
}

/// <summary>Ctrl+Shift+K: the contacts.</summary>
public sealed class ContactsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Contacts";

    public override string Description => "Open the contact manager: names, email addresses, phone numbers and companies, with a filter.";

    public override Key? Key { get; init; } = new(ConsoleKey.K, true, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.ContactsDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Presentation.Model.Contacts.ContactStore>()));
}

/// <summary>Tools > Recipes: the recipe book.</summary>
public sealed class RecipesCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Recipes";

    public override string Description => "Browse favourite recipes from Switzerland, Germany, France, Italy and Hungary, and keep your own with their ingredients and steps.";

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.RecipesDialog(Theme, Screen.Services, new RecipesModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Recipes.IRecipeService>())));
}

/// <summary>Ctrl+Shift+X: the saved passwords.</summary>
public sealed class PasswordsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Passwords";

    public override string Description => "Open the password manager: every saved network, mail and service password.";

    public override Key? Key { get; init; } = new(ConsoleKey.X, true, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.PasswordsDialog(Theme, Screen.Services, new PasswordsModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.IPasswordManager>(),
            Screen.Services.GetService<iTerminal.Application.Services.YubiKey.YubiKeyPasswordProtection>())));
}

/// <summary>The YubiKey dialog (palette only): the keys, slot 2's challenge-response, the OATH codes on the key, and the password store's YubiKey protection.</summary>
public sealed class YubiKeyCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "YubiKey";

    public override string Description => "Open the YubiKey dialog: choose the key the features use, test its challenge-response slot, read its one-time codes, and seal the password store under it.";

    protected override Task OpenAsync()
    {
        var services = Screen.Services;
        return Screen.ShowDialogAsync(new Dialogs.YubiKeyDialog(Theme, services, new YubiKeyModel(
            services.GetRequiredService<iTerminal.Application.Services.YubiKey.IYubiKeyService>(),
            services.GetService<iTerminal.Application.Services.YubiKey.YubiKeyPasswordProtection>(),
            services.GetRequiredService<iTerminal.Application.Services.IPasswordManager>())));
    }
}

/// <summary>Ctrl+Shift+F2: the saved screen layouts.</summary>
public sealed class WorkspacesCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Workspaces";

    public override string Description => "Open the workspace manager: save the screen layout (both panels, their sort order and the bottom bar) under a name, and switch back to any saved one.";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, true, false, true);

    protected override Task OpenAsync()
    {
        var workspaces = Screen.Services.GetRequiredService<iTerminal.Application.Services.Workspaces.IWorkspaceService>();
        return Screen.ShowDialogAsync(new Dialogs.WorkspacesDialog(Theme, Screen.Services, workspaces,
            Screen.Services.GetService<iConsole.Services.INotificationService>()));
    }
}

/// <summary>Tools > Plugin manager: the viewer and editor plug-ins.</summary>
public sealed class PluginsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Plugin manager…";

    public override string Description => "Load or unload the viewer and editor plug-ins in the plug-in folder.";

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.PluginsDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Plugins.IPluginManagerService>()));
}

/// <summary>Tools > Software updates: the operating system's pending updates.</summary>
public sealed class SoftwareUpdatesCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Software updates";

    public override string Description => iConsole.Localization.UiText.Get("SoftwareUpdates.CommandDescription", "Show the pending Windows or Linux updates and install them.");

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.SoftwareUpdatesDialog(Theme, Screen.Services, new SoftwareUpdatesModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.SoftwareUpdates.ISoftwareUpdateService>())));
}

/// <summary>Apps > Network tools: ping, traceroute, lookups, whois, port check, headers and subnet scan.</summary>
public sealed class NetworkToolsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Network tools";

    public override string Description => "Ping, traceroute, DNS and reverse DNS lookups, whois, a port check and web headers, for a host you type.";

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.NetworkToolsDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.NetworkTools.INetworkToolService>()));
}

/// <summary>Ctrl+Shift+B: the performance benchmark.</summary>
public sealed class BenchmarkCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Performance benchmark";
    public override string Description => "Measure the speed of the disks and the processor.";

    public override Key? Key { get; init; } = new(ConsoleKey.B, true, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.BenchmarkDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Benchmark.IPerformanceBenchmarkService>()));
}

/// <summary>Security > Edit metadata: the tags of an MP3 or FLAC, or the text of a JPEG or PNG, under the cursor.</summary>
public sealed class MetadataCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Edit metadata";
    public override string Description => "Edit or strip the metadata of the file under the cursor.";

    protected override async Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { IsFolder: false } entry)
        {
            return;
        }
        var path = Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), entry.Name);
        if (iTerminal.Application.Services.Music.AudioTagWriter.CanWrite(path))
        {
            var tags = iTerminal.Application.Services.Music.MusicTagReader.ReadAll(path);
            await Screen.ShowDialogAsync(new Dialogs.TagsDialog(Theme, Screen.Services, new TagsModel(path, tags), entry.Name));
        }
        else if (iTerminal.Application.Services.Images.ImageMetadataWriter.CanWrite(path))
        {
            var current = iTerminal.Application.Services.Images.ImageMetadataEdit.From(iTerminal.Application.Services.Images.ImageInfoReader.ReadFile(path));
            await Screen.ShowDialogAsync(new Dialogs.ImageTextDialog(Theme, Screen.Services, new ImageTextModel(path, current), entry.Name));
        }
        else
        {
            Screen.ViewModel.Status = "Metadata can be written to MP3, FLAC, JPEG and PNG files.";
        }
    }
}

/// <summary>Command > File transfer: serves the selected files to a phone on the same network.</summary>
public sealed class FileTransferCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "File transfer";

    public override string Description => "Share the selected files on this network: a QR code and a link open them in a phone's browser while this dialog is open.";

    protected override Task OpenAsync()
    {
        var folder = Screen.ViewModel.FolderOf(Screen.ActiveSide);
        IReadOnlyList<string> paths = [.. ActiveSelection().Select(entry => Path.Combine(folder, entry.Name))];
        return Screen.ShowDialogAsync(new Dialogs.FileTransferDialog(Theme, Screen.Services, new FileTransferModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Sharing.IFileShareService>(), paths)));
    }
}

/// <summary>Ctrl+P: prints the file under the cursor and manages the printer's queue.</summary>
public sealed class PrintCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Print";

    public override string Description => "Print the file under the cursor and manage the print queue: hold, resume and cancel jobs.";

    public override Key? Key { get; init; } = new(ConsoleKey.P, false, false, true);

    protected override Task OpenAsync()
    {
        var file = ActiveOperableEntry() is { IsFolder: false } entry
            ? Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), entry.Name)
            : null;
        return Screen.ShowDialogAsync(new Dialogs.PrintDialog(Theme, Screen.Services, new PrintModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Printing.IPrintService>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.ISettingsService>(), file)));
    }
}

/// <summary>Ctrl+Shift+F10: the computer's name, environment variables and time zone.</summary>
public sealed class SystemSettingsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "System settings";

    public override string Description => "Change the computer name, workgroup, environment variables and time zone.";

    public override Key? Key { get; init; } = new(ConsoleKey.F10, true, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.SystemSettingsDialog(Theme, Screen.Services, new SystemSettingsModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.SystemSettings.ISystemSettingsService>())));
}

/// <summary>Ctrl+F2: the AI models of the local and remote sources.</summary>
public sealed class AiModelsCommand(MainScreen screen, bool info) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => info ? "AI model info" : "AI manager";

    public override string Description => "List the AI model sources and their models; use, download, delete, load or unload a model.";

    public override Key? Key { get; init; } = info ? new(ConsoleKey.F2, false, false, true) : null;

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.AiModelsDialog(Theme, Screen.Services, new AiModelsModel(
            Screen.Services.GetRequiredService<iTerminal.Application.AI.IAiModelSelection>(),
            Screen.ViewModel.Chat,
            Screen.Services.GetServices<iTerminal.Application.AI.IAiModelSource>(),
            Screen.Services.GetRequiredService<iTerminal.Application.AI.IAiProviderInstaller>())));
}

/// <summary>Ctrl+F1: favourites, drives, history and other places to show in the active panel.</summary>
public sealed class FolderSelectorCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Select drive or folder";
    public override string Description => "Choose a drive or a folder to show in the panel.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, false, false, true);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var model = new FolderSelectorModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.ISettingsService>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.FolderHistoryService>(),
            Screen.Services.GetRequiredService<iTerminal.Presentation.Model.DriveInfoModel>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Remote.IRemoteConnectionService>(),
            Screen.ViewModel.FolderOf(side));
        return Screen.ShowDialogAsync(new Dialogs.FolderSelectorDialog(Theme, Screen.Services, model, url => Screen.ViewModel.OpenUrl(side, url),
            () => _ = Screen.NetworkHosts.RunAsync(null)));
    }
}

/// <summary>Ctrl+Shift+J: the Bluetooth devices.</summary>
public sealed class BluetoothCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Bluetooth devices";

    public override string Description => "Scan for, connect, pair and forget Bluetooth devices.";

    public override Key? Key { get; init; } = new(ConsoleKey.J, true, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.BluetoothDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Bluetooth.IBluetoothService>()));
}

/// <summary>System > Users and groups: the local accounts.</summary>
public sealed class UsersAndGroupsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "User and group manager";
    public override string Description => "Manage the users and groups of this machine.";

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.UsersAndGroupsDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.UsersAndGroups.IUserGroupService>(),
            Screen.Services.GetRequiredService<iConsole.Services.IPromptService>()));
}

/// <summary>Ctrl+D: the calendar and its meetings.</summary>
public sealed class CalendarCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Calendar";

    public override string Description => "Open the month calendar, with the day's meetings.";

    public override Key? Key { get; init; } = new(ConsoleKey.D, false, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.CalendarDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iConsole.Services.IDateTimeProviderService>(),
            Screen.Services.GetRequiredService<iTerminal.Presentation.Model.Calendar.MeetingStore>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.NetworkTime.INetworkTimeService>()));
}

/// <summary>Alt+F8: the system's package manager.</summary>
public sealed class PackagesCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Packages";
    public override string Description => "Manage the installed packages.";

    public override Key? Key { get; init; } = new(ConsoleKey.F8, false, true, false);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.PackagesDialog(Theme, Screen.Services, new PackagesModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.PackageManager.IPackageManagerService>())));
}

/// <summary>Ctrl+Shift+F1: the BitTorrent manager.</summary>
public sealed class TorrentsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "BitTorrent";
    public override string Description => "Manage the BitTorrent downloads.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, true, false, true);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var model = new TorrentsModel(Screen.Services.GetRequiredService<iTerminal.Application.Services.Torrents.ITorrentService>());
        return Screen.ShowDialogAsync(new Dialogs.TorrentsDialog(Theme, Screen.Services, model,
            folder => Screen.ViewModel.OpenUrl(side, new iConsole.Data.Url(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar))));
    }
}

/// <summary>Ctrl+Shift+I: scans into the active panel's folder.</summary>
public sealed class ScannerCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Scan";

    public override string Description => "Scan a page or the document feeder, preview it and save it.";

    public override Key? Key { get; init; } = new(ConsoleKey.I, true, false, true);

    protected override Task OpenAsync()
    {
        var dialog = new Dialogs.ScannerDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Scanning.IScanService>());
        // W saves into the folder the panel shows, when that is a local one.
        var side = Screen.ActiveSide;
        dialog.Load(Screen.ViewModel.DriveOf(side) is null ? Screen.ViewModel.FolderOf(side) : null);
        return Screen.ShowDialogAsync(dialog);
    }
}

/// <summary>Ctrl+Shift+G: keeps the active folder's repository in step with its remote.</summary>
public sealed class GitSyncCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Git sync";

    public override string Description => "Open the git sync: the branches, the pull and push options, and any conflicts.";

    public override Key? Key { get; init; } = new(ConsoleKey.G, true, false, true);

    /// <summary>Offered only in a folder of a working tree: a check for a .git entry up the folder chain.</summary>
    protected override Task OpenAsync()
    {
        var folder = Screen.ViewModel.FolderOf(Screen.ActiveSide);
        if (!IsInWorkingTree(folder))
        {
            Screen.ViewModel.Status = "Git sync is for a folder of a git working tree.";
            return Task.CompletedTask;
        }
        return Screen.ShowDialogAsync(new Dialogs.GitSyncDialog(Theme, Screen.Services, new GitSyncModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Git.IGitService>(), folder)));
    }

    private static bool IsInWorkingTree(string folder)
    {
        for (var current = folder; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
        {
            if (Directory.Exists(Path.Combine(current, ".git")) || File.Exists(Path.Combine(current, ".git")))
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>Alt+F2: the saved remote connections.</summary>
public sealed class ConnectionsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Remote connections";
    public override string Description => "Manage the saved remote connections (FTP, SFTP, SMB).";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, false, true, false);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var connections = Screen.Services.GetRequiredService<iTerminal.Application.Services.Remote.IRemoteConnectionService>();
        var model = new ConnectionsModel(connections, Screen.Services.GetRequiredService<iTerminal.Application.Services.Shell.IInteractiveShellService>());
        return Screen.ShowDialogAsync(new Dialogs.ConnectionsDialog(Theme, Screen.Services, model, url => Screen.ViewModel.OpenUrl(side, new iConsole.Data.Url(url))));
    }
}

/// <summary>Games menu: one game, on the shared game page. The game is kept while the app runs, so closing its window does not end it.</summary>
public sealed class GameCommand(MainScreen screen, string title, Func<iTerminal.Application.Games.IGame> game) : FileCommand(screen)
{
    private iTerminal.Application.Games.IGame? _game;

    protected override bool WorksOnDrives => true;

    public override string Title => title;
    public override string Description => "Play a game in a window.";

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.GameDialog(Theme, Screen.Services, new GameModel(_game ??= game(),
            Screen.Services.GetService<iConsole.Services.ITimeProvider>() ?? new iConsole.Services.SystemTimeProvider()), title));
}

/// <summary>Apps > Voice recorder.</summary>
public sealed class VoiceRecorderCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Voice recorder";

    public override string Description => "Record from the microphone to a WAV file, with an optional offline AI transcription (Whisper).";

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.VoiceRecorderDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Voice.IVoiceRecorderService>()));
}

/// <summary>Alt+F3: the document library.</summary>
public sealed class DocumentsCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Documents";
    public override string Description => "Search the indexed documents.";

    public override Key? Key { get; init; } = new(ConsoleKey.F3, false, true, false);

    protected override Task OpenAsync()
    {
        var side = Screen.ActiveSide;
        var model = new DocumentsModel(Screen.Services.GetRequiredService<iTerminal.Application.Services.Documents.IDocumentLibraryService>());
        return Screen.ShowDialogAsync(new Dialogs.DocumentsDialog(Theme, Screen.Services, model, path =>
        {
            var folder = Path.GetDirectoryName(path)! + Path.DirectorySeparatorChar;
            Screen.ViewModel.OpenUrl(side, new iConsole.Data.Url(folder));
        }));
    }
}

/// <summary>Ctrl+G: the git client over the repository of the active folder.</summary>
public sealed class GitCommand(MainScreen screen) : FileCommand(screen)
{
    public override string Title => "Git";

    public override string Description => "Open the Git client (changed files, staging, commit history).";

    public override Key? Key { get; init; } = new(ConsoleKey.G, false, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.GitDialog(Theme, Screen.Services, new GitModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Git.IGitService>(), Screen.ViewModel.FolderOf(Screen.ActiveSide))));
}

/// <summary>Ctrl+W: the mail.</summary>
public sealed class MailCommand(MainScreen screen) : FileCommand(screen)
{
    protected override bool WorksOnDrives => true;

    public override string Title => "Mail";

    public override string Description => "Open the mail client: the inbox (POP3), sending (SMTP) and the address book (LDAP).";

    public override Key? Key { get; init; } = new(ConsoleKey.W, false, false, true);

    protected override Task OpenAsync() =>
        Screen.ShowDialogAsync(new Dialogs.MailDialog(Theme, Screen.Services,
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Mail.MailAccountStore>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Mail.IMailService>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.IPasswordManager>()));
}

/// <summary>Ctrl+S: the web browser. The tabs stay while the application runs.</summary>
public sealed class BrowserCommand(MainScreen screen) : FileCommand(screen)
{
    private iTerminal.Presentation.Model.Web.WebBrowserModel? _browser;

    protected override bool WorksOnDrives => true;

    public override string Title => "Web Browser";

    public override string Description => "Open the Web Browser: a full-screen, text-mode browser with tabs, bookmarks, history, find and forms.";

    public override Key? Key { get; init; } = new(ConsoleKey.S, false, false, true);

    protected override Task OpenAsync()
    {
        _browser ??= new iTerminal.Presentation.Model.Web.WebBrowserModel(
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Web.IWebFetcher>(),
            Screen.Services.GetRequiredService<iTerminal.Application.Services.Web.WebBrowserStore>(),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        return Screen.ShowDialogAsync(new Dialogs.BrowserDialog(Theme, Screen.Services, new BrowserModel(_browser)));
    }
}

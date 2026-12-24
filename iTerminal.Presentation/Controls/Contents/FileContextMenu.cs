using iConsole.Localization;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Interfaces;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Services.DialogCommands;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Application.Services.FileAssociations;

namespace iTerminal.Presentation.Controls.Contents;

/// <summary>
/// What the right-click menu of a panel row offers, worked out from what the panel can already do —
/// nothing here is a feature of its own, which is why the menu can never disagree with the keys.
///
/// <list type="bullet">
/// <item><b>Open</b> is Enter on the row, so a folder is entered, an archive opened and a file run
/// (or opened with the program the user chose for it) exactly as the key would.</item>
/// <item><b>The programs for this type of file</b> come from the file associations: "Open with
/// &lt;name&gt;" for each program that matches the file's name, the user's default first, and the same
/// for editors. Local files only — a program is handed a path.</item>
/// <item><b>The rest are the panel's own commands</b>, listed with the key each is bound to, and
/// only those that can run on this row now (<see cref="ICommand.CanExecute"/>): a link is not offered
/// on a file inside an archive, Extract only on an archive.</item>
/// </list>
/// Nothing is offered on the ".." row, on a row that stands for a container, or on the music drives,
/// whose rows have their own keys.
/// </summary>
public static class FileContextMenu
{
    /// <summary>How many programs of each kind are listed by name; the "…with…" dialog has the rest.</summary>
    internal const int MaxPrograms = 3;

    public static IReadOnlyList<ContextMenuItem> Build(
        IContentModel? model,
        IEnumerable<ICommand> commands,
        FileAssociationRunner? associations,
        Func<Task> open)
    {
        var entry = model?.GetFocusedEntry();
        if (model is null
            || entry is null
            || model is ContentModelMusicBase
            || FocusedEntry.IsParentEntry(entry)
            || entry is IDriveObjectEntry)
        {
            return [];
        }

        var snapshot = commands.ToList();
        var items = new List<(string Title, string Key, Func<Task> Run)>
        {
            (UiText.Get("Ctx.Open", "Open"), "Enter", open),
        };

        var path = FileAssociationRunner.LocalFilePath(entry.Url);
        if (associations is not null && path is not null)
        {
            var name = Path.GetFileName(path);
            foreach (var program in associations.Associations.GetFor(name, FileAssociationKind.Open).Take(MaxPrograms))
            {
                var chosen = program;
                items.Add((string.Format(UiText.Get("Ctx.OpenWith", "Open with {0}"), chosen.Name), string.Empty, () => associations.Start(chosen, path)));
            }

            foreach (var program in associations.Associations.GetFor(name, FileAssociationKind.Edit).Take(MaxPrograms))
            {
                var chosen = program;
                items.Add((string.Format(UiText.Get("Ctx.EditWith", "Edit with {0}"), chosen.Name), string.Empty, () => associations.Start(chosen, path)));
            }
        }

        // In the order a person scans a menu: look at it, change it, move it, pack it, know about it.
        AddKind(items, snapshot, DialogCommandKind.ViewFileDialog, UiText.Get("Ctx.View", "View"));
        AddCommands<EditTextFileDialogCommand>(items, snapshot, UiText.Get("Ctx.Edit", "Edit"));
        AddKind(items, snapshot, DialogCommandKind.OpenWithDialog, null);
        AddKind(items, snapshot, DialogCommandKind.DiffFilesDialog, UiText.Get("Ctx.CompareFiles", "Compare files"));
        AddKind(items, snapshot, DialogCommandKind.CopyDialog, UiText.Get("Ctx.Copy", "Copy"));
        AddKind(items, snapshot, DialogCommandKind.MoveDialog, UiText.Get("Ctx.Move", "Move"));
        AddKind(items, snapshot, DialogCommandKind.DeleteDialog, UiText.Get("Ctx.Delete", "Delete"));
        AddKind(items, snapshot, DialogCommandKind.CompressDialog, UiText.Get("Ctx.Compress", "Compress"));
        AddKind(items, snapshot, DialogCommandKind.ExtractDialog, UiText.Get("Ctx.Extract", "Extract"));
        AddKind(items, snapshot, DialogCommandKind.CreateLinkDialog, UiText.Get("Ctx.CreateLink", "Create link"));
        AddKind(items, snapshot, DialogCommandKind.EditLinkDialog, UiText.Get("Ctx.EditLink", "Edit link"));
        AddKind(items, snapshot, DialogCommandKind.ChecksumDialog, UiText.Get("Ctx.Checksums", "Checksums"));
        AddKind(items, snapshot, DialogCommandKind.HashManifestDialog, UiText.Get("Ctx.HashManifest", "Hash manifest"));
        AddKind(items, snapshot, DialogCommandKind.SignatureDialog, UiText.Get("Ctx.Signatures", "Signatures"));
        AddPrintCommand(items, snapshot);
        AddKind(items, snapshot, DialogCommandKind.FileEncryptionDialog, UiText.Get("Ctx.EncryptDecrypt", "Encrypt / decrypt"));
        AddKind(items, snapshot, DialogCommandKind.SecureWipeDialog, UiText.Get("Ctx.SecureWipe", "Secure wipe"));
        AddKind(items, snapshot, DialogCommandKind.StreamsDialog, UiText.Get("Ctx.StreamsAndAttributes", "Streams and attributes"));
        AddCommands<ScanWithDefenderCommand>(items, snapshot, UiText.Get("Ctx.ScanWithMicrosoftDefender", "Scan with Microsoft Defender"));
        AddCommands<GitPullRebaseCommand>(items, snapshot, null);
        AddKind(items, snapshot, DialogCommandKind.GitSync, null);
        AddKind(items, snapshot, DialogCommandKind.PropertiesDialog, UiText.Get("Ctx.Properties", "Properties"));

        // A panel's commands are initialised more than once as its model changes, so the same
        // command can be in the list several times: one row each is enough.
        items = [.. items.DistinctBy(i => (i.Title, i.Key))];

        return [.. items.Select(i => new ContextMenuItem(EscapeHotKey(i.Title))
        {
            Shortcut = i.Key,
            Execute = () => RunContained(i.Run),
        })];
    }

    /// <summary>A program or command name with an ampersand ("A&amp;B") must not be read as a hot key marker.</summary>
    private static string EscapeHotKey(string title) => title.Replace("&", "&&", StringComparison.Ordinal);

    /// <summary>A command contains its own failures; this only keeps a stray one off the input loop.</summary>
    private static async Task RunContained(Func<Task> run)
    {
        try
        {
            await run();
        }
        catch
        {
            // Deliberately swallowed, as the menu always did.
        }
    }

    /// <summary>
    /// Print always runs (without a file it is the queue manager), so the usual "can it run" test would list it on a folder
    /// or an archive row; the menu offers it only on a local file, and Ctrl+P, the File menu and the palette keep the rest.
    /// </summary>
    private static void AddPrintCommand(List<(string Title, string Key, Func<Task> Run)> items, List<ICommand> commands)
    {
        foreach (var command in commands.Where(c => CommandKindAttribute.KindOf(c) == DialogCommandKind.PrintDialog && c is IPrintableFileCommand { HasPrintableFile: true }))
        {
            var run = command;
            items.Add((UiText.Get("Menu.Print", "Print"), command.KeyDisplayText, () => run.RunAsync(null)));
        }
    }

    /// <summary>Adds the commands of a kind (see <see cref="CommandKindAttribute"/>) that can run on this row.</summary>
    private static void AddKind(
        List<(string Title, string Key, Func<Task> Run)> items,
        List<ICommand> commands,
        DialogCommandKind kind,
        string? title) =>
        AddRunnable(items, commands.Where(command => CommandKindAttribute.KindOf(command) == kind), title);

    private static void AddCommands<TCommand>(
        List<(string Title, string Key, Func<Task> Run)> items,
        List<ICommand> commands,
        string? title)
        where TCommand : ICommand =>
        AddRunnable(items, commands.OfType<TCommand>().Cast<ICommand>(), title);

    private static void AddRunnable(
        List<(string Title, string Key, Func<Task> Run)> items,
        IEnumerable<ICommand> matches,
        string? title)
    {
        foreach (var command in matches)
        {
            bool canExecute;
            try
            {
                canExecute = command.CanExecute();
            }
            catch
            {
                canExecute = false;
            }

            if (!canExecute)
            {
                continue;
            }

            var run = command;
            items.Add((title ?? command.Title, command.KeyDisplayText, () => run.RunAsync(null)));
        }
    }
}

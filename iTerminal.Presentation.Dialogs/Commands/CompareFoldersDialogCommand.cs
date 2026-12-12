using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// Shift+F2: compare the two panels' folders (<see cref="CompareFoldersDialog"/>). Offered whenever
/// both panels show something whose rows can be marked — the music drives and the preview cannot.
/// </summary>
[CommandKind(DialogCommandKind.CompareFoldersDialog)]
public class CompareFoldersDialogCommand(
    CompareFoldersDialog dialog,
    IContentModelService contentModelService)
    : ShowDialogCommand<CompareFoldersDialog>(dialog)
{
    public override string Title => "Compare folders";
    public override string Description => "Compare the two panels' folders, list the differences and mark what to copy across.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F2, true, false, false);

    public override bool CanExecute() =>
        new[] { ContentModelService.Left, ContentModelService.Right }.All(name =>
            contentModelService.ContentModels.FirstOrDefault(m => m.Name == name) is IMarkableContentModel { CanMark: true });
}

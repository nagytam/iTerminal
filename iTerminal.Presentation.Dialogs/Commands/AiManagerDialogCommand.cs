using iTerminal.Presentation.Services.DialogCommands;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

/// <summary>The AI manager: the AI models, their sources, the model the chat uses, and download, delete, load and unload. Listed in the command palette, with no hot key.</summary>
[CommandKind(DialogCommandKind.AiManagerDialog)]
public class AiManagerDialogCommand(AiModelDialog dialog) : ShowDialogCommand<AiModelDialog>(dialog)
{
    public override string Title => "AI manager";
    public override string Description => "List the AI model sources and their models; use, download, delete, load or unload a model.";
}

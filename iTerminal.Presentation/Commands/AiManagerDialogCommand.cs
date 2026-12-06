using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

/// <summary>The AI manager: the local model sources and the models each holds, with load and unload. Listed in the command palette, with no hot key.</summary>
public class AiManagerDialogCommand(AiManagerDialog dialog) : ShowDialogCommand<AiManagerDialog>(dialog)
{
    public override string Title => "AI manager";
    public override string Description => "List the local AI model sources and their models, and load or unload a model.";
}

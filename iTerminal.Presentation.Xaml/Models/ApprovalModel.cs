using iConsole.Data;
using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the AI asks to do: its summary, then every action it would take, for Y to approve or N or Esc to refuse.</summary>
public sealed class ApprovalModel(AiActionApprovalRequest request) : ObservableModel
{
    public string Summary => request.Summary;

    public IReadOnlyList<string> Actions => request.Actions;

    public static string Hint => "Y approve    N or Esc cancel";
}

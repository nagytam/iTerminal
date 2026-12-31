using iTerminal.Presentation.Services;
using iConsole.Localization;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Application.Services.CommandPalette;
using Microsoft.Extensions.AI;
using System.Text;
using iTerminal.Application.AI;

namespace iTerminal.Presentation.AI;

/// <summary>
/// The AI tools that reach every command the command palette (Shift+F1) offers: <c>list_commands</c> lists them with
/// their keys, <c>run_command</c> runs one by its name. Between them they reach every feature the keys reach, including
/// the panel commands (copy, link, encrypt, ...), which the dedicated panel tools do not all cover.
///
/// <para>Running a command is an action on the machine. Like every file-writing tool, <c>run_command</c> previews when
/// <c>confirmed=false</c>, and runs only after the user answers Yes in the app's approval dialog. The model cannot approve
/// its own action. A command runs the same way the palette runs it, so its own confirmations (such as a delete's y/n)
/// still apply.</para>
/// </summary>
public sealed class AiCommandTools(IUiService uiService, AiPanelTools panelTools, IAiActionApprovalService? approvalService = null)
{
    /// <summary>The most commands a listing returns, so a long catalog cannot swamp the model's context.</summary>
    internal const int MaxListedCommands = 200;

    #pragma warning disable S2325 // ListCommands and RunCommand are instance methods; the tool functions bind to this.
    public IReadOnlyList<AITool> Create() =>
    [
        AIFunctionFactory.Create(ListCommands, "list_commands",
            "List the app commands that can run now, with their keys, as the command palette (Shift+F1) lists them. panel: left, right, focused (default) or other, the panel whose commands are offered. query narrows the list to commands whose title, key or description contain every word of it."),
        AIFunctionFactory.Create(RunCommand, "run_command",
            "Run one command from list_commands by its title or English name (case-insensitive). panel: as in list_commands. Without confirmed=true this only previews. With confirmed=true, the app must show an approval dialog and the user must approve there; this argument is not authorization."),
    ];

    internal string ListCommands(string? panel = null, string? query = null)
    {
        if (!TryPanelName(panel, out string panelName, out string error))
        {
            return error;
        }

        IReadOnlyList<PaletteEntry> matches = CommandCatalog.Filter(uiService.CommandsOffered(panelName), query);
        if (matches.Count == 0)
        {
            return "No command that can run now matches. Try a shorter query, or another panel.";
        }

        var sb = new StringBuilder();
        foreach (PaletteEntry entry in matches.Take(MaxListedCommands))
        {
            sb.Append(Label(entry));
            if (entry.Description.Length > 0)
            {
                sb.Append(" - ").Append(entry.Description);
            }
            sb.AppendLine();
        }

        if (matches.Count > MaxListedCommands)
        {
            sb.AppendLine($"... {matches.Count - MaxListedCommands} more: narrow with query.");
        }
        return sb.ToString().TrimEnd();
    }

    internal async Task<string> RunCommand(string name, string? panel = null, bool confirmed = false)
    {
        string wanted = (name ?? string.Empty).Trim();
        if (wanted.Length == 0)
        {
            return "Error: give the name of a command from list_commands.";
        }
        if (!TryPanelName(panel, out string panelName, out string error))
        {
            return error;
        }

        PaletteEntry[] matches = [.. uiService.CommandsOffered(panelName).Where(entry => Matches(entry, wanted))];
        if (matches.Length == 0)
        {
            return $"Error: no command that can run now is called '{wanted}'. Use list_commands to see the names.";
        }
        if (matches.Length > 1)
        {
            return $"Error: '{wanted}' matches {matches.Length} commands: {string.Join("; ", matches.Select(Label))}. Give the exact title.";
        }

        PaletteEntry entry = matches[0];
        string label = Label(entry);
        string operation = $"running the command '{label}'";
        if (!confirmed)
        {
            return $"Preview, nothing changed: {operation}. Ask the user to confirm, then call again with confirmed=true.";
        }
        if (approvalService is null)
        {
            return "Error: AI action approval is unavailable; nothing was run.";
        }

        string summary = string.Format(
            UiText.Get("Ai.Approval.WriteSummary", "AI requests {0}. Review every action below."),
            operation);
        bool approved = await approvalService.ConfirmAsync(new AiActionApprovalRequest(summary, [$"Run command: {label}"]));
        if (!approved)
        {
            return "The user did not approve the command; nothing was run.";
        }

        bool ran = await uiService.RunCommandAsync(panelName, entry);
        return ran ? $"Ran '{label}'." : $"'{label}' did not run: it cannot run now.";
    }

    private bool TryPanelName(string? panel, out string panelName, out string error)
    {
        var model = panelTools.ResolvePanel(panel);
        if (model is null)
        {
            panelName = string.Empty;
            error = $"Error: there is no '{panel ?? "focused"}' panel. Use left, right, focused or other.";
            return false;
        }

        if (model.Name != PanelNames.Left && model.Name != PanelNames.Right)
        {
            panelName = string.Empty;
            error = "Error: commands run for the file panels only. Use left, right, focused or other.";
            return false;
        }

        panelName = model.Name;
        error = string.Empty;
        return true;
    }

    private static bool Matches(PaletteEntry entry, string wanted) =>
        string.Equals(entry.Title, wanted, StringComparison.OrdinalIgnoreCase)
        || string.Equals(entry.Name, wanted, StringComparison.OrdinalIgnoreCase)
        || string.Equals(Label(entry), wanted, StringComparison.OrdinalIgnoreCase);

    private static string Label(PaletteEntry entry) =>
        entry.Key.Length > 0 ? $"{entry.Title} [{entry.Key}]" : entry.Title;
}

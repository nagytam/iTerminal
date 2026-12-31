using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The fields of one agent while it is added or changed.</summary>
public sealed class AiAgentModel(AiAgentDefinition? previous, Func<AiAgentDefinition, AiAgentDefinition?, string?> save) : ObservableModel
{
    private string _name = previous?.Name ?? string.Empty;
    private string _description = previous?.Description ?? string.Empty;
    private string _instructions = OneLine(previous?.Instructions ?? string.Empty);
    private string _subagents = string.Join(", ", previous?.Subagents ?? []);
    private string _status = string.Empty;

    public string Name { get => _name; set => Set(ref _name, value); }

    public string Description { get => _description; set => Set(ref _description, value); }

    public string Instructions { get => _instructions; set => Set(ref _instructions, value); }

    public string Subagents { get => _subagents; set => Set(ref _subagents, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>True when the agent was saved; otherwise <see cref="Status"/> says why not.</summary>
    public bool Save()
    {
        // The field holds one line: instructions of several lines that were not touched are kept as they were.
        string typed = (Instructions ?? string.Empty).Trim();
        string instructions = previous is not null && typed == OneLine(previous.Instructions).Trim() ? previous.Instructions : typed;
        var agent = new AiAgentDefinition((Name ?? string.Empty).Trim(), (Description ?? string.Empty).Trim(), instructions, previous?.Enabled ?? true)
        {
            Subagents = [.. (Subagents ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)],
        };
        string? problem = save(agent, previous);
        Status = problem ?? string.Empty;
        return problem is null;
    }

    private static string OneLine(string text) => text.ReplaceLineEndings(" ");
}

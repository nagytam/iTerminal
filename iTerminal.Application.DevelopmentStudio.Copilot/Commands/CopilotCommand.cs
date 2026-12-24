namespace iTerminal.Application.DevelopmentStudio.Copilot.Commands;

/// <summary>What the chat's input line asks for: a prompt for the agent, or one of the studio's own commands.</summary>
public enum CopilotCommandKind
{
    /// <summary>Plain text: sent to the agent as a prompt.</summary>
    Prompt,

    /// <summary>/help: lists the commands.</summary>
    Help,

    /// <summary>/skills or /agents: opens the skill and agent manager.</summary>
    Manage,

    /// <summary>/agent: lists the agents, selects one by name, or returns to the default with off.</summary>
    Agent,

    /// <summary>/workflows: lists the workflows.</summary>
    Workflows,

    /// <summary>/workflow name request: runs a workflow on the request.</summary>
    Workflow,

    /// <summary>/new: starts a new session in the folder; the old one stays open in the manager's list until closed.</summary>
    New,

    /// <summary>/stop: stops the turn in progress.</summary>
    Stop,

    /// <summary>A slash command the studio does not know.</summary>
    Unknown,
}

/// <summary>A parsed input line. <see cref="Argument"/> is the first word after the command and <see cref="Rest"/> the remainder.</summary>
public sealed record CopilotCommand(CopilotCommandKind Kind, string Argument, string Rest, string Input)
{
    /// <summary>Parses one input line. Text that does not start with a slash is a prompt, whatever it contains.</summary>
    public static CopilotCommand Parse(string? input)
    {
        string text = (input ?? string.Empty).Trim();
        if (!text.StartsWith('/'))
        {
            return new CopilotCommand(CopilotCommandKind.Prompt, string.Empty, text, text);
        }

        int space = text.IndexOfAny([' ', '\t']);
        string name = (space < 0 ? text[1..] : text[1..space]).ToLowerInvariant();
        string after = space < 0 ? string.Empty : text[(space + 1)..].Trim();
        int argumentEnd = after.IndexOfAny([' ', '\t']);
        string argument = argumentEnd < 0 ? after : after[..argumentEnd];
        string rest = argumentEnd < 0 ? string.Empty : after[(argumentEnd + 1)..].Trim();

        CopilotCommandKind kind = name switch
        {
            "help" or "?" => CopilotCommandKind.Help,
            "skills" or "agents" or "manage" => CopilotCommandKind.Manage,
            "agent" => CopilotCommandKind.Agent,
            "workflows" => CopilotCommandKind.Workflows,
            "workflow" => CopilotCommandKind.Workflow,
            "new" => CopilotCommandKind.New,
            "stop" => CopilotCommandKind.Stop,
            _ => CopilotCommandKind.Unknown,
        };

        // /agent takes the whole rest of the line as the name; /workflow takes the workflow's name, then the request.
        if (kind == CopilotCommandKind.Agent)
        {
            return new CopilotCommand(kind, after, string.Empty, text);
        }

        return new CopilotCommand(kind, kind == CopilotCommandKind.Unknown ? name : argument, rest, text);
    }
}

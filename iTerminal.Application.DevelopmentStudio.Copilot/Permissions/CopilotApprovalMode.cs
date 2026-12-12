namespace iTerminal.Application.DevelopmentStudio.Copilot.Permissions;

/// <summary>How the agent's actions are approved. Reads are always approved; the mode decides the rest.</summary>
public enum CopilotApprovalMode
{
    /// <summary>Each action that changes something, runs a command or reaches the network waits for the user's y or n.</summary>
    Ask,

    /// <summary>Only reads are approved; every other action is refused without asking.</summary>
    ReadOnly,
}

/// <summary>What the component does with one permission request of the agent.</summary>
public enum CopilotPermissionDecision
{
    Approve,
    Ask,
    Deny,
}

/// <summary>The approval rule as a pure function of the request's kind and the mode, so the rule is tested without the runtime.</summary>
public static class CopilotPermissionPolicy
{
    /// <summary>The kind of permission request that reads a file; the only kind approved without asking.</summary>
    public const string ReadKind = "read";

    /// <summary>
    /// Reads are approved. In <see cref="CopilotApprovalMode.Ask"/> mode every other kind waits for the user; in
    /// <see cref="CopilotApprovalMode.ReadOnly"/> mode it is refused. Nothing is approved without the user, so there is no approve-all.
    /// </summary>
    public static CopilotPermissionDecision Decide(string kind, CopilotApprovalMode mode)
    {
        if (kind == ReadKind) return CopilotPermissionDecision.Approve;
        return mode == CopilotApprovalMode.Ask ? CopilotPermissionDecision.Ask : CopilotPermissionDecision.Deny;
    }
}

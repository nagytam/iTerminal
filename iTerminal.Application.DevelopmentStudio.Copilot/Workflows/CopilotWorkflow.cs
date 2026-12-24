namespace iTerminal.Application.DevelopmentStudio.Copilot.Workflows;

/// <summary>
/// A fixed sequence of prompts the agent runs in one chat, closed by a check. When the check fails its output goes back to the agent
/// as a repair prompt, up to <see cref="MaxRepairs"/> times.
/// </summary>
/// <param name="Name">The name the chat's <c>/workflow</c> command selects it by.</param>
/// <param name="Description">What it does, as <c>/workflow</c> lists it.</param>
/// <param name="Steps">The prompts in order; <c>{request}</c> is replaced by what the user asked for.</param>
/// <param name="VerifyCommand">The command that checks the result, run in the chat's folder; empty for no check.</param>
/// <param name="MaxRepairs">How many repair turns a failed check gets before the workflow gives up.</param>
public sealed record CopilotWorkflow(string Name, string Description, IReadOnlyList<string> Steps, string VerifyCommand, int MaxRepairs);

/// <summary>The outcome of one run of the check: whether it passed, and its output (the tail of it goes to the agent when it fails).</summary>
public sealed record CopilotVerdict(bool Passed, string Output);

/// <summary>How a workflow ended: whether it succeeded, how many repair turns it took, and what the chat is told.</summary>
public sealed record CopilotWorkflowResult(bool Succeeded, int Repairs, string Message);

/// <summary>The workflows the chat offers, and the text they send.</summary>
public static class CopilotWorkflows
{
    /// <summary>What a step's text uses where the request goes.</summary>
    public const string RequestPlaceholder = "{request}";

    /// <summary>The longest output the agent is sent back when a check fails; the end of it is where the errors are.</summary>
    public const int MaxOutputForRepair = 3000;

    public static IReadOnlyList<CopilotWorkflow> BuiltIn { get; } =
    [
        new(
            "implement",
            "Plan, carry the plan out, then build until it compiles",
            [
                "Plan the change for this request: {request}. List the files you will touch and the tests you will add. Do not edit files yet.",
                "Carry out the plan for this request: {request}. Keep to the plan and to the code around it.",
            ],
            "dotnet build",
            MaxRepairs: 2),
        new(
            "test-first",
            "Write the failing tests, then make them pass",
            [
                "Write the tests for this request: {request}. They must fail for the reason the request describes. Do not change production code yet.",
                "Make the tests for this request pass: {request}. Change production code only where the tests require it.",
            ],
            "dotnet test",
            MaxRepairs: 3),
        new(
            "review",
            "Review the uncommitted change in this folder, without editing",
            ["Review the uncommitted change in this folder against this request: {request}. Report the bugs, missing tests and risks you find, most serious first. Do not edit any file."],
            VerifyCommand: string.Empty,
            MaxRepairs: 0),
    ];

    /// <summary>The workflow with this name (case ignored), or null.</summary>
    public static CopilotWorkflow? Find(string name) =>
        BuiltIn.FirstOrDefault(workflow => workflow.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>A step's text with the request put in.</summary>
    public static string Render(string step, string request) => step.Replace(RequestPlaceholder, request, StringComparison.Ordinal);

    /// <summary>The prompt that sends a failed check back to the agent with the end of its output.</summary>
    public static string RepairPrompt(string command, string output) =>
        $"The check `{command}` failed. Fix the errors below, keeping to the request.\n\n{Tail(output)}";

    /// <summary>The last <see cref="MaxOutputForRepair"/> characters of the output, with a mark when some were cut.</summary>
    public static string Tail(string output)
    {
        string trimmed = output.Trim();
        return trimmed.Length <= MaxOutputForRepair ? trimmed : "…" + trimmed[^MaxOutputForRepair..];
    }
}

/// <summary>
/// Runs a workflow in a chat: each step is sent as a turn, then the check runs; a failed check is repaired by a turn with its output.
/// The sending and the check are delegates, so the sequence and its limits are tested without a runtime or a process.
/// </summary>
public static class CopilotWorkflowRunner
{
    /// <summary>
    /// Runs the steps, then the check. <paramref name="send"/> returns false when the turn failed or could not start, which ends the
    /// workflow. <paramref name="verify"/> is null when the folder has nothing to check; a workflow with no check then succeeds after its steps.
    /// </summary>
    public static async Task<CopilotWorkflowResult> RunAsync(
        CopilotWorkflow workflow,
        string request,
        Func<string, CancellationToken, Task<bool>> send,
        Func<CancellationToken, Task<CopilotVerdict>>? verify,
        Action<string> report,
        CancellationToken cancellationToken = default)
    {
        for (int index = 0; index < workflow.Steps.Count; index++)
        {
            report($"{workflow.Name}: step {index + 1} of {workflow.Steps.Count}");
            if (!await send(CopilotWorkflows.Render(workflow.Steps[index], request), cancellationToken))
            {
                return new CopilotWorkflowResult(false, 0, $"{workflow.Name} stopped at step {index + 1}: the turn failed.");
            }
        }

        if (verify is null || string.IsNullOrWhiteSpace(workflow.VerifyCommand))
        {
            return new CopilotWorkflowResult(true, 0, $"{workflow.Name} finished; there was nothing to check.");
        }

        int repairs = 0;
        while (true)
        {
            report($"{workflow.Name}: checking with {workflow.VerifyCommand}");
            CopilotVerdict verdict = await verify(cancellationToken);
            if (verdict.Passed)
            {
                return new CopilotWorkflowResult(true, repairs, $"{workflow.Name} finished; the check passed after {repairs} repair(s).");
            }

            if (repairs >= workflow.MaxRepairs)
            {
                return new CopilotWorkflowResult(false, repairs, $"{workflow.Name} stopped: the check still fails after {repairs} repair(s).");
            }

            repairs++;
            report($"{workflow.Name}: repair {repairs} of {workflow.MaxRepairs}");
            if (!await send(CopilotWorkflows.RepairPrompt(workflow.VerifyCommand, verdict.Output), cancellationToken))
            {
                return new CopilotWorkflowResult(false, repairs, $"{workflow.Name} stopped: the repair turn failed.");
            }
        }
    }
}

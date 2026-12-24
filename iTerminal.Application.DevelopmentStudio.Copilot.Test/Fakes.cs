using iTerminal.Application.Services;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

/// <summary>A settings table held in memory.</summary>
internal sealed class MemorySettings : ISettingsService
{
    public Dictionary<string, string> Values { get; } = [];
    public bool IsDirty => false;
    public string? Get(string key) => Values.TryGetValue(key, out string? value) ? value : null;
    public bool? GetAsBool(string key, bool? defaultValue = false) => Values.TryGetValue(key, out string? value) && bool.TryParse(value, out bool parsed) ? parsed : defaultValue;
    public void Set(string key, string value) => Values[key] = value;
    public void Write() { }
}

/// <summary>A git runner that answers the git commands the worktree service sends, and records each command it was asked to run.</summary>
internal sealed class FakeGit : IDevelopmentProcessRunner
{
    public string? RepositoryRoot { get; set; }
    public List<string> WorktreeListLines { get; } = [];
    public int RemoveExitCode { get; set; }
    public List<string> Commands { get; } = [];

    public Task<int> RunAsync(ProcessCommand command, Action<string> onOutputLine, CancellationToken cancellationToken = default)
    {
        string joined = string.Join(' ', command.Arguments);
        Commands.Add(joined);
        if (command.Arguments[0] == "rev-parse")
        {
            if (RepositoryRoot is null) return Task.FromResult(128);
            onOutputLine(RepositoryRoot);
            return Task.FromResult(0);
        }

        if (command.Arguments[1] == "list")
        {
            foreach (string line in WorktreeListLines) onOutputLine(line);
            return Task.FromResult(0);
        }

        if (command.Arguments[1] == "remove")
        {
            if (RemoveExitCode != 0) onOutputLine("fatal: contains modified or untracked files");
            return Task.FromResult(RemoveExitCode);
        }

        return Task.FromResult(0);
    }
}

/// <summary>A runtime whose sessions answer with the prompt they are given, and which keep the last start request for the test to inspect.</summary>
internal sealed class FakeRuntime : ICopilotRuntime
{
    public List<CopilotSessionStart> Starts { get; } = [];
    public List<FakeRuntimeSession> Sessions { get; } = [];
    public Exception? SendFailure { get; set; }
    public CopilotRuntimeStatus Status { get; set; } = new(true, "tester", string.Empty, ["model-a"]);

    public Task<CopilotRuntimeStatus> GetStatusAsync(Settings.CopilotOptions options, CancellationToken cancellationToken = default) => Task.FromResult(Status);

    public Task<ICopilotRuntimeSession> StartSessionAsync(CopilotSessionStart start, CancellationToken cancellationToken = default)
    {
        Starts.Add(start);
        var session = new FakeRuntimeSession(this);
        Sessions.Add(session);
        return Task.FromResult<ICopilotRuntimeSession>(session);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed class FakeRuntimeSession(FakeRuntime owner) : ICopilotRuntimeSession
{
    public bool Disposed { get; private set; }
    public List<string> Prompts { get; } = [];
    public List<string> SelectedAgents { get; } = [];
    public List<(string Name, bool Enabled)> SkillChanges { get; } = [];
    public List<CopilotAgentInfo> Agents { get; set; } = [new("reviewer", "Reviews the change", false), new("explore", "Explores the code", false)];
    /// <summary>What the next send answers: the replies it gives, the activity it reports, and whether it fails.</summary>
    public Func<string, bool>? Turn { get; set; }

    public Task SendAsync(string prompt, Action<string> onMessage, Action<string> onActivity, CancellationToken cancellationToken = default)
    {
        Prompts.Add(prompt);
        if (owner.SendFailure is { } failure) return Task.FromException(failure);
        if (Turn is { } turn && !turn(prompt))
        {
            return Task.FromException(new InvalidOperationException("the turn failed"));
        }
        onActivity("read_file");
        onMessage("echo: " + prompt);
        return Task.CompletedTask;
    }

    public Task AbortAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<IReadOnlyList<CopilotAgentInfo>> ListAgentsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CopilotAgentInfo>>(Agents.Select(agent => agent with { IsSelected = agent.Name == SelectedAgents.LastOrDefault() }).ToList());

    public Task SelectAgentAsync(string? name, CancellationToken cancellationToken = default)
    {
        SelectedAgents.Add(name ?? string.Empty);
        return Task.CompletedTask;
    }

    public Task SetSkillEnabledAsync(string name, bool enabled, CancellationToken cancellationToken = default)
    {
        SkillChanges.Add((name, enabled));
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}

using iTerminal.Application.DevelopmentStudio.Copilot.Commands;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Workflows;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>
/// The Copilot chat of a folder: one session, its transcript, a y/n for each thing the agent asks to do, and the chat's own commands
/// (<c>/help</c> lists them). In a git repository a new session works in a worktree of its own. A workflow runs its steps in the
/// session and checks the result with a build or a test, sending a failure back to the agent.
/// </summary>
public sealed class CopilotModel : ObservableModel, IDisposable
{
    public const string Footer = "Enter send  F2 skills & agents  Esc stop/close  PgUp/PgDn scroll";

    /// <summary>The line /help writes into the transcript.</summary>
    public const string Help =
        "/agent [name|off]  list, select or clear the agent · /skills or /agents  manage skills and agents · /workflows  list workflows · /workflow <name> <request>  run one · /new  start a new session · /stop  stop the turn · /help";

    private readonly CopilotSessionManager _sessions;
    private readonly IDevelopmentProcessRunner _runner;
    private readonly string _folder;
    private readonly object _gate = new();
    private readonly List<CopilotMessage> _pending = [];
    private IReadOnlyList<string> _shown = [];
    private string _prompt = string.Empty;
    private string _status = "Ask Copilot about this folder. /help lists the commands.";
    private CopilotChatSession? _session;
    private Task? _sending;
    private CancellationTokenSource? _running;
    private string? _progress;
    private (CopilotApprovalRequest Request, TaskCompletionSource<bool> Answer)? _asked;
    private int _back;

    public CopilotModel(CopilotSessionManager sessions, IDevelopmentProcessRunner runner, string folder)
    {
        _sessions = sessions;
        _runner = runner;
        _folder = folder;
        // A session outlives the page: reopening it shows the same conversation.
        _session = sessions.Sessions.LastOrDefault(session => !session.IsClosed);
        _sessions.ApprovalHandler = ApproveAsync;
    }

    public string Prompt { get => _prompt; set => Set(ref _prompt, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public IReadOnlyList<string> Lines
    {
        get => _shown;
        private set
        {
            _shown = value;
            OnPropertyChanged(nameof(Lines));
        }
    }

    public bool IsAsking => _asked is not null;

    public bool IsBusy => _sending is { IsCompleted: false };

    /// <summary>Whether the input line asks for the skill and agent manager, which the dialog opens (the model cannot open dialogs).</summary>
    public bool WantsManager => CopilotCommand.Parse(Prompt).Kind == CopilotCommandKind.Manage;

    /// <summary>Sends the input line: a prompt to the agent, or one of the chat's commands.</summary>
    public void Send()
    {
        CopilotCommand command = CopilotCommand.Parse(Prompt);
        if (command.Kind == CopilotCommandKind.Manage || string.IsNullOrWhiteSpace(command.Input))
        {
            return;
        }

        if (IsBusy && command.Kind is not (CopilotCommandKind.Help or CopilotCommandKind.Stop or CopilotCommandKind.Unknown))
        {
            Status = "Copilot is still working. /stop ends the turn.";
            return;
        }

        Prompt = string.Empty;
        _back = 0;
        switch (command.Kind)
        {
            case CopilotCommandKind.Prompt:
                Status = "Copilot is working…";
                Run(async (session, token) => await session.SendAsync(command.Input, token));
                break;
            case CopilotCommandKind.Help:
                Note(CopilotRole.Activity, Help);
                break;
            case CopilotCommandKind.Workflows:
                Note(CopilotRole.Activity, string.Join("\n", CopilotWorkflows.BuiltIn.Select(workflow => $"/workflow {workflow.Name}  {workflow.Description}")));
                break;
            case CopilotCommandKind.Workflow:
                StartWorkflow(command);
                break;
            case CopilotCommandKind.Agent:
                StartAgentCommand(command.Argument);
                break;
            case CopilotCommandKind.New:
                StartNewSession();
                break;
            case CopilotCommandKind.Stop:
                Stop();
                break;
            default:
                Note(CopilotRole.Error, $"Unknown command /{command.Argument}. /help lists the commands.");
                break;
        }
    }

    public void Answer(bool yes)
    {
        var asked = _asked;
        _asked = null;
        asked?.Answer.TrySetResult(yes);
        Status = yes ? "Allowed." : "Refused.";
    }

    /// <summary>Stops the turn or the workflow in progress, or answers a question with no.</summary>
    public void Stop()
    {
        if (IsAsking)
        {
            Answer(false);
        }
        _running?.Cancel();
        if (_session is { } session)
        {
            _ = Task.Run(() => session.AbortAsync());
        }
    }

    public void Scroll(int lines) => _back = Math.Max(0, _back + lines);

    public void Tick(int width, int height)
    {
        if (_asked is { } asked)
        {
            Status = $"Allow {asked.Request.Kind}: {asked.Request.Summary}? (y/n)";
        }
        else if (_sending is { IsCompleted: true } sent)
        {
            _sending = null;
            _running?.Dispose();
            _running = null;
            _progress = null;
            Status = sent.IsCompletedSuccessfully ? "Done." : sent.Exception?.GetBaseException().Message ?? "Cancelled.";
        }
        else if (_sending is not null && _progress is { } progress)
        {
            Status = progress;
        }

        List<CopilotMessage> messages;
        lock (_gate) messages = _session is { } session ? [.. session.Transcript] : [.. _pending];
        List<string> lines = [];
        foreach (var message in messages)
        {
            var text = $"{message.Role}: {message.Text}";
            foreach (var part in text.ReplaceLineEndings("\n").Split('\n'))
            {
                var at = 0;
                do
                {
                    lines.Add(part.Substring(at, Math.Min(Math.Max(1, width), part.Length - at)));
                    at += Math.Max(1, width);
                }
                while (at < part.Length);
            }
        }
        _back = Math.Min(_back, Math.Max(0, lines.Count - height));
        var shown = lines.SkipLast(_back).TakeLast(Math.Max(1, height)).ToList();
        if (!shown.SequenceEqual(Lines))
        {
            Lines = shown;
        }
    }

    public void Dispose()
    {
        _asked?.Answer.TrySetResult(false);
        _asked = null;
        _running?.Cancel();
        _sessions.ApprovalHandler = null;
    }

    /// <summary>Runs a workflow in the session: its steps, then the check, with the progress on the status line.</summary>
    private void StartWorkflow(CopilotCommand command)
    {
        CopilotWorkflow? workflow = CopilotWorkflows.Find(command.Argument);
        if (workflow is null)
        {
            Note(CopilotRole.Error, $"No workflow named {command.Argument}. /workflows lists them.");
            return;
        }

        if (string.IsNullOrWhiteSpace(command.Rest))
        {
            Note(CopilotRole.Error, $"Give the request after the workflow name: /workflow {workflow.Name} <request>.");
            return;
        }

        Status = $"{workflow.Name} started.";
        var cancellation = new CancellationTokenSource();
        _running = cancellation;
        _sending = Task.Run(async () =>
        {
            CopilotChatSession session = await EnsureSessionAsync();
            CopilotWorkflowResult result = await CopilotWorkflowRunner.RunAsync(
                workflow,
                command.Rest,
                async (prompt, token) => await session.SendAsync(prompt, token) && !session.LastTurnFailed,
                Verifier(session.WorkingDirectory, workflow.VerifyCommand),
                progress => _progress = progress,
                cancellation.Token);
            session.Note(result.Succeeded ? CopilotRole.Activity : CopilotRole.Error, result.Message);
        });
    }

    /// <summary>
    /// The check a workflow runs in the folder: its command, run with the studio's process runner. Null when the workflow has no
    /// command or the folder holds no solution or project for it to check.
    /// </summary>
    private Func<CancellationToken, Task<CopilotVerdict>>? Verifier(string folder, string command)
    {
        string[] parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !HasProject(folder))
        {
            return null;
        }

        return async cancellationToken =>
        {
            List<string> output = [];
            int code = await _runner.RunAsync(new ProcessCommand(parts[0], parts[1..], folder), line => { lock (output) output.Add(line); }, cancellationToken);
            lock (output) return new CopilotVerdict(code == 0, string.Join('\n', output));
        };
    }

    private void StartAgentCommand(string argument)
    {
        if (argument.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            Status = "Agent: default.";
            Run(async (session, token) =>
            {
                await session.SelectAgentAsync(null, token);
                return true;
            });
            return;
        }

        Status = argument.Length == 0 ? "Listing the agents…" : $"Selecting {argument}…";
        Run(async (session, token) =>
        {
            if (argument.Length == 0)
            {
                IReadOnlyList<CopilotAgentInfo> agents = await session.ListAgentsAsync(token);
                session.Note(CopilotRole.Activity, agents.Count == 0
                    ? "No agents: add a custom agent (*.agent.md) to a folder in the Copilot settings."
                    : string.Join("\n", agents.Select(agent => $"{(agent.IsSelected ? "*" : " ")} {agent.Name}  {agent.Description}")));
                return true;
            }

            await session.SelectAgentAsync(argument, token);
            return true;
        });
    }

    private void StartNewSession()
    {
        CopilotChatSession? old;
        lock (_gate)
        {
            old = _session;
            _session = null;
            _pending.Clear();
        }

        if (old is not null)
        {
            _ = Task.Run(() => _sessions.CloseAsync(old));
        }

        Status = "A new session starts with your next prompt.";
    }

    /// <summary>Runs one action on the session on a background task; the session is started on the first one.</summary>
    private void Run(Func<CopilotChatSession, CancellationToken, Task<bool>> action)
    {
        var cancellation = new CancellationTokenSource();
        _running = cancellation;
        _sending = Task.Run(async () =>
        {
            CopilotChatSession session = await EnsureSessionAsync();
            await action(session, cancellation.Token);
        });
    }

    /// <summary>The session of this folder, started (with its worktree) when there is none. Notes written before it started go into it.</summary>
    private async Task<CopilotChatSession> EnsureSessionAsync()
    {
        if (_session is { IsClosed: false } open)
        {
            return open;
        }

        CopilotChatSession created = await _sessions.NewSessionAsync(_folder);
        lock (_gate)
        {
            foreach (CopilotMessage note in _pending)
            {
                created.Note(note.Role, note.Text);
            }

            _pending.Clear();
            _session = created;
        }

        return created;
    }

    /// <summary>Writes a line into the transcript: into the session when there is one, otherwise into the notes it will get.</summary>
    private void Note(CopilotRole role, string text)
    {
        lock (_gate)
        {
            if (_session is { } session)
            {
                session.Note(role, text);
            }
            else
            {
                _pending.Add(new CopilotMessage(role, text));
            }
        }
    }

    /// <summary>Whether the folder holds a solution or project a build can check. A folder without one has nothing to check.</summary>
    private static bool HasProject(string folder)
    {
        try
        {
            return Directory.Exists(folder)
                && Directory.EnumerateFiles(folder).Any(file => file.EndsWith(".sln", StringComparison.OrdinalIgnoreCase)
                    || file.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
                    || file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private async Task<bool> ApproveAsync(CopilotApprovalRequest request, CancellationToken cancellationToken)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _asked = (request, answer);
        await using var registration = cancellationToken.Register(() => answer.TrySetResult(false));
        return await answer.Task;
    }
}

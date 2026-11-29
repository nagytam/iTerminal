using iTerminal.Core.Model.Dotnet;
using iTerminal.Core.Services.Dotnet;
using iTerminal.Core.Services.Sdk;
using iTerminal.DevelopmentStudio.Model;
using iTerminal.DevelopmentStudio.Services;

namespace iTerminal.DevelopmentStudio.Workloads.Testing;

/// <summary>Records every command and replays scripted output and an exit code.</summary>
public sealed class FakeProcessRunner : IDevelopmentProcessRunner
{
    public List<ProcessCommand> Commands { get; } = [];

    public List<string> Output { get; set; } = [];

    public int ExitCode { get; set; }

    /// <summary>The exit code of one command, when set; otherwise <see cref="ExitCode"/>.</summary>
    public Func<ProcessCommand, int>? ExitCodeFor { get; set; }

    /// <summary>Runs for each command before its output is replayed (a test writes the files a real tool would).</summary>
    public Action<ProcessCommand>? OnRun { get; set; }

    /// <summary>The output of one command, when set; otherwise <see cref="Output"/>.</summary>
    public Func<ProcessCommand, IReadOnlyList<string>>? OutputFor { get; set; }

    /// <summary>When set, a command runs until its cancellation token fires, as a long build does, and then returns a negative exit code.</summary>
    public bool HoldUntilCancelled { get; set; }

    /// <summary>
    /// When set and true for a command, the command holds after its output is replayed, until it is cancelled: a test run that has
    /// printed its summaries but has not ended.
    /// </summary>
    public Func<ProcessCommand, bool>? HoldAfterOutputFor { get; set; }

    /// <summary>How many commands were cancelled while held.</summary>
    public int CancelledCommands { get; private set; }

    public async Task<int> RunAsync(ProcessCommand command, Action<string> onOutputLine, CancellationToken cancellationToken = default)
    {
        lock (Commands) Commands.Add(command);
        OnRun?.Invoke(command);
        if (HoldUntilCancelled)
        {
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                lock (Commands) CancelledCommands++;
                return -1;
            }
        }

        foreach (string line in OutputFor?.Invoke(command) ?? Output) onOutputLine(line);
        if (HoldAfterOutputFor?.Invoke(command) == true)
        {
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                lock (Commands) CancelledCommands++;
                return -1;
            }
        }

        return ExitCodeFor?.Invoke(command) ?? ExitCode;
    }
}

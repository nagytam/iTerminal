using iTerminal.Application.Services.Shell;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A command the command line ran, and what it left: the terminal dialog (F2) shows them.</summary>
public sealed record CommandRun(string Command, string Folder, DateTime Started)
{
    public DateTime? Finished { get; init; }

    /// <summary>The environment the command was started with.</summary>
    public string Environment { get; init; } = string.Empty;

    public int? ExitCode { get; init; }

    public string Output { get; init; } = string.Empty;

    public string Error { get; init; } = string.Empty;

    public bool IsRunning => Finished is null;

    public override string ToString() =>
        $"{Started:HH:mm:ss}  {(IsRunning ? "running" : $"exit {ExitCode}"),-8}  {Command}";
}

/// <summary>
/// The command line under the panels. What is typed while a panel has the focus goes to it; Enter runs it in the shell session
/// (<see cref="ILocalShellSessionService"/>) in the active panel's folder, on a background task, and Esc clears it. <c>cd folder</c> moves
/// the panel instead, since the shell it would run in keeps no folder the panel could see. A finished command lists the panels again
/// (it may have changed what they show), and the panel follows the folder the shell ended in.
/// </summary>
public sealed partial class ShellViewModel
{
    private readonly List<CommandRun> _log = [];
    private string _commandText = string.Empty;
    private ILocalShellSessionService? _shell;

    /// <summary>The shell the command line runs in; null leaves the command line refusing commands.</summary>
    public void UseShell(ILocalShellSessionService? shell) => _shell = shell;

    public string CommandText
    {
        get => _commandText;
        set
        {
            if (_commandText != value)
            {
                _commandText = value ?? string.Empty;
                OnPropertyChanged(nameof(CommandText));
                OnPropertyChanged(nameof(Prompt));
            }
        }
    }

    /// <summary>The command line's row: the active folder and what is typed.</summary>
    public string Prompt => $"{PromptFolder}$ {_commandText}";

    private string PromptFolder { get; set; } = string.Empty;

    /// <summary>The active panel changed, or its folder: the prompt shows the folder a command would run in.</summary>
    public void PromptFor(PanelSide side)
    {
        var folder = LocalFolderOf(side);
        if (folder != PromptFolder)
        {
            PromptFolder = folder;
            OnPropertyChanged(nameof(Prompt));
        }
    }

    /// <summary>The commands run so far, the last one last.</summary>
    public IReadOnlyList<CommandRun> CommandLog
    {
        get
        {
            lock (_log)
            {
                return [.. _log];
            }
        }
    }

    private int _recall = -1;
    private string _draft = string.Empty;

    /// <summary>Alt+P and Alt+N: the commands run before on the line, and past the newest the line that was being typed.</summary>
    public bool RecallCommand(int step)
    {
        var log = CommandLog;
        if (log.Count == 0 || log[^1].IsRunning)
        {
            return false;
        }
        // A line edited since it was recalled is a new draft.
        if (_recall < 0 || _recall >= log.Count || log[_recall].Command != CommandText)
        {
            _draft = CommandText;
            _recall = log.Count;
        }
        _recall = Math.Clamp(_recall + step, 0, log.Count);
        CommandText = _recall == log.Count ? _draft : log[_recall].Command;
        return true;
    }

    /// <summary>Enter on the command line: runs what is typed in the folder of <paramref name="side"/>.</summary>
    public void RunCommandLine(PanelSide side)
    {
        var line = _commandText.Trim();
        if (line.Length == 0)
        {
            return;
        }
        var folder = LocalFolderOf(side);
        if (TryChangeDirectory(side, folder, line))
        {
            CommandText = string.Empty;
            return;
        }
        if (_shell is not { IsAvailable: true } shell)
        {
            Status = "No shell is available to run commands here.";
            return;
        }
        if (shell.IsBusy || CommandLog.LastOrDefault() is { IsRunning: true })
        {
            Status = "A command is still running.";
            return;
        }
        CommandText = string.Empty;
        var run = new CommandRun(line, folder, DateTime.Now) { Environment = iTerminal.Application.Services.Shell.CommandEnvironment.Describe() };
        lock (_log)
        {
            _log.Add(run);
        }
        Status = $"Running {line}…";
        _ = Task.Run(async () =>
        {
            CommandRun done;
            try
            {
                var result = await shell.RunAsync(folder, line);
                done = run with { Finished = DateTime.Now, ExitCode = result.ExitCode, Output = result.Output, Error = result.Error };
                if (result.Folder is { } ended && ended != folder && Directory.Exists(ended))
                {
                    NavigateTo(side, ended);
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                done = run with { Finished = DateTime.Now, ExitCode = -1, Error = exception.Message };
            }
            lock (_log)
            {
                _log[_log.IndexOf(run)] = done;
            }
            var firstLine = (done.Output.Length > 0 ? done.Output : done.Error).Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.TrimEnd() ?? string.Empty;
            Relist(done.ExitCode == 0
                ? $"{line}: done{(firstLine.Length > 0 ? "  " + firstLine : string.Empty)}  (F2 shows the output)"
                : $"{line}: exit code {done.ExitCode}{(firstLine.Length > 0 ? "  " + firstLine : string.Empty)}  (F2 shows the output)");
        });
    }

    /// <summary>A plain <c>cd</c>: the panel moves; a missing folder is said in the status line. Anything with shell operators runs.</summary>
    private bool TryChangeDirectory(PanelSide side, string folder, string line)
    {
        if (line != "cd" && !line.StartsWith("cd ", StringComparison.Ordinal))
        {
            return false;
        }
        var argument = line.Length > 2 ? line[3..].Trim().Trim('"') : string.Empty;
        if (argument.IndexOfAny(['&', ';', '|', '<', '>', '`', '$', '(', ')']) >= 0)
        {
            return false;
        }
        var target = argument switch
        {
            "" or "~" => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            _ when argument.StartsWith("~/", StringComparison.Ordinal) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), argument[2..]),
            _ => Path.GetFullPath(Path.Combine(folder, argument)),
        };
        if (Directory.Exists(target))
        {
            NavigateTo(side, target);
        }
        else
        {
            Status = $"cd: {argument} is not a folder.";
        }
        return true;
    }
}

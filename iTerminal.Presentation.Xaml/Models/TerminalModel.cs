using iConsole.Data;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// F2: the commands the command line ran, the last one chosen, and its output, its errors and its details on tabs. A command still
/// running is shown as such and filled in when it ends.
/// </summary>
public sealed class TerminalModel(ShellViewModel shell) : ObservableModel
{
    private IReadOnlyList<CommandRun> _runs = [];
    private CommandRun? _current;

    public IReadOnlyList<CommandRun> Runs
    {
        get => _runs;
        private set => Set(ref _runs, value);
    }

    public CommandRun? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(Output));
                OnPropertyChanged(nameof(Errors));
                OnPropertyChanged(nameof(Details));
                OnPropertyChanged(nameof(DetailText));
                OnPropertyChanged(nameof(Environment));
            }
        }
    }

    /// <summary>The output text: a text viewer scrolls it, so it is one string, a line break per row.</summary>
    public string Output => Text(_current?.Output, _current is null ? "No terminal command has been run yet." : "No output.");

    public string Errors => Text(_current?.Error, "No errors.");

    public string Environment => Text(_current?.Environment, "No environment variables were recorded.");

    public IReadOnlyList<string> Details => _current is not { } run
        ? ["No command has run yet: type one under the panels and press Enter."]
        :
        [
            $"Command:   {run.Command}",
            $"Folder:    {run.Folder}",
            $"Started:   {run.Started:yyyy-MM-dd HH:mm:ss}",
            run.Finished is { } finished ? $"Finished:  {finished:yyyy-MM-dd HH:mm:ss} ({(finished - run.Started).TotalSeconds:0.0} s)" : "Running…",
            run.ExitCode is { } code ? $"Exit code: {code}" : string.Empty,
        ];

    /// <summary>The details as one text, so a text viewer draws them with its scroll bar.</summary>
    public string DetailText => string.Join('\n', Details.Where(line => line.Length > 0));

    public static string Footer => " Ctrl+1..4 or Ctrl+Left/Right:page   Up/Down:scroll   Esc:close";

    /// <summary>On the idle passes: the log, when a command started or ended; the cursor stays on its command, or goes to the newest.</summary>
    public void Tick()
    {
        var runs = shell.CommandLog;
        if (runs.Count == _runs.Count && runs.SequenceEqual(_runs))
        {
            return;
        }
        var follow = _current is null || ReferenceEquals(_current, _runs.LastOrDefault()) || !runs.Contains(_current);
        Runs = [.. runs];
        var at = follow ? runs.LastOrDefault() : _current;
        // A run that ended is a new record: the one with its command and start time.
        Current = at is null ? null : runs.LastOrDefault(run => run.Command == at.Command && run.Started == at.Started);
        OnPropertyChanged(nameof(Output));
        OnPropertyChanged(nameof(Errors));
        OnPropertyChanged(nameof(Details));
        OnPropertyChanged(nameof(DetailText));
        OnPropertyChanged(nameof(Environment));
    }

    private static IReadOnlyList<string> Lines(string? text, string empty) =>
        string.IsNullOrEmpty(text) ? [empty] : text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');

    private static string Text(string? text, string empty) =>
        string.IsNullOrEmpty(text) ? empty : text.Replace("\r\n", "\n").TrimEnd('\n');
}

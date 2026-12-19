using System.Collections.Concurrent;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Services.Dap;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>Starts the debug adapter of a plan.</summary>
public interface IDebugSessionStarter
{
    DebugSession Start(DebugPlan plan, string workingDirectory, Action<IDebugNotification> notify);
}

/// <summary>The adapter as a child process.</summary>
public sealed class ProcessDebugSessionStarter : IDebugSessionStarter
{
    public DebugSession Start(DebugPlan plan, string workingDirectory, Action<IDebugNotification> notify) =>
        DebugSession.Start(plan, workingDirectory, notify);
}

public sealed record SourceRow(int Number, string Text, bool HasBreakpoint, bool IsCurrent)
{
    public override string ToString() => $"{(HasBreakpoint ? '●' : ' ')}{(IsCurrent ? '►' : ' ')}{Number,4}  {Text}";
}

/// <summary>
/// Debugging one project: the source with its breakpoints, continue and step, and the call stack and locals where the program stops.
/// The adapter's notifications arrive on its own thread and are queued; the idle pass applies them.
/// </summary>
public sealed class DebugModel : ObservableModel, IDisposable
{
    public const string Keys = "F5 start/continue  F9 breakpoint  F10 over  F11 into";

    public const string MoreKeys = "Shift+F11 out  Shift+F5 stop  w watch  Esc close";

    private const int MaxSource = 4 * 1024 * 1024;

    private readonly DevelopmentProject _project;
    private readonly IDevelopmentToolchain _toolchain;
    private readonly IDevelopmentProcessRunner _runner;
    private readonly BreakpointStore _breakpoints;
    private readonly IDebugSessionStarter _starter;
    private readonly ConcurrentQueue<object> _incoming = new();
    private readonly List<string> _output = [];
    private readonly CancellationTokenSource _closed = new();
    private IReadOnlyList<SourceRow> _source = [];
    private IReadOnlyList<string> _variables = [];
    private IReadOnlyList<string> _shown = [];
    private SourceRow? _current;
    private string _status = "F5 starts debugging.";
    private string _path;
    private int _stoppedLine;
    private readonly List<string> _watches = [];
    private DebugSession? _session;
    private Task? _work;
    private bool _paused;

    public DebugModel(DevelopmentProject project, IDevelopmentToolchain toolchain, IDevelopmentProcessRunner runner,
        BreakpointStore breakpoints, IDebugSessionStarter starter, string path)
    {
        _project = project;
        _toolchain = toolchain;
        _runner = runner;
        _breakpoints = breakpoints;
        _starter = starter;
        _path = path;
        Load(path, 0);
    }

    public IReadOnlyList<SourceRow> Source
    {
        get => _source;
        private set
        {
            _source = value;
            OnPropertyChanged(nameof(Source));
        }
    }

    public SourceRow? Current { get => _current; set => Set(ref _current, value); }

    public IReadOnlyList<string> Variables
    {
        get => _variables;
        private set
        {
            _variables = value;
            OnPropertyChanged(nameof(Variables));
        }
    }

    public IReadOnlyList<string> Output
    {
        get => _shown;
        private set
        {
            _shown = value;
            OnPropertyChanged(nameof(Output));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>F5: starts the program, or continues it when it is stopped.</summary>
    public void Go()
    {
        if (_session is null)
        {
            if (_work is null or { IsCompleted: true })
            {
                Start();
            }
        }
        else
        {
            Step(session => session.ContinueAsync(_closed.Token));
        }
    }

    public void StepOver() => Step(session => session.StepOverAsync(_closed.Token));

    public void StepInto() => Step(session => session.StepInAsync(_closed.Token));

    public void StepOut() => Step(session => session.StepOutAsync(_closed.Token));

    /// <summary>An expression evaluated at every stop, and at once when the program is stopped.</summary>
    public void Watch(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return;
        }
        _watches.Add(expression.Trim());
        if (_paused)
        {
            Inspect();
        }
        else
        {
            Status = $"Watching {expression.Trim()}.";
        }
    }

    public void Stop()
    {
        if (_session is { } session)
        {
            _session = null;
            _paused = false;
            _work = Task.Run(async () => await session.DisposeAsync());
            Show(0);
            Variables = [];
            Status = "Stopped.";
        }
    }

    public void ToggleBreakpoint()
    {
        if (Current is not { } row)
        {
            return;
        }
        var set = _breakpoints.Toggle(_path, row.Number);
        Source = [.. Source.Select(line => line.Number == row.Number ? line with { HasBreakpoint = set } : line)];
        _current = Source[row.Number - 1];
        OnPropertyChanged(nameof(Current));
        if (_session is { } session)
        {
            var path = _path;
            var lines = _breakpoints.LinesIn(path);
            _ = Task.Run(() => session.SetBreakpointsAsync(path, lines, _closed.Token));
        }
    }

    public void Tick(int outputHeight)
    {
        var more = false;
        while (_incoming.TryDequeue(out var item))
        {
            switch (item)
            {
                case string line:
                    _output.Add(line);
                    more = true;
                    break;
                case DebugStoppedNotification:
                    Inspect();
                    break;
                case DebugContinuedNotification:
                    _paused = false;
                    Status = "Running…";
                    break;
                case DebugOutputNotification output:
                    _output.Add(output.Text.TrimEnd('\r', '\n'));
                    more = true;
                    break;
                case DebugEndedNotification ended:
                    var reason = ended.Reason;
                    Stop();
                    Status = reason;
                    break;
                case Stopped stopped:
                    Apply(stopped);
                    break;
                case Loaded loaded:
                    _path = loaded.Path;
                    Source = loaded.Rows;
                    _current = Source.ElementAtOrDefault(Math.Max(0, loaded.Line - 1));
                    OnPropertyChanged(nameof(Current));
                    break;
                case Failure failure:
                    Stop();
                    Status = failure.Message;
                    break;
            }
        }
        if (more || Output.Count != Math.Min(_output.Count, Math.Max(1, outputHeight)))
        {
            Output = [.. _output.TakeLast(Math.Max(1, outputHeight))];
        }
    }

    public void Dispose()
    {
        _closed.Cancel();
        if (_session is { } session)
        {
            _session = null;
            _ = Task.Run(async () => await session.DisposeAsync());
        }
        _closed.Dispose();
    }

    private void Start()
    {
        Status = $"Starting {_project.Name}…";
        var token = _closed.Token;
        _work = Run(async () =>
        {
            string? assembly = null;
            if (_project.Language is DevelopmentLanguage.DotNet or DevelopmentLanguage.Rust && _toolchain.Build(_project) is { } build)
            {
                // A compiled program is built first, so the debugger starts what matches the source.
                _incoming.Enqueue($"> {build.Display}");
                if (await _runner.RunAsync(build, _incoming.Enqueue, token) != 0)
                {
                    _incoming.Enqueue(new Failure("The build failed, so nothing was started."));
                    return;
                }
                assembly = _toolchain.FindBuiltAssembly(_project);
            }
            if (_toolchain.PlanDebug(_project, assembly, false) is not { } plan)
            {
                _incoming.Enqueue(new Failure($"Debugging {_project.Name} is not available here."));
                return;
            }
            var session = _starter.Start(plan, _project.Directory, _incoming.Enqueue);
            _session = session;
            var breakpoints = _breakpoints.Files().ToDictionary(file => file, file => _breakpoints.LinesIn(file), StringComparer.OrdinalIgnoreCase);
            await session.LaunchAsync(plan.Launch, breakpoints, token);
        });
    }

    private void Step(Func<DebugSession, Task> step)
    {
        if (_session is not { } session || !_paused)
        {
            Status = _session is null ? "Not debugging. F5 starts it." : "The program is running.";
            return;
        }
        _paused = false;
        Show(0);
        Status = "Running…";
        _work = Run(() => step(session));
    }

    private void Inspect()
    {
        _paused = true;
        if (_session is not { } session)
        {
            return;
        }
        var token = _closed.Token;
        string[] watches = [.. _watches];
        _work = Run(async () =>
        {
            var frames = await session.StackTraceAsync(token);
            List<string> lines = [];
            List<string> watched = [];
            lines.Add("Call stack:");
            lines.AddRange(frames.Select(frame => $"  {frame.Name}  {Path.GetFileName(frame.Path)}:{frame.Line}"));
            if (frames.Count > 0 && (await session.ScopesAsync(frames[0].Id, token)).FirstOrDefault() is { } scope)
            {
                lines.Add($"{scope.Name}:");
                var variables = await session.VariablesAsync(scope.Reference, token);
                lines.AddRange(variables.Select(variable => $"  {variable.Name} = {variable.Value}"));
            }
            if (frames.Count > 0 && watches.Length > 0)
            {
                watched.Add("Watch:");
                foreach (var expression in watches)
                {
                    try
                    {
                        watched.Add($"  {expression} = {(await session.EvaluateAsync(expression, frames[0].Id, token)).Value}");
                    }
                    catch (DapException exception)
                    {
                        watched.Add($"  {expression}: {exception.Message}");
                    }
                }
            }
            lines.InsertRange(0, watched);
            _incoming.Enqueue(new Stopped(frames.Count > 0 ? frames[0].Path : string.Empty, frames.Count > 0 ? frames[0].Line : 0, lines));
        });
    }

    private void Apply(Stopped stopped)
    {
        Variables = stopped.Lines;
        Status = $"Stopped at line {stopped.Line}.";
        if (stopped.Path.Length > 0 && stopped.Path != _path)
        {
            _stoppedLine = stopped.Line;
            Load(stopped.Path, stopped.Line);
            return;
        }
        Show(stopped.Line);
    }

    private void Show(int stoppedLine)
    {
        _stoppedLine = stoppedLine;
        var at = stoppedLine > 0 ? stoppedLine : Current?.Number ?? 1;
        Source = [.. Source.Select(line => line with { IsCurrent = line.Number == stoppedLine })];
        _current = Source.ElementAtOrDefault(at - 1);
        OnPropertyChanged(nameof(Current));
    }

    private void Load(string path, int line)
    {
        _ = Run(async () =>
        {
            if (!File.Exists(path) || new FileInfo(path).Length > MaxSource)
            {
                _incoming.Enqueue(new Failure($"{Path.GetFileName(path)} cannot be shown."));
                return;
            }
            await _breakpoints.Loaded;
            var text = await File.ReadAllLinesAsync(path);
            _incoming.Enqueue(new Loaded(path, line,
                [.. text.Select((content, i) => new SourceRow(i + 1, content.Replace("\t", "    "), _breakpoints.Contains(path, i + 1), i + 1 == _stoppedLine))]));
        });
    }

    private Task Run(Func<Task> work) => Task.Run(async () =>
    {
        try
        {
            await work();
        }
        catch (Exception exception) when (exception is InvalidOperationException or DapException or OperationCanceledException or IOException
            or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _incoming.Enqueue(new Failure(exception.Message));
        }
    });

    private sealed record Stopped(string Path, int Line, IReadOnlyList<string> Lines);

    private sealed record Loaded(string Path, int Line, IReadOnlyList<SourceRow> Rows);

    private sealed record Failure(string Message);
}

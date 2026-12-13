using System.Collections.Concurrent;
using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

public sealed record ProjectRow(DevelopmentProject Project)
{
    public override string ToString() => $"{Project.Name}{(Project.IsTest ? "  (tests)" : string.Empty)}";
}

public sealed record FileRow(string Path, string Name)
{
    public override string ToString() => Name;
}

/// <summary>
/// The Development studio: the solutions and projects of a folder, their files, and building, running, testing and cleaning them. One
/// action runs at a time, on a background task; its output is collected there and shown on the idle passes.
/// </summary>
public sealed class StudioModel : ObservableModel, IDisposable
{
    public const string Keys = "Enter open  b build  r run  t test  l tests  c clean  Esc cancel/close";

    public const string MoreKeys = "Tab list  g config  n NuGet  k SDKs  d debug  o open  s set  PgUp/Dn";

    private const int MaxOutput = 2000;
    private const int MaxFiles = 2000;

    private static readonly HashSet<string> Ignored = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", ".vscode", ".idea", "bin", "obj", "node_modules", ".venv", "venv", "__pycache__", "TestResults", "target",
    };

    private readonly IDevelopmentWorkspaceScanner _scanner;
    private readonly IDevelopmentProcessRunner _runner;
    private readonly DevelopmentWorkloads _workloads;
    private readonly ConcurrentQueue<string> _incoming = new();
    private readonly List<string> _output = [];
    private readonly ISettingsService _settings;
    private IReadOnlyList<ProjectRow> _projects = [];
    private IReadOnlyList<FileRow> _files = [];
    private IReadOnlyList<string> _shown = [];
    private ProjectRow? _project;
    private FileRow? _file;
    private string _folder;
    private string _status = string.Empty;
    private int _back;
    private Task<IReadOnlyList<DevelopmentProject>>? _scan;
    private Task<IReadOnlyList<FileRow>>? _list;
    private Task<string>? _action;
    private CancellationTokenSource? _cancellation;

    public StudioModel(IDevelopmentWorkspaceScanner scanner, IDevelopmentProcessRunner runner, DevelopmentWorkloads workloads, ISettingsService settings, string folder)
    {
        _settings = settings;
        _scanner = scanner;
        _runner = runner;
        _workloads = workloads;
        _folder = folder;
        Scan();
    }

    public static StudioModel Create(IServiceProvider services) => new(
        services.GetRequiredService<IDevelopmentWorkspaceScanner>(),
        services.GetRequiredService<IDevelopmentProcessRunner>(),
        services.GetRequiredService<DevelopmentWorkloads>(),
        services.GetRequiredService<ISettingsService>(),
        services.GetRequiredService<IStartFolder>().Path);

    /// <summary>A folder, or a solution file in one.</summary>
    public string Folder { get => _folder; set => Set(ref _folder, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public IReadOnlyList<ProjectRow> Projects
    {
        get => _projects;
        private set
        {
            _projects = value;
            OnPropertyChanged(nameof(Projects));
        }
    }

    public IReadOnlyList<FileRow> Files
    {
        get => _files;
        private set
        {
            _files = value;
            OnPropertyChanged(nameof(Files));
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

    public ProjectRow? Project
    {
        get => _project;
        set
        {
            if (Set(ref _project, value))
            {
                ListFiles();
            }
        }
    }

    public FileRow? File { get => _file; set => Set(ref _file, value); }

    public bool IsBusy => _action is not null;

    /// <summary>The folder being shown, even when the box holds a solution file.</summary>
    public string ScanFolder => System.IO.File.Exists(Folder.Trim()) ? Path.GetDirectoryName(Path.GetFullPath(Folder.Trim()))! : Folder.Trim();

    public BuildConfiguration Configuration =>
        Enum.TryParse(_settings.Get(StudioSettings.BuildConfigurationKey), out BuildConfiguration stored) ? stored : BuildConfiguration.Debug;

    public void Open(string solution)
    {
        Folder = solution;
        Scan();
    }

    public IDevelopmentToolchain ToolchainFor(DevelopmentProject project)
    {
        var host = _settings.Get(StudioSettings.SdkHostKey);
        return _workloads.ToolchainFor(project, new WorkloadSettings(System.IO.File.Exists(host) ? host : null, Configuration));
    }

    public void Scan()
    {
        var path = Folder.Trim();
        var folder = System.IO.File.Exists(path) ? Path.GetDirectoryName(Path.GetFullPath(path))! : path;
        Status = $"Reading {folder}…";
        _scan = Task.Run(() => _scanner.Scan(folder));
    }

    public void ToggleConfiguration()
    {
        var next = Configuration == BuildConfiguration.Debug ? BuildConfiguration.Release : BuildConfiguration.Debug;
        _settings.Set(StudioSettings.BuildConfigurationKey, next.ToString());
        Status = $"Configuration: {next}.";
    }

    public void Build() => Start("Build", (toolchain, project) => [toolchain.Build(project)]);

    public void RunProject() => Start("Run", (toolchain, project) => [toolchain.Run(project)]);

    public void Test() => Start("Test", (toolchain, project) => [toolchain.Test(project)]);

    public void Clean() => Start("Clean", (toolchain, project) => [toolchain.Clean(project)]);

    public void ListTests() => Start("Test list", (toolchain, project) => [toolchain.ListTests(project)], listing: true);

    public void Cancel() => _cancellation?.Cancel();

    public void Scroll(int lines)
    {
        _back = Math.Clamp(_back + lines, 0, Math.Max(0, _output.Count - 1));
        ShowOutput();
    }

    public void Tick(int outputHeight)
    {
        if (_scan is { IsCompleted: true } scanned)
        {
            _scan = null;
            if (scanned.IsCompletedSuccessfully)
            {
                Projects = [.. scanned.Result.Select(project => new ProjectRow(project))];
                _project = Projects.FirstOrDefault();
                OnPropertyChanged(nameof(Project));
                ListFiles();
                Status = Projects.Count == 0 ? "No solutions or projects here." : $"{Projects.Count} solutions and projects.";
            }
            else
            {
                Status = scanned.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            Files = listed.IsCompletedSuccessfully ? listed.Result : [];
            _file = Files.FirstOrDefault();
            OnPropertyChanged(nameof(File));
        }
        var more = false;
        while (_incoming.TryDequeue(out var line))
        {
            _output.Add(line);
            more = true;
        }
        if (_output.Count > MaxOutput)
        {
            _output.RemoveRange(0, _output.Count - MaxOutput);
        }
        _height = Math.Max(1, outputHeight);
        if (more || _height != _shownHeight)
        {
            ShowOutput();
        }
        if (_action is { IsCompleted: true } done && _incoming.IsEmpty)
        {
            _action = null;
            Status = done.IsCompletedSuccessfully ? done.Result
                : done.IsCanceled ? "Cancelled."
                : done.Exception?.GetBaseException().Message ?? "Failed.";
        }
    }

    public void Dispose()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }

    private int _height = 1;
    private int _shownHeight;

    private void ShowOutput()
    {
        _shownHeight = _height;
        var end = Math.Max(Math.Min(_height, _output.Count), _output.Count - _back);
        var start = Math.Max(0, end - _height);
        Output = _output.GetRange(start, end - start);
    }

    private void Start(string name, Func<IDevelopmentToolchain, DevelopmentProject, ProcessCommand?[]> plan, bool listing = false)
    {
        if (IsBusy)
        {
            Status = "Still working; Esc cancels.";
            return;
        }
        if (Project?.Project is not { } project)
        {
            return;
        }
        var toolchain = ToolchainFor(project);
        ProcessCommand[] commands = [.. plan(toolchain, project).OfType<ProcessCommand>()];
        if (commands.Length == 0)
        {
            Status = $"{name} is not available for {project.Name}.";
            return;
        }
        _output.Clear();
        _back = 0;
        ShowOutput();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        Status = $"{name}: {project.Name}…";
        _action = Task.Run(async () =>
        {
            List<string> lines = [];
            foreach (var command in commands)
            {
                _incoming.Enqueue($"> {command.Display}");
                var exit = await _runner.RunAsync(command, line =>
                {
                    if (listing)
                    {
                        lock (lines)
                        {
                            lines.Add(line);
                        }
                    }
                    _incoming.Enqueue(line);
                }, token);
                token.ThrowIfCancellationRequested();
                if (exit != 0)
                {
                    return $"{name} failed (exit code {exit}).";
                }
            }
            return listing ? $"{TestDiscoveryParser.Parse(project.Language, lines).Count} tests." : $"{name} succeeded.";
        }, token);
    }

    private void ListFiles()
    {
        var project = Project?.Project;
        if (project is null)
        {
            Files = [];
            return;
        }
        var folder = project.Kind == DevelopmentProjectKind.Script ? null : project.Directory;
        _list = Task.Run<IReadOnlyList<FileRow>>(() =>
        {
            if (folder is null)
            {
                return [new FileRow(project.Path, Path.GetFileName(project.Path))];
            }
            List<FileRow> found = [];
            var pending = new Stack<string>([folder]);
            while (pending.Count > 0 && found.Count < MaxFiles)
            {
                var at = pending.Pop();
                found.AddRange(Directory.EnumerateFiles(at).Select(path => new FileRow(path, Path.GetRelativePath(folder, path))));
                foreach (var sub in Directory.EnumerateDirectories(at).Where(sub => !Ignored.Contains(Path.GetFileName(sub))))
                {
                    pending.Push(sub);
                }
            }
            return [.. found.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)];
        });
    }
}

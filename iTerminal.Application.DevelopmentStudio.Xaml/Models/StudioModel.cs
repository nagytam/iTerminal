using System.Collections.Concurrent;
using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Lsp;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Services.Analysis;
using iConsole.Controls;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

public sealed record ProjectRow(DevelopmentProject Project, bool IsStartup = false)
{
    public override string ToString() => $"{Project.Name}{(Project.IsTest ? "  (tests)" : string.Empty)}{(IsStartup ? "  [startup]" : string.Empty)}";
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
    // The studio is used in terminals 80 columns wide, so each hint line stays within 78 cells.
    public const string Keys = "Enter open  F5 debug  Ctrl+F5 run  b build  r run  t test  c clean  Esc close";

    public const string AnalysisKeys = "a analyze e errors v coverage p profile l tests f specs x docs w trees i AI";

    public const string MoreKeys = "d debug item  m startup  g config  o open  s set  n NuGet  k SDKs  +/- F8/F9";

    private const int MaxOutput = 2000;
    private const long WatchInterval = 2000;
    private const int MaxFiles = 2000;

    // The files a program usually starts in, the likeliest first.
    private static readonly string[] EntryFiles =
        ["Program.cs", "main.py", "__main__.py", "src/main.rs", "Main.java", "src/main/java/Main.java"];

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
    private readonly CSharpLanguageServer _language;
    private IReadOnlyList<ProjectRow> _projects = [];
    private IReadOnlyList<FileRow> _files = [];
    private IReadOnlyList<string> _shown = [];
    private ProjectRow? _project;
    private FileRow? _file;
    private string _folder;
    private string _status = string.Empty;
    private int _back;
    private BuildConfiguration? _shownConfiguration;
    private string _runFolder = string.Empty;
    private readonly List<ErrorRow> _errors = [];
    private long _watched;
    private Task<(string Project, string Value)>? _fingerprint;
    private (string Project, string Value) _built;
    private Task<IReadOnlyList<DevelopmentProject>>? _scan;
    private Task<IReadOnlyList<FileRow>>? _list;
    private Task<string>? _action;
    private CancellationTokenSource? _cancellation;
    private readonly StartupProjectStore _startup;

    public StudioModel(IDevelopmentWorkspaceScanner scanner, IDevelopmentProcessRunner runner, DevelopmentWorkloads workloads, ISettingsService settings,
        CSharpLanguageServer language, string folder, StartupProjectStore startup)
    {
        _startup = startup;
        _language = language;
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
        services.GetRequiredService<CSharpLanguageServer>(),
        services.GetRequiredService<IStartFolder>().Path,
        services.GetRequiredService<StartupProjectStore>());

    /// <summary>A folder, or a solution file in one.</summary>
    public string Folder { get => _folder; set => Set(ref _folder, value); }

    public string Status
    {
        get => _status;
        private set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusLine));
            }
        }
    }

    /// <summary>The status with the configuration "g" toggles in front of it, so it is always in sight.</summary>
    public string StatusLine => $"[{Configuration}] {Status}";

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

    public FileRow? File
    {
        get => _file;
        set
        {
            if (Set(ref _file, value) && value is not null)
            {
                Check(value.Path, saved: false);
            }
        }
    }

    /// <summary>
    /// Tells the C# language server about a file, so its errors are known before a build. The server is started by the first one; without
    /// one installed nothing happens.
    /// </summary>
    public void Check(string path, bool saved)
    {
        if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        var folder = ScanFolder;
        _ = Task.Run(async () =>
        {
            try
            {
                var text = await System.IO.File.ReadAllTextAsync(path);
                if (saved)
                {
                    _language.SaveFile(folder, path, text);
                }
                else
                {
                    _language.OpenFile(folder, path, text);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The file went away: there is nothing to check.
            }
        });
    }

    public bool IsBusy => _action is not null;

    /// <summary>The errors and warnings of the commands run since the last one started.</summary>
    public IReadOnlyList<ErrorRow> Errors => [.. _errors.Concat(_language.AllDiagnostics().Select(live => new ErrorRow(
        new BuildDiagnostic(live.IsError, live.Path, live.Line, live.Column, $"{live.Code} {live.Message}", live.Message), live.Path))).DistinctBy(row => (row.Path, row.Diagnostic.Line, row.Diagnostic.Message))];

    /// <summary>The folder being shown, even when the box holds a solution file.</summary>
    public string ScanFolder => System.IO.File.Exists(Folder.Trim()) ? Path.GetDirectoryName(Path.GetFullPath(Folder.Trim()))! : Folder.Trim();

    public BuildConfiguration Configuration =>
        Enum.TryParse(_settings.Get(StudioSettings.BuildConfigurationKey), out BuildConfiguration stored) ? stored : BuildConfiguration.Debug;

    /// <summary>"+" and "-": makes the output pane taller or shorter, kept in the studio's layout setting.</summary>
    public void ResizeOutput(int delta)
    {
        var layout = StudioPanelLayout.Parse(_settings.Get(StudioSettings.LayoutKey));
        if (layout.Resize(StudioPanelKind.Output, delta))
        {
            _settings.Set(StudioSettings.LayoutKey, layout.Serialize());
        }
    }

    public int OutputPercent => StudioPanelLayout.Parse(_settings.Get(StudioSettings.LayoutKey)).PercentOf(StudioPanelKind.Output);

    /// <summary>F8: moves the output pane between the bottom and the right of the lists, kept in the layout setting.</summary>
    public void MoveOutput()
    {
        var layout = StudioPanelLayout.Parse(_settings.Get(StudioSettings.LayoutKey));
        layout.Move(StudioPanelKind.Output, IsOutputBeside ? DockSide.Bottom : AreListsLast ? DockSide.Left : DockSide.Right);
        _settings.Set(StudioSettings.LayoutKey, layout.Serialize());
    }

    public bool IsOutputBeside =>
        StudioPanelLayout.Parse(_settings.Get(StudioSettings.LayoutKey)).SideOf(StudioPanelKind.Output) is DockSide.Right or DockSide.Left;

    /// <summary>F9: the lists change places with the output: before it (left or above) or after it (right or below).</summary>
    public void MoveLists()
    {
        var layout = StudioPanelLayout.Parse(_settings.Get(StudioSettings.LayoutKey));
        layout.Move(StudioPanelKind.Explorer, AreListsLast ? DockSide.Left : DockSide.Right);
        _settings.Set(StudioSettings.LayoutKey, layout.Serialize());
    }

    public bool AreListsLast => StudioPanelLayout.Parse(_settings.Get(StudioSettings.LayoutKey)).SideOf(StudioPanelKind.Explorer) == DockSide.Right;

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

    /// <summary>
    /// The file the debugger shows first: the source under the cursor when it belongs to the project, else the file the program
    /// starts in. Only the project under the cursor has its files listed; another one is probed for the usual names.
    /// </summary>
    public string DebugSource(DevelopmentProject project)
    {
        var cursor = File?.Path;
        if (cursor is not null && IsSourceOf(project, cursor))
        {
            return cursor;
        }
        if (IsSourceOf(project, project.Path))
        {
            return project.Path;
        }
        if (Project?.Project.Path == project.Path && Files
            .Where(row => IsSourceOf(project, row.Path)
                && EntryFiles.Any(entry => Path.GetFileName(entry).Equals(Path.GetFileName(row.Path), StringComparison.OrdinalIgnoreCase)))
            .MinBy(row => row.Name.Length) is { } listed)
        {
            return listed.Path;
        }
        return EntryFiles.Select(entry => Path.Combine([project.Directory, .. entry.Split('/')]))
            .FirstOrDefault(path => IsSourceOf(project, path) && System.IO.File.Exists(path)) ?? cursor ?? project.Path;
    }

    private static bool IsSourceOf(DevelopmentProject project, string path)
    {
        var extension = project.Language switch
        {
            DevelopmentLanguage.DotNet => ".cs",
            DevelopmentLanguage.Python => ".py",
            DevelopmentLanguage.PowerShell => ".ps1",
            DevelopmentLanguage.Java => ".java",
            DevelopmentLanguage.Rust => ".rs",
            _ => null,
        };
        return extension is not null && path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
            && Path.GetRelativePath(project.Directory, path) is var relative
            && !Path.IsPathRooted(relative) && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    public IReadOnlyList<(string Path, string Name, string Folder)> DocumentedProjects() =>
        [.. Projects.Select(row => row.Project).Where(project => project.Kind == DevelopmentProjectKind.DotNetProject)
            .Select(project => (project.Path, project.Name, project.Directory))];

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
        OnPropertyChanged(nameof(StatusLine));
    }

    /// <summary>Whether the project is the Startup project: never a solution, and the one the store names.</summary>
    public bool IsStartup(DevelopmentProject project) =>
        project.Kind != DevelopmentProjectKind.Solution && _startup.Path.Equals(project.Path, StringComparison.OrdinalIgnoreCase);

    /// <summary>The Startup project, or null when none is set.</summary>
    public DevelopmentProject? StartupProject => Projects.Select(row => row.Project).FirstOrDefault(IsStartup);

    /// <summary>What F5 and Ctrl+F5 act on: the Startup project when one is set, otherwise the item under the cursor.</summary>
    public DevelopmentProject? RunTarget => StartupProject ?? Project?.Project;

    /// <summary>M: makes the project under the cursor the Startup project, or clears it when it already is one.</summary>
    public void ToggleStartup()
    {
        var item = Project?.Project;
        if (item is null)
        {
            Status = "Select an item first: move the cursor onto a project or a script in the explorer.";
            return;
        }
        if (item.Kind == DevelopmentProjectKind.Solution)
        {
            Status = "A solution cannot be the Startup project. Select a project or a script.";
            return;
        }
        if (!IsStartup(item) && !item.IsStartable)
        {
            Status = $"{item.Name} has no program to start. Only a console or web project, or a script, can be the Startup project.";
            return;
        }
        if (IsStartup(item))
        {
            _startup.Clear();
            Status = "No Startup project: F5 starts the item under the cursor.";
        }
        else
        {
            _startup.Set(item.Path);
            Status = $"{item.Name} is the Startup project. F5 and Ctrl+F5 start it.";
        }
        Projects = [.. Projects.Select(row => new ProjectRow(row.Project, IsStartup(row.Project)))];
    }

    /// <summary>Ctrl+F5: runs the Startup project, or the item under the cursor, without the debugger.</summary>
    public void RunWithoutDebugging() => Start("Run", (toolchain, project) => [toolchain.Run(project)], target: RunTarget);

    public void Build() => Start("Build", (toolchain, project) => [toolchain.Build(project)]);

    public void RunProject() => Start("Run", (toolchain, project) => [toolchain.Run(project)]);

    public void Test() => Start("Test", (toolchain, project) => [toolchain.Test(project)]);

    public void Clean() => Start("Clean", (toolchain, project) => [toolchain.Clean(project)]);

    public void ListTests()
    {
        var language = Project?.Project.Language ?? default;
        Start("Test list", (toolchain, project) => [toolchain.ListTests(project)],
            lines => $"{TestDiscoveryParser.Parse(language, lines).Count} tests.");
    }

    public void Analyze() => Start("Analysis", (toolchain, project) => [toolchain.Analyze(project)], keepGoing: true);

    public void Coverage()
    {
        var results = Path.Combine(Path.GetTempPath(), "DevelopmentStudio-coverage-" + Guid.NewGuid().ToString("N"));
        IDevelopmentToolchain? used = null;
        Start("Coverage", (toolchain, project) =>
        {
            used = toolchain;
            ProcessCommand[] commands = [.. toolchain.Coverage(project, results)];
            if (commands.Length > 0)
            {
                Directory.CreateDirectory(results);
            }
            return commands;
        }, _ =>
        {
            try
            {
                if (used?.FindCoverageReport(results) is not { } file)
                {
                    return "No coverage report was written.";
                }
                var report = CoberturaParser.Parse(System.IO.File.ReadAllText(file));
                foreach (var entry in report.Files.OrderBy(entry => entry.Percent))
                {
                    _incoming.Enqueue($"{entry.Percent,5:0.0}%  {entry.CoveredLines}/{entry.ValidLines}  {entry.Path}");
                }
                return $"Coverage {report.Percent:0.0}% of {report.ValidLines} lines.";
            }
            finally
            {
                if (Directory.Exists(results))
                {
                    Directory.Delete(results, true);
                }
            }
        }, keepGoing: true);
    }

    public void Profile()
    {
        var profile = Path.Combine(Path.GetTempPath(), "DevelopmentStudio-profile-" + Guid.NewGuid().ToString("N") + ".prof");
        IDevelopmentToolchain? used = null;
        Start("Profile", (toolchain, project) =>
        {
            used = toolchain;
            return [toolchain.Profile(project, profile), toolchain.ProfileSummary(project, profile)];
        }, lines =>
        {
            System.IO.File.Delete(profile);
            var entries = used!.ParseProfile(lines).OrderByDescending(entry => entry.TotalSeconds).ToList();
            foreach (var entry in entries.Take(50))
            {
                _incoming.Enqueue($"{entry.TotalSeconds,8:0.000}s  {entry.Calls,8}  {entry.Function}");
            }
            return entries.Count == 0 ? "The profile is empty." : $"{entries.Count} functions; most time in {entries[0].Function}.";
        });
    }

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
                // With no Startup project chosen and exactly one executable project in the workspace, that project is the Startup project.
                var executables = scanned.Result.Where(project => project.Kind != DevelopmentProjectKind.Solution && project.IsStartable).ToList();
                if (_startup.Path.Length == 0 && executables is [var only])
                {
                    _startup.Set(only.Path);
                }
                Projects = [.. scanned.Result.Select(project => new ProjectRow(project, IsStartup(project)))];
                _project = Projects.FirstOrDefault();
                OnPropertyChanged(nameof(Project));
                ListFiles();
                Status = Projects.Count switch
                {
                    0 => "No solutions or projects here.",
                    1 => "1 solution or project.",
                    var count => $"{count} solutions and projects.",
                };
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
            if (_file is { } first)
            {
                Check(first.Path, saved: false);
            }
        }
        var more = false;
        while (_incoming.TryDequeue(out var line))
        {
            _output.Add(line);
            more = true;
            // Relative paths are relative to the project that is running, wherever the cursor has moved since.
            if (BuildDiagnosticParser.Parse(line) is { } diagnostic && _runFolder.Length > 0)
            {
                _errors.Add(new ErrorRow(diagnostic, Path.GetFullPath(diagnostic.File, _runFolder)));
            }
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
            Status = done.IsCompletedSuccessfully ? done.Result + ProblemSummary()
                : done.IsCanceled ? "Cancelled."
                : done.Exception?.GetBaseException().Message ?? "Failed.";
        }
        Watch();
        // The settings page changes the configuration too.
        if (_shownConfiguration != Configuration)
        {
            _shownConfiguration = Configuration;
            OnPropertyChanged(nameof(StatusLine));
        }
    }

    /// <summary>How many errors and warnings the run just printed, and the key that lists them; nothing when there are none.</summary>
    private string ProblemSummary()
    {
        var found = _errors.DistinctBy(row => (row.Path, row.Diagnostic.Line, row.Diagnostic.Message)).ToList();
        if (found.Count == 0)
        {
            return string.Empty;
        }
        var errors = found.Count(row => row.Diagnostic.IsError);
        var warnings = found.Count - errors;
        var parts = new List<string>(2);
        if (errors > 0)
        {
            parts.Add(errors == 1 ? "1 error" : $"{errors} errors");
        }
        if (warnings > 0)
        {
            parts.Add(warnings == 1 ? "1 warning" : $"{warnings} warnings");
        }
        return $" {string.Join(", ", parts)}: e lists {(found.Count == 1 ? "it" : "them")}.";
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

    /// <summary>
    /// The background build: when a source of the project under the cursor changes on disk, it is built, and tested if it is a test
    /// project. The first look at a project only remembers what it looks like.
    /// </summary>
    private void Watch()
    {
        if (_fingerprint is { IsCompleted: true } looked)
        {
            _fingerprint = null;
            if (looked.IsCompletedSuccessfully)
            {
                var changed = _built.Project == looked.Result.Project && _built.Value != looked.Result.Value;
                _built = looked.Result;
                if (changed && !IsBusy && Project?.Project is { } project && project.Path == looked.Result.Project)
                {
                    Start("Background build", (toolchain, item) => [toolchain.Build(item), item.IsTest ? toolchain.TestAfterBuild(item) : null]);
                }
            }
        }
        if (_fingerprint is not null || IsBusy || Project?.Project is not { } watched
            // A script has nothing to build, and its folder can be anything, down to the whole home folder.
            || watched.Kind == DevelopmentProjectKind.Script || Environment.TickCount64 - _watched < WatchInterval
            || (bool.TryParse(_settings.Get(StudioSettings.AutoBuildTestKey), out var on) && !on))
        {
            return;
        }
        _watched = Environment.TickCount64;
        _fingerprint = Task.Run(() => (watched.Path, BuildFingerprint.Compute([watched.Directory], [], "build")));
    }

    private void Start(string name, Func<IDevelopmentToolchain, DevelopmentProject, ProcessCommand?[]> plan,
        Func<IReadOnlyList<string>, string>? finish = null, bool keepGoing = false, DevelopmentProject? target = null)
    {
        if (IsBusy)
        {
            Status = "Still working; Esc cancels.";
            return;
        }
        if ((target ?? Project?.Project) is not { } project)
        {
            Status = $"{name}: select a project first.";
            return;
        }
        ProcessCommand[] commands = [.. plan(ToolchainFor(project), project).OfType<ProcessCommand>()];
        if (commands.Length == 0)
        {
            Status = $"{name} is not available for {project.Name}.";
            return;
        }
        _runFolder = project.Directory;
        _output.Clear();
        _errors.Clear();
        _back = 0;
        ShowOutput();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        Status = $"{name}: {project.Name}… (Esc cancels)";
        _action = Task.Run(async () =>
        {
            List<string> lines = [];
            var failed = 0;
            foreach (var command in commands)
            {
                _incoming.Enqueue($"> {command.Display}");
                var exit = await _runner.RunAsync(command, line =>
                {
                    lock (lines)
                    {
                        lines.Add(line);
                    }
                    _incoming.Enqueue(line);
                }, token);
                token.ThrowIfCancellationRequested();
                // Coverage and analysis report what they found even when a test or a rule failed.
                failed = exit != 0 ? exit : failed;
                if (exit != 0 && !keepGoing)
                {
                    break;
                }
            }
            if (failed != 0 && !keepGoing)
            {
                return $"{name} failed (exit code {failed}).";
            }
            if (finish is not null)
            {
                return finish(lines);
            }
            return failed != 0 ? $"{name} found problems." : $"{name} succeeded.";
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

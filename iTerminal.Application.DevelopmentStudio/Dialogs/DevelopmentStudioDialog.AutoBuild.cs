using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using iConsole.Display;
using iConsole.Localization;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>What one background activity is doing: waiting, running, how it ended, paused by a forced command, or not needed.</summary>
public enum BackgroundStep { Waiting, Running, Passed, Failed, Paused, Skipped }

/// <summary>
/// The background package restore, build, test discovery and test run, each with its step. The discovery carries the number of
/// test projects it listed, and the test run the totals it counted.
/// </summary>
public sealed record BackgroundActivities(BackgroundStep Restore, BackgroundStep Build, BackgroundStep Discover, BackgroundStep Tests, int TestProjects, TestTotals Totals)
{
    public static BackgroundActivities Waiting { get; } = new(BackgroundStep.Waiting, BackgroundStep.Waiting, BackgroundStep.Waiting, BackgroundStep.Waiting, 0, TestTotals.Empty);
}

/// <summary>
/// The background build and test: with <see cref="StudioSettings.AutoBuildTestKey"/> on, the studio builds the solutions, then
/// tests them, without the user asking. It starts when the studio opens, when a file is saved and when the folder is refreshed.
/// A forced build, test, run or debug pauses it: its process is stopped, and it starts again from the build once the forced
/// command has finished (and the debugged program, if any, has ended). The header shows what it is doing.
/// </summary>
public partial class DevelopmentStudioDialog
{
    /// <summary>What the background build and test is doing: nothing, restoring packages, building, listing tests, testing, or paused by a forced command.</summary>
    public enum BackgroundPhase { Idle, Restoring, Building, Discovering, Testing, Paused }

    /// <summary>Whether the studio builds and tests in the background. Read from the settings when the studio opens and when they change.</summary>
    private bool _autoBuildTest = true;

    /// <summary>The phase, written by the background run and read by the header. Volatile: the run is on a worker thread.</summary>
    private volatile BackgroundPhase _backgroundPhase = BackgroundPhase.Idle;

    /// <summary>The project or solution the background run is building or testing, for the header.</summary>
    private volatile string _backgroundTarget = string.Empty;

    /// <summary>The step of each background activity, for the indicators at the right of the menu row. Volatile: the run writes it on a worker thread.</summary>
    private volatile BackgroundActivities _activities = BackgroundActivities.Waiting;

    /// <summary>The steps of the background build, discovery and test run, as the indicators show them.</summary>
    public BackgroundActivities Activities => _activities;

    /// <summary>The background run in progress, cancelled when a forced command pauses it or a newer run replaces it.</summary>
    private CancellationTokenSource? _backgroundCts;

    /// <summary>The last background run, which the next one waits for, so two builds never write to the same folders at once.</summary>
    private Task _backgroundTask = Task.CompletedTask;

    /// <summary>The clock of the background run, shown in the header as it runs.</summary>
    private Stopwatch? _backgroundClock;

    /// <summary>The whole second the header last showed for the background run; the dialog redraws when the second changes.</summary>
    private long _backgroundShownSeconds = -1;

    /// <summary>Set by a trigger (open, save, refresh, settings) and cleared when a run starts, so triggers coalesce into one run.</summary>
    private bool _backgroundRequested;

    /// <summary>
    /// The targets whose last restore failed or was cancelled; their next run restores again whatever the files say. Only the
    /// background run reads or writes it.
    /// </summary>
    private readonly HashSet<string> _restoreFailedTargets = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The test names each target's last successful listing found, with the signature of the test assemblies it listed. A listing
    /// whose signature still matches is reused. Only the background run reads or writes it.
    /// </summary>
    private readonly Dictionary<string, (string Signature, Dictionary<string, IReadOnlyList<string>> NamesByProject)> _discoveryCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The fingerprint (see <see cref="BuildKeyOf"/>) each target's last successful build was judged by. A build whose fingerprint
    /// is unchanged is skipped. Guarded by the state lock: the targets run side by side.
    /// </summary>
    private readonly Dictionary<string, string> _builtKeys = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The output of each target's last passing test run, with the key of the build and the command it ran on. A run on the same key
    /// replays the output instead of running the tests again; a failed run is never kept. Guarded by the state lock. A forced
    /// command clears it.
    /// </summary>
    private readonly Dictionary<string, (string Key, IReadOnlyList<string> Lines)> _testReplays = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Set while a forced command holds the background off. It is cleared once the command and any debugging have ended.</summary>
    private bool _backgroundPaused;

    /// <summary>Set by the background build's stream when the Errors list changed; the idle pass redraws it. Volatile: written on a worker thread.</summary>
    private volatile bool _errorsStale;

    /// <summary>Set by the background build's stream when its first error or warning arrives; the idle pass shows the Errors tab once.</summary>
    private volatile bool _showErrorsPending;

    /// <summary>
    /// Set when a run (the background one, or a forced command) moved the progress bar or the test list; the idle pass redraws the
    /// explorer. Volatile: written on a worker thread.
    /// </summary>
    private volatile bool _progressStale;

    /// <summary>Set when the background run changed its indicators; the idle pass redraws the header. Volatile: written on a worker thread.</summary>
    private volatile bool _indicatorsStale;

    /// <summary>The phase the header and the tests read: what the background run is doing now.</summary>
    public BackgroundPhase Background => _backgroundPhase;

    /// <summary>Whether the background build and test is on (the setting).</summary>
    public bool AutoBuildTest => _autoBuildTest;

    /// <summary>Reads the setting. Missing or unreadable means on, the default.</summary>
    private void ReadAutoBuildSetting()
    {
        _autoBuildTest = !bool.TryParse(_settings.Get(StudioSettings.AutoBuildTestKey), out bool stored) || stored;
    }

    /// <summary>
    /// Asks for a background build and test. It runs on the next idle pass, when no forced command or debugging holds it off, so a
    /// burst of triggers (a save, then a refresh) starts one run.
    /// </summary>
    private void RequestBackgroundBuild()
    {
        if (_autoBuildTest) _backgroundRequested = true;
    }

    /// <summary>
    /// Pauses the background run for a forced build, test, run or debug: its process is cancelled, and no new run starts until
    /// <see cref="ApplyBackgroundRequests"/> finds the studio free again. Does nothing when the setting is off.
    /// </summary>
    private void PauseBackground()
    {
        if (!_autoBuildTest) return;
        _backgroundPaused = true;
        _backgroundRequested = false;
        _backgroundPhase = BackgroundPhase.Paused;
        // A forced command may have run the tests, so the output of the last background run no longer stands for them.
        lock (_stateLock) _testReplays.Clear();
        SetActivities(activities => activities with { Restore = PausedStep(activities.Restore), Build = PausedStep(activities.Build), Discover = PausedStep(activities.Discover), Tests = PausedStep(activities.Tests) });
        _backgroundCts?.Cancel();
    }

    /// <summary>
    /// Runs on the UI thread's idle pass. It resumes a paused background once no command and no debugging hold it off, and starts a
    /// requested run when the studio is free. Commands finish on worker threads, so the dialog polls here rather than being told.
    /// </summary>
    private void ApplyBackgroundRequests()
    {
        if (_backgroundPaused && !_busy && _session is null)
        {
            _backgroundPaused = false;
            _backgroundRequested = true;
        }

        if (!_autoBuildTest || _backgroundPaused || _busy || _session is not null || !_backgroundRequested) return;

        // A run still in progress finishes first; the request stays set, and the next idle pass after it starts the new run.
        if (!_backgroundTask.IsCompleted) return;

        _backgroundRequested = false;
        StartBackgroundBuildAndTest();
    }

    /// <summary>
    /// Starts a run of the solutions' build, then their tests. It is only called once the last run has ended (see
    /// <see cref="ApplyBackgroundRequests"/>), so a save during a build does not throw that build's progress away: the request waits.
    /// </summary>
    private void StartBackgroundBuildAndTest()
    {
        var targets = BackgroundTargets();
        if (targets.Count == 0)
        {
            _backgroundPhase = BackgroundPhase.Idle;
            return;
        }

        var cts = new CancellationTokenSource();
        _backgroundCts = cts;
        var previous = _backgroundTask;
        _backgroundPhase = BackgroundPhase.Restoring;
        _backgroundClock = Stopwatch.StartNew();
        _backgroundShownSeconds = -1;
        _backgroundTask = Task.Run(async () =>
        {
            await previous;
            await BackgroundBuildAndTestAsync(targets, cts.Token);
        }, CancellationToken.None);
    }

    /// <summary>
    /// The items the background run builds and tests: the .NET solutions, or the .NET projects when the folder has no solution. Each
    /// solution is built and tested whole, so the tests cover every project it lists.
    /// </summary>
    private IReadOnlyList<DevelopmentProject> BackgroundTargets()
    {
        var dotNet = _items.Where(item => item.Language == DevelopmentLanguage.DotNet).ToList();
        var solutions = dotNet.Where(item => item.Kind == DevelopmentProjectKind.Solution).ToList();
        return solutions.Count > 0 ? solutions : dotNet.Where(item => item.Kind == DevelopmentProjectKind.DotNetProject).ToList();
    }

    /// <summary>The most targets the background run works on at once. A target's own build is already parallel inside MSBuild.</summary>
    private static int MaxParallelTargets => Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    /// <summary>
    /// The package restore of each target, then the build of each, then, when it passed, the test discovery and the tests. Each stage
    /// runs the targets side by side (see <see cref="ConflictFreeScheduler"/>), and a stage ends before the next one starts. A build no
    /// change has touched since its last success is skipped, and a test run whose build is unchanged replays the output of its last
    /// passing run. A cancelled run leaves the phase to whoever cancelled it: a pause sets it to paused, and a newer run sets its own.
    /// </summary>
    private async Task BackgroundBuildAndTestAsync(IReadOnlyList<DevelopmentProject> targets, CancellationToken token)
    {
        try
        {
            // The bar counts a restore for each target, each project a target builds, then a test listing and a test run for each
            // test project: one step each.
            var testProjects = TestProjectsOf(targets);
            BeginProgress(targets.Count + targets.Sum(target => BuiltProjectsOf(target)) + testProjects.Count + testProjects.Count);
            ClearBackgroundDiagnostics();
            SetActivities(_ => BackgroundActivities.Waiting with { Restore = BackgroundStep.Running });
            _backgroundPhase = BackgroundPhase.Restoring;
            int restoreFailures = 0;
            int restored = 0;

            // The fingerprint each target's build was judged by, which its test run keys its replay on.
            var sourceKeys = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            await ConflictFreeScheduler.RunAsync(targets, KeysOf, MaxParallelTargets, async item =>
            {
                token.ThrowIfCancellationRequested();
                _backgroundTarget = item.Name;
                string restoring = string.Format(CultureInfo.InvariantCulture, UiText.Get("DevelopmentStudio.BackgroundRestoring", "restoring {0} in the background"), item.Name);
                SetProgressLabel(restoring);
                var restore = ToolchainFor(item).Restore(item);
                if (restore is not null && RestoreIsCurrent(item))
                {
                    // Restored by an earlier run, and nothing the restore reads has changed since: the restore is skipped.
                    restore = null;
                }

                if (restore is not null)
                {
                    Interlocked.Increment(ref restored);
                    // Marked before the run and unmarked only when it succeeds, so a cancelled or failed restore is repeated next time.
                    MarkRestoreFailed(item.Path, failed: true);
                    int exitCode = await _runner.RunAsync(restore, line => RecordBackgroundDiagnostic(line), token);
                    if (exitCode == 0) MarkRestoreFailed(item.Path, failed: false);
                    else Interlocked.Increment(ref restoreFailures);
                }

                AddProgress(1, restoring);
            }, token);

            if (restoreFailures > 0)
            {
                SetActivities(activities => activities with { Restore = BackgroundStep.Failed, Build = BackgroundStep.Skipped, Discover = BackgroundStep.Skipped, Tests = BackgroundStep.Skipped });
                SetStatus(string.Format(UiText.Get("DevelopmentStudio.BackgroundRestoreFailed", "Background restore failed for {0} item(s)."), restoreFailures), StatusSeverity.Error);
                return;
            }

            // The build follows the restore. A run with no restore to do (no target has one) shows that step as skipped.
            SetActivities(activities => activities with { Restore = restored > 0 ? BackgroundStep.Passed : BackgroundStep.Skipped, Build = BackgroundStep.Running });
            _backgroundPhase = BackgroundPhase.Building;
            int buildFailures = 0;
            await ConflictFreeScheduler.RunAsync(targets, KeysOf, MaxParallelTargets, async item =>
            {
                token.ThrowIfCancellationRequested();
                _backgroundTarget = item.Name;
                int projects = BuiltProjectsOf(item);
                string building = string.Format(CultureInfo.InvariantCulture, UiText.Get("DevelopmentStudio.BackgroundBuilding", "building {0} in the background"), item.Name);
                string sourceKey = BuildKeyOf(item);
                sourceKeys[item.Path] = sourceKey;
                if (BuildIsCurrent(item, sourceKey))
                {
                    // Built by an earlier run, and nothing it reads has changed since: the build is skipped, and it counts as passed.
                    RecordBuildOutcomes(item, 0, [], []);
                    AddProgress(projects, building);
                    return;
                }

                // The output is read as it streams in: each error and warning reaches the Errors list at once, and each
                // project that finishes moves the bar and is recorded as built, for its colour in the Explorer.
                var builtProjects = new List<string>();
                var errorFiles = new List<string>();
                int advanced = 0;
                SetProgressLabel(building);
                MarkRunning(BuildScope(item), ItemState.Building);
                var build = ToolchainFor(item).BuildAfterRestore(item);
                if (build is not null)
                {
                    int exitCode = await _runner.RunAsync(build, line =>
                    {
                        if (RecordBackgroundDiagnostic(line) is { IsError: true } error) lock (errorFiles) errorFiles.Add(error.File);
                        if (BuildDiagnosticParser.ProjectBuilt(line) is not { } project) return;

                        bool counted;
                        lock (builtProjects)
                        {
                            builtProjects.Add(project);
                            counted = advanced < projects;
                            if (counted) advanced++;
                        }

                        if (!counted) return;
                        _backgroundTarget = project;
                        AddProgress(1, string.Format(CultureInfo.InvariantCulture, UiText.Get("DevelopmentStudio.BackgroundBuilding", "building {0} in the background"), project));
                    }, token);
                    if (exitCode != 0) Interlocked.Increment(ref buildFailures);
                    IReadOnlyList<string> reported;
                    IReadOnlyList<string> failedFiles;
                    lock (builtProjects) reported = [.. builtProjects];
                    lock (errorFiles) failedFiles = [.. errorFiles];
                    RecordBuildOutcomes(item, exitCode, reported, failedFiles);
                    RememberBuild(item, exitCode == 0 ? sourceKey : null);
                }

                int remaining;
                lock (builtProjects) remaining = projects - advanced;
                AddProgress(remaining, building);
                MarkRunning(BuildScope(item), null);
            }, token);

            if (buildFailures > 0)
            {
                SetActivities(activities => activities with { Build = BackgroundStep.Failed, Discover = BackgroundStep.Skipped, Tests = BackgroundStep.Skipped });
                SetStatus(string.Format(UiText.Get("DevelopmentStudio.BackgroundBuildFailed", "Background build failed for {0} item(s)."), buildFailures), StatusSeverity.Error);
                return;
            }

            // The tests are listed from the build that has just passed, before they run, so the Test Explorer can show their names.
            SetActivities(activities => activities with { Build = BackgroundStep.Passed, Discover = BackgroundStep.Running, TestProjects = testProjects.Count });
            _backgroundPhase = BackgroundPhase.Discovering;
            // One listing per target, not per test project: the listing of a solution names the tests of all its test projects.
            int discoverFailures = 0;
            await ConflictFreeScheduler.RunAsync(targets, KeysOf, MaxParallelTargets, async target =>
            {
                token.ThrowIfCancellationRequested();
                var targetTests = TestProjectsOf([target]);
                if (targetTests.Count == 0) return;

                _backgroundTarget = target.Name;
                MarkRunning(targetTests, ItemState.Discovering);
                bool listed = await DiscoverTestsAsync(target, targetTests, token);
                MarkRunning(targetTests, null);
                if (!listed) Interlocked.Increment(ref discoverFailures);
                foreach (var _ in targetTests) AddProgress(1, UiText.Get("DevelopmentStudio.BackgroundTesting", "testing in the background"));
            }, token);

            BackgroundStep discoverStep = discoverFailures > 0 ? BackgroundStep.Failed : BackgroundStep.Passed;
            if (discoverFailures == 0 && testProjects.Count == 0) discoverStep = BackgroundStep.Skipped;
            SetActivities(activities => activities with { Discover = discoverStep, Tests = BackgroundStep.Running });
            _backgroundPhase = BackgroundPhase.Testing;
            var lines = new List<string>();
            int testFailures = 0;
            await ConflictFreeScheduler.RunAsync(targets, KeysOf, MaxParallelTargets, async item =>
            {
                token.ThrowIfCancellationRequested();
                _backgroundTarget = item.Name;
                var test = ToolchainFor(item).TestAfterBuild(item);
                MarkRunning(TestScope(item), ItemState.Testing);
                var targetLines = new List<string>();

                // One step per test project of the target. dotnet test prints a summary as each project's run ends: that project's
                // step is done and the counts move then, not when the whole solution has run.
                int projects = TestProjectsOf([item]).Count;
                int finished = 0;
                string testing = UiText.Get("DevelopmentStudio.BackgroundTesting", "testing in the background");
                void Observe(string line)
                {
                    lock (lines) lines.Add(line);
                    bool counted = false;
                    lock (targetLines)
                    {
                        targetLines.Add(line);
                        if (TestOutputParser.IsVsTestSummary(line) && finished < projects)
                        {
                            finished++;
                            counted = true;
                        }
                    }

                    if (!TestOutputParser.IsVsTestSummary(line)) return;
                    RecordProjectTotals(TestProjectsOf([item]), [line]);
                    if (counted) AddProgress(1, testing);
                    SetActivities(activities => activities with { Totals = activities.Totals.Add(TestOutputParser.Parse([line])) });
                }

                if (test is not null)
                {
                    string key = TestKeyOf(sourceKeys.GetValueOrDefault(item.Path, string.Empty), test);
                    if (TestReplayOf(item, key) is { } replay)
                    {
                        // The build and the command are the ones of the last passing run: its output stands, and is read the same way.
                        foreach (string line in replay) Observe(line);
                    }
                    else
                    {
                        int exitCode = await _runner.RunAsync(test, Observe, token);
                        if (exitCode != 0) Interlocked.Increment(ref testFailures);
                        else
                        {
                            IReadOnlyList<string> printed;
                            lock (targetLines) printed = [.. targetLines];
                            RememberTests(item, key, printed);
                        }
                    }
                }

                // A run whose summaries did not all come (no test host, or a project without tests) still moves the bar to its end.
                IReadOnlyList<string> output;
                lock (targetLines) output = [.. targetLines];
                int remaining;
                lock (targetLines) remaining = projects - finished;
                AddProgress(remaining, testing);
                RecordSpecOutcomes(TestProjectsOf([item]), output);
                RecordProjectTotals(TestProjectsOf([item]), output);
                MarkRunning(TestScope(item), null);
            }, token);

            TestTotals totals;
            lock (lines) totals = TestOutputParser.Parse(lines);
            SetStatus(string.Format(UiText.Get("DevelopmentStudio.BackgroundTests", "Background tests: {0} passed, {1} failed, {2} skipped."), totals.Passed, totals.Failed, totals.Skipped),
                totals.Failed == 0 ? StatusSeverity.Success : StatusSeverity.Error);
            SetActivities(activities => activities with { Tests = totals.Failed == 0 && testFailures == 0 ? BackgroundStep.Passed : BackgroundStep.Failed, Totals = totals });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Paused or replaced: the one that cancelled the run sets the phase.
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
            SetStatus(exception.Message, StatusSeverity.Error);
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                // The run's outcome stays under the Explorer's progress, where the eye already is, until the next run starts.
                (string outcome, StatusSeverity severity) = (_status, _statusSeverity);
                Color? outcomeColor = severity switch
                {
                    StatusSeverity.Error => Color.Red,
                    StatusSeverity.Success => Color.Green,
                    _ => null,
                };
                lock (_stateLock) _progressResult = (outcome, outcomeColor);
            }

            lock (_stateLock) _itemStates.Clear();
            _errorsStale = true;
            EndProgress();

            // The documentation is re-read once the build has written it, when the Document Explorer has been shown before.
            if (!token.IsCancellationRequested && _documentsBuilt) _ = LoadDocumentsAsync();

            // Idle is set last: a reader that sees it also sees the explorer's redraw already requested for the idle pass.
            if (!token.IsCancellationRequested) _backgroundPhase = BackgroundPhase.Idle;
            StateHasChanged();
        }
    }

    /// <summary>The project paths a target's build and restore use (its solution's projects, or the project), the keys the scheduler keeps apart.</summary>
    private IReadOnlyCollection<string> KeysOf(DevelopmentProject target) => BuildScope(target).Select(item => item.Path).ToList();

    /// <summary>
    /// The fingerprint a build of the target is judged by: the folders it covers, the restore output of its projects and the shared
    /// inputs above them, and the build command. Two equal fingerprints mean the build would find nothing new to do.
    /// </summary>
    private string BuildKeyOf(DevelopmentProject target)
    {
        var projects = BuildScope(target).ToList();
        var folders = projects.Select(project => project.Directory).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var extras = new List<string>();
        foreach (string folder in folders) extras.AddRange(DotNetRestoreFreshness.InputsAbove(folder));
        foreach (var project in projects.Where(project => project.Kind == DevelopmentProjectKind.DotNetProject))
        {
            extras.Add(Path.Combine(project.Directory, "obj", "project.assets.json"));
        }

        return BuildFingerprint.Compute(folders, extras, CommandText(ToolchainFor(target).BuildAfterRestore(target)));
    }

    /// <summary>The test run's key: the build it runs on, and the command.</summary>
    private static string TestKeyOf(string buildKey, ProcessCommand test) => buildKey + "\n" + CommandText(test);

    /// <summary>A command as one line, which is what a key compares.</summary>
    private static string CommandText(ProcessCommand? command) =>
        command is null ? string.Empty : command.FileName + " " + string.Join(' ', command.Arguments) + " @" + command.WorkingDirectory;

    /// <summary>Whether the target's last successful build was judged by this fingerprint, so the build can be skipped.</summary>
    private bool BuildIsCurrent(DevelopmentProject target, string key)
    {
        lock (_stateLock) return _builtKeys.TryGetValue(target.Path, out var built) && built == key;
    }

    /// <summary>Keeps the fingerprint of a target's successful build, or forgets it (null) when the build failed.</summary>
    private void RememberBuild(DevelopmentProject target, string? key)
    {
        lock (_stateLock)
        {
            if (key is null) _builtKeys.Remove(target.Path);
            else _builtKeys[target.Path] = key;
        }
    }

    /// <summary>The output of the target's last passing test run, when it ran on the same key; null when it must run.</summary>
    private IReadOnlyList<string>? TestReplayOf(DevelopmentProject target, string key)
    {
        lock (_stateLock) return _testReplays.TryGetValue(target.Path, out var replay) && replay.Key == key ? replay.Lines : null;
    }

    /// <summary>Keeps the output of a passing test run, so the next run on the same key replays it.</summary>
    private void RememberTests(DevelopmentProject target, string key, IReadOnlyList<string> lines)
    {
        lock (_stateLock) _testReplays[target.Path] = (key, lines);
    }

    /// <summary>Marks a target's restore as failed (or, when <paramref name="failed"/> is false, as not failed), so its next run restores again.</summary>
    private void MarkRestoreFailed(string path, bool failed)
    {
        lock (_stateLock)
        {
            if (failed) _restoreFailedTargets.Add(path);
            else _restoreFailedTargets.Remove(path);
        }
    }

    /// <summary>How many projects a target's build builds: the ones its solution lists, or the project itself. The bar counts them.</summary>
    private int BuiltProjectsOf(DevelopmentProject target)
    {
        if (target.Kind != DevelopmentProjectKind.Solution) return 1;
        int listed = _items.Count(item => item.Kind == DevelopmentProjectKind.DotNetProject
            && item.SolutionPath?.Equals(target.Path, StringComparison.OrdinalIgnoreCase) == true);
        return Math.Max(1, listed);
    }

    /// <summary>The .NET projects a target restores: its solution's listed projects, or the project itself.</summary>
    private IReadOnlyList<string> DotNetProjectPathsOf(DevelopmentProject target)
    {
        if (target.Kind != DevelopmentProjectKind.Solution) return [target.Path];
        return _items
            .Where(item => item.Kind == DevelopmentProjectKind.DotNetProject && item.SolutionPath?.Equals(target.Path, StringComparison.OrdinalIgnoreCase) == true)
            .Select(item => item.Path)
            .ToList();
    }

    /// <summary>
    /// Whether a .NET target's restore can be skipped: no earlier restore of it failed, and its restore output is newer than everything
    /// the restore reads (see <see cref="DotNetRestoreFreshness"/>). Other languages always restore.
    /// </summary>
    private bool RestoreIsCurrent(DevelopmentProject target)
    {
        if (target.Language != DevelopmentLanguage.DotNet) return false;
        lock (_stateLock)
        {
            if (_restoreFailedTargets.Contains(target.Path)) return false;
        }

        string? solution = target.Kind == DevelopmentProjectKind.Solution ? target.Path : null;
        return DotNetRestoreFreshness.IsCurrent(solution, DotNetProjectPathsOf(target));
    }

    /// <summary>Starts a background run's Errors list empty: the errors of the build it runs replace the last ones.</summary>
    private void ClearBackgroundDiagnostics()
    {
        lock (_stateLock)
        {
            _diagnostics.Clear();
            _diagnosticTexts.Clear();
        }

        _errorsStale = true;
    }

    /// <summary>
    /// Records one line of the background build's output when it is an error or a warning, once. The first one of a run asks for
    /// the Errors tab. Runs on the worker thread, so it only records; the idle pass redraws the panel. Returns the diagnostic the
    /// line holds, whether or not it was recorded again, or null when the line is not one.
    /// </summary>
    private BuildDiagnostic? RecordBackgroundDiagnostic(string line)
    {
        if (BuildDiagnosticParser.Parse(line) is not { } diagnostic) return null;

        lock (_stateLock)
        {
            if (_diagnostics.Count >= MaxOutputLines || !_diagnosticTexts.Add(diagnostic.Text)) return diagnostic;
            if (_diagnostics.Count == 0) _showErrorsPending = true;
            _diagnostics.Add(diagnostic);
        }

        _errorsStale = true;
        return diagnostic;
    }

    /// <summary>
    /// Counts steps of the background run done and names the step the bar shows. Several targets run at once, so each count is added
    /// to the bar's total, not set. The idle pass redraws the bar, so a build's stream does not redraw the explorer for every line.
    /// </summary>
    private void AddProgress(int steps, string label)
    {
        lock (_stateLock)
        {
            if (_progressTotal <= 0) return;
            _progressDone = Math.Min(_progressDone + Math.Max(0, steps), _progressTotal);
            _progressLabel = label;
        }

        _progressStale = true;
    }

    /// <summary>Names the step the bar shows, without counting one. The idle pass redraws the bar.</summary>
    private void SetProgressLabel(string label)
    {
        lock (_stateLock)
        {
            if (_progressTotal > 0) _progressLabel = label;
        }

        _progressStale = true;
    }

    /// <summary>
    /// Redraws what the background run changed on a worker thread: the progress bar, and the Errors list. When the build has found an
    /// error or a warning, the Errors tab comes to the front; the focus stays where it is, so the Solution Explorer keeps it.
    /// </summary>
    private void ApplyBackgroundStreams()
    {
        if (_indicatorsStale)
        {
            _indicatorsStale = false;
            StateHasChanged();
        }

        if (_progressStale)
        {
            _progressStale = false;
            RebuildExplorer();
        }

        if (!_errorsStale) return;

        _errorsStale = false;
        if (_showErrorsPending)
        {
            _showErrorsPending = false;
            if (!_busy) _outputTab = OutputTab.Errors;
        }

        RebuildOutputPanel();
    }

    /// <summary>
    /// The .NET test projects the background run has built: those of each target solution, or the target project itself. The
    /// Test Explorer lists test projects, so the names are kept per project.
    /// </summary>
    private IReadOnlyList<DevelopmentProject> TestProjectsOf(IReadOnlyList<DevelopmentProject> targets) =>
        _items.Where(item => item.IsTest && item.Kind == DevelopmentProjectKind.DotNetProject
            && targets.Any(target => target.Kind == DevelopmentProjectKind.Solution
                ? item.SolutionPath?.Equals(target.Path, StringComparison.OrdinalIgnoreCase) == true
                : target.Path.Equals(item.Path, StringComparison.OrdinalIgnoreCase)))
            .ToList();

    /// <summary>
    /// Lists the names of the tests of one target's test projects, and keeps them per project for the Test Explorer. A solution
    /// is listed in one run when all its test projects are VSTest; otherwise each VSTest project is listed on its own. Each test
    /// run the listing prints is given to the project whose folder holds its assembly. Microsoft Testing Platform projects are
    /// never listed, because <c>dotnet test --list-tests</c> runs their tests; their names stay empty. A failed listing leaves
    /// the projects with no names, so a stale list never outlives its build.
    /// </summary>
    private async Task<bool> DiscoverTestsAsync(DevelopmentProject target, IReadOnlyList<DevelopmentProject> projects, CancellationToken token)
    {
        // The names of an unchanged build are the ones listed before: a listing is a test host start per solution, and the names
        // depend only on the test assemblies.
        string signature = DiscoverySignature(target, projects);
        Dictionary<string, IReadOnlyList<string>>? cachedNames = null;
        lock (_stateLock)
        {
            if (_discoveryCache.TryGetValue(target.Path, out var cached) && cached.Signature == signature) cachedNames = cached.NamesByProject;
            if (cachedNames is not null)
            {
                foreach (var (path, names) in cachedNames) _discoveredTests[path] = names;
            }
        }

        if (cachedNames is not null)
        {
            _progressStale = true;
            return true;
        }

        var toolchain = ToolchainFor(target);
        var listable = projects.Where(project => !DotNetTestPlatform.UsesMicrosoftTestingPlatform(project.Path)).ToList();
        var commands = new List<ProcessCommand>();
        if (listable.Count == projects.Count)
        {
            if (toolchain.ListTests(target) is { } solutionCommand) commands.Add(solutionCommand);
        }
        else
        {
            foreach (var project in listable)
            {
                if (ToolchainFor(project).ListTests(project) is { } projectCommand) commands.Add(projectCommand);
            }
        }

        var lines = new List<string>();
        int exitCode = 0;
        foreach (var command in commands)
        {
            if (await _runner.RunAsync(command, line => { lock (lines) lines.Add(line); }, token) != 0) exitCode = 1;
        }

        IReadOnlyList<TestDiscoveryParser.TestRun> runs = [];
        if (exitCode == 0) lock (lines) runs = TestDiscoveryParser.ParseRuns(target.Language, lines);

        var namesByProject = projects.ToDictionary(project => project.Path, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);
        foreach (var run in runs)
        {
            if (OwnerOf(run.Assembly, listable) is { } owner) namesByProject[owner.Path].AddRange(run.Names);
        }

        lock (_stateLock)
        {
            foreach (var path in projects.Select(project => project.Path))
            {
                _discoveredTests[path] = exitCode == 0 ? namesByProject[path] : [];
            }
        }

        // A failed listing is not kept: the next run lists again.
        lock (_stateLock)
        {
            if (exitCode == 0)
            {
                _discoveryCache[target.Path] = (signature, projects.ToDictionary(project => project.Path, project => (IReadOnlyList<string>)namesByProject[project.Path], StringComparer.OrdinalIgnoreCase));
            }
            else
            {
                _discoveryCache.Remove(target.Path);
            }
        }

        _progressStale = true;
        return exitCode == 0;
    }

    /// <summary>
    /// What a listing depends on: the target, and each test project with the write time of its built test assembly. Equal signatures
    /// mean the build has not changed the tests, so the names listed before still hold.
    /// </summary>
    private string DiscoverySignature(DevelopmentProject target, IReadOnlyList<DevelopmentProject> projects)
    {
        var parts = new List<string> { target.Path };
        foreach (var project in projects)
        {
            string? assembly = ToolchainFor(project).FindBuiltAssembly(project);
            parts.Add(assembly is null ? project.Path + "|none" : assembly + "|" + File.GetLastWriteTimeUtc(assembly).Ticks);
        }

        return string.Join("\n", parts);
    }

    /// <summary>
    /// The test project a test assembly belongs to: the one whose folder is the longest prefix of the assembly's path, or, when
    /// none is, the one named like the assembly. Null when no project owns it.
    /// </summary>
    private static DevelopmentProject? OwnerOf(string assembly, IReadOnlyList<DevelopmentProject> projects)
    {
        string path = assembly.Replace('\\', '/');
        DevelopmentProject? owner = null;
        int ownerLength = -1;
        foreach (var project in projects)
        {
            string folder = project.Directory.Replace('\\', '/').TrimEnd('/') + "/";
            if (path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && folder.Length > ownerLength)
            {
                owner = project;
                ownerLength = folder.Length;
            }
        }

        if (owner is not null) return owner;
        string file = Path.GetFileName(path);
        return projects.FirstOrDefault(project => file.Equals(project.Name + ".dll", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The background indicators at the right of the menu row: the restore, the build, the test discovery and the test run, each with a glyph for
    /// its step and its label, with the count once it has one. The running step also names the project it is on, in brackets, and
    /// shows the run's count (steps done out of the run's steps). Empty when the background run is off. The compact form drops the
    /// details (the project, the counts) so the indicators fit a narrow header.
    /// </summary>
    private IReadOnlyList<(string Text, Color? Color)> BackgroundIndicators(bool compact = false)
    {
        if (!_autoBuildTest) return [];
        BackgroundActivities activities = _activities;
        string running = compact ? string.Empty : RunningDetail();

        string discoverLabel = UiText.Get("DevelopmentStudio.IndicatorDiscover", "Discover");
        if (!compact && activities.Discover == BackgroundStep.Passed) discoverLabel += $" ({activities.TestProjects})";

        string testsLabel = UiText.Get("DevelopmentStudio.IndicatorTests", "Tests");
        if (!compact && activities.Tests is (BackgroundStep.Running or BackgroundStep.Paused or BackgroundStep.Passed or BackgroundStep.Failed) && activities.Totals.Total > 0)
        {
            testsLabel += " " + string.Format(CultureInfo.InvariantCulture, UiText.Get("DevelopmentStudio.IndicatorTestCounts", "{0} passed, {1} failed"), activities.Totals.Passed, activities.Totals.Failed);
        }

        return
        [
            BackgroundIndicator(UiText.Get("DevelopmentStudio.IndicatorRestore", "Restore"), activities.Restore, running),
            BackgroundIndicator(UiText.Get("DevelopmentStudio.IndicatorBuild", "Build"), activities.Build, running),
            BackgroundIndicator(discoverLabel, activities.Discover, running),
            BackgroundIndicator(testsLabel, activities.Tests, running),
        ];
    }

    /// <summary>The project the run is on and the run's count, as the running step's suffix: " (App) 3/7". Empty between steps.</summary>
    private string RunningDetail()
    {
        string project = _backgroundTarget;
        int done;
        int total;
        lock (_stateLock)
        {
            done = _progressDone;
            total = _progressTotal;
        }

        string projectPart = project.Length > 0 ? $" ({project})" : string.Empty;
        string countPart = total > 0 ? $" {done}/{total}" : string.Empty;
        return projectPart + countPart;
    }

    /// <summary>
    /// One indicator: a glyph for its step, then its label. Only a running step takes <paramref name="detail"/>. The colours and glyphs are the
    /// Explorer's (running yellow, passed green, failed red); paused is dark yellow so it is not taken for running, and skipped is dark gray.
    /// Waiting keeps the header's colour.
    /// </summary>
    private static (string Text, Color? Color) BackgroundIndicator(string label, BackgroundStep step, string detail) => step switch
    {
        BackgroundStep.Running => ("▶ " + label + detail, Color.Yellow),
        BackgroundStep.Passed => ("✓ " + label, Color.Green),
        BackgroundStep.Failed => ("✗ " + label, Color.Red),
        BackgroundStep.Paused => ("❚❚ " + label, Color.DarkYellow),
        BackgroundStep.Skipped => ("· " + label, Color.DarkGray),
        _ => ("○ " + label, null),
    };

    private static BackgroundStep PausedStep(BackgroundStep step) => step == BackgroundStep.Running ? BackgroundStep.Paused : step;

    /// <summary>
    /// Changes the activities the indicators show. Runs on the worker thread, so it only records the change and sets the flag;
    /// the idle pass (<see cref="ApplyBackgroundStreams"/>) redraws the header.
    /// </summary>
    private void SetActivities(Func<BackgroundActivities, BackgroundActivities> change)
    {
        lock (_stateLock) _activities = change(_activities);
        _indicatorsStale = true;
    }

    /// <summary>The header's background note moves while the run goes, so the dialog redraws when the second on screen changes.</summary>
    private void RedrawBackgroundClock()
    {
        if (_backgroundPhase is not (BackgroundPhase.Restoring or BackgroundPhase.Building or BackgroundPhase.Discovering or BackgroundPhase.Testing) || _backgroundClock is not { IsRunning: true } clock) return;
        long seconds = (long)clock.Elapsed.TotalSeconds;
        if (seconds == _backgroundShownSeconds) return;
        _backgroundShownSeconds = seconds;
        StateHasChanged();
    }

    /// <summary>
    /// Applies a change of the setting: turning it off stops the run and forgets any pause; turning it on starts a run as the studio
    /// does when it opens.
    /// </summary>
    private void ApplyAutoBuildSetting(bool enabled)
    {
        if (enabled == _autoBuildTest) return;
        _autoBuildTest = enabled;
        if (enabled)
        {
            RequestBackgroundBuild();
            return;
        }

        _backgroundRequested = false;
        _backgroundPaused = false;
        _backgroundCts?.Cancel();
        _backgroundPhase = BackgroundPhase.Idle;
        _activities = BackgroundActivities.Waiting;
    }
}

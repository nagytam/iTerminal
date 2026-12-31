# Profiling overview

Measured hot spots of the unit tests and the running application, as of 2026-12-31. The document holds only open findings. They are cited elsewhere as "finding N" or "item N", so a number never changes and is never reused. The highest number used is 31; numbers missing below belong to findings that were closed.

## Scope, method and machines

Scope: the unit tests (26 projects) and the XAML application. The end-to-end suite (`iTerminal.Xaml.Test`) and `iConsole.Inputs.Windows.Test` were not run. Commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), built from a clone in a scratch folder so that nothing was generated in the checkout.

Two machines appear below. Numbers from different machines are not compared as facts.

| Label | Machine | Date | Commit |
| --- | --- | --- | --- |
| macOS | Apple M5, 10 cores, 16 GB, macOS 27.3.1, .NET SDK 11.0.101 | 2026-12-31 | `61bf425c` |
| Linux | 48 CPUs, 499 GB, Linux 7.3.0, .NET SDK 11.0.101 | 2026-12-24 | `ecd1c8c3` |

The macOS machine was busy with other work: the one-minute load average was 10 to 46 during the test runs and 6 to 18 during the application runs, so times there are upper bounds. `dotnet-trace`, `dotnet-counters` and `dotnet-gcdump` are not installed and nothing was installed. On macOS the tools were the TRX files, `StartupTrace`, `ps`, a throw-away `DOTNET_STARTUP_HOOKS` probe (GC counters and `GCAllocationTick` types), a pseudo terminal driven from Python, and `sandbox-exec` to deny the app the network. Every run of the app had its `DataDirectory`, `HOME` and start folder in the scratch folder.

Not measured: CPU time by method, the published ReadyToRun build, the end-to-end suite, "mark all", the time of a sort, and docker, music, MTP and remote drives. At start the app also launches a headless Google Chrome for the quote indicator; its CPU and memory are not in the numbers. Several tests return at once on macOS because they need Linux; findings 16, 18 and 29 could only be re-checked in the source.

## Summary

- At idle the app writes a full screen every second and allocates 9.3 MB/s (38.2 MB/s with 10 000 files on screen), using 7 to 9 % of a core on macOS and 53 % on Linux (findings 1, 25, 27).
- A folder is still listed on the key-handler thread: Enter on 10 000 files gave first output after 69 to 220 ms on macOS and 105 to 358 ms on Linux (finding 24).
- The biggest test-run wins are the 32 s race in `iConsole.Test` (finding 14), the serial generator tests (finding 28) and the fixed cost before the first test (finding 2).
- The start-up splash swallows every key for 4.5 s (finding 21).

## Measurements

### Build

| Step | Time (s) | Samples |
| --- | --- | --- |
| `dotnet build iTerminal.slnx -c Release`, fresh clone, warm NuGet cache, 454 warnings, 0 errors (macOS) | 33.3 | 1 (**single sample**) |
| The same on Linux | 117.4 | 1 (**single sample**) |

### Unit tests per project (macOS)

`dotnet test <project> -c Release --no-build`, three runs each, one project at a time. "Span" is first test start to last test end; "fixed" is median wall-clock minus median span.

| Project | Tests passed (not run) | Wall-clock (s), 3 runs | Median wall (s) | Span (s) | Fixed (s) |
| --- | --- | --- | --- | --- | --- |
| `iConsole.Test` | 4 905 (10) | 40.1, 39.4, 44.1 | 40.1 | 37.7 | 2.5 |
| `iConsole.Xaml.Generator.Test` | 80 (0) | 22.9, 36.6, 25.1 | 25.1 | 23.7 | 1.3 |
| `iTerminal.Core.Test` | 4 110 (91) | 22.5, 15.5, 15.2 | 15.5 | 13.4 | 2.2 |
| `iTerminal.Architecture.Tests` | 18 (0) | 9.1, 8.0, 7.0 | 8.0 | 5.9 | 2.1 |
| `iTerminal.Application.Formats.Test` | 887 (0) | 6.7, 5.4, 7.7 | 6.7 | 5.6 | 1.1 |
| `iTerminal.Application.Media.Speech.Test` | 35 (1) | 5.1, 5.4, 5.3 | 5.3 | 4.0 | 1.3 |
| `iTerminal.Application.DevelopmentStudio.Test` | 100 (0) | 4.1, 4.0, 4.1 | 4.1 | 2.7 | 1.3 |
| `iTerminal.Application.Games.Test` | 170 (0) | 3.3, 3.2, 4.3 | 3.3 | 2.4 | 0.9 |
| `iTerminal.Application.Media.Video.Test` | 100 (18) | 2.7, 2.5, 2.2 | 2.5 | 0.9 | 1.6 |
| `iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Test` | 87 (0) | 2.2, 2.1, 2.6 | 2.2 | 1.1 | 1.1 |
| `iTerminal.Presentation.Widgets.Test` | 379 (3) | 3.0, 2.0, 2.2 | 2.2 | 0.8 | 1.4 |
| `iTerminal.Application.Media.Audio.Test` | 23 (19) | 1.8, 2.1, 2.0 | 2.0 | 0.7 | 1.3 |
| `iConsole.Xaml.Test` | 27 (0) | 1.9, 1.6, 1.8 | 1.8 | 0.6 | 1.2 |
| `iTerminal.Application.DevelopmentStudio.Xaml.Test` | 18 (0) | 2.1, 1.6, 1.7 | 1.7 | 0.6 | 1.2 |
| `iTerminal.Presentation.Xaml.Test` | 53 (0) | 1.4, 2.8, 1.7 | 1.7 | 0.5 | 1.2 |
| Eleven other projects, each | 2 to 71 | 0.8 to 2.7 | 1.1 to 1.5 | under 0.2 | 1.1 to 1.4 |

In total 11 196 tests passed and none failed. The sum of the median wall-clocks is 136.8 s, of which 35.5 s is fixed cost. On Linux (2026-12-24) the same suite took 393 s, 243 s of it fixed (7.3 to 11.9 s per project).

### Slowest tests (macOS, median of 3 runs)

| Test | Project | Duration (s) | Finding |
| --- | --- | --- | --- |
| `AnOpeningUpdateThatFinishesAfterAKeystrokeDoesNotCloseTheList` | `iConsole.Test` | 32.29 | 14 |
| `EveryPublicControl_CanBeNamedInMarkup` | `iConsole.Xaml.Generator.Test` | 13.19 (11.8 to 20.1) | 28 |
| `EveryProjectInTheTableIsLoaded` (one-time assembly load) | `iTerminal.Architecture.Tests` | 5.61 | none |
| `SignIn_PollsThroughPendingAndSlowDown_ThenStoresTheTokens` | `iTerminal.Core.Test` | 4.06 | 10 |
| `ARecorderThatDiesAfterTheStartProbe_IsReportedOnStop_NotSilentlyIgnored` | `iTerminal.Application.Media.Speech.Test` | 3.91 | 11 |
| `Run_WhenTheResizeHandlerFailsOnce_TellsItAgainSoTheLayoutDoesNotStayStale` | `iConsole.Test` | 3.00 | 30 |
| `Run_WritesChangedLinesToTheDriver_AndFollowsWindowSize` | `iConsole.Test` | 3.00 | 30 |
| `ALateListingDoesNotOverwriteANewerUpdate` | `iTerminal.Core.Test` | 2.30 | none |
| `Follow_WaitsForTheEndOfALine_BeforeAddingIt` | `iConsole.Test` | 2.21 | 9 |
| `BreakpointStopsTheProgramAndTheLocalsWatchAndTheEndAreRead` | `iTerminal.Application.DevelopmentStudio.Test` | 2.17 | 31 |
| `ARequestIsAnsweredWithItsResponseBody` | `iTerminal.Application.DevelopmentStudio.Test` | 2.01 | 31 |
| Five computer-opponent tests (`ChessTest`, `NineMensMorrisTest`), each | `iTerminal.Application.Games.Test` | 2.00 | 19 |
| `TheComputerNeverLosesAtTicTacToe` | `iTerminal.Application.Games.Test` | 1.82 | 7 |

### Start-up of the application (macOS)

Milliseconds since the process started, from the marks of [StartupTrace](../../iConsole/Diagnostics/StartupTrace.cs), median of 5 pairs. Cold is an empty data folder, warm the same folder again.

| Mark | Cold (ms) | Warm (ms) |
| --- | --- | --- |
| `db-init-start` | 928 | 809 |
| `db-init-done` | 1 105 | 896 |
| `desktop-start` | 1 117 | 904 |
| `screens-initialized` | 1 293 | 1 050 |
| `first-frame` | 1 322 (960 to 1 491) | 1 073 (814 to 1 277) |
| First byte on the terminal | 710 | 650 |
| First key accepted after `first-frame` (finding 21) | not tested | between 4 000 and 6 000 |

The very first launch of the freshly built binaries took 3 432 ms (1 sample). On Linux the first frame came at 6 404 ms cold and 5 781 ms warm (medians of 5).

### Idle and steady state (macOS)

Nothing pressed; 20 s window for the small folder, 15 s for the folder of 10 000 files; three runs.

| Measure | Small folder | 10 000 files shown |
| --- | --- | --- |
| CPU, % of one core | 8.3, 7.4, 7.7 | 6.9, 6.9, 7.0 |
| Terminal output (kB/s) | 12.67 | 12.90 |
| Allocation (MB/s) | 9.30 to 9.31 | 38.15 to 38.20 |
| Collections in the window, gen0 / gen1 | 21 to 22 / 2 | 64 / 1 |
| Resident set (MB) | 117 to 198 | 116 to 162 |
| Managed heap (MB) | 15 to 19 | 20 to 23 |
| Threads | 54 to 55 | 51 to 59 |
| Thread-pool queue, maximum | 1 | 0 |

On Linux the idle CPU was 53.6 % (small folder) and 30.6 to 64.3 % (10 000 files), with 7.45 and 36.45 MB/s of allocation.

| Allocated type, sampled (macOS) | Small folder | 10 000 files shown | Finding |
| --- | --- | --- | --- |
| `IListItem<FileEntry>[]` | not in the top fifteen | 434 MB, 77 % of the top fifteen | 25 |
| `ICommand[]` | 76 MB, 48 % of the top fifteen | 58 MB | 27 |
| `System.String` | 27 MB | 25 MB | 27 |
| `Conxel[]` | 27 MB | 22 MB | 1 |

| Experiment in a scratch copy (macOS, 15 s window, 3 runs) | CPU % of one core | Allocation (MB/s) |
| --- | --- | --- |
| As committed | 9.1, 9.5, 8.9 | 9.2 to 9.3 |
| `ControlRendererJob` sleeps 10 ms instead of 1 ms | 6.7, 4.5, 5.3 | 3.25 |
| `KeyBar.OnIdle` without `Offered()` | 8.5, 8.4, 7.7 | 5.1 |

### Per-operation timings against the budgets (macOS)

In a folder of 10 000 files (three runs). "First output" is key to first byte written, "visible" is key to the expected text on an emulated screen. Budgets: 200 ms for a key handler, 3 000 ms for a content load.

| Operation | First output (ms) | Visible (ms) |
| --- | --- | --- |
| Enter on the folder | 75, 220, 161 (and 83, 69, 75 in the idle runs) | 77, 292, 162 |
| Down, End, Home, PageDown | 4 to 8 | not timed |
| Shift+F11 sort dialog | 10, 10, 13 | 21, 24, 21 |
| F7 find dialog | 23, 19, 7 | not timed |
| Shift+F1 command palette, first time | 23, 18, 19 | not timed |
| Shift+F1 command palette, second time | 11, 15, 9 | not timed |
| F3 on a text file | 12, 14, 10 | 38, 59, 49 |

### Database and shutdown (macOS)

| Item | Value | Samples |
| --- | --- | --- |
| SQLite file after a start | 163 840 bytes, 12 rows in `Settings`, 1 in `DatabaseMetadata` | 1 |
| Second start on the same folder | `ModelHash`, inode, size and rows unchanged | 1 (**single sample**) |
| `db-init-start` to `db-init-done` | 177 ms cold, 87 ms warm | 5 pairs |
| Quit (F10 to process exit) | 0.04 to 0.13 s | over 10 |

## Findings

Each expected gain is an **estimate** unless it says it was measured. Within an impact level the order is by expected gain.

### High impact

#### 1. Both render loops and the key reader poll every millisecond, and the screen is repainted once a second at idle

- Impact: High. Area: idle, rendering.
- Evidence: 12.67 kB/s of terminal output at idle (one full 120 x 40 frame per second) on macOS and 12.89 on Linux; 7 to 9 % of a core on macOS, 53.6 % on Linux. With a 10 ms sleep in the control render loop the CPU fell from about 9.2 to 5.5 % and allocation from 9.3 to 3.25 MB/s (macOS), and from 59.5 to 31.6 % (Linux). The loops: [ControlRendererJob.cs:36](../../iConsole/Jobs/ControlRendererJob.cs), [ConsoleBufferRendererJob.cs:151](../../iConsole/Jobs/ConsoleBufferRendererJob.cs), [PosixTerminalInputPublisherJob.cs:220](../../iConsole.Inputs.Posix/Jobs/PosixTerminalInputPublisherJob.cs), [KeyboardEventPublisherJob.cs:45](../../iConsole/Jobs/KeyboardEventPublisherJob.cs). The one-second fallbacks: [ControlRendererJob.cs:10](../../iConsole/Jobs/ControlRendererJob.cs), [ConsoleBufferRendererJob.cs:19](../../iConsole/Jobs/ConsoleBufferRendererJob.cs).
- Cause: each loop wakes to ask whether anything changed, and the fallback marks the whole tree changed once a second, so the diff renderer rewrites every cell although only the clock moves.
- Improvement: let the loops wait on a signal (set by control state changes, key events and the clock tick) with a timeout, and lengthen the fallback repaint to about 30 s. Keep the `Buffer.SyncLock` and `ConsoleOwnership` brackets.
- Expected gain: idle output from 12.7 kB/s to the bytes of a clock tick; idle CPU and allocation at least to the levels of the 10 ms experiment.
- Effort: M.

#### 24. A folder is listed on the key-handler thread

- Impact: High (breaks the 200 ms budget). Area: rendering.
- Evidence: Enter on 10 000 files gave first output after 69 to 220 ms on macOS (6 samples, one over budget) and 105 to 358 ms on Linux. [ShellViewModel.cs:387](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) assigns `Read(...)` directly, and [ShellViewModel.cs:611](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) enumerates, filters, sorts and builds the rows.
- Cause: the XAML panel reads the disk synchronously, so a slow or unreachable mount holds the keyboard for as long as the file system takes.
- Improvement: run `Read` on `TaskManager`, keep the old rows until the new ones arrive, and apply them on idle with a stale-folder check, as the content models do with `IsCurrentUrl()`. The same call serves sort, filter and option changes.
- Expected gain: first output after Enter in a few ms, the level of the other keys.
- Effort: M.

#### 25. The list controls copy the whole list several times per row

- Impact: High (38 MB/s of allocation at idle with 10 000 files). Area: allocation, rendering.
- Evidence: with 10 000 files on screen `IListItem<FileEntry>[]` is 434 MB of the sampled allocation, 77 % of the top fifteen types; the rate is 38.2 MB/s against 9.3 in a small folder (Linux: 36.45 against 7.45). [ConcurrentList.cs:43](../../iConsole/Data/ConcurrentList.cs) copies on every `AsSnapshot()`, [ListBoxModel.cs:46](../../iConsole/Model/ListBoxModel.cs) returns that copy from `ListItems`, [ListBox.cs:424](../../iConsole/Controls/ListBox.cs) reads `ListItems[index]` for one row and is called at [ListBox.cs:358](../../iConsole/Controls/ListBox.cs) and `:373`. [EntryList.cs:46](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) lets the base class paint every row, then copies the list again at `:48` and paints every row a second time.
- Cause: a property that looks like a field access costs one array the length of the list.
- Improvement: take one snapshot per `Draw` and pass the item to `GetVisualState`, or read through the cached `ConcurrentList.AsArray()`; let `EntryList.Draw` skip the base row painting.
- Expected gain: allocation with a large folder down to the level of a small one.
- Effort: S.

#### 14. A race in the test's own model makes one test wait out a 30 s gate

- Impact: High (32 of the 37.7 s span of `iConsole.Test`). Area: test.
- Evidence: 32.29, 32.30 and 32.29 s in three runs. [BlockingCompletionModelTest.cs:181](../../iConsole.Test/Controls/BlockingCompletionModelTest.cs) blocks the first call and `:183` is `OpeningGate.Wait(TimeSpan.FromSeconds(30))`. All other tests of the project overlap in the first 5.4 s.
- Cause: the model assumes the opening update is call 1; it and the keystroke's update run on different threads, and when the keystroke's call arrives first nothing sets the gate. The order was read from the code, not traced (**unverified**).
- Improvement: block by identity, not by order, or make both calls wait on a gate the test opens after both arrived. Keep the 30 s only as a safety timeout.
- Expected gain: wall-clock from 40 s to under 10 s on macOS.
- Effort: S.

#### 28. `iConsole.Xaml.Generator.Test` runs serially and loads every reference once per control

- Impact: High. Area: test.
- Evidence: 25.1 s median wall-clock on macOS (57.0 on Linux); the span of 23.7 s equals the summed durations. `EveryPublicControl_CanBeNamedInMarkup` takes 11.8 to 20.1 s; [ControlCoverageTest.cs:198](../../iConsole.Xaml.Generator.Test/ControlCoverageTest.cs) calls `References()` ([:45](../../iConsole.Xaml.Generator.Test/ControlCoverageTest.cs)) for each control. The project has no `Parallelize` attribute.
- Cause: the tests run one after another, and `MetadataReference.CreateFromFile` is repeated for every trusted assembly and control.
- Improvement: add the `Parallelize` attribute the other projects use and keep the references in a static field.
- Expected gain: about half the run. A scratch copy on Linux went from 57.0 to 25.3 s (measured 2026-12-24).
- Effort: S.

#### 2. Every `dotnet test` of a project pays a fixed cost before the first test

- Impact: High. Area: test.
- Evidence: 35.5 of the 136.8 s of the 26 runs on macOS (0.9 to 2.5 s per project; `iTerminal.Security.Test` runs 71 tests in 0.1 s inside 1.3 s); 243 of 393 s on Linux. No project or props file sets `EnableMSTestRunner`.
- Cause: the VSTest adapter starts the VSTest console and a test host and discovers all tests again on every run.
- Improvement: move the test projects to the MSTest runner (Microsoft.Testing.Platform, part of MSTest), keeping the TRX and coverage reports the workflows use.
- Expected gain: most of the fixed cost per project run; the saving on `dotnet test iTerminal.slnx`, which runs projects side by side, was not measured. **Unverified**: no runner switch was tried.
- Effort: M.

#### 16. `GetDevices_GivesUpOnAHungAplayInsteadOfWaitingForIt` waits out the real 5 s timeout

- Impact: High for its project on Linux. Area: test.
- Evidence: 5.49 s of a 6.9 s span (Linux). Source re-checked: [AplayAudioSink.cs:290](../../iTerminal.Application.Media.Audio/Sinks/AplayAudioSink.cs) still has `WaitForExit(5000)`. The test ([AplayAudioOutputBackendTest.cs:62](../../iTerminal.Application.Media.Audio.Test/AplayAudioOutputBackendTest.cs)) does not run on macOS.
- Cause: the timeout is a constant, so the test can only wait it out.
- Improvement: give `AplayAudioOutputBackend` an optional timeout (default 5 s) and pass 200 ms from the test.
- Expected gain: about 5 s on Linux.
- Effort: S.

### Medium impact

#### 21. The start-up splash swallows every key for 4.5 s

- Impact: Medium (a person typing ahead, or a script, loses keys). Area: start-up.
- Evidence: F10 sent 0, 0.5, 1, 2, 3, 3.5 and 4 s after the first frame did nothing and was never applied later; at 6, 10 and 15 s the app quit in 0.04 to 0.08 s (macOS, 1 run each). A screen capture 1 s after the first frame shows the "iTerminal BETA" welcome box over the panels, and Down changed nothing. It is added at [MainScreen.cs:205](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs) and closes after `DisplayTime`, 4 500 ms ([SplashDialog.cs:24](../../iTerminal.Presentation.Xaml/Dialogs/SplashDialog.cs)), or on Esc.
- Cause: the splash is a dialog, so it keeps the keyboard until its timer ends.
- Improvement: close the splash on any key and hand that key on to the panel.
- Expected gain: up to 4.5 s before the first key is accepted.
- Effort: S.

#### 27. The key bar asks the commands whether they can run on every render pass

- Impact: Medium. Area: idle, allocation.
- Evidence: without the `Offered()` call in `KeyBar.OnIdle`, idle allocation fell from 9.25 to 5.11 MB/s and CPU from about 9.2 to 8.2 % (macOS, 3 runs); `ICommand[]` is the largest allocated type at idle. [KeyBar.cs:187](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs) calls it, and `Keys.CanPress` at [MainScreen.cs:222](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs) snapshots the command list for each key.
- Cause: each pass copies the command list of the screen and builds a string to see whether a button appeared or disappeared.
- Improvement: recompute when the focus, the panel's folder or the drive changes, or at most a few times a second.
- Expected gain: about 4 MB/s of allocation and 1 point of one core on macOS (4 points on Linux).
- Effort: S.

#### 4. Start-up takes over 5 s to the first frame on Linux

- Impact: Medium. Area: start-up.
- Evidence: `first-frame` at 6 404 ms cold and 5 781 ms warm on Linux; 1 322 and 1 073 ms on macOS, with most of it before `db-init-start`. [Program.cs](../../iTerminal/Program.cs) has no start-up marks, and no hosted service is marked.
- Cause: not traced. The host builds its hosted services and their dependencies on one thread before the first `StartAsync` (reading, **unverified**).
- Improvement: add `StartupTrace.Mark` calls around the host build and each hosted service, then move the slowest into `StartupWarmUp` or make them lazy. Measure a published ReadyToRun build to see what JIT costs in the shipped app.
- Expected gain: up to 1 s on Linux, unknown on macOS.
- Effort: S for the marks, M for the fix.

#### 26. The start-up warm-ups are never called

- Impact: Medium on Linux; no gain measured on macOS. Area: start-up.
- Evidence: `StartupWarmUp.Start` and `DatabaseWarmUp.Start` ([StartupWarmUp.cs:29](../../iTerminal.Presentation/Hosting/StartupWarmUp.cs), [DatabaseWarmUp.cs:15](../../iTerminal.Infrastructure/Data/DatabaseWarmUp.cs)) are called only by their tests. With the two calls added in a scratch copy the warm first frame went from 5 781 to 5 108 ms on Linux (5 starts each), but on macOS the median was 849 ms as committed and 897 ms with them (7 starts each, ranges 626 to 1 018 and 581 to 1 243).
- Cause: the calls were lost when the XAML `Program.cs` replaced the original one.
- Improvement: add the two calls again (the original ran `StartupWarmUp.Start` after `IPasswordManager.Unlock()`), after checking that `StartupWarmUp.SlowServices` still names the slow services; or delete both classes if the gain is not worth keeping.
- Expected gain: 0.67 s warm and 0.23 s cold on Linux.
- Effort: S.

#### 29. A real 3 s wait sits in the serial phase of `iTerminal.Core.Test`

- Impact: Medium on Linux (19 % of the span). Area: test.
- Evidence: `OpenerStillRunningAfterTheWait_IsStarted_AndDoesNotBlockTheCaller` took 3.01 s of a 16.0 s span on Linux. Source re-checked: [FileLauncher.cs:122](../../iTerminal.Application/Services/FileAssociations/FileLauncher.cs) has `OpenerWait` as a constant of 3 s. The test needs Linux and returns at once on macOS.
- Cause: the test can only wait the constant out, and its class is `DoNotParallelize`.
- Improvement: give `FileLauncher` an optional wait (default 3 s) and pass a short one from the test.
- Expected gain: about 2.7 s on Linux.
- Effort: S.

### Low impact

#### 30. Two renderer tests run the job for a fixed 3 s each

- Impact: Low now; a large share of `iConsole.Test` once finding 14 is fixed. Area: test.
- Evidence: 3.00 s each for `Run_WritesChangedLinesToTheDriver_AndFollowsWindowSize` and `Run_WhenTheResizeHandlerFailsOnce_TellsItAgainSoTheLayoutDoesNotStayStale`; [ConsoleBufferRendererJobRunTest.cs:58](../../iConsole.Test/Jobs/ConsoleBufferRendererJobRunTest.cs) and `:198` call `RunFor(job, 3000)`.
- Cause: the tests wait a fixed time for the job to notice the new window size.
- Improvement: wait on a `TaskCompletionSource` completed by `WindowSizeChanged`, with a deadline, then cancel the job.
- Expected gain: up to 2 s per test.
- Effort: S.

#### 31. `DapClient.DisposeAsync` waits its full 2 s in the tests

- Impact: Low. Area: test.
- Evidence: `DapClientTest` sums to 8.2 s; `ARequestIsAnsweredWithItsResponseBody` 2.01 s and `AReverseRequestIsRefusedSoTheAdapterIsNotLeftWaiting` 2.14 s. [DapClient.cs:232](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs) waits up to 2 s for the reader to see the adapter's end close.
- Cause: the test's fake adapter keeps its end open until after the client is disposed (read from the code, **unverified**).
- Improvement: close the fake adapter's write end before the client is disposed.
- Expected gain: about 2 s per affected test, under 1 s of the 2.7 s project span.
- Effort: S.

#### 8. PDF signature tests make new 2 048-bit RSA keys for every test

- Impact: Low. Area: test.
- Evidence: `PdfSignatureReaderTest` sums to 25.1 s over 34 tests and sets the 5.6 s span of `iTerminal.Application.Formats.Test`; keys are made at [PdfSignatureReaderTest.cs:18](../../iTerminal.Application.Formats.Test/Pdf/PdfSignatureReaderTest.cs), `:27` and `:33`.
- Cause: each test builds its own certificate chain.
- Improvement: build the key and chain once in `[ClassInitialize]` where the tests only read them.
- Expected gain: a few seconds of summed time, perhaps half of the project span.
- Effort: S.

#### 10. The OAuth sign-in tests wait out real poll intervals

- Impact: Low. Area: test.
- Evidence: 4.06 s for the pending and slow-down test and about 1.05 s for three more; the class sums to 7.5 s. The tests answer `"interval":1` ([OAuthTokenProviderTest.cs:92](../../iTerminal.Core.Test/Services/Cloud/OAuthTokenProviderTest.cs)), and [OAuthTokenProvider.cs:266](../../iTerminal.Infrastructure/Services/Cloud/OAuthTokenProvider.cs) clamps to at least one second.
- Cause: the minimum poll interval has no injection point.
- Improvement: add a constructor parameter for the minimum interval, next to `slowDownStep`.
- Expected gain: about 7 s of summed time.
- Effort: S.

#### 11. `RecordingTest` sleeps 3.5 s for a process that is gone after 1.2 s

- Impact: Low (but 98 % of its project's span). Area: test.
- Evidence: 3.91 s of a 4.0 s span; [RecordingTest.cs:217](../../iTerminal.Application.Media.Speech.Test/RecordingTest.cs) is `Thread.Sleep(3500)` after a script that runs `sleep 1.2`.
- Cause: a fixed sleep stands in for "the recorder has exited".
- Improvement: wait for the exit with a short step and a deadline.
- Expected gain: about 2.3 s.
- Effort: S.

#### 19. Game tests wait out the computer's two-second search budget

- Impact: Low. Area: test.
- Evidence: five tests of 2.00 s; the default is `SearchMilliseconds = 2000` ([ChessGame.cs:326](../../iTerminal.Application.Games/ChessGame.cs), [NineMensMorrisGame.cs:861](../../iTerminal.Application.Games/NineMensMorrisGame.cs)). The project span is 2.4 s.
- Cause: these tests keep the default.
- Improvement: set 100 ms in the tests that check undo and stale moves, and keep the default in the one that checks the budget.
- Expected gain: the span from 2.4 s to under 2 s.
- Effort: S.

#### 9. Fixed waits of 1.1 to 1.5 s in `FileViewerFollowTest`, `DateTimerTest` and `NotificationJobTest`

- Impact: Low. Area: test.
- Evidence: `FileViewerFollowTest` sums to 6.6 s over 6 tests ([FileViewerFollowTest.cs:74](../../iConsole.Test/Dialogs/FileViewerFollowTest.cs), `Task.Delay(1100)`); `DateTimerTest` two tests of 1.50 s ([DateTimerTest.cs:62](../../iConsole.Test/Controls/StatusBar/DateTimerTest.cs) and `:75`); `WhileTheTerminalIsLent_TimeStandsStill` 1.23 s.
- Cause: the tests wait out a real interval instead of advancing an injected clock.
- Improvement: give the follow check an injected interval or time source, and replace the "nothing happens" delays with ticks of a fake clock.
- Expected gain: about 10 s of summed time.
- Effort: S to M.

#### 13. The serial test classes stretch the end of `iTerminal.Core.Test`

- Impact: Low. Area: test.
- Evidence: fewer than three tests run at once from 9.7 s of a 13.4 s span (macOS); on Linux about 7 of 16.0 s.
- Cause: `DoNotParallelize` classes that change process-wide state run alone.
- Improvement: check each large serial class for its documented reason; a class that only needs its own database can run in parallel. Do not remove the attribute from a class that swaps `Console.In` or flips a static switch.
- Expected gain: up to 3 s.
- Effort: M.

#### 18. `Cancellation_EndsALongRun` takes 2.9 s for a 0.5 s cancel on Linux

- Impact: Low. Area: test.
- Evidence: 2.99 and 2.90 s on Linux; 0.55 to 0.61 s on macOS. `Dispose` waits up to 2 s for the shell ([LocalShellSession.cs:176](../../iTerminal.Application/Services/Shell/LocalShellSession.cs)); test at [LocalShellSessionTest.cs:153](../../iTerminal.Core.Test/Services/Shell/LocalShellSessionTest.cs).
- Cause: not traced; a child that outlives the shell may hold the output streams open (**unverified**).
- Improvement: time the start, cancel and dispose phases in one Linux run; if the child holds the pipe, kill the process group on interrupt.
- Expected gain: about 2 s for each of two tests on Linux.
- Effort: S to M.

#### 5. The first EF model build stalls the first wave of tests

- Impact: Low. Area: test.
- Evidence: the four first `CacheServiceTest` tests take 0.8 to 1.65 s on macOS (about 3 s on Linux) while later ones take under 0.2 s ([CacheServiceTest.cs:30](../../iTerminal.Core.Test/Services/CacheServiceTest.cs) calls `EnsureCreated`); `BreakpointStoreTest` shows the same in the Development studio tests. `new SettingsService()`, which makes a temporary database ([SettingsService.cs:33](../../iTerminal.Infrastructure/Services/SettingsService.cs) and `:147`), is used 84 times in 27 test files of `iTerminal.Core.Test`.
- Cause: a one-time cost of building the EF model in the test process, which the first workers wait for. The per-test cost of the temporary databases was not separated (**unverified**).
- Improvement: warm the EF model on a background task in `[AssemblyInitialize]` of the test project.
- Expected gain: 0 to 1 s of the span.
- Effort: S.

#### 7. `TheComputerNeverLosesAtTicTacToe` searches the whole game tree for 200 games

- Impact: Low. Area: test.
- Evidence: 1.82 s on macOS, 2.56 s on Linux; [TicTacToeGame.cs:203](../../iTerminal.Application.Games/TicTacToeGame.cs) has no memo.
- Cause: each move is a full negamax search, and all games run in one test.
- Improvement: memoize the positions, or split the seeds into data rows.
- Expected gain: under 1 s of the project span.
- Effort: S.

#### 22. The command palette collects its commands on the key-handler thread

- Impact: Low (was 106 to 122 ms the first time on Linux, 60 % of the budget). Area: allocation, rendering.
- Evidence: first output 18 to 23 ms the first time and 9 to 15 ms the second on macOS. [FileCommands.cs:787](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) calls `CommandCatalog.Collect` before opening the dialog.
- Cause: the first collection probably pays for localizing every title (**unverified**).
- Improvement: time `Collect` on Linux; if it is the cost, warm it in the background once.
- Expected gain: about 80 ms on the first opening on Linux.
- Effort: S.

#### 6. `DriveInfoJob` reads the mount table many times every 5 s on Linux

- Impact: Low. Area: idle.
- Evidence: 294 opens of `/proc/self/mountinfo` in 14 s on Linux (not re-measured on macOS). Source re-checked: [DriveInfoJob.cs:53](../../iTerminal.Presentation/Jobs/DriveInfoJob.cs) calls `DriveInfo.GetDrives()` and `:104` waits 5 s.
- Cause: on Linux each `DriveInfo` property read parses the mount table again.
- Improvement: read each property once per pass and skip a pass when the mount table has not changed.
- Expected gain: the burst of file opens goes away; the CPU saving was not measured.
- Effort: S.

## Observed while profiling (not performance)

- The panel shows at most 10 000 entries and says nothing ([ShellViewModel.cs:16](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs), `MaxEntries`). The cut is made before sorting, so which entries are missing is arbitrary.
- `MusicFolder_IsNeverAHardCodedDeveloperPath` asserts that the folder does not contain `/home/tamas` ([MusicLibraryServiceTest.cs:98](../../iTerminal.Core.Test/Services/Music/MusicLibraryServiceTest.cs)), so it fails for a Linux user of that name. It passes on macOS.
- `LaunchOptions.Parse`, `UpdateCommandLine.RunAsync` and `PendingRelaunch.TryExecute` have no production caller, so `--help`, `--update` and the restart with other rights are not wired in [Program.cs](../../iTerminal/Program.cs).
- When the tests are built outside the repository (`--artifacts-path` elsewhere), tests in the Architecture, XAML generator, Formats and Core projects fail because they look for repository files above the test folder.

## What is already fast

- Single keys in a 10 000-file panel give output in 4 to 8 ms, and the sort, find, palette and F3 operations are all under 60 ms on macOS.
- Quit takes 0.04 to 0.13 s, against the five seconds jobs get.
- The database survives a second start unchanged, so the schema stamp rule of `CLAUDE.md` holds.
- The managed heap stays at 15 to 27 MB and the thread-pool queue at 0 or 1.
- Most test projects are short: 17 of the 26 have a span under 1 s on macOS.

## Suggested order

1. Quick wins (S): 25 (list copies), 14 (the race), 28 (generator tests), 21 (splash keys), 27 (key bar), then 29, 16, 11, 30, 31 and 26.
2. High with more work: 24 (listing off the key thread), 1 (idle loops), 2 (test runner).
3. The rest: 4, 8, 10, 19, 9, 13, 18, 5, 7, 22 and 6.

## How to reproduce

1. Clone the commit into a scratch folder; `dotnet build iTerminal.slnx -c Release` and `dotnet build iConsole.Inputs.Posix.Test/iConsole.Inputs.Posix.Test.csproj -c Release` (the solution build does not build it everywhere).
2. Tests: for every directory ending in `.Test` or `.Tests` except `iTerminal.Xaml.Test` and `iConsole.Inputs.Windows.Test`, three times: `dotnet test <project>/<project>.csproj -c Release --no-build --logger "trx;LogFileName=<project>_<n>.trx" --results-directory <scratch>/trx`, timed from a script. A second script reads the TRX files and computes counts, spans, medians per test and the time after which fewer than three tests overlap.
3. Application: a Python script opens a pseudo terminal (120 x 40), emulates cursor positioning and starts `sandbox-exec -p '(version 1)(allow default)(deny network*)' dotnet <clone>/iTerminal/bin/Release/net11.0/iTerminal.dll` (on Linux `bwrap --unshare-net`) with `DataDirectory`, `HOME`, the `XDG_*` folders and `ITERMINAL_STARTUP_TRACE` under the scratch folder. Close the dependency dialog of a new data folder with `s`. Wait at least 6 s after the first frame before sending keys (finding 21).
4. Start-up: read the trace file once it holds `first-frame`; cold is a new data folder, warm the same folder again.
5. Idle: CPU time and resident set from `ps`; a startup-hook assembly in the scratch folder, loaded with `DOTNET_STARTUP_HOOKS`, writes `GC.GetTotalAllocatedBytes`, collection counts and thread-pool figures every second and, with an `EventListener` on `Microsoft-Windows-DotNETRuntime` (keyword 0x1), the `GCAllocationTick` bytes per type.
6. Operations: a folder with `big/` (10 000 small files) and `notes.txt`; send the terminal bytes of each key and time the first byte written and the first match on the emulated screen.
7. Experiments: a copy of the clone per change (the two warm-up calls in `Program.cs`; `Thread.Sleep(10)` in `ControlRendererJob`; `_offered` instead of `Offered()` in `KeyBar.OnIdle`), alternated with the committed build.

# Architecture overview

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

This document holds the architect reviews of iTerminal, one section per scope. A later review of the same scope replaces its section. Finding numbers are unique across the whole document and are never reused; a finding that is fixed moves to the **Resolved** list at the end with its number.

## Whole repository

Reviewed on 2026-12-02, scope "Whole repository" (a full review, asked for by the caller), on branch `docs/architecture-review-whole-repository`, cut from `main` at `4af5bc13`. This pass replaces the whole-repository pass of 2026-11-29 (at `6e467c64`) and re-checks every section of this document against the 63 commits since then. The changes that matter for the architecture: the studio's language code split into a shared layer and one project per language (#908, #909, and Rust in #913), the Copilot component as a new project `iTerminal.Application.DevelopmentStudio.Copilot` with the `GitHub.Copilot.SDK` package (#923 to #929), the embedded terminal pane on a pseudo-terminal, with a terminal emulator in `iConsole` (#946 to #956 and #961), the event clean-up of `iConsole` (#933 to #941), and the move of the `IFileSystem` callers to the asynchronous members (#931). Sections refreshed in full: this one and "Dependencies and packages". New findings: 78 in "Dependencies and packages", 79 in "Threading and state", 81 in "Composition and DI", and 80 and 82 in "Interfaces and seams". Findings 76 and 77 moved from "Dependencies and packages" to "Layering and dependencies", as the last pass asked. Findings 36, 41, 44, 48, 66 and 74 were rewritten to the current code. The line references of every other open finding were moved from `6e467c64` to `4af5bc13` with a script that maps each cited line through `git diff -U0`. Seven links that pointed at files moved by the workload split were redirected, and the references that fell inside a changed hunk were checked by hand; all of them were in finding 36, whose caller list #931 had already converted.

Read: `CLAUDE.md`; `ui-framework.md`, `ui-framework/embedded-terminal.md` and the structure of `ui-framework/terminal-emulator.md`; `runtime-dependencies.md` (the Copilot CLI), `dialogs.md` (the studio and Copilot sections) and `testing.md`; the iConsole events, profiling and dev-features overviews; `iTerminal.slnx`, every project file, `Directory.Build.props` and `global.json`. In the source: the Copilot project (every file by size, its `using` lines, its registrations and the sandbox); `IPseudoTerminal`, `PseudoTerminalService`, the read, write and wait loops of `LinuxPseudoTerminal` and `WindowsPseudoTerminal`, `EmbeddedShellSession` in full, the fields and disposal of `EmbeddedTerminalPane`, and `ShellLaunch`; the bottom-bar code of `Content`, `IBottomBarContribution`, `AiBottomBarContribution` and `UiService`; `Window.Close`, `BeginClose` and every close override; the subscriptions to the long-lived events; `HotKeyCollisionTest` and the hot-key commits; the run blocks, fields and partial files of `DevelopmentStudioDialog`; the five workloads by size and the studio's language branches; `IFileSystem` and its remaining synchronous callers. Counted with `git grep` and three small scripts (licences from `project.assets.json`, line re-anchoring, link check).

Run against nuget.org, read-only: `dotnet list iTerminal.slnx package` with `--outdated`, `--outdated --include-prerelease`, `--vulnerable --include-transitive` and `--deprecated`, and `--vulnerable --include-transitive` for `iTerminal.ThirdPartyNotices`. Not done: no build, no test run, no run-time check. The embedded pane, the Copilot chat and the studio were not opened, so every finding about them rests on reading the code.

**Summary**

- No new High finding. Finding 33 (user data in the cache database) is still the only High one. No entity changed since 2026-11-29 (#931 added two constants to `MusicLibraryEntry`, which the model hash does not read), so no upgrade in this period deleted user data.
- The Copilot SDK that #923 added is already deprecated on nuget.org in favour of `Microsoft.Copilot.SDK`, and it ships in every release (finding 78). No package has a known vulnerability.
- The embedded terminal is placed well: the emulator and the pseudo-terminal are reusable primitives in `iConsole`, the pane is app behaviour in Core, and a session feeds its emulator under a lock and only sets a flag from the reader thread. But its two back ends are copies that have drifted. The Windows reader lets an exception from the output callback end the whole process, where the Linux reader catches it (finding 79). The Windows output path has no running test, while its page says the Windows CI job verifies it (finding 80).
- Hot-key collisions keep reaching `main`. #961 is at least the seventh fix of two commands on one chord; each was found by a failing end-to-end test or by hand, then guarded by a test written for that one pair (finding 81).
- The studio keeps growing in one class: 5 088 lines in four partial files and 120 fields (finding 66), with the five run lifecycles and the per-line output rebuild unchanged (findings 67 and 68). The workload split itself is lean: the five language projects hold 2 236 lines, and the dialog branches on a language in six places.
- #931 did steps 1 and 2 of finding 36, but no file system implements the new token overloads, so the token every caller now passes is dropped (finding 36, rewritten).

**Findings**

41. **Seven documents describe a state the code has left** — **Low**, kind: documentation.
    - **Where:**
      - [CLAUDE.md:43](../../CLAUDE.md) lists the vault among the contents of the database. The password manager keeps its own store and reads the old `VaultEntries` rows only once, to migrate them ([PasswordManager.cs:392](../../iTerminal.Core/Services/PasswordManager.cs)).
      - [CLAUDE.md:49](../../CLAUDE.md) lists the extension contracts of `iTerminal.Core.Extensions` without `ISolutionDialogFactory`, which the studio uses for F3 on a solution ([ISolutionDialogFactory.cs:9](../../iTerminal.Core/Extensions/ISolutionDialogFactory.cs)); [dialogs.md:468](../architecture/dialogs.md) names it.
      - [dialogs.md:492](../architecture/dialogs.md) says the studio's background writes "are under `_stateLock`". `_status`, `_busy`, `_runCts` and the background phase are written from the worker tasks without it ([DevelopmentStudioDialog.cs:2531](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.cs), `:2532`; finding 67).
      - [panels-and-drives.md:11](../architecture/panels-and-drives.md) says the no-argument `SettingsService()` creates "a temporary in-memory DB". It creates a file in the temp folder ([SettingsService.cs:151](../../iTerminal.Core/Services/SettingsService.cs), finding 34). The same line lists `WeatherService` and `IForecastService` under `iTerminal.Core/Services/`, and `:12` lists `OnlineQuoteJob` and `WeatherJob` under `iTerminal.Core/Jobs/`; all four moved to `iTerminal.Presentation.Widgets` in #822.
      - The widget sections of [dialogs.md:179](../architecture/dialogs.md) (translator), `:261` (radio) and `:321` (encyclopedia) give folders such as `Services/Translation/` with no project, which a reader resolves under `iTerminal.Core`.
      - [build-and-packaging.md](../architecture/build-and-packaging.md) does not mention `global.json` or the `Tools/ensure-sdk` scripts of #887, and still says "default `1.0.0`" at `:10` (finding 15).
      - [UiText.cs:4](../../iConsole/Localization/UiText.cs) calls itself the localizer for "the few places" that are not handed an `ILocalizer`. It is the main path; the studio projects alone call `UiText.Get` 399 times.
      - [iTerminal/iTerminal.csproj:27](../../iTerminal/iTerminal.csproj) says the notice generator is "compiled by RoslynCodeTaskFactory". [ThirdPartyNotices.targets:28](../../iTerminal/Build/ThirdPartyNotices.targets) runs it with `dotnet run`.
      - New since 2026-11-29: [embedded-terminal.md:13](../architecture/ui-framework/embedded-terminal.md) says the pane "owns one session"; since #956 it holds several ([EmbeddedTerminalPane.cs:34](../../iTerminal.Core/Controls/Terminals/EmbeddedTerminalPane.cs)), as the same page says further down. Its `:42` is finding 80.
    - **Problem:** a developer who trusts these lines looks for the vault and the widgets in the wrong place, misses one of the contracts a new feature can plug into, assumes the studio's state is all behind one lock, and expects test databases to disappear. Principle: explicit contracts.
    - **Improvement:** correct the sentences: name `PasswordManager`'s own store and add `ISolutionDialogFactory` in `CLAUDE.md`; say in `dialogs.md` which studio fields are volatile or written without the lock (or fix them with finding 67 first); say "a temporary file" in `panels-and-drives.md` (or follow finding 34) and move the four widget names to an "Online information widgets (`iTerminal.Presentation.Widgets`)" paragraph; prefix the widget folders in `dialogs.md` with `iTerminal.Presentation.Widgets/`; add `global.json` to `build-and-packaging.md`; describe `UiText` as the ambient localizer that `ILocalizer` sets; correct the project comment; say "several sessions" in the pane row of `embedded-terminal.md`.
    - **Effort:** S.
    - **Risk of the change:** none (text only).

**What works well**

- The dependency chain that `CLAUDE.md` states is the one the project files build, now with 16 studio projects (seven of them tests): no workload references the studio or another workload, the Copilot component references only `iTerminal.Core` and the shared workload layer ([iTerminal.Application.DevelopmentStudio.Copilot.csproj:20](../../iTerminal.Application.DevelopmentStudio.Copilot/iTerminal.Application.DevelopmentStudio.Copilot.csproj)), and Core names none of them. `Program.cs` and the end-to-end host call `AddWidgets` and `AddDevelopmentStudio` in the same order.
- The embedded terminal follows the split `CLAUDE.md` asks for. The emulator (`iConsole/Emulation/`, pure: text in, screen out) and the pseudo-terminal (`iConsole/Pty/`, behind `IPseudoTerminalService`) are reusable primitives, and the pane, its sessions and the key encoder are app behaviour in Core. It reuses `ShellLaunch` from Ctrl+O, so the shell choice exists once, and `AnsiSgr` from the log view, so both read colours the same way.
- `EmbeddedShellSession` is a model of the worker-to-UI rule: output is decoded and fed under `_screenLock` with a generation check against a restarted shell, the reader thread only sets a flag, and `Draw` copies the visible rows under the same lock ([EmbeddedShellSession.cs:88](../../iTerminal.Core/Controls/Terminals/EmbeddedShellSession.cs), `:158`).
- The Copilot component is small (969 lines in ten files), starts git through the studio's `IDevelopmentProcessRunner`, keeps its sessions behind one lock with a version number the dialog polls, disposes its SDK clients in `DisposeAsync`, and sets `CopilotSkipCliDownload` so the build does not fetch a CLI ([iTerminal.Application.DevelopmentStudio.Copilot.csproj:11](../../iTerminal.Application.DevelopmentStudio.Copilot/iTerminal.Application.DevelopmentStudio.Copilot.csproj)).
- The cancellable close of #940 is applied everywhere it must be: all 52 close overrides of window types call `BeginClose` (the 53rd override is `Tab`, a plain control). The long-lived events have no leaking subscribers: the two transient subscribers (`SystemInfoDialog`, `ContentModelPreview`) unsubscribe, and the others are singletons.
- No entity changed in this period, so the schema-stamp rule cost no user data, and the NuGet audit is still not silenced anywhere.

**Research cross-reference**

- iConsole events overview, "Not verified": subscriber lifetime is now checked and sound (above). Handler exceptions on the hot path remain unchecked; finding 79 is one such path, on a reader thread.
- Profiling overview: neither run measured the studio, the embedded pane or the Copilot chat, so findings 68 and 79 have no measured cost. Item 4 (start-up, 1.1 to 1.4 s unexplained) still has finding 32 as a candidate cause.
- Dev-features overview, item 67 (workspace trust): unchanged; finding 74 now also covers the Copilot runtime, which starts a CLI and creates git worktrees in the user's repository.
- Security overview, item 27: finding 7, unchanged.
- Design review, findings 88 to 94: unchanged, still the user-facing side of findings 44 and 45.

**Suggested order** (all scopes in this document)

1. Quick wins, S, no dependencies:
   - finding 79 step 1 (catch in the Windows reader) and finding 80 (run the Windows output tests where they can pass, and correct the page);
   - finding 81 step 1 (one whole-app chord test);
   - finding 78 step 1 (record the deprecation), findings 3 and 75 together, then 9, 25, 29, 40, 14 and 15 (packages and documents, one per pull request);
   - finding 67 (one run lifecycle), then 68; findings 70 and 71;
   - finding 76 step 1, finding 61 steps 1 and 2, finding 69 step 1, finding 62 step 1, finding 64;
   - findings 27, 28, 35 step 1, 39; findings 55, 59, 60;
   - findings 38, 41, 47, 48, 49, 51, 53, 73, 74 and 77.
2. High: finding 33 needs a maintainer decision (a second database file) before code. Its hash part, step 3 of finding 61 and step 2 of finding 69 come only after the split, because each recreates the cache and would drop the labels, the queue, the recipes and the breakpoints with it. Finding 65's open steps (the shared run owner and the cancellation at shutdown) are listed under it in **Resolved**.
3. Medium:
   - finding 78 step 2 (move to `Microsoft.Copilot.SDK`) once its API is checked;
   - finding 66, one extraction per pull request, after findings 67 and 68;
   - finding 36's remaining step, then finding 72;
   - finding 18 (validated container test) after finding 61 step 1, then finding 32 with finding 62 step 2, one consumer per pull request; finding 81 step 2 with finding 18;
   - finding 34 together with profiling item 5 and finding 73;
   - finding 5 (central versions; the analyzer line first), then 6 (audit and lock files);
   - finding 57, then 54, then 56;
   - finding 37 (the registry; the five lists first), then 19;
   - finding 43 steps 1 to 3, then finding 42 step 2; finding 44, then 45;
   - findings 46, 4 and 7 after a maintainer decision.
4. Low, when the code is touched anyway: findings 20, 50, 52, 58 and 82, and finding 79 step 2 (the shared back-end base).

## Threading and state

Part of the whole-repository pass of 2026-11-21. Re-checked on 2026-11-24 at `c5c693b3` and on 2026-11-29 at `6e467c64` in the whole-repository passes. The 2026-11-29 pass added findings 65, 67 and 68, all in the Development studio; the earlier text below still holds. Read for this scope:

- `Button`, `Control.GetVisualState`, `Command.RunAsync` and `ICommand`;
- the four commands whose `CanExecute` asks a content model whether a file exists;
- `ContentModelRemoteDrive`, `ContentModelAsyncDrive` and `RuntimeDependencyService`;
- `ConsoleOwnership` and its participants;
- the `static` fields of `iConsole` and `iTerminal.Core`;
- every `.Wait()` and `GetAwaiter().GetResult()` outside the tests (72 matches on 2026-11-21; 118 matches of `.Wait(`, `GetAwaiter().GetResult()` and `.Result` in the product projects on 2026-11-24, 78 of them in `iTerminal.Core`);
- on 2026-11-29: the close path, the five run methods, the output path, the idle pass and the background build of `DevelopmentStudioDialog` (`iTerminal.Application.DevelopmentStudio/Dialogs/`), and the 21 `Task.Run` starts in its two files;
- on 2026-12-02, at `4af5bc13` in the whole-repository pass: the threads of the two pseudo-terminal back ends (`iConsole/Pty/`), `EmbeddedShellSession` and the disposal of `EmbeddedTerminalPane`, and the locks and disposal of the Copilot sessions. Finding 79 was added; findings 67 and 68 were re-anchored and still hold as written.

**Summary**

- New on 2026-12-02: each pseudo-terminal back end runs three threads of its own (reader, writer, and an exit waiter or reaper), and the two copies disagree on what an exception in the output callback does: on Linux it ends the session, on Windows it ends the process (finding 79). The session above them is sound.
- The studio starts work on background tasks as the rules ask, but it has no single owner for that work: closing it stopped the command and not the background build (finding 65, fixed in #900 for the close), five run methods each write their own begin-and-end code (finding 67), and the output path rebuilds the whole panel for each line it receives (finding 68).
- `CanExecute` is on the render path: a `Button` asks it on every draw. Its contract is on `ICommand` since #831 (finding 31, resolved).
- The terminal-ownership rule holds everywhere: the four loops that read or write the terminal bracket each pass, and only the console drivers write to it. The studio does not touch the terminal.
- The worker-to-UI hand-off is still written by hand in 12 dialogs (finding 19, in "Layering and dependencies"); the studio is a thirteenth, with its own `_stateLock`, two `volatile` flags and eight `Apply*` steps in `OnIdle`.

**Findings**

67. **The run lifecycle is written five times, the copies disagree on order, and a finished run can clear the next run's cancellation** — **Medium**, kind: concurrency, duplication.
    - **Where:** [DevelopmentStudioDialog.cs](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.cs). Begin: `new CancellationTokenSource()`, `_runCts = cts`, `_busy = true` at `:2481` (coverage), `:2566` (code analysis), `:2702` (profile), `:2883` (build, test, run) and `:3376` (debug start). End, in each `finally` on the worker: `:2531`, `:2650`, `:2744`, `:2979` and `:3434`.
    - **Copies:** 5 in one file, about 12 lines each; about 45 lines would go. Drifted: yes. The coverage, code-analysis and profile copies rebuild the view and then clear `_busy`, and the first says why: "the view is rebuilt before the run is marked finished, so anyone who waits for it sees the result" (`:2528`). The build and debug copies clear `_busy` first and rebuild after (`:2979` to `:2981`, `:3434` to `:3436`). Those three are the correct ones. No copy disposes its `CancellationTokenSource`.
    - **Problem:** a test (or the idle pass) that waits for `IsBusy` to become false can read the view before the build's result is in it, so the build and debug tests can be flaky where the coverage and analysis tests are not. In the copies that clear `_busy` first, a new run can start on the UI thread between `_busy = false` and `_runCts = null`; the old worker then nulls the new run's source, and Ctrl+W or the Cancel entry can no longer stop that run (finding 65). Principle: one place per decision, explicit contracts for background work.
    - **Improvement:** two private helpers in the dialog, used by the five methods, with the coverage copy's order and a compare-and-swap on the source:

      ```csharp
      /// <summary>UI thread. False when a run is going; otherwise marks the studio busy and returns the run's token source.</summary>
      private bool TryBeginRun([NotNullWhen(true)] out CancellationTokenSource? cts);
      /// <summary>Worker thread, in the run's finally. Rebuilds the view, then marks the run finished.</summary>
      private void EndRun(CancellationTokenSource cts)
      {
          RebuildView();
          Interlocked.CompareExchange(ref _runCts, null, cts);
          cts.Dispose();
          _busy = false;
          StateHasChanged();
      }
      ```
    - **Effort:** S.
    - **Risk of the change:** the build and debug methods also stop their clock and the progress bar in the `finally`; those lines stay in the method before `EndRun`. `DevelopmentStudioDialogTest` and `JavaToolchainTest` drive the runs through `FakeProcessRunner` and show an order change.

68. **Each output line rebuilds the whole output panel from the worker thread** — **Medium**, kind: performance, consistency.
    - **Where:** [DevelopmentStudioDialog.cs:2127](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.cs) (`AppendOutput`, the line callback of every run) calls `RebuildOutputPanel` at `:2145` for each line while the Output tab shows. `RebuildOutputPanel` (`:1956`) copies the whole log (up to `MaxOutputLines`, 5 000) under `_stateLock`, swaps it into the list with `ReplaceAll` (`:1993`), and calls `_outputListBox.UpdateModel()` (`:1994`), which projects every row again and moves the scroll model ([ListBox.cs:116](../../iConsole/Controls/ListBox.cs)), on the process runner's output thread.
    - **Problem:** the work per line grows with the log, so a build that prints 5 000 lines does on the order of 25 million row projections and 5 000 list swaps while the render thread draws the same list. The cost was not measured (**unverified**; neither profiling run opened the studio). The same file already uses the pattern the rest of the app uses for this, a flag polled from `OnIdle` (`_marksStale`, `:255`), and `NetworkToolsDialog` queues its lines and moves them in `OnIdle` ([dialogs.md](../architecture/dialogs.md), Network tools). Principle: consistency with the framework, performance structure.
    - **Improvement:** in `AppendOutput`, only append under the lock and set a `volatile bool _outputStale`; in `OnIdle`, when it is set, clear it and call `RebuildOutputPanel` once. The panel then rebuilds at most once per idle pass, on the UI thread. The same applies to `RebuildErrorPanel` at `:2146`.
    - **Effort:** S.
    - **Risk of the change:** a test that reads `OutputLines` right after a fake run must run the idle pass first; `DevelopmentStudioDialogTest` shows where. Do it after finding 67, so `EndRun` can set the same flag.
    - **unverified:** cost from reading; no measurement.

79. **Two reader threads added in this period let an exception end the whole process: the Windows pseudo-terminal reader, and the debugger's reader since #919** — **Medium**, kind: concurrency, duplication.
    - **Where:**
      - [WindowsPseudoTerminal.cs:166](../../iConsole/Pty/WindowsPseudoTerminal.cs) (`ReadLoop`, on its own thread, `:85`) calls the owner's `_onOutput` at `:176` inside a `try` that has only a `finally`; the one `catch` (`:186`) guards `_onExit`. Its Linux twin catches every exception around the same call ([LinuxPseudoTerminal.cs:96](../../iConsole/Pty/LinuxPseudoTerminal.cs), `:108`, `:113`), with the comment "A callback that throws must not leave the process unreaped".
      - The callback is [EmbeddedShellSession.cs:88](../../iTerminal.Core/Controls/Terminals/EmbeddedShellSession.cs), which feeds the emulator (`:95`). [TerminalEmulator.cs:76](../../iConsole/Emulation/TerminalEmulator.cs) (`Feed`) and its 1 200 lines of parser and grid code contain no `catch`, so an emulator defect on an unusual escape sequence reaches the reader thread.
      - [DapClient.cs:44](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs) starts the debugger's reader on a dedicated thread since #919. Its `catch` (`:106`) is filtered to `IOException`, `ObjectDisposedException`, `JsonException` and `InvalidOperationException`. `int.Parse` of the header (`:184`) throws `FormatException`, and `GetProperty` on a message without `type` or `request_seq` (`:132`, `:136`) throws `KeyNotFoundException`; neither is in the filter. Finding 71 recorded the missing `FormatException` catch when the reader was a task, where it only faulted the task.
      - No `AppDomain.UnhandledException` handler is registered in `iTerminal`, `iConsole` or `iTerminal.Core` (`git grep`), so nothing logs such a failure.
    - **Problem:** an exception on a thread started with `new Thread` is unhandled, and .NET ends the process. On Windows, one escape sequence the emulator mishandles, in any program run in the shell pane, closes iTerminal with the user's panels, edits and running copies; on every platform, a debug adapter that sends one malformed header or an unexpected message does the same. A task would only have faulted. The Linux copy shows the intended rule, and the Windows copy lost it: a drifted copy. Principle: ownership and lifetime (a thread's owner decides what its failure does), consistency between two back ends of one interface.
    - **Improvement:**
      1. (S) In `WindowsPseudoTerminal.ReadLoop`, catch `Exception` around the read loop as the Linux loop does, and end the session. In `DapClient.ReadLoop`, widen the filter to `catch (Exception exception) when (exception is not OutOfMemoryException)` so every failure ends the session and fails the pending requests, as the `finally` already does. Write the rule beside the threading rules in `ui-framework.md`: the body of a dedicated thread ends in a catch-all that ends its own work and logs, because an exception there ends the process.
      2. (M) Give the two back ends one base class in `iConsole/Pty`, which owns the command channel, the reader and writer threads, the catch-all around both callbacks and the write-all loop, and leaves the platform calls abstract:

         ```csharp
         internal abstract class PseudoTerminalBase : IPseudoTerminal
         {
             protected PseudoTerminalBase(Action<byte[]> onOutput, Action onExit);
             protected abstract int ReadOutput(byte[] buffer);                // reader thread; 0 or less at the end
             protected abstract int WriteInput(byte[] bytes, int offset);     // writer thread; 0 or less on failure
             protected abstract void ResizeConsole(int columns, int rows);    // writer thread
             protected abstract int? OnOutputEnded();                         // reader thread; reaps or closes, returns the exit code
         }
         ```
    - **Copies:** 2 (`LinuxPseudoTerminal`, `WindowsPseudoTerminal`): the read loop, the write loop and `WriteAll`, about 40 lines each, about 40 lines would go. Drifted: yes, in the catch; the Linux copy is the correct one.
    - **Effort:** S for step 1; M for step 2.
    - **Risk of the change:** a session that ends on an emulator defect shows "the shell has ended" instead of closing the app, which hides the defect unless the catch logs it. `LinuxPseudoTerminalTest`, `WindowsPseudoTerminalTest` (two of its tests are ignored, finding 80), `EmbeddedTerminalPaneTest`, `DapClientTest` and `DebugSessionTest` cover the paths; each step needs a test whose callback or message throws.
    - **unverified:** read, not run; whether a real escape sequence makes the emulator throw was not tried.

**What works well**

- New on 2026-12-02: `EmbeddedShellSession` restarts a shell with a new generation, so output of the ended program that is still in flight is dropped instead of drawn into the new screen ([EmbeddedShellSession.cs:92](../../iTerminal.Core/Controls/Terminals/EmbeddedShellSession.cs)), and each pseudo-terminal has one writer thread that owns the input and the resizes, so a key handler never waits on the kernel's input buffer.
- Terminal ownership is applied everywhere it is needed. `ConsoleBufferRendererJob`, `KeyboardEventPublisherJob`, `PosixTerminalInputPublisherJob` and `MouseEventPublisherJob` bracket each pass with `TryBeginUse`. The only direct console writes outside the drivers are in `InteractiveShellService` (writing to the lent terminal) and the key reader.
- `ContentModelAsyncDrive` answers the F3, F5 and F8 checks from the listing and says why in its comment; it is the pattern finding 31 extended to the remote drives.
- `FileHandlerRegistry` publishes one immutable snapshot of its handlers, so a plug-in loaded at run time never shows a half-changed list to the render thread.
- The two ambient statics that tests would trip over have per-flow scopes (`UiText.Scope`, `TextClipboard.Scope`). `DialogRefreshHostedService` takes its static service provider back when the host stops, so the container is not kept alive after the app ends.
- Shutdown takes 0.11 to 0.16 s in the profiling measurements, far inside the five seconds jobs get.
- The studio keeps its language server off the UI thread and reads it only in `OnIdle` through a version number ([DevelopmentStudioDialog.cs:2178](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.cs)), and a source file read lands through a request-and-apply pair that drops a stale read (`_sourceRequest`, `:247`).

**Research cross-reference**

- Profiling overview, item 1: finding 56 in "Rendering pipeline". It is the rendering-pipeline change that needs a design decision first.
- Design review, finding 68 (hand-painted tables), and finding 19 here: the shared hand-off primitive is still missing; finding 68 above is one more place it would serve.
- Dev-features overview, item 67 (workspace trust): finding 65 is the lifetime side of the same background build.

**Suggested order**

1. Finding 79 step 1 (S; two catch clauses and a rule).
2. Finding 67 (S; finding 65 step 1 is done in #900).
3. Finding 68, after 67.
4. Finding 65 step 2.
5. Finding 79 step 2 (the shared back-end base), when the pseudo-terminal code is next touched.

## Drives and content models

Part of the whole-repository pass of 2026-11-21. Re-checked on 2026-11-24 at `c5c693b3` and on 2026-11-29 at `6e467c64` in the whole-repository passes. On 2026-11-29 finding 36 was rewritten to what #878 left, finding 37 gained the four new drives (NFS, Dropbox, Azure Blob, OBEX) and five more lists, and finding 72 was added. Read for this scope:

- `IFileSystem`, `IContentModel` and `IRemoteFileSystemService`;
- on 2026-11-29: #878 (`f3eea24c`) and its message, `WebDavFileSystemService` in full, the sync wrappers of `HttpFileSystemServiceBase` and `MtpDriveService`, and the drive-kind lists that #855 and #856 edited;
- the SSH, SMB, FTP, WebDAV, S3, OneDrive, Google Drive and MTP services, and `HttpFileSystemServiceBase`;
- the content model classes and `ContentModelService.AddContentModel`;
- `Container`, `ContainerType`, `Url` (scheme references only) and `FolderUrlValidationModel`;
- on 2026-12-02, at `4af5bc13` in the whole-repository pass: #931 (`cbcbdaa8`), `IFileSystem`, the remaining synchronous callers and the implementers of the token overloads. Finding 36 was rewritten; findings 37 and 72 still hold (no drive was added, and `WebDavFileSystemService` did not change).

**Summary**

- #878 gave `IFileSystem` asynchronous existence and delete members with tokens, and #931 moved the async callers to them and added token overloads for the other five members. 27 synchronous calls in 12 files remain, all without an async caller, but no file system implements the five new overloads (finding 36).
- WebDAV now runs one request two ways, locked and blocking or unlocked and async (finding 72).
- Every drive scheme of the app is defined in `iConsole`, so a new drive changes the framework's public enum; the four drives added since 2026-11-24 each did, and also edited lists the checklist does not name (finding 37).

**Findings**

36. **`IFileSystem`'s new token overloads are implemented by no file system, so the token callers pass is dropped, and `WriteFileAsync` still takes a `MemoryStream`** — **Medium**, kind: interface, concurrency.
    - **Status:** step 1 of the earlier text landed in #878 (`f3eea24c`): `ExistsFileAsync`, `ExistsFolderAsync`, `DeleteFileAsync` and `DeleteFolderAsync` with a token, implemented natively by the cloud base and its five subclasses, WebDAV and MTP. Steps 1 and 2 of the 2026-11-29 text landed in #931 (`cbcbdaa8`): the callers that run in an async method await those members (with the helper `EntryExistsAsync` in `IFileSystemExtensions`), and `ReadFileAsync`, `WriteFileAsync`, `MoveAsync`, `CopyAsync` and `CreateFolderAsync` gained token overloads with default bodies ([IFileSystem.cs:47](../../iConsole/Interfaces/IFileSystem.cs) to `:71`). The synchronous calls fell from 48 in 25 files to 27 in 12 files (counted on 2026-12-02), and the ones left have no async caller: the content models that forward to their service (18 of the 27), four calls inside the services themselves (memory drive, FTP, local file system), the draw-time and `CanExecute` gates (`ContentModelListing`, `FocusedEntry`), `FileClipboardOperations.Plan`, and the undo bookkeeping of [TransferCommand.cs:269](../../iTerminal.Core/Commands/TransferCommand.cs), which runs before the task is queued. Step 3 (`[Obsolete]`) was left out on purpose: it would warn on about 50 content-model overrides that implement the sync contract.
    - **Where:**
      - No class outside the interface implements any of the five new overloads (`git grep` for each signature: 0 files), while 29 files implement the token-less members. Every token passed in therefore reaches the default body ([IFileSystem.cs:47](../../iConsole/Interfaces/IFileSystem.cs), `:53`, `:59`, `:65`, `:71`), which drops it.
      - About 10 of the 84 calls of these five member names in the product pass a token (counted by name with `git grep`, so the count includes a few calls on other types with the same names).
      - The services keep the synchronous members as blocking wrappers with `CancellationToken.None`: [HttpFileSystemServiceBase.cs:60](../../iTerminal.Core/Services/Cloud/HttpFileSystemServiceBase.cs) to `:66`, and `:181` for the listing; [MtpDriveService.cs:119](../../iTerminal.Core/Services/Mtp/MtpDriveService.cs), `:188`, `:250` and `:258`. WebDAV keeps a second, locked copy of each request instead (finding 72).
      - `WriteFileAsync` still takes a concrete `MemoryStream` ([IFileSystem.cs:7](../../iConsole/Interfaces/IFileSystem.cs)), so a write holds the whole file in memory, beside `StreamFromAsync` (`:83`), which streams.
    - **Problem:** the signatures now say that a copy, move or folder creation can be cancelled, and none can: a cancelled transfer on a slow server waits for the request in flight, because every implementer still runs the token-less member. A reader of a caller cannot see that from the call. Principle: explicit contracts (the type promises what the implementations do not do), interface segregation.
    - **Improvement:**
      1. (S) Implement the token overloads in the two shared bases that already pass tokens to their own requests: `HttpFileSystemServiceBase` (the five cloud drives) and `MtpDriveService`. Then make their token-less members call the token overloads with `CancellationToken.None`, so each request exists once.
      2. (M) The same for WebDAV with finding 72, and for SSH, SMB, FTP and NFS one per pull request.
      3. (later, a breaking change for any implementer outside the solution) Once every implementer in the solution overrides them, turn the default bodies around, so that the token-less members forward to the token overloads, and add `Task WriteFileAsync(Url url, Stream source, CancellationToken cancellationToken)` beside the `MemoryStream` one.
    - **Effort:** S for step 1; M for step 2.
    - **Risk of the change:** a cancelled request now throws `OperationCanceledException` from a member that never did; the copy, move and delete walkers already handle it for the four members of #878. `S3FileSystemServiceOperationsTest`, `DropboxFileSystemServiceTest`, `AzureBlobFileSystemServiceTest`, `MtpTest` and the end-to-end `FileTransferTest` cover the paths.

37. **The URL schemes of the app's drives are defined in the framework, and five more drive-kind lists sit outside the checklist** — **Medium**, kind: layering, evolution cost.
    - **Where:**
      - In `iConsole`: [Container.cs:5](../../iConsole/Data/Container.cs) to `:79` (28 scheme constants on 2026-11-29, 24 on 2026-11-24, among them `musicplaylist://`, `musiccatalog://`, `evidence://`, `recycle://` and `gdrive://`), [ContainerType.cs:3](../../iConsole/Data/ContainerType.cs) (28 values), and 88 `Container.` references in `iConsole/Data/Url.cs` (1 159 lines).
      - In `iTerminal.Core`: [ContentModelService.cs:146](../../iTerminal.Core/Services/ContentModelService.cs) (`AddContentModel`, 25 `case ContainerType.` branches, 21 on 2026-11-24; the constructor takes 38 parameters, 24 of them optional) and [FolderUrlValidationModel.cs:24](../../iTerminal.Core/Model/Validations/FolderUrlValidationModel.cs) (a hand-kept copy of the list, whose comment says so).
      - The checklist in `CLAUDE.md` ("A new URL scheme needs all of"): six places in two projects.
      - New since 2026-11-24, measured on the four drives of #855 and #856: each edited `Container`, `ContainerType` and `Url` in `iConsole`, and also one or more of five drive-kind lists that the checklist does not name: [ContentModelAsyncDrive.cs:80](../../iTerminal.Core/Model/ContentModels/ContentModelAsyncDrive.cs) (`IsAsyncDrive`, 14 kinds), [Drive.cs:46](../../iTerminal.Core/Data/Drive.cs) (`IsCloud`), [FileClipboardOperations.cs:59](../../iTerminal.Core/Services/Clipboard/FileClipboardOperations.cs) (`CanPasteInto`), and in `iConsole` [Url.cs:940](../../iConsole/Data/Url.cs) (`IsSlashSeparatedVirtualDrive`) and `:955` (`IsHttpPathDrive`). The NFS pull request touched 21 product files, the Dropbox, Azure Blob and OBEX one 21.
    - **Problem:** a new drive in `iTerminal.Core` changes `iConsole`'s public `Container` and `ContainerType` and its `Url` parser. That is app behaviour in the framework, against the split `CLAUDE.md` states, and any project outside the solution that switches on `ContainerType` breaks at each new drive. Each drive costs edits in six files that the checklist names and up to five that it does not, and a drive that misses one of the unnamed lists is silently treated as the wrong kind (a cloud drive that is not `IsCloud` drops out of the disk manager's cloud rows; one missing from `IsAsyncDrive` loses its way back to the previous folder). Principle: dependency direction, evolution cost.
    - **Improvement:** a drive registry in `iTerminal.Core`, first used by the app-side lists:

      ```csharp
      [Flags] public enum DriveTraits { None = 0, Async = 1, Cloud = 2, PasteTarget = 4, OfferedInPathBox = 8 }
      public sealed record DriveScheme(string Prefix, ContainerType Type, DriveTraits Traits);
      // one per drive, beside its other registrations
      services.AddSingleton(new DriveScheme(Container.MTP, ContainerType.Mtp, DriveTraits.Async | DriveTraits.PasteTarget | DriveTraits.OfferedInPathBox));
      ```

      `FolderUrlValidationModel.SupportedSchemes`, `IsAsyncDrive`, `Drive.IsCloud` and `CanPasteInto` read `IEnumerable<DriveScheme>` (one list per decision becomes one flag per drive), and a test checks that each `ContainerType` that `AddContentModel` handles has exactly one `DriveScheme`. Until then, add the five lists to the `CLAUDE.md` checklist. A later step moves the app-only schemes out of `Container`, lets `Url` parse any `scheme://` generically (which would take `IsSlashSeparatedVirtualDrive` and `IsHttpPathDrive` with it), and replaces `ContainerType` for those drives with the registry key. That step breaks `iConsole`'s public API and needs a decision.
    - **Effort:** S for the checklist line; M for the registry and the four app-side lists; L for moving the schemes out of `iConsole`.
    - **Risk of the change:** `Url` treats some schemes specially (archives nested in another drive). The `Url` tests in `iConsole.Test`, `FolderUrlValidationModelTest`, `DriveTest` and `DriveInfoJobTest` cover the parser, the path box and the cloud rows; no test covers `CanPasteInto` or `IsAsyncDrive` directly, so the registry step needs one for each.

72. **WebDAV runs the same requests under two locking rules: the old members hold one lock across each network call, the new async ones take none** — **Medium**, kind: concurrency, consistency, duplication.
    - **Where:** [WebDavFileSystemService.cs](../../iTerminal.Core/Services/WebDavFileSystemService.cs).
      - One `Lock _gate` (`:42`) guards the client swap in `Connect` and `Disconnect` (`:80`, `:99`) and is also held around every synchronous request: the listing (`:261`), `Exists` (`:323`), `Delete` (`:453`), `MoveOrCopy` (`:478`), and the two streams (`:509`, `:534`). Each of those requests blocks in `Send` (`:122`, `GetAwaiter().GetResult()`) with a client timeout of 30 minutes (`:91`).
      - `ReadFileAsync`, `WriteFileAsync` and `CreateFolderAsync` (`:387`, `:404`, `:419`) return a `Task` but do the whole request synchronously inside the lock, so their callers block although the signature says they do not.
      - The async members of #878 take no lock and say so (`:340` to `:342`): `ExistsAsync` (`:364`) and `DeleteAsync` (`:436`). They are second copies of `Exists` and `Delete` (`:314`, `:450`), so each request is written twice.
    - **Problem:** one slow synchronous request (a large upload in `StreamFromAsync`, a PROPFIND on a big folder) blocks every other synchronous call on that drive, including a listing on the panel's background task, for as long as the server takes. The async delete and existence checks run beside those requests on the same `HttpClient`, so whether two requests can overlap now depends on which member a caller picked. A `Disconnect` during an async request disposes its client, and an existence check then reads as "not there", which the overwrite prompt trusts. Principle: consistency (one concurrency rule per service), explicit contracts (a `Task` member that blocks).
    - **Improvement:** keep the lock for the client swap only. Read `_client` and `_baseAddress` once into a local pair under `_gate`, then send without the lock; `HttpClient` is safe for concurrent requests. Make the synchronous `Exists` and `Delete` wrap `ExistsAsync` and `DeleteAsync`, as the cloud base does, so each request exists once, and make `ReadFileAsync`, `WriteFileAsync` and `CreateFolderAsync` truly asynchronous. To keep a disconnect from turning into "not there", let `ExistsAsync` rethrow an `ObjectDisposedException` instead of returning false.
    - **Copies:** 2 pairs (exists and delete), about 30 lines would go. Drifted: yes, in the locking and in the exception filter (the async check rethrows a cancellation, the synchronous one swallows it).
    - **Effort:** S to M.
    - **Risk of the change:** requests that used to be serialised can now overlap; a server that refuses concurrent connections for one user would show it. `WebDavFileSystemServiceTest` (with its fake handler) covers the requests and needs a case for two overlapping calls.

**What works well**

- `ContentModelAsyncDrive` (docker, git, MTP and the other tool-backed drives) keeps every tool call off the key path and answers checks from the listing.
- The WebDAV service escapes each path segment when it builds a request, unescapes the server's hrefs, and has `internal` hooks for its tests ([panels-and-drives.md:57](../architecture/panels-and-drives.md)).
- Credentials come from saved profiles, never from the URL, on every remote drive.
- `FolderUrlValidationModel`'s comment names the two other lists it must match, so the cost of finding 37 is at least visible.

**Research cross-reference**

**Suggested order**

1. Finding 36 step 1 and the checklist line of finding 37 (S each).
2. Finding 72, then finding 36 step 2.
3. Finding 37, registry step.

## Persistence

Part of the whole-repository pass of 2026-11-21. Re-checked on 2026-11-24 at `c5c693b3` and on 2026-11-29 at `6e467c64` in the whole-repository passes. On 2026-11-29 finding 33 gained two user tables (#862, #872), and the counts of finding 34 were taken again. Read for this scope:

- `SettingsService`, `ISettingsService`, `DatabaseInitializationHostedService` and `iTerminalDbContext`;
- on 2026-11-29: `RecipeService`, `BreakpointStore`, `DevelopmentBreakpointEntry`, the studio's settings keys (`StudioSettings`, all prefixed `DevelopmentStudio.`) and the model changes since `c5c693b3` (`git diff` of `iTerminal.Core/Data`);
- `FileLabelService`, `MusicPlaylistStore`, and `PasswordManager` (the migration from the old vault);
- the models that save through the settings service: to-dos, contacts, meetings, mail accounts, radio stations, the browser store and plug-ins;
- `SettingsServiceTest` and the profiling measurements of the database.

**Summary**

- The schema-stamp rule holds. The stamp has its own table, `SettingsService` neither reads nor writes `__` keys, a test covers both directions, and the profiling run saw the cached tables survive a second start.
- User data is stored in three ways with three different lifetimes, and four of its tables (two added since 2026-11-24) are deleted with the caches on every model change (finding 33). The two changes that added them each triggered that deletion on upgrade.
- The studio keeps its settings under its own `DevelopmentStudio.` prefix, never under `__`, and writes them through `Set`, which `SettingsSynchronizationJob` flushes; the reserved-key rule holds.
- The test constructor of `SettingsService` leaves a database file behind on every call (finding 34).

**Findings**

33. **User data shares the cache database and is deleted with it on any model change** — **High**, kind: persistence (data loss).
    - **Where:**
      - The recreate: [DatabaseInitializationHostedService.cs:90](../../iTerminal.Core/Application/DatabaseInitializationHostedService.cs) to `:101`. A different model hash deletes and recreates the whole file.
      - The user tables in that file: [iTerminalDbContext.cs:22](../../iTerminal.Core/Data/iTerminalDbContext.cs) (`FileLabels`, the colour labels and tags a user sets, [FileLabelService.cs:29](../../iTerminal.Core/Services/Labels/FileLabelService.cs)) `:25` (`MusicPlaylistEntries`, the playing queue, [MusicPlaylistStore.cs:69](../../iTerminal.Core/Services/Music/MusicPlaylistStore.cs)), and, new since 2026-11-24, `:30` (`Recipes`, the user's own recipes, [RecipeService.cs:11](../../iTerminal.Core/Services/Recipes/RecipeService.cs), #862) and `:32` (`DevelopmentBreakpoints`, the studio's breakpoints, [BreakpointStore.cs:32](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/BreakpointStore.cs), #872; finding 69).
      - Each of #862 and #872 added an entity, so each changed the model hash: the first start of a build that contains either deletes every existing user's labels and queue (and, after #862, the recipes saved since).
      - The other user data lives as JSON in the `Settings` table, and it survives because `SettingsService` holds it in memory and writes it back: [ToDoTask.cs:285](../../iTerminal.Core/Model/ToDo/ToDoTask.cs), [Contact.cs:159](../../iTerminal.Core/Model/Contacts/Contact.cs), [Meeting.cs:261](../../iTerminal.Core/Model/Calendar/Meeting.cs), [MailModels.cs:118](../../iTerminal.Core/Model/Mail/MailModels.cs), [RadioStationStore.cs:177](../../iTerminal.Presentation.Widgets/Model/Radio/RadioStationStore.cs) and [WebBrowserStore.cs:161](../../iTerminal.Core/Services/Web/WebBrowserStore.cs). Each of those saves calls `Write()`, which reads and rewrites the whole table ([SettingsService.cs:107](../../iTerminal.Core/Services/SettingsService.cs)).
      - The hash covers entity and property names and CLR types only ([DatabaseInitializationHostedService.cs:227](../../iTerminal.Core/Application/DatabaseInitializationHostedService.cs)). The 46 key, index and length settings in `OnModelCreating` are not in it.
      - `CLAUDE.md` says "a model change means the cached tables are dropped", but labels, the queue, recipes and breakpoints are not caches.
    - **Problem:** every release that adds or changes any entity (the music index, the document index, a new cache) deletes every user's file labels, playing queue, custom recipes and breakpoints without a word, while to-dos and contacts survive. Two such changes landed in the five days since the last review. Which data survives an upgrade depends on where its author happened to store it. An added index never reaches an existing database, because it changes nothing the hash reads, so old and new installs run different schemas. If a model change lands before a user's first unlock after the vault migration, the old vault rows that `PasswordManager` still has to read are deleted too (**unverified**; it depends on the release order). Principle: ownership and lifetime of data, explicit contracts.
    - **Improvement:**
      1. Decide which entities are caches.
      2. Move the user-data entities (`FileLabelEntry`, `MusicPlaylistEntry`, `RecipeEntry`, `DevelopmentBreakpointEntry`) into a second context on a second file, `iTerminal.user.sqlite`. Create it with EF migrations (or a version row and hand-written upgrades) and never recreate it. Keep the hash-and-recreate for the cache file.
      3. Copy the four tables across once, on the first start after the change and before the cache check runs.
      4. Only after that, add the keys and indexes to `ComputeModelHash` (`GetKeys()`, `GetIndexes()`), which recreates the cache once.
      5. Write the rule in `CLAUDE.md`: a cache table goes in `iTerminalDbContext`, user data in the user context.
    - **Effort:** L (M for the hash part once the split exists).
    - **Risk of the change:** the one-off copy is the step that can lose data if it runs after the recreate. `DatabaseInitializationHostedServiceTest` and `DatabaseInitializationRecoveryTest` need a case "labels survive a model change". The `DataDirectory` key must move both files together; the end-to-end tests point it at a temporary folder and would show a missing file.

34. **The test constructor of `SettingsService` leaves a database file in the temp folder on every call** — **Medium**, kind: testability, lifetime.
    - **Where:** [SettingsService.cs:31](../../iTerminal.Core/Services/SettingsService.cs) (`public SettingsService()`) and `:151`, which writes a new `iTerminal.Settings.<guid>.sqlite` to `Path.GetTempPath()` and never deletes it; the class is not `IDisposable`. [testing.md:6](../architecture/testing.md) recommends the constructor, and there are 127 call sites in 46 test files (unchanged since 2026-11-24; 123 at the pass of 2026-11-21; profiling overview, item 5). On the machine of this review, `/tmp` held 29 158 of these files (3.2 GB) on 2026-11-21 and, after the folder was emptied, 6 009 again (681 MB) on 2026-11-24, and 2 684 on 2026-11-29.
    - **Problem:** a production class carries a test-only constructor whose file has no owner. Each test run adds files to every developer's and runner's temp folder until the disk fills, and the same construction is the 2.5 s set-up cost of profiling item 5. Principle: ownership and lifetime, testability seams kept in test code.
    - **Improvement:** move the temporary factory to `iTerminal.Core.Test/Helper` as `TestSettings.Create()`. Back it with an in-memory SQLite connection kept open for the life of the service, or with a copy of the template database that profiling item 5 proposes, deleted in a `[TestCleanup]`. Replace the 127 calls mechanically, and remove the parameterless constructor from `SettingsService`. The tests that need no database can use the in-memory fake of finding 73 instead.
    - **Effort:** M (mechanical).
    - **Risk of the change:** `InstantiateAllTypesTest` may use the parameterless constructor to build `SettingsService` for other types. It then needs the container path or a registered factory, and the test shows it. An in-memory database behaves like the file for the settings tests.

**What works well**

- The schema stamp is in its own `DatabaseMetadata` table. `SettingsService` skips `__` keys on read and on write and drops stale reserved rows ([SettingsService.cs:117](../../iTerminal.Core/Services/SettingsService.cs)), and `SettingsServiceTest` asserts both directions.
- The initializer clears the SQLite connection pools before it deletes the file. The clean-up of old cache rows waits until 10 s after start instead of compiling queries on the start-up path.
- `MusicPlaylistStore` states why it rewrites the whole queue (consistent positions). `FileLabelService` keeps an in-memory copy, so the render thread never queries the database.

**Research cross-reference**

- Profiling overview, "What is already fast" (cached tables survive a second start): confirmed for an unchanged model. Finding 33 is about a changed one, which the profiling run did not exercise.
- Profiling overview, item 5: finding 34 is the lifetime side of the same constructor.

**Suggested order**

1. Finding 34 (with profiling item 5).
2. Finding 33: the decision and the split first, the hash change last.

## Composition and DI

Re-checked on 2026-11-24 in the whole-repository pass at `c5c693b3` (see "Whole repository"), replacing the text of 2026-11-21, and again on 2026-11-29 at `6e467c64`: findings 32, 35 and 39 still hold (the counts of finding 32 were taken again), the studio's `AddDevelopmentStudio` follows the widgets' pattern, and finding 74 was added for its sandbox. Since then #822 moved the online information widgets into `iTerminal.Presentation.Widgets` with their own `AddWidgets()`, and #824 added the extension contracts in `iTerminal.Core.Extensions` through which the widgets reach the menus, the hot-key row, the menu bar, the AI tool and the warm-up. Read for this scope:

- `Program.cs` (which now calls `AddWidgets` after `AddiTerminal`, [Program.cs:58](../../iTerminal/Program.cs)), `iConsoleApplicationBuilderExtension` (52 registrations), `iTerminalApplicationBuilderExtension` (706 lines, 332 registrations), `WidgetsApplicationBuilderExtension` (43 registrations) and `StartupWarmUp`;
- the eight contracts in `iTerminal.Core/Extensions` and their consumers (`ToolsMenuItem`, `HotKeys`, `TerminalMenuBar`, `UiService`, `StartupWarmUp`);
- `ShowDialogCommand` and `DialogRefresh`; `HotKeys`, `TerminalMenuBar`, `ToolsMenuItem`, `FileMenuItem`, `FilePanelFactory` and `ContentBrowser`;
- `UiService`, `AiChatService` (the dialog tool) and `CommandCatalog`;
- the sandbox registrations in `iTerminal.Test/TerminalApp.cs`;
- the service-locator calls outside composition code: 35 in 8 files (43 in 9 at the last pass), 27 of them in `UiService`;
- on 2026-12-02, at `4af5bc13` in the whole-repository pass: the registrations of the Copilot component and the embedded pane, the sandbox in `TerminalApp`, `HotKeyCollisionTest`, `KeyMap`, and the hot-key commits. Finding 81 was added and finding 74 rewritten; findings 32, 35 and 39 were re-anchored and still hold. `iTerminalApplicationBuilderExtension` now has 751 lines and 344 `services.Add` calls.

**Summary**

- New on 2026-12-02: global chords are contributed from four places and nothing checks them as a set; #961 is at least the seventh collision fixed after it reached `main` (finding 81).

- The constructors that take every dialog shrank only a little: 125, 78, 68 and 67 parameters (133, 80, 67 and 66 before), because the widgets' dialogs left them. Their replacement, the contribution contracts, resolves each dialog as eagerly as before and builds three of them twice (finding 32; the contracts themselves are finding 62 in "Interfaces and seams").
- The AI's dialog tool now has a fourth list, the widgets' `IOpenableDialogContribution` names, beside the description, the switch and the app's commands (finding 35).
- The three media projects still have no registration extension of their own (finding 39).
- `AddWidgets` is called from `Program.cs` and the end-to-end host in the same order ([TerminalApp.cs:205](../../iTerminal.Test/TerminalApp.cs)), and the sandbox replaces the widgets' providers there (translation, weather, quotes, map tiles).
- `AddDevelopmentStudio` is called right after `AddWidgets` in both hosts. Its sandbox covers the language server and the SDK manager, not the build runner, NuGet or, since #923, the Copilot runtime; the embedded pane's pseudo-terminal has no stand-in either (finding 74).

**Findings**

32. **Menus, the footer and the panels take about 200 dialogs as constructor arguments, so every dialog is built at start-up** — **Medium**, kind: coupling, lifetime, performance.
    - **Where:**
      - Constructor sizes at `6e467c64`, as parameters / optional / dialog-typed (counted with a parameter-counting script): [TerminalMenuBar.cs:42](../../iTerminal.Core/Controls/MenuBar/TerminalMenuBar.cs) 126 / 90 / 94, [HotKeys.cs:30](../../iTerminal.Core/Controls/StatusBar/HotKeys.cs) 78 / 42 / 54, [ContentBrowser.cs:102](../../iTerminal.Core/Controls/Contents/ContentBrowser.cs) 69 / 64 / 47, [FilePanelFactory.cs:14](../../iTerminal.Core/Factories/FilePanelFactory.cs) 67 / 60 / 42. Also [ToolsMenuItem.cs:12](../../iTerminal.Core/Controls/MenuBar/ToolsMenuItem.cs) (55 parameters, 49 of them dialogs) and [FileMenuItem.cs:15](../../iTerminal.Core/Controls/MenuBar/FileMenuItem.cs) (47). Since `c5c693b3` the studio replaced the `SolutionViewerDialog?` parameter with `ISolutionDialogFactory?` in `HotKeys`, `FileMenuItem` and the panel path, which is one dialog fewer built at start-up, and the recipe manager added one dialog to `TerminalMenuBar` and `ToolsMenuItem`.
      - `AddiTerminal` registers 110 dialogs as transient, `AddWidgets` 9 more and `AddDevelopmentStudio` one, which its Tools entry resolves when the menu is built ([DevelopmentStudioApplicationBuilderExtension.cs:47](../../iTerminal.Application.DevelopmentStudio/Application/DevelopmentStudioApplicationBuilderExtension.cs)). So `GitClientDialog` ([iTerminalApplicationBuilderExtension.cs:178](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs)) and `SettingsDialog` (`:340`) are each built once for `HotKeys` and once for `TerminalMenuBar`. The widget dialogs follow the same rule through the contracts: `StockBrowserDialog`, `TranslatorDialog` and `CurrencyConverterDialog` are resolved once for the Tools entry ([WidgetsApplicationBuilderExtension.cs:141](../../iTerminal.Presentation.Widgets/Application/WidgetsApplicationBuilderExtension.cs)) and once for the hot key (`:118` to `:123`), and the hot key and the menu open two different instances.
      - `ShowDialogCommand` holds the dialog it was given ([ShowDialogCommand.cs:58](../../iTerminal.Core/Commands/ShowDialogCommand.cs)). The static `DialogRefresh.Services` (`:13`) exists only to rebuild it after a language change.
      - Two other mechanisms exist beside it: `UiService` resolves on demand ([UiService.cs:30](../../iTerminal.Core/AI/UiService.cs)), and `FilePanelFactory` takes two dialogs as `Func<>` ([FilePanelFactory.cs:42](../../iTerminal.Core/Factories/FilePanelFactory.cs) and `:58`).
      - `FilePanelFactory` is on the warm-up list ([StartupWarmUp.cs:20](../../iTerminal.Core/Application/StartupWarmUp.cs)). Profiling overview, item 4.
    - **Problem:** the start-up path builds every dialog whether or not it is ever opened, and builds some twice. A dialog that keeps state (a search text, a selected tab) shows different state from its hot key and from its menu entry. A new dialog touches up to four constructors in Core; a widget dialog avoids that, but only by registering a factory that builds the dialog when the menu is built. The `= null` defaults hide a missing registration: the container passes `null`, and the hot key or menu entry quietly disappears. A validated container (finding 18) would not catch that either, because an optional parameter with no registration is valid. Principle: ownership and lifetime, evolution cost, performance structure. The start-up cost is **unverified**: profiling item 4 found 1.1 to 1.4 s without a cause, and this is a candidate.
    - **Improvement:** one open-generic factory, which `ShowDialogCommand` takes instead of the dialog:

      ```csharp
      public interface IDialogFactory<out TDialog> where TDialog : Dialog { TDialog Create(); }
      internal sealed class DialogFactory<TDialog>(IServiceProvider services) : IDialogFactory<TDialog> where TDialog : Dialog
      {
          public TDialog Create() => services.GetRequiredService<TDialog>();
      }
      // AddiTerminal
      services.AddSingleton(typeof(IDialogFactory<>), typeof(DialogFactory<>));

      // before
      public abstract class ShowDialogCommand<TDialog>(TDialog dialog) : Command where TDialog : Dialog
      // after: the dialog is built on first open and kept, so its state lasts as it does today
      public abstract class ShowDialogCommand<TDialog>(IDialogFactory<TDialog> dialogs) : Command where TDialog : Dialog
      ```

      - Rebuilding after a language change becomes `dialogs.Create()` in the command, and `DialogRefresh` with its hosted service can go.
      - Convert one consumer per pull request, starting with `HotKeys`, and measure each with `StartupTrace`.
      - Let the menu and the footer share one command per dialog, so both open the same instance.
      - The contracts of #824 are the way out of the large constructors: once a contribution carries a factory instead of a built command (finding 62), Core's own Tools entries and hot keys can be registered as contributions too, and `ToolsMenuItem` and `HotKeys` lose their dialog parameters one group at a time.
      - The 95 `ShowDialogCommand` subclasses change their constructor parameter type. All are in `iTerminal.Core`, so nothing outside the solution breaks.
    - **Effort:** L in total; M for the factory and `HotKeys`.
    - **Risk of the change:** the first open of each dialog pays its construction on the key path. A dialog whose constructor does I/O would then break the 200 ms rule and must be found: the end-to-end `DialogsTest` opens every dialog by its key, and `DialogKeyHintsTest` checks the footer. `InstantiateAllTypesTest` must accept the open generic.

35. **The AI's `open_dialog` tool keeps its own list of dialogs and reports success for a name it does not know** — **Medium**, kind: consistency, interface.
    - **Where:**
      - [AiChatService.cs:317](../../iTerminal.Core/AI/AiChatService.cs) to `:323`: the tool description names 13 dialogs, and the reply is "Opened {name}." whatever happened.
      - [UiService.cs:30](../../iTerminal.Core/AI/UiService.cs) to `:65`: a `switch` over 24 dialogs and their aliases, resolved through the service provider, then (since #824) the names of `IOpenableDialogContribution` (`:68` to `:75`; four widget dialogs). Each call resolves a new transient instance, so a dialog the AI opens is a third instance beside the hot key's and the menu's.
      - [IUiService.cs:11](../../iTerminal.Core/AI/IUiService.cs): `Task OpenDialogAsync(string name)`, with no result.
      - There are 95 `ShowDialogCommand` subclasses, and [CommandCatalog.cs:32](../../iTerminal.Core/Services/CommandPalette/CommandCatalog.cs) already gathers every command from the control tree for the palette. The Watch dialog of #801 and the print, mail and weather dialogs are among those the tool cannot open.
    - **Problem:** four lists of the same thing drift apart: the description offers 13 names, the switch knows 24, the contributions add 4 (the translator is named in the description and served by a contribution), and the app has about 100 dialogs. An unknown name opens nothing, the tool tells the model it opened, and the model tells the user. Principle: one place per decision, explicit contracts.
    - **Improvement:** first return the result:

      ```csharp
      // before
      Task OpenDialogAsync(string name);
      // after
      Task<bool> OpenDialogAsync(string name);
      ```

      and let the tool answer "No dialog is called {name}. Available: …" when it is false (1 caller, 1 implementation plus 4 test doubles in `iTerminal.Core.Test`). Then build the names from `CommandCatalog`: every entry whose command is a `ShowDialogCommand<>`, by its English title, and run that command. A new dialog command is then reachable by the AI with no change to `UiService`.
    - **Effort:** S for the result, M for the catalog.
    - **Risk of the change:** the AI tool tests assert the reply text and need the new wording. The catalog gathers commands from the controls on screen, so a dialog whose command is not on any screen is not offered (today's switch can open it).

39. **The three media projects have no registration extension; `AddiTerminal` registers their types one by one** — **Low**, kind: consistency.
    - **Where:** [FileFormatsServiceCollectionExtension.cs:39](../../iTerminal.Application.Formats/Application/FileFormatsServiceCollectionExtension.cs) (`AddFileFormats`, called from `AddiTerminal` at [iTerminalApplicationBuilderExtension.cs:64](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs)). Against that: the audio sinks at `:250` to `:252` (their order is the fallback order), the video decoder factories at `:273` and `:274`, and the speech recognizer and microphone at `:699` and `:700`. All come from projects split out in #792, #796 and #797.
    - **Problem:** the projects are meant to be reusable beside `iConsole`, but another host must copy decisions that belong to them, such as the sink order. Principle: consistency with the framework (the format project solved the same problem one way, the media projects another).
    - **Improvement:** `AddAudioOutput()` in `iTerminal.Application.Media.Audio`, `AddVideoDecoders()` in `iTerminal.Application.Media.Video` and `AddSpeech(Func<string, string?> findOnPath)` in `iTerminal.Application.Media.Speech`, called from `AddiTerminal` in place of the lines.
    - **Effort:** S.
    - **Risk of the change:** a changed registration order changes which sink is tried first. `iTerminalApplicationBuilderExtensionTest` and `MusicPanelsRegistrationTest` check the registrations.

81. **Nothing checks that the app's global chords are unique, so collisions reach `main` one at a time and each gets a test for one pair** — **Medium**, kind: testability, consistency.
    - **Where:**
      - A global command answers any key equal to its active key ([Command.cs:85](../../iConsole/Commands/Command.cs)), and the first command that answers wins. Global commands come from at least four places: the constructors of `HotKeys` and `TerminalMenuBar` (finding 32), the commands `Content` adds itself ([Content.cs:91](../../iTerminal.Core/Controls/Contents/Content.cs) to `:100`, among them `SwitchBottomBarCommand`), the widgets' `IStatusBarHotKey` contributions ([HotKeys.cs:465](../../iTerminal.Core/Controls/StatusBar/HotKeys.cs)), and the user's remaps in `KeyMap`, which accepts any key for any command ([KeyMap.cs](../../iConsole/Commands/KeyMap.cs), 60 lines, no check).
      - [HotKeyCollisionTest.cs:11](../../iTerminal.Core.Test/Commands/HotKeyCollisionTest.cs) holds one test per collision found, each for one pair or one rule (eight tests).
      - The collisions fixed after they reached `main`, by commit message: #294 (Ctrl+F, the File menu), #348 (F6 in the editor), #613 (Copy Path), #695 (Ctrl+Shift+X, evidence and the password manager), #826 (the voice recorder and the password manager), #877 (the menus' Ctrl+letter keys) and #961 (Ctrl+Shift+Y, the shell switcher of #956 and the online radio in `iTerminal.Presentation.Widgets`, found when `AGlobalDialogOpensOnTopAndClosesCleanly` failed on `main`; [SwitchBottomBarCommand.cs:24](../../iTerminal.Core/Commands/SwitchBottomBarCommand.cs)).
      - The pattern for a whole-set check exists for dialogs: [DialogHintsWholeTest.cs:83](../../iTerminal.Core.Test/Commands/DialogHintsWholeTest.cs) builds every dialog and asserts that each key hint appears once.
    - **Problem:** a chord taken twice leaves one feature unreachable, with no error. The widgets and the studio add chords from outside Core, so the author of one cannot see the other's chords in one file. Each collision costs a red `main` or a user's report, then a fix and a test that guards only that pair. Principle: testability seams (the invariant is "one command per global chord", and no test states it), consistency with `DialogHintsWholeTest`.
    - **Improvement:**
      1. (S) Add `GlobalChordsAreUniqueTest` to the end-to-end suite, which boots the real tree with the widgets and the studio: walk the root's controls as `CommandCatalog.Collect` does ([CommandCatalog.cs:35](../../iTerminal.Core/Services/CommandPalette/CommandCatalog.cs)), take the `ActiveKey` of every command owned by the always-present controls (`HotKeys`, the menu bar, `Content` and the file panels), group by key, and fail on any key with two owners, listing both. Keep a short allow-list for pairs that are gated on purpose (a command that only runs on its own drive, see the `GetFocusedModel()` rule in `CLAUDE.md`), each with a reason.
      2. (S, with finding 18) The same check on the validated container, so it runs in the unit tests in seconds, and a warning in `KeyMap` when a remap takes a chord another command already has.
    - **Effort:** S per step.
    - **Risk of the change:** the first run may find collisions that are hidden today because one command is gated; each is either a fix or an allow-list line with its reason. No production change in step 1.

74. **The end-to-end host has no stand-in for the studio's build runner, NuGet, the Copilot runtime or the pseudo-terminal, and no end-to-end test opens the studio or the shell pane** — **Low**, kind: testability.
    - **Where:**
      - [TerminalApp.cs:207](../../iTerminal.Test/TerminalApp.cs) (`ILanguageServerLauncher`) and `:228` (`ISdkManager`) are replaced with `SandboxServices` fakes.
      - Not replaced: `IDevelopmentProcessRunner` and `INuGetPackageService` ([DevelopmentStudioApplicationBuilderExtension.cs:28](../../iTerminal.Application.DevelopmentStudio/Application/DevelopmentStudioApplicationBuilderExtension.cs) and `:38`); new since 2026-11-29, `ICopilotRuntime` and `CopilotSessionManager` (`:40`, `:42`), which start the user's `copilot` CLI and create git worktrees in the opened repository; and `IPseudoTerminalService` ([iTerminalApplicationBuilderExtension.cs:715](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs)), which starts the user's shell for the pane.
      - No file in `iTerminal.Test` other than the host and the sandbox names the studio, and none names the embedded pane. Its two chords, Ctrl+Shift+P (#947) and Ctrl+Shift+F (#961), are covered by unit tests with a fake service (`EmbeddedTerminalPaneTest`, `ContentBehaviourTest`), not in the real app.
    - **Problem:** `CLAUDE.md` asks for a sandbox replacement for "a new service that acts on the real machine" before any test goes through the app, and for each new hot key to be tested in the real app. The first end-to-end test that opens the studio on a folder with a solution would run the real `dotnet build` of that folder, could start the Copilot CLI and add a worktree to the repository, and a NuGet key would run `dotnet add package`. The shell pane would start the CI machine's shell. Finding 81's collision was caught only because the radio happens to have an end-to-end test. Principle: testability seams, the sandbox rule.
    - **Improvement:** add `SandboxServices.DevelopmentProcesses` (prints a fixed build and test output and returns 0), `SandboxServices.NuGetPackages` (an empty listing), `SandboxServices.CopilotRuntime` (refuses to start, as a machine without the CLI does) and `SandboxServices.PseudoTerminals` (a fake that echoes its input, like the one in `EmbeddedTerminalPaneTest`), and register them in `TerminalApp` beside the language server. Then add one `DialogsTest` case that opens Tools > Development studio, waits for the background build from the fake output and closes it with Ctrl+W, and one that toggles the shell pane with Ctrl+Shift+P, types a line and leaves with Ctrl+Shift+P.
    - **Effort:** S.
    - **Risk of the change:** none at run time; the end-to-end suite grows by two tests of a few seconds.

**What works well**

- One registration point: `Program.cs` calls `AddiConsoleCore` and `AddiTerminal`, and the end-to-end host calls the same `AddiTerminal` and then replaces what reaches outside the machine ([TerminalApp.cs:204](../../iTerminal.Test/TerminalApp.cs)). The app and its test host cannot drift apart.
- The service-locator calls outside composition code are few (35 in 8 files at `c5c693b3`, 27 of them in `UiService`), and each states why: breaking a construction cycle (`UiService`), staying out of the desktop's construction graph (`ErrorPromptService`, `PromptService`, `UpdateCheckJob`), or the language refresh.
- `StartupWarmUp` builds the slow independent singletons on their own threads while the host builds the rest.
- `DialogRefreshHostedService` releases the static it fills, which fixed a 40 MB growth per start in the end-to-end suite.

**Research cross-reference**

- Profiling overview, item 4: finding 32 is a candidate cause. Add the `StartupTrace` marks first, then measure the construction of `HotKeys` and `TerminalMenuBar`.
- AI overview: no item covers the dialog tool's list; finding 35 is the first.

**Suggested order**

1. Finding 81 step 1, finding 35 first step, finding 39 and finding 74 (S).
2. Finding 18 (validated container test, in "Layering and dependencies") with finding 81 step 2, then finding 32, one consumer per pull request, with finding 62 step 2 (in "Interfaces and seams") for the widget contracts.

## Layering and dependencies

Re-checked on 2026-11-24 in the whole-repository pass at `c5c693b3` on `fix/build-warnings-3`, replacing the refresh of 2026-11-21. The changes since then that touch this scope are #821 (the unused language server client removed from `iConsole`), #822 (the online information widgets moved into `iTerminal.Presentation.Widgets`), #823 (the file-security code moved into `iTerminal.Security`) and #824 (the extension contracts in `iTerminal.Core.Extensions`). Read: every `*.csproj`, `iTerminal.slnx` and `Directory.Build.props`; the `using` lines of `iTerminal.Presentation.Widgets` and `iTerminal.Security`; `iTerminal.Core/AssemblyInfo.cs`; the eight extension contracts; `CacheService`, `iTerminalDbContext` and the cache clean-up in `DatabaseInitializationHostedService`; the two `Instantiate*TypesTest` classes. The `ProjectReference`, `namespace` and `using` edges were checked with `grep`; the `internal` types of `iTerminal.Core` were matched against `iTerminal.Presentation.Widgets` by name. Not done: no build, no test run, no run-time check. Re-checked on 2026-11-29 at `6e467c64` in the whole-repository pass: the new project `iTerminal.Application.DevelopmentStudio` references only `iTerminal.Core`, and Core never names it; finding 69 was added for the studio code that stayed in Core, and finding 38 gained the studio's test reference. Re-checked on 2026-12-02 at `4af5bc13` in the whole-repository pass: the project graph of `iTerminal.slnx` (42 projects) was mapped again from the `ProjectReference` lines. The new Copilot project references only `iTerminal.Core` and the shared workload layer, its test project references only those two, and no workload references the studio or another workload. Findings 76 and 77 moved here from "Dependencies and packages", where the pass of 2026-11-29 found them. Findings 18, 19, 20, 27, 28, 38, 61 and 69 were re-anchored and still hold: the SDK manager, the solution service and the .NET models are still in Core, and the breakpoint store moved to the shared workload layer in #908 while its entity stays in `iTerminalDbContext`.

**Summary**

- The dependency direction holds for the product. `iTerminal.Core` names `iTerminal.Presentation.Widgets` in one place, its `InternalsVisibleTo` ([AssemblyInfo.cs:4](../../iTerminal.Core/AssemblyInfo.cs)), and never in code. `iTerminal.Presentation.Widgets` references only `iTerminal.Core` and uses two of Core's 80 internal types (`PackageManagerProcess`, `PasteHelper`). `iTerminal.Security` references only `iConsole`, uses only `iConsole.Localization` from it, and has no file, process or network call: the "pure functions" claim of `CLAUDE.md` is true.
- The split left one piece of widget behaviour in Core: the weather and quote cache, with the only scoped registration in the app (finding 61).
- The studio split left more behind: the SDK manager, the solution service, the .NET models and the breakpoint table, about 1 500 lines that only the studio uses (finding 69).
- The tests do not follow the product's direction: `iTerminal.Core.Test` references `iTerminal.Presentation.Widgets`, and `iTerminal.Presentation.Widgets.Test` and now `iTerminal.Application.DevelopmentStudio.Test` reference `iTerminal.Core.Test` (finding 38).
- New in this section on 2026-12-02 (moved from "Dependencies and packages"): two studio-only types sit in the shared workload layer and its namespaces do not name its assembly (finding 76), and three pages describe the split without Rust (finding 77).
- Added on 2026-12-12 (a targeted pass on the layers, not the full re-check): the Domain layer's file entries choose colours with iConsole display types (finding 83); the architecture test checks whole assemblies, so it passes two edges that `CLAUDE.md` does not allow (finding 84); Application imports two media projects (finding 85); the test namespaces still say `iTerminal.Core` (finding 86). The two untracked draft folders were removed (finding 87, in Resolved).
- Still open, unchanged in substance: no test builds the real container (finding 18), five dialogs hand-write the worker-to-UI hand-off (finding 19), the converter interface mixes routing with conversion (finding 20; 21 `iConsole.Test` files still use `iTerminal.Application.Formats`), the version is read in two places (finding 27), and the WinGet hint is decided in three places (finding 28).

**Findings**

18. **No test builds the real container, and `InstantiateAllTypesTest` does not check what `CLAUDE.md` says it checks** — **Medium**, kind: testability, documentation.
    - **Where:**
      - [iTerminal.Core.Test/Generated/InstantiateAllTypesTest.cs:141](../../iTerminal.Core.Test/Generated/InstantiateAllTypesTest.cs): any type no constructor can build is allocated with `GetUninitializedObject` and counts as a success; again at `:243`, `:294` and `:312`.
      - [iConsole.Test/Generated/InstantiateIConsoleTypesTest.cs:41](../../iConsole.Test/Generated/InstantiateIConsoleTypesTest.cs): the same fallback.
      - [iTerminal.Core.Test/Application/iTerminalApplicationBuilderExtensionTest.cs:22](../../iTerminal.Core.Test/Application/iTerminalApplicationBuilderExtensionTest.cs): checks registrations by type and builds nothing.
      - The contract is in [CLAUDE.md:117](../../CLAUDE.md) and [testing.md:9](../architecture/testing.md). No `.cs` file passes `ValidateOnBuild`, and the host builder in [iConsoleApplicationBuilder.cs:20](../../iConsole/Application/iConsoleApplicationBuilder.cs) does not either.
    - **Problem:** neither test uses the container, and both fall back to an uninitialised object, so a public type whose dependencies are not registered passes. Since the pass of 2026-11-21, #822 moved the widget registrations into a second extension that a host must remember to call after `AddiTerminal`, and the only scoped registration in the app is consumed by two singleton jobs (finding 61); `ValidateScopes = true` would refuse that today. The dialogs that need them are transient and resolved only when opened, so a host that misses one builds, starts, and fails on first use. Only the end-to-end suite (4 to 5 minutes) reaches that path. A validated container still cannot see an optional parameter whose service is missing (finding 32). Principle: testability seams, explicit contracts.
    - **Improvement:** add `iTerminal.Core.Test/Application/CompositionRootTest`. It registers what `Program.cs` registers (`AddDefaultConsoleDriver`, `AddiConsoleCore`, `AddiTerminal` with a temporary `DataDirectory`, `AddWidgets`, and the sandbox replacements the end-to-end host uses), builds with `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }`, and resolves every registered non-factory service type once. Then correct `CLAUDE.md:117` and `testing.md:9` to say what `InstantiateAllTypesTest` checks (that each public type can be allocated and, where possible, constructed), and point to the new test for the "the container can resolve it" contract.
    - **Effort:** S to M. The sandbox list exists in [iTerminal.Test/TerminalApp.cs:204](../../iTerminal.Test/TerminalApp.cs); some factories may need a stand-in.
    - **Risk of the change:** the first run may fail on real gaps or on services whose constructor touches the machine (`UpdateService` reads the registry on Windows). Each is either a fix or a sandbox registration. No production change.

61. **The widgets' cache stayed in Core: `ICacheService`, its two tables and their lifetimes, and the app's only scoped registration** — **Medium**, kind: layering, lifetime.
    - **Where:**
      - [CacheService.cs:6](../../iTerminal.Core/Services/CacheService.cs) to `:12`: `ICacheService` has five members, all about the weather and the instrument quotes, and its only users are the widgets' jobs: [WeatherJob.cs:13](../../iTerminal.Presentation.Widgets/Jobs/WeatherJob.cs), [OnlineQuoteJob.cs:15](../../iTerminal.Presentation.Widgets/Jobs/OnlineQuoteJob.cs) and [InstrumentQuoteHelper.cs:51](../../iTerminal.Presentation.Widgets/Jobs/InstrumentQuoteHelper.cs).
      - The tables: [iTerminalDbContext.cs:17](../../iTerminal.Core/Data/iTerminalDbContext.cs) and `:18` (`CachedWeatherInfos`, `CachedInstrumentValues`), with `WeatherInfo` in `iTerminal.Core/Data`.
      - The lifetimes are written twice: 15 minutes and 5 minutes in [CacheService.cs:22](../../iTerminal.Core/Services/CacheService.cs) and `:66`, and again in Core's start-up clean-up ([DatabaseInitializationHostedService.cs:130](../../iTerminal.Core/Application/DatabaseInitializationHostedService.cs) and `:137`).
      - [iTerminalApplicationBuilderExtension.cs:162](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs): `AddScoped<ICacheService, CacheService>()`, the only `AddScoped` in the solution. No code creates a scope, and both jobs are singletons (`IJob`, [WidgetsApplicationBuilderExtension.cs:101](../../iTerminal.Presentation.Widgets/Application/WidgetsApplicationBuilderExtension.cs) and `:102`), so the service is resolved once from the root provider and lives as a singleton.
    - **Problem:** `CLAUDE.md` puts the widgets in their own project so that a change to a widget does not touch Core, but a change to how the weather or the quotes are cached still edits Core's service, Core's database model and Core's start-up clean-up. The scoped lifetime says something the code does not do, and a container built with `ValidateScopes` (finding 18) refuses a singleton that takes a scoped service, so that test would fail on this first. Principle: dependency direction (app behaviour of a feature in its own layer), ownership and lifetime.
    - **Improvement:** three steps; the first two are behaviour-preserving.
      1. (S) Register `CacheService` as a singleton. It takes an `IDbContextFactory` and makes a context per call, so it holds no per-scope state.
      2. (S) Move `ICacheService`, `CacheService` and `WeatherInfo` to `iTerminal.Presentation.Widgets` and register them in `AddWidgets`. Give `CacheService` a `PurgeExpiredAsync(CancellationToken)` with the two lifetimes as its own constants, and call it from the widgets (a hosted service or the jobs' first pass) instead of from `DatabaseInitializationHostedService`.
      3. (later) Move the two entity types out of `iTerminalDbContext`. The model hash includes each entity's CLR name ([DatabaseInitializationHostedService.cs:232](../../iTerminal.Core/Application/DatabaseInitializationHostedService.cs)), so this recreates the database and deletes the file labels and the queue (finding 33). Do it only after finding 33's split.
    - **Effort:** S for steps 1 and 2.
    - **Risk of the change:** the clean-up moves from start-up to the widgets, so an install without the widgets keeps stale rows (harmless: the readers check the age). `WeatherJobTest`, `OnlineQuoteJobTest`, `InstrumentQuoteHelperTest` and `DatabaseInitializationHostedServiceTest` cover the paths.

69. **The Development studio's SDK manager, solution service, .NET models and breakpoint table stayed in Core** — **Medium**, kind: layering, persistence.
    - **Where:**
      - `iTerminal.Core/Services/Sdk/` (`SdkManager`, `DotNetSdkFeed`, `JdkFeed`, `SdkModels`; 575 lines) and `iTerminal.Core/Services/Dotnet/` (`DotnetSolutionService`, `IDotnetSolutionService`; 483 lines), with `iTerminal.Core/Model/Dotnet/` (six files, 411 lines). Outside their own folders, the only code users are in `iTerminal.Application.DevelopmentStudio` (`DevelopmentStudioDialog`, `SdkManagerDialog`, `DevelopmentWorkspaceScanner`, `NuGetPackageService`) and Core's registrations ([iTerminalApplicationBuilderExtension.cs:241](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs) and `:675`, which also builds the manager's own `HttpClient`). The solution viewer that used them in Core was removed in #854.
      - The breakpoint entity: [DevelopmentBreakpointEntry.cs](../../iTerminal.Core/Data/DevelopmentBreakpointEntry.cs) and [iTerminalDbContext.cs:32](../../iTerminal.Core/Data/iTerminalDbContext.cs), used only by [BreakpointStore.cs:32](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/BreakpointStore.cs).
      - The studio's 278 strings in Core's `AppStrings` are a stated decision ([dialogs.md:468](../architecture/dialogs.md)) and are not part of this finding.
    - **Problem:** this is finding 61 again, for the studio: a change to how SDKs are found or downloaded, or to how a solution is parsed, rebuilds `iTerminal.Core` and its tests, and a studio feature changes Core's database model. The breakpoint table also puts studio data into the file that any model change recreates (finding 33). Principle: dependency direction (a feature's behaviour in the feature's project), the reason `CLAUDE.md` gives for the widget and studio splits.
    - **Improvement:**
      1. (S) Move `Services/Sdk/`, `Services/Dotnet/` and `Model/Dotnet/` to `iTerminal.Application.DevelopmentStudio/Services/Sdk`, `Services/Dotnet` and `Model/Dotnet`, their tests to `iTerminal.Application.DevelopmentStudio.Test`, and their two registrations into `AddDevelopmentStudio`. Change the sandbox line in [TerminalApp.cs:228](../../iTerminal.Test/TerminalApp.cs) to the new namespace. Check first with `grep` that nothing else in Core uses `DotnetSdk` or `SolutionInfo`; on `6e467c64` nothing does.
      2. (later) Move the entity out of `iTerminalDbContext` into the user-data context of finding 33. This changes the model hash and recreates the database, so it waits for finding 33's split.
    - **Effort:** S for step 1; step 2 is part of finding 33.
    - **Risk of the change:** the namespace moves break any `using` in the end-to-end host and the tests, which the build shows. The `HttpClient` of the SDK manager keeps its infinite timeout. `DotNetSdkFeedTest`, `DotnetSolutionServiceTest`, the three `Model/Dotnet` tests and `SdkManagerDialogTest` cover the moved code.

19. **Five dialogs hand-write the same worker-to-UI hand-off, in two styles** — **Medium**, kind: concurrency, consistency.
    - **Where:**
      - With a lock, a generation counter, an in-flight count and `PendingOperation`: [PrintDialog.cs:84](../../iTerminal.Core/Dialogs/PrintDialog.cs) and `:170` (19 `lock (_sync)` blocks), [StreamsDialog.cs:51](../../iTerminal.Core/Dialogs/StreamsDialog.cs) and `:271`, [TorrentManagerDialog.cs:45](../../iTerminal.Core/Dialogs/Torrents/TorrentManagerDialog.cs) and `:355`.
      - With `volatile` fields instead of a lock: [BluetoothDeviceManagerDialog.cs:31](../../iTerminal.Core/Dialogs/Bluetooth/BluetoothDeviceManagerDialog.cs) and `:279`.
      - [ToDoListDialog.cs:42](../../iTerminal.Core/Dialogs/ToDo/ToDoListDialog.cs) and `:94`.
      - Across `iTerminal.Core/Dialogs` and `iConsole/Dialogs`, 12 files expose a `PendingOperation` (unchanged), and `iConsole/Tasks` still has no shared primitive for it. Design review, finding 68.
    - **Problem:** each dialog re-implements the threading rule "don't mutate the control tree from a worker" with its own fields, lock and stale-result check. A slip in one copy (a missed generation check, a write outside the lock) is a race that only shows under load, and the tests poke `ListCountForTest`-style internals rather than a shared contract. Principle: consistency with the framework, explicit contracts for background work.
    - **Improvement:** one primitive in `iConsole/Tasks`, for example:

      ```csharp
      public sealed class UiHandoff<T>
      {
          public int Begin();                         // any thread: starts a new request, returns its generation
          public void Post(int generation, T value);  // any thread: kept only if generation is still current
          public bool TryTake(out T value);           // UI thread (OnIdle, key, mouse): the latest value, once
          public Task Pending { get; }                // what tests await instead of PendingOperation
      }
      ```

      Convert the five dialogs of #778 first (they apply with `ConcurrentObservableCollection.ReplaceAll` already), then the rest as they are touched. Document it in `ui-framework.md` beside `TaskManager`.
    - **Effort:** M (the primitive is S; each dialog is S).
    - **Risk of the change:** a dialog that relied on a side effect of its own lock may change order. The five dialog test classes (`PrintDialogTest`, `StreamsDialogTest`, `TorrentManagerDialogTest`, `BluetoothDeviceManagerDialogTest`, `ToDoListDialogTest`) await `PendingOperation` and would show it.

20. **`IFileToTextConverterService` mixes extension routing with conversion, so two fakes forward to the real converter, and `iConsole.Test` depends on `iTerminal.Application.Formats`** — **Low**, kind: interface, testability.
    - **Where:**
      - [iConsole/Services/IFileToTextConverterService.cs:32](../../iConsole/Services/IFileToTextConverterService.cs) to `:41`: four predicates.
      - Five call sites: [FileViewerDialog.cs:342](../../iConsole/Dialogs/FileViewerDialog.cs), `:503`, `:523`, `:603`, and [TextFileEditorDialog.cs:646](../../iConsole/Dialogs/TextFileEditorDialog.cs).
      - The two fakes that forward the predicates to the real converter: [FileViewerDialogDisassemblyTest.cs:17](../../iConsole.Test/Dialogs/FileViewerDialogDisassemblyTest.cs) and [FileViewerDialogPdfSignaturesTest.cs:22](../../iConsole.Test/Dialogs/FileViewerDialogPdfSignaturesTest.cs).
      - [iConsole.Test/iConsole.Test.csproj:30](../../iConsole.Test/iConsole.Test.csproj) (the reference) and `:40` (fixtures linked from the other test project).
      - 21 files in `iConsole.Test` use an `iTerminal.Application.Formats.*` namespace (15 at the last pass; #802 moved more readers).
      - `TextFileEditorDialogTest` now uses a mock ([TextFileEditorDialogTest.cs:18](../../iConsole.Test/Dialogs/TextFileEditorDialogTest.cs)), so that part of the earlier finding no longer applies.
    - **Problem:** the predicates are lookups in extension tables and need no format package. On the interface, though, every fake must implement them, and the only way to get them right is to call the production class. So the `iConsole` tests need `iTerminal.Application.Formats` and its packages, which the seam was meant to avoid. Principle: interface segregation.
    - **Improvement:** move the extension tables the predicates read into `iConsole` as a static `ViewerFileKinds` class, following the existing `*FileTypes` classes there, and call it from the two dialogs:

      ```csharp
      // before (on IFileToTextConverterService)
      bool IsEncodingRelevant(Url? url);
      bool HasDisassembly(Url? url);
      bool HasPdbSummary(Url? url);
      bool HasPdfSignatures(Url? url);
      // after (iConsole/Services/ViewerFileKinds.cs)
      public static class ViewerFileKinds
      {
          public static bool IsEncodingRelevant(Url? url);
          public static bool HasDisassembly(Url? url);
          public static bool HasPdbSummary(Url? url);
          public static bool HasPdfSignatures(Url? url);
      }
      ```

      The converter keeps using the same tables. The two fakes lose their forwarding lines. The tests in the 21 files that need the real readers either move to `iTerminal.Application.Formats.Test` or get a fake, so the `iTerminal.Application.Formats` reference can leave `iConsole.Test.csproj`. Callers: 5 in two dialogs; implementations: 3 (one real, two fakes). It removes interface members, so any implementer outside this solution breaks (none is known in this repository).
    - **Effort:** S for the interface; M with the 21 test files.
    - **Risk of the change:** a table that differs between the static class and the converter would show a wrong code-page switch or a missing disassembly. `FileViewerDialogDisassemblyTest`, `FileViewerDialogPdfSignaturesTest`, `TextFileEditorDialogTest` and `FileToTextConverterServiceFixtureTest` cover each predicate.

27. **The app version is read in two places with two fallbacks, and `UpdateService` takes it from a dialog** — **Low**, kind: layering, consistency.
    - **Where:** [iTerminal.Core/Application/ApplicationInfo.cs:8](../../iTerminal.Core/Application/ApplicationInfo.cs) (fallback `"0.0.0.0"`) and [iTerminal.Core/Dialogs/AboutDialog.cs:81](../../iTerminal.Core/Dialogs/AboutDialog.cs) (fallback `"unknown"`, at `:94`). Users: [UpdateService.cs:70](../../iTerminal.Core/Services/Updates/UpdateService.cs) (the service's current version comes from `AboutDialog`), [TerminalScreen.cs:54](../../iTerminal.Core/Screens/TerminalScreen.cs) (the title, from `ApplicationInfo`) and `:78` (the splash, from `AboutDialog`), and [iTerminal/Program.cs:108](../../iTerminal/Program.cs) (`ApplicationInfo`).
    - **Problem:** one fact has two readers that differ on the edge cases. On a build without an informational version, the window title and the update check can disagree about the running version; `"unknown"` parses to no version, and the check then offers every release. A service that depends on a dialog type also inverts the order inside `iTerminal.Core`. Principle: dependency direction, one place per decision.
    - **Improvement:** keep `ApplicationInfo.Version` as the only reader. Make `AboutDialog.Version` return it (or remove it and change its uses), and pass `ApplicationInfo.Version` in `UpdateService`'s public constructor. No public API changes (`AboutDialog.Version` is `internal`).
    - **Effort:** S.
    - **Risk of the change:** the About dialog shows `0.0.0.0` instead of `unknown` on an unstamped build. `AboutDialogTest`, `ControlIntegrationTest` and `KeyHintGuardTest` compare against the property and stay green.

28. **The WinGet case is decided separately in each consumer of `IUpdateService`** — **Low**, kind: interface, consistency.
    - **Where:**
      - [IUpdateService.cs:49](../../iTerminal.Core/Services/Updates/IUpdateService.cs) (`InstallKind`) and `:52` (`CanInstall`).
      - Three consumers each branch on `InstallKind == UpdateInstallKind.PackageManager` and build the hint themselves:
        - [UpdateDialog.cs:167](../../iTerminal.Core/Dialogs/UpdateDialog.cs);
        - [UpdateCheckJob.cs:116](../../iTerminal.Core/Jobs/UpdateCheckJob.cs), with the same localized key and English fallback as the dialog, copied;
        - [UpdateCommandLine.cs:85](../../iTerminal.Core/Services/Updates/UpdateCommandLine.cs), with English text and `UpdateService.WinGetPackageId`, checked before `CanInstall` at `:91`.
    - **Problem:** "why this copy cannot install, and what to do instead" is a decision of the service, but each consumer re-derives it from the enum. The next install variant touches three files plus the enum, and the copies of the text can drift. Principle: explicit contracts, evolution cost.
    - **Improvement:** add one member and use it in the three places:

      ```csharp
      // IUpdateService (new)
      /// <summary>Why this copy does not install a release itself and what the user does instead; null when CanInstall is true.</summary>
      string? ManualUpdateHint { get; }
      ```

      `UpdateService` builds it from its install kind, `WinGetPackageId` and `ReleasesAddress` with the existing `Update.WinGetManaged` and `Update.DownloadFrom` keys. Callers: 3. Implementations: `UpdateService` plus the test doubles in `UpdateCommandLineTest`, `UpdateCheckJobTest`, `UpdateDialogProgressTest` and `DialogKeyHintsTest`. The interface is internal to the app.
    - **Effort:** S.
    - **Risk of the change:** the command line's output text changes if it starts using the localized string; `UpdateCommandLineTest` and `UpdateServiceTest` assert on it.

38. **Test projects reference each other and the layer above them, and the shared test helper pulls the video stack into every test** — **Low**, kind: layering, testability.
    - **Where:**
      - [iConsole.Test.Core/iConsole.Test.Core.csproj:16](../../iConsole.Test.Core/iConsole.Test.Core.csproj) references `iTerminal.Application.Media.Video` for one fake ([FakeVideoDecoder.cs:1](../../iConsole.Test.Core/Video/FakeVideoDecoder.cs)), used by four tests in `iTerminal.Core.Test/Dialogs/Video` and one in `iTerminal.Application.Media.Video.Test`.
      - So every project that uses the helper (`iConsole.Test`, `iTerminal.Application.Formats.Test`, `iTerminal.Application.Media.Audio.Test`, `iTerminal.Core.Test`, `iTerminal.Test`) also builds `iTerminal.Application.Media.Video`, `iTerminal.Application.Formats` with SkiaSharp's natives, and `iTerminal.Application.Media.Audio`.
      - [iTerminal.Core.Test/iTerminal.Core.Test.csproj:34](../../iTerminal.Core.Test/iTerminal.Core.Test.csproj) references the test project `iTerminal.Application.Games.Test` for one helper, `ChessTest.FromFen` ([GamesDialogTest.cs:279](../../iTerminal.Core.Test/Dialogs/Games/GamesDialogTest.cs)).
      - New since #822: [iTerminal.Core.Test.csproj:37](../../iTerminal.Core.Test/iTerminal.Core.Test.csproj) references `iTerminal.Presentation.Widgets`, the layer above `iTerminal.Core`, so that the menu and key-hint tests can build widget dialogs (6 files) and so that `InstantiateAllTypesTest`, which loads every `i*.dll` in its output folder ([InstantiateAllTypesTest.cs:35](../../iTerminal.Core.Test/Generated/InstantiateAllTypesTest.cs)), sees the widget types. [iTerminal.Presentation.Widgets.Test.csproj:30](../../iTerminal.Presentation.Widgets.Test/iTerminal.Presentation.Widgets.Test.csproj) references the test project `iTerminal.Core.Test` for `UiTestHelper` (19 of its 49 files). New since 2026-11-24: [iTerminal.Application.DevelopmentStudio.Test.csproj:30](../../iTerminal.Application.DevelopmentStudio.Test/iTerminal.Application.DevelopmentStudio.Test.csproj) does the same, for `UiTestHelper` in 5 of its 29 files.
    - **Problem:** the helper project for the framework's tests sits above a media project, so the `iConsole` tests cannot be built without layers that `CLAUDE.md` places above `iConsole`, and a change in the video project rebuilds every test project. The Core tests now build only with the widgets present, so the rule "`iTerminal.Core` never references `iTerminal.Presentation.Widgets`" holds for the product and not for its tests, and a Core test can come to depend on a widget without anyone noticing. A test project that references another one copies its test assembly into its output; whether the runner then runs those tests twice was not checked (**unverified**). Principle: dependency direction, applied to the tests.
    - **Improvement:** move `FakeVideoDecoder` and `FakeVideoDecoderFactory` to `iTerminal.Core.Test/Helper` (four users), give `iTerminal.Application.Media.Video.Test` its own copy or a linked file, and drop the reference from `iConsole.Test.Core`. Move FEN parsing into the engine as `ChessState.FromFen` (it is a domain function, and the engine's own tests use it), and drop the test-to-test reference. Move `UiTestHelper` and its `TestTheme` into a small test-support project for the app (`iTerminal.Test.Support`, beside `iConsole.Test.Core`) that `iTerminal.Core.Test`, `iTerminal.Presentation.Widgets.Test` and `iTerminal.Application.DevelopmentStudio.Test` reference. Move the 6 cross-cutting tests that build widget dialogs, and a copy of the instantiation test for the widgets assembly, into `iTerminal.Presentation.Widgets.Test`, then drop its reference from `iTerminal.Core.Test`.
    - **Effort:** S for the video fake and FEN; M with the widget test moves.
    - **Risk of the change:** none at run time; the build of each test project shows a missing type.

76. **The shared language layer holds two types only the studio dialog uses, and namespaces cross the project lines** — **Low**, kind: layering, consistency.
    - **Where:**
      - [iTerminal.Application.DevelopmentStudio.Workloads/Model/StudioPanelLayout.cs:2](../../iTerminal.Application.DevelopmentStudio.Workloads/Model/StudioPanelLayout.cs) (`using iConsole.Controls;`, for `DockSide`, used 21 times in the file) is the dialog's panel arrangement. [iTerminal.Application.DevelopmentStudio.Workloads/Services/StudioSettings.cs:5](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/StudioSettings.cs) holds the dialog's setting keys. No workload project uses either. Their users are the studio's dialogs and settings tab pages and the studio tests (15 files, `git grep`).
      - They are the only `iConsole.Controls` use in the six workload projects. The project comment ([iTerminal.Application.DevelopmentStudio.Workloads.csproj:10](../../iTerminal.Application.DevelopmentStudio.Workloads/iTerminal.Application.DevelopmentStudio.Workloads.csproj)) describes the layer as "the model, the toolchain and workload contracts ... and the parsers every language uses".
      - The shared project declares `iTerminal.Application.DevelopmentStudio.Model` (11 files) and `iTerminal.Application.DevelopmentStudio.Services` (12 files). The studio project declares `iTerminal.Application.DevelopmentStudio.Workloads` for its registry ([iTerminal.Application.DevelopmentStudio/Workloads/DevelopmentWorkloads.cs:9](../../iTerminal.Application.DevelopmentStudio/Workloads/DevelopmentWorkloads.cs)), the same namespace that [IDevelopmentWorkload.cs](../../iTerminal.Application.DevelopmentStudio.Workloads/IDevelopmentWorkload.cs) uses in the shared project. The language projects use `iTerminal.Application.DevelopmentStudio.Workloads.<Language>`, which matches their assembly names.
      - [iTerminal.Application.DevelopmentStudio.Workloads.DotNet.csproj:14](../../iTerminal.Application.DevelopmentStudio.Workloads.DotNet/iTerminal.Application.DevelopmentStudio.Workloads.DotNet.csproj) references `iTerminal.Core` directly, which it already gets through the shared project. The other four language projects do not.
    - **Problem:** a UI layout type in the language layer makes every workload compile against `iConsole.Controls`. It also puts a dialog concern where a new language's author looks for contracts. A namespace that does not name its assembly is the shape finding 21 removed from `iTerminal.Application.Formats`: `using iTerminal.Application.DevelopmentStudio.Services;` (now 40 files, 2 of them in the Copilot project of #923) does not say which project holds the type. Principle: dependency direction (the layer below holds only what the layers above share) and consistency with finding 21.
    - **Improvement:**
      - Step 1 (S): move `StudioPanelLayout.cs` and `StudioSettings.cs` into `iTerminal.Application.DevelopmentStudio` (`Model/` and `Services/`), keeping their namespaces, so no `using` changes. Drop the redundant `iTerminal.Core` reference from the .NET workload, or give it a comment that says why it is there.
      - Step 2 (M, optional, its own pull request): rename the shared project's namespaces to `iTerminal.Application.DevelopmentStudio.Workloads.Model` and `.Services` (about 90 files with a `using`, all inside the studio projects and their tests), or write down in `dialogs.md` that the shared layer keeps the studio's historical namespaces.
    - **Effort:** S (step 1); M (step 2).
    - **Risk of the change:** step 1 moves two public types to another assembly. Nothing outside the solution references the studio assemblies, so it is not a breaking change for a shipped library. The studio's `InstantiateAllTypesTest` loads every `i*.dll` beside it and still finds both types. `StudioPanelLayoutTest`, `StudioPanelLayoutStorageTest` and `DevelopmentStudioSettingsDialogTest` cover the behaviour. Step 2 is a mechanical rename; the build catches every miss.
    - **unverified:** rests on reading and `git grep`; nothing was built.

77. **Three pages describe the workload split without Rust, and one says the language projects reference only the shared layer** — **Low**, kind: documentation.
    - **Where:**
      - [CLAUDE.md:49](../../CLAUDE.md) lists the language projects as "`iTerminal.Application.DevelopmentStudio.Workloads.DotNet`, `.Python`, `.Java`, `.PowerShell`". `.Rust` came in #913 and is in [iTerminal.slnx](../../iTerminal.slnx) and the studio's references ([iTerminal.Application.DevelopmentStudio.csproj:23](../../iTerminal.Application.DevelopmentStudio/iTerminal.Application.DevelopmentStudio.csproj)).
      - [dialogs.md:470](../architecture/dialogs.md) lists the same four projects, and says "The language projects reference it and nothing else of the studio". That holds for the studio, but `.DotNet` also references `iTerminal.Core` (finding 76). The same page's `Rust (Workloads.Rust)` entry, at `:488`, names the namespace but not the project.
      - [testing.md:3](../architecture/testing.md) lists eight test projects as the ones that mirror the source folders. It does not name `iTerminal.Application.DevelopmentStudio.Test`, the five workload test projects, `iTerminal.Application.DevelopmentStudio.Copilot.Test` (#923), or `WorkloadTestBase` as the shared base of the workload tests.
      - Checked again on 2026-12-02: `CLAUDE.md` now names the Copilot project, but still lists four language projects; `dialogs.md` names Rust only in its own paragraph ([dialogs.md:488](../architecture/dialogs.md)).
    - **Problem:** a developer who adds a sixth language follows the four-project list, and a reader of `testing.md` does not learn where the workload tests and their fakes live. This is the same drift as finding 41, on newer pages. Principle: explicit contracts.
    - **Improvement:** add `.Rust` to both lists, say in `dialogs.md` that the .NET workload also references Core (or remove the reference with finding 76 step 1), and add the studio test projects and `WorkloadTestBase` to `testing.md`.
    - **Effort:** S.
    - **Risk of the change:** none (text only).

83. **The Domain layer's file entries choose colours and use iConsole display types** — **Medium**, kind: layering, testability.
    - **Where:**
      - [iTerminal.Domain/Model/ContentModels/EntryBase.cs:2](../../iTerminal.Domain/Model/ContentModels/EntryBase.cs) imports `iConsole.Controls` and `iConsole.Display`. `GetForegroundColor` ([`:131`](../../iTerminal.Domain/Model/ContentModels/EntryBase.cs)) and `GetBackgroundColor` ([`:167`](../../iTerminal.Domain/Model/ContentModels/EntryBase.cs)) return `Color` and take a `ColorScheme` and a `VisualState`.
      - `EntryBase` also builds its displayed strings with `UiText.Get` (`:23`, `:62`).
      - Nine Domain files import `iConsole.Controls`, `iConsole.Display`, `iConsole.Interfaces` or `iConsole.Helper`, among them `ParentEntry`, `PanelSort` and the `ContentModels` folder.
    - **Problem:** `CLAUDE.md` says Domain holds "the rules that need no I/O", and the table in [ArchitectureDefinition.cs](../../iTerminal.Architecture.Tests/ArchitectureDefinition.cs) allows Domain to use the whole of iConsole, so the check passes. A theme or colour change therefore edits the domain, and the entity tests need the rendering types. Principle: the domain does not know how it is drawn.
    - **Improvement:** move the two colour methods into a Presentation mapper (for example `EntryStyle`) that takes the entry and the colour scheme. Move the display strings that depend on the UI into that mapper too, and keep the domain methods that return plain values. Then add a namespace rule to the architecture test: no type in the Domain layer uses `iConsole.Controls` or `iConsole.Display`.
    - **Effort:** M.
    - **Risk of the change:** the panel colours must not change. A test that compares the colours of a listing before and after the move would show it.

84. **The architecture test checks whole assemblies, so two edges `CLAUDE.md` does not allow pass** — **Medium**, kind: layering, testability.
    - **Where:**
      - [iTerminal.Presentation.Widgets](../../iTerminal.Presentation.Widgets) holds 8 `using iTerminal.Presentation.Dialogs` lines. `CLAUDE.md` describes Widgets as referencing Infrastructure and Presentation only, and `ArchitectureDefinition` allows `Widgets` to depend on `Dialogs`.
      - [iTerminal.Application.DevelopmentStudio.Workloads.DotNet.csproj](../../iTerminal.Application.DevelopmentStudio.Workloads.DotNet/iTerminal.Application.DevelopmentStudio.Workloads.DotNet.csproj) references `iTerminal.Presentation`. `CLAUDE.md` says each language project references only the shared Workloads project; the Python, Java, PowerShell and Rust projects do so. The table allows `Workloads` to depend on Presentation, so the test passes.
    - **Problem:** the rules are written per layer, and the test checks types only against the layer of their assembly. An edge that `CLAUDE.md` forbids therefore passes if the table allows the layer. The Workloads-to-Infrastructure edge is recorded in `CLAUDE.md` and in the table's comment; the Widgets-to-Dialogs and `.DotNet`-to-Presentation edges are recorded nowhere.
    - **Improvement:** decide each edge. Either remove it (the `.DotNet` project can take its one Presentation type through the shared layer or a contract), or write it into `CLAUDE.md` and the table (Widgets may use Dialogs, because it opens them). Then make the table list the allowed edges per project, so a new edge is a decision in review. Add one test per rule in the Architecture section of `CLAUDE.md`, so a rule that is written down is also checked.
    - **Effort:** S for the decision and the documents; M to remove the `.DotNet` edge.
    - **Risk of the change:** none for the decision; removing the `.DotNet` edge needs the .NET workload tests to pass.

85. **Application imports two media projects whose concrete types the contracts may expose** — **Low**, kind: layering.
    - **Where:** six `using` lines in `iTerminal.Application`: four of `iTerminal.Application.Media.Audio` and two of `iTerminal.Application.Media.Speech`.
    - **Problem:** `CLAUDE.md` says Application holds "use-case contracts and pure services". If a contract in Application exposes a decoder or recorder type, every consumer of the contract also builds the media project. The test does not see this, because the media projects form the Library layer, which every layer may use.
    - **Improvement:** check which of the six lines name a type that a public Application contract exposes. Move such a type to Application (its contract) and keep the decoder in the media project. Move a service that merely uses a decoder out of Application into Infrastructure. Then forbid the concrete media types in a public Application signature with a test.
    - **Effort:** S to check; S to M to move.
    - **Risk of the change:** none if the types only move.

86. **The test namespaces still say `iTerminal.Core`, a project that no longer exists** — **Low**, kind: consistency, documentation.
    - **Where:** `namespace iTerminal.Core.Test.Dialogs;` in 70 files and `namespace iTerminal.Core.Test.Commands;` in 59 files, counted with `grep` on 2026-12-12. 32 documents mention `iTerminal.Core`. [software-architecture.md](../architecture/software-architecture.md) lists the name as known debt.
    - **Problem:** a test's namespace names a project that is gone, so a reader cannot tell which layer the test covers from its name. The names also differ from the folders, which breaks the convention in `software-architecture.md` that folder names are the namespace segments.
    - **Improvement:** rename the test namespaces to their folder path, with a script that changes each file once. Do this in the same pull request as the move in finding 38, so each test file moves only once. Then correct the documents that name the old project.
    - **Effort:** M (a large, mechanical diff).
    - **Risk of the change:** none at run time. Check that `InstantiateAllTypesTest` and the test discovery still find every test.

**What works well**

- The edges are the right ones:
  - `iTerminal.Application.Formats` → `iConsole` only ([iTerminal.Application.Formats.csproj:38](../../iTerminal.Application.Formats/iTerminal.Application.Formats.csproj));
  - `iTerminal.Application.Media.Video` → `iTerminal.Application.Formats` and `iTerminal.Application.Media.Audio`, as `CLAUDE.md` states ([iTerminal.Application.Media.Video.csproj:16](../../iTerminal.Application.Media.Video/iTerminal.Application.Media.Video.csproj) and `:17`);
  - `iTerminal.Core` → all of them;
  - `iTerminal.Presentation.Widgets` → `iTerminal.Core` only, and `iTerminal.Security` → `iConsole` only;
  - `iTerminal` reaches them through `iTerminal.Core`, and references `iTerminal.Presentation.Widgets` itself.
- Each new project says in its project file what it holds and why it is separate, and each has its own test project. For example, [iTerminal.Application.Games.csproj:9](../../iTerminal.Application.Games/iTerminal.Application.Games.csproj) says a change to a game rebuilds that project and its tests, not the whole of `iTerminal.Core`.
- The namespace is the layer: implementations in `iTerminal.Application.Formats.*` and `iConsole.Media.*`, contracts in `iConsole.*`. A layering test can be written against namespaces.
- The seams are small and owned by the consumer: `IStructuredDocumentParser`, `IExecutableDisassembler` (with "blocking file I/O: the caller runs it on a worker thread" in the type), `IVideoDecoderFactory`, `ISpeechRecognizer` and `IMicrophoneCaptureFactory`.
- The widget split was done through contracts that Core owns (`iTerminal.Core.Extensions`), not by Core learning the widgets' types, and the `InternalsVisibleTo` comment asks for the list of shared internals to stay short; it is two types.
- #788 put the WinGet decision where it can be tested (`UpdateService.KindFor` takes the registry answer as a `bool`), and `--help` returns before any service, database or terminal is touched.

**Research cross-reference**

- Design review, finding 68 (hand-painted tables): finding 19 is the architecture follow-up, so the remaining conversions do not add more copies of the hand-off.
- Profiling overview, finding 4: still does not measure the `--update` path, which builds every registration before it runs.

**Suggested order**

1. Quick wins: finding 61 steps 1 and 2, finding 69 step 1, finding 27, finding 28, finding 38 (the video fake and FEN first).
2. Finding 18 (a validated container test), after finding 61 step 1 and before finding 32.
3. Finding 20 (routing out of the converter interface): the interface part first, the 21 test files after.
4. Finding 19 (one hand-off primitive), on its own branch; convert the five #778 dialogs in the same pull request.
5. Finding 76 step 1 and finding 77 (S each); finding 76 step 2 only if the maintainer wants the namespace rename, otherwise document the namespaces.
6. Findings 83 and 84 (S for the decision and the documents; M for the colour move and the `.DotNet` edge): decide each edge in finding 84 before adding rules, then move the colours out of the domain in finding 83. Findings 85 and 86 after finding 38, so each test moves once.

## Dependencies and packages

Reviewed on 2026-12-02 (eighth pass, replacing the seventh one of 2026-11-29 at `eb72e733`), within the whole-repository pass at `4af5bc13` on `docs/architecture-review-whole-repository`, cut from `main`. 63 commits landed since `6e467c64`. None of them changed a package version, `Directory.Build.props`, `global.json`, the installer, the Linux packaging, the notice generator or a workflow. What changed in the project files:

- #923 added `iTerminal.Application.DevelopmentStudio.Copilot` and its test project, with one new package, `GitHub.Copilot.SDK` 1.0.34, and the property `CopilotSkipCliDownload` that keeps the package's build targets from downloading the Copilot CLI ([iTerminal.Application.DevelopmentStudio.Copilot.csproj:11](../../iTerminal.Application.DevelopmentStudio.Copilot/iTerminal.Application.DevelopmentStudio.Copilot.csproj)). `iTerminal.slnx` now lists 42 C# projects and the installer; with the notice generator, which is outside it, there are 43 C# project files.
- The workload projects of #908, #909 and #913, which the seventh pass already covered. Its two project-graph findings, 76 and 77, moved to "Layering and dependencies" in this pass.

Read: every `*.csproj`, the `.wixproj`, the Linux `.proj`, `Directory.Build.props`, `global.json`, `iTerminal.slnx`, `winget.yml`, `runtime-dependencies.md` (the new Copilot CLI section), the nuspec and the build targets of `GitHub.Copilot.SDK`, and every `using` of the SDK's namespaces.

Run against nuget.org, read-only: `dotnet list iTerminal.slnx package` with `--outdated`, `--outdated --include-prerelease`, `--vulnerable --include-transitive` and `--deprecated`, and `--vulnerable --include-transitive` for `iTerminal.ThirdPartyNotices`, which is not in the solution. The WiX project is skipped by restore (`NU1503`), and `Packaging.Targets` is restored only when `LinuxPackaging` is `true`, so their latest versions stay **unverified**, as does the latest stable `Serilog.Sinks.File`.

Licence check: `iTerminal/obj/project.assets.json` has the targets `net11.0` and `net11.0/linux-x64`. 97 packages under them carry runtime, native or resource files: the 96 of the seventh pass and `GitHub.Copilot.SDK`. Every nuspec was in the local cache. The Windows and macOS runtime targets were not restored here, so the Windows-only and macOS natives are **unverified**.

Not done: no build, no test run, no publish. There is still no `Directory.Packages.props`, `Directory.Build.targets`, `nuget.config` or `.github/dependabot.yml`.

**Summary**

- No package has a known vulnerability, direct or transitive, in any of the 42 projects checked or in the notice generator.
- New: the one package added since the last pass, `GitHub.Copilot.SDK`, is already deprecated on nuget.org, with `Microsoft.Copilot.SDK` named as its successor, and it ships in every release (finding 78). `imobiledevice-net` is still deprecated too (finding 4).
- Updates waiting: `Microsoft.Playwright` 1.65.2 (a patch, in four projects together), `SkiaSharp` and its Linux natives 4.159.0 (a minor), `Serilog` 4.4.1 (finding 75), and `OpenMcdf` 3.4.0, held back on purpose (finding 25). `Serilog.Sinks.File` is still a development pre-release (finding 3).
- Licences of the 97 shipped packages: 78 MIT, 6 Apache-2.0, 6 licence files, one each of MPL-2.0, LGPL-3.0-or-later, BSD-3-Clause, BSD-2-Clause and MS-PL, and two URL-only statements that `Overrides.txt` covers. No shipped package is under a strong copyleft licence. The new SDK is MIT.
- The cost of finding 5 grew again by one project: the analyzer line is now in 22 project files and the test packages in 18 to 21.

**Findings**

3. **The log sink is a development pre-release** — **Medium**, kind: dependency.
   - **Where:** [iTerminal.Core/iTerminal.Core.csproj:36](../../iTerminal.Core/iTerminal.Core.csproj) (`Serilog.Sinks.File` `8.0.0-dev-02318`, there since the first public commit `6a1069a2`). The only use is `.WriteTo.File(path)` in [iTerminal.Core/Logger/Logger.cs:33](../../iTerminal.Core/Logger/Logger.cs). `--include-prerelease` lists a newer CI build, `8.0.0-nblumhardt-02322`, and still no stable 8.x. The local package cache holds `serilog.sinks.file/7.0.0`, so a stable 7.0.0 exists. Whether it is the latest stable was not checked.
   - **Problem:** every release ships a CI build of the sink that was never published as stable. `dotnet list --outdated` cannot report a stable update for it, because the stable line is below it. The one call used exists in every stable version. Principle: shipped dependencies are stable unless a feature needs otherwise.
   - **Improvement:** reference the newest stable `Serilog.Sinks.File` (7.0.0 or a later 7.x, to be confirmed on nuget.org), together with `Serilog` 4.4.1 (finding 75).
   - **Effort:** S.
   - **Risk of the change:** this downgrades a pre-release. The build and `iTerminal.Core.Test` (the `Logger` tests) show any API gap, and NuGet reports NU1605 if another package needs the newer one.

4. **`imobiledevice-net` is deprecated and its Linux native files are never shipped; the warning that says so is silenced** — **Medium**, kind: dependency.
   - **Where:** [iTerminal.Core/iTerminal.Core.csproj:26](../../iTerminal.Core/iTerminal.Core.csproj); [Directory.Build.props:6](../../Directory.Build.props) (`NETSDK1206` suppressed for the whole solution); [iTerminal.Core/Services/IPhoneDeviceService.cs:39](../../iTerminal.Core/Services/IPhoneDeviceService.cs) (a failure to load shows no devices); [panels-and-drives.md:26](../architecture/panels-and-drives.md) (`iphone://`).
   - **Problem:** `dotnet list --deprecated` still reports the package as "Legacy" with no alternative (checked again on 2026-12-02 at `4af5bc13`). Its native files are for `win-x86`, `win-x64`, `osx-x64` and `ubuntu.16.04-x64` only. .NET 8 and later ignore the Ubuntu identifier, so the Linux packages carry no `libimobiledevice`. On Linux the `iphone://` drive can only work with a system library of a matching name. The macOS arm64 archive gets no native file either. The suppressed warning is the build's only signal of this. Whether a system library is picked up was not tried: **unverified**.
   - **Improvement:** decide the platform contract of the iPhone drive first. If it is Windows only (and macOS x64), say so in `panels-and-drives.md`, hide the drive elsewhere through `OperatingSystem` checks, and scope the `NoWarn` to `iTerminal.Core.csproj` with a comment that names the effect. If Linux matters, the replacement needs a maintained binding, which is a new dependency decision for the maintainer.
   - **Effort:** M.
   - **Risk of the change:** hiding the drive changes the drive list on Linux. The drive-selector tests in `iTerminal.Core.Test` and the Places page tests in `iTerminal.Test` show it.

29. **The WinGet workflow runs an unpinned, unverified `wingetcreate` with the publishing token** — **Medium**, kind: dependency.
   - **Where:** [.github/workflows/winget.yml:52](../../.github/workflows/winget.yml) (`Invoke-WebRequest https://aka.ms/wingetcreate/latest -OutFile wingetcreate.exe`), `:59` (run without the token) and `:82` (run with `--token $env:WINGET_PAT`, a `public_repo` token, [build-and-packaging.md:15](../architecture/build-and-packaging.md)). The actions in the workflows are pinned by major tag, not by commit. Unchanged since the sixth pass.
   - **Problem:** what runs depends on the day. A redirect chooses the binary, nothing records which version produced a submitted manifest, and nothing checks the file before it receives a token that can push to a fork and open pull requests on `microsoft/winget-pkgs`. The workflow runs only when started by hand, which limits the exposure. Principle: reproducibility, explicit contracts.
   - **Improvement:** download a fixed release from `github.com/microsoft/winget-create/releases/download/v<version>/wingetcreate.exe`, compare `Get-FileHash -Algorithm SHA256` with a hash written in the workflow, and fail the job on a mismatch. Note the version in the run summary. Pinning the actions by commit belongs with finding 6.
   - **Effort:** S.
   - **Risk of the change:** a version bump needs the hash updated in the same edit. A stale hash fails the run before anything is submitted.

5. **No Central Package Management: each version is written in up to 22 project files** — **Medium**, kind: dependency, consistency, duplication.
   - **Where:** there is no `Directory.Packages.props`.
     - `SonarAnalyzer.CSharp` 10.37.0.15768 is in 22 project files (14 at the sixth pass; the seven non-test workload projects and, since #923, the Copilot project add one each), each with the same `PrivateAssets="all"` line and comment, for example [iTerminal.Application.DevelopmentStudio.Workloads.Rust/iTerminal.Application.DevelopmentStudio.Workloads.Rust.csproj:18](../../iTerminal.Application.DevelopmentStudio.Workloads.Rust/iTerminal.Application.DevelopmentStudio.Workloads.Rust.csproj). It is the one package that every non-test project shares, so `Directory.Build.props` can hold it once with `Condition="'$(IsTestProject)' != 'true'"`.
     - `MSTest.TestFramework` 4.5.3 is in 21 project files; `MSTest.TestAdapter` 4.5.3 and `Microsoft.NET.Test.Sdk` 18.12.0 are in 20; `coverlet.collector` 10.1.1 is in 18 (six more each than at the sixth pass, from the five workload test projects and the Copilot test project); `Moq` 4.21.0 is in 6.
     - The five workload test projects also repeat the same `PropertyGroup` (`IsPackable`, `IsTestProject`, `ServerGarbageCollection`, `TieredPGO`, with the same comment), for example [iTerminal.Application.DevelopmentStudio.Workloads.Rust.Test/iTerminal.Application.DevelopmentStudio.Workloads.Rust.Test.csproj:8](../../iTerminal.Application.DevelopmentStudio.Workloads.Rust.Test/iTerminal.Application.DevelopmentStudio.Workloads.Rust.Test.csproj) to `:13`.
     - `Microsoft.Playwright` 1.65.1 is in 4 project files ([iTerminal.Core/iTerminal.Core.csproj:33](../../iTerminal.Core/iTerminal.Core.csproj), [iTerminal.Core.Test/iTerminal.Core.Test.csproj:26](../../iTerminal.Core.Test/iTerminal.Core.Test.csproj), [iTerminal.Presentation.Widgets.Test/iTerminal.Presentation.Widgets.Test.csproj:22](../../iTerminal.Presentation.Widgets.Test/iTerminal.Presentation.Widgets.Test.csproj) and [iTerminal.Application.DevelopmentStudio.Test/iTerminal.Application.DevelopmentStudio.Test.csproj:22](../../iTerminal.Application.DevelopmentStudio.Test/iTerminal.Application.DevelopmentStudio.Test.csproj)). `Microsoft.Data.Sqlite` 11.0.0 is in 2.
     - Several `Version="11.0.0"` lines cover the Microsoft packages that move with the runtime.
     - The WiX version 7.0.1 appears four times in [iTerminal.Installer/iTerminal.Installer.wixproj:20](../../iTerminal.Installer/iTerminal.Installer.wixproj), `:33`, `:34` and `:59`.
   - **Problem:** an update means editing every copy by hand, and a missed copy is silent. Each new project copies the lines again: the workload split alone added 7 analyzer lines and 20 test-package lines. The Playwright set matters most. `PlaywrightRuntimeDependency.LibraryVersion()` ([PlaywrightRuntimeDependency.cs:70](../../iTerminal.Core/Services/RuntimeDependencies/PlaywrightRuntimeDependency.cs)) installs the driver for the library version, so a test project on another version tests a driver the app never asks for. Principle: one place per decision.
   - **Copies:** 22 analyzer lines and 79 test-package lines in 43 project files. About 22 lines go with the analyzer step, and 4 to 6 lines per test project go with a test `Directory.Build.props` block. The copies have not drifted: every copy is on the same version.
   - **Improvement:**
     - Step 1 (S): move the analyzer into `Directory.Build.props`, conditioned on `IsTestProject`.
     - Step 2 (M): add `Directory.Packages.props` with `ManagePackageVersionsCentrally` and one `PackageVersion` per package, and remove the `Version` attributes from the `PackageReference` items. Keep the WiX SDK version in one MSBuild property used by both `Import` elements and the two extensions. `Packaging.Targets` can stay conditional.
     - Step 3 (S): put the test packages and the shared test properties into a `Directory.Build.props` block conditioned on `IsTestProject`, keeping `Moq` and `Playwright` per project.
   - **Effort:** M overall (about 42 project files, mechanical); S for step 1 alone.
   - **Risk of the change:** restore resolves exactly as before if the versions are copied as they are, and `dotnet list package --include-transitive` must give the same output before and after. `WorkloadTestBase` is not a test project but feeds test projects, so step 1 must leave it with the analyzer, as now. Build and run all test projects; the Windows job checks the installer.

6. **Restore has no guard rails: no lock files, no audit gate, no update automation, no source mapping** — **Medium**, kind: dependency.
   - **Where:** no `packages.lock.json`; no `NuGetAuditMode`, `NuGetAuditLevel` or `WarningsAsErrors` for `NU1901` to `NU1904` in any project file (checked again with `git grep` at `4af5bc13`); no `nuget.config`; no `.github/dependabot.yml`. The build workflows restore from the default feed ([.github/workflows/build.yml:32](../../.github/workflows/build.yml)).
   - **Problem:** today `--vulnerable --include-transitive` is clean, but nothing makes a future advisory fail a pull request: the SDK's audit only warns. Without lock files, a release build can resolve a different transitive set from the one tested. Without package source mapping, any feed added later is searched for every package. Without update automation, updates arrive by hand inside feature work, as in #880 (finding 75). Principle: explicit contracts for the build.
   - **Improvement:**
     - in `Directory.Build.props`, set `NuGetAuditMode` to `all` and turn `NU1903` and `NU1904` (high and critical) into errors;
     - add `RestorePackagesWithLockFile`, with `--locked-mode` in the workflows;
     - add a `nuget.config` with one source and `packageSourceMapping`;
     - add a Dependabot `nuget` entry (with an `ignore` rule for `OpenMcdf` 3.4.x, finding 25) and a `github-actions` entry, which would also propose commit pins for the actions (finding 29).
   - **Effort:** S for the audit and source mapping, M with lock files.
   - **Risk of the change:** lock files fail a restore when a version changes without the file, and the build workflow shows it at once. An audit error can block a release on an advisory that has no fix, so the level is the maintainer's call.

7. **Runtime downloads follow four different version policies, and two of them float** — **Medium**, kind: dependency, consistency.
   - **Where:**
     - [OllamaRuntimeDependency.cs:27](../../iTerminal.Core/Services/RuntimeDependencies/OllamaRuntimeDependency.cs) and `:75`: `Built` 0.40.4, any 0.40.x accepted, the newest offered;
     - [PowerShellRuntimeDependency.cs:24](../../iTerminal.Core/Services/RuntimeDependencies/PowerShellRuntimeDependency.cs) and `:84`: `Built` 7.7.0, any 7.x;
     - [WhisperRuntimeDependency.cs:29](../../iTerminal.Core/Services/RuntimeDependencies/WhisperRuntimeDependency.cs): pinned URL, size and SHA-256;
     - [PlaywrightRuntimeDependency.cs:70](../../iTerminal.Core/Services/RuntimeDependencies/PlaywrightRuntimeDependency.cs): the library's own version, NuGet SHA-512;
     - the package-manager tools (git, ffmpeg, yt-dlp, rar), [runtime-dependencies.md:5](../architecture/runtime-dependencies.md) to `:22`;
     - not a runtime dependency but the same policy question: the studio's SDK manager installs .NET SDKs and JDKs that the user picks, each checked against the digest its own feed lists ([runtime-dependencies.md:24](../architecture/runtime-dependencies.md)). The Rust, Python, Java and PowerShell workloads of #910 to #913 download nothing: `cargo`, `ruff`, `PSScriptAnalyzer`, `lldb-dap` and the rest are found on the machine (no install call in the `iTerminal.Application.DevelopmentStudio.Workloads*` projects, checked with `git grep`).
   - **Problem:** for Ollama and PowerShell, what a user installs depends on the day: the newest release of the line, checked only against the digest GitHub records next to the file. A release cannot say which version it was tested with, and one compromised account changes the file and its digest together (security overview, item 27). Principle: explicit contracts and reproducibility. The Playwright and Whisper policies are the sound ones.
   - **Improvement:** give `OllamaRuntimeDependency` and `PowerShellRuntimeDependency` a pinned default, installed by default: a version plus the SHA-256 of each platform asset, verified once by a real download as for Whisper. Keep "newer on the same line" as an offered update that the user accepts. Put the pins of all four downloaded dependencies in one internal `RuntimeDependencyPins` class.
   - **Effort:** M.
   - **Risk of the change:** a wrong pinned hash refuses the install; `VerifiedDownload` already deletes a mismatch. The `*RuntimeDependencyTest` classes fake the feeds and cover the line rule.

78. **The Copilot component ships a package that nuget.org already lists as deprecated, in favour of `Microsoft.Copilot.SDK`** — **Medium**, kind: dependency.
    - **Where:** [iTerminal.Application.DevelopmentStudio.Copilot.csproj:25](../../iTerminal.Application.DevelopmentStudio.Copilot/iTerminal.Application.DevelopmentStudio.Copilot.csproj) (`GitHub.Copilot.SDK` 1.0.34, added in #923 on 2026-11-30). `dotnet list --deprecated` reports it as "Legacy", with the alternative `Microsoft.Copilot.SDK >= 0.0.0`. It is shipped: `iTerminal/obj/project.assets.json` lists it with runtime files, under MIT. One file uses it, [SdkCopilotRuntime.cs:3](../../iTerminal.Application.DevelopmentStudio.Copilot/Runtime/SdkCopilotRuntime.cs) (266 lines), behind the component's own seam `ICopilotRuntime`. The project switches off the package's build-time download of the CLI (`:11`), so the CLI the user installed can be a different version from the one this SDK version pins in its build targets.
    - **Problem:** a deprecated package gets no more releases under its id, so a later advisory against it may have no patched version there, and `--outdated` will never offer the successor, because it is another id. Every release ships it from now on. The component is a week old and the SDK sits behind one interface in one file, so the move is cheapest now. Principle: shipped dependencies are maintained; one adapter per outside SDK.
    - **Improvement:**
      1. (S) Write the deprecation and its successor in an XML comment above the reference and in the Copilot section of [runtime-dependencies.md:23](../architecture/runtime-dependencies.md), so the next update pass does not miss it.
      2. (M) Move to `Microsoft.Copilot.SDK` once its API has been checked against the calls in `SdkCopilotRuntime` (the client, the session, `ProviderConfig` and the RPC events). Keep `ICopilotRuntime` unchanged, so nothing else moves. Check that the successor's build targets still honour `CopilotSkipCliDownload` (or its new name); otherwise the build starts to download a CLI.
    - **Effort:** S for step 1; M for step 2.
    - **Risk of the change:** the tests in `iTerminal.Application.DevelopmentStudio.Copilot.Test` fake `ICopilotRuntime` and do not reach the SDK, so step 2 needs a run by hand against an installed CLI, and a look at the build output for a download.
    - **unverified:** the successor's API, maturity and licence were not looked at; the deprecation record's "`>= 0.0.0`" says nothing about them.

9. **`Microsoft.FeatureManagement` is referenced and never used** — **Low**, kind: dependency.
   - **Where:** [iConsole/iConsole.csproj:17](../../iConsole/iConsole.csproj), one of only two packages `iConsole` references. The only feature flag is read as plain configuration in [iConsole.Inputs.Windows/Extensions/BuilderExtension.cs:27](../../iConsole.Inputs.Windows/Extensions/BuilderExtension.cs). No source file uses the `Microsoft.FeatureManagement` namespace, `AddFeatureManagement` or `IFeatureManager` (checked again on 2026-12-02 at `4af5bc13`: 0 files).
   - **Problem:** every consumer of `iConsole` restores and ships the package for nothing. That now includes the media projects, the game engines and every studio project. Principle: no unused dependencies.
   - **Improvement:** remove the reference. Keep the `FeatureManagement` section name in `appSettings.json`, so existing settings still apply.
   - **Effort:** S.
   - **Risk of the change:** a transitive package it brought may be needed elsewhere; the build shows a missing type. `BuilderExtensionCoverageTest` covers the flag.

75. **Package and toolset updates arrive inside feature pull requests: WiX 7 and its maintenance-fee EULA came with a studio change, and `Serilog` 4.4.1 waits** — **Low**, kind: dependency.
   - **Where:**
     - #880 (`619ece9d`, "Development studio: context hot key bar, settings dialog, Ctrl+W close") also updated `SkiaSharp`, `Svg.Skia`, `NfsSharp.Client` and `ZstdSharp.Port`, and moved the installer from WiX 5.0.2 to 7.0.1 ([iTerminal.Installer.wixproj:20](../../iTerminal.Installer/iTerminal.Installer.wixproj)). The Windows job then failed with `WIX7015` until #882 added `<AcceptEula>wix7</AcceptEula>` (`:24`). Its comment links the Open Source Maintenance Fee page, and that commit's message says the page asks for the fee to be paid before accepting.
     - `Serilog` 4.4.0 in [iTerminal.Core.csproj:35](../../iTerminal.Core/iTerminal.Core.csproj); `--outdated` still lists 4.4.1 (a patch, no advisory; 68 files use the namespace).
     - The 63 commits since 2026-11-29 changed no package version, so neither part has moved. The one package added, `GitHub.Copilot.SDK` (#923), came with the feature that uses it, which is the right place for a new dependency; finding 78 is about which package it is.
   - **Problem:** a feature pull request that also changes a shipped native library and the installer's toolset major version cannot be reverted for one reason without the other, and a red `main` from the toolset looks like a studio regression. Accepting a EULA in the build is a licence decision for the maintainer, not a build fix, and it is recorded only in a comment and a commit message. WiX is build-only and ships nothing, so this is Low. Principle: one reason per update, explicit contracts for the release.
   - **Improvement:** record the WiX decision in `build-and-packaging.md`: WiX 7 is under the OSMF EULA, whether the fee applies to this project is the maintainer's call, and who decided. Take `Serilog` 4.4.1 in its own pull request together with finding 3. From now on, one package or toolset per pull request until finding 6's Dependabot does it.
   - **Effort:** S.
   - **Risk of the change:** `Serilog` 4.4.1 is a patch; `iTerminal.Core.Test` (the `Logger` tests) covers it. The WiX part is text only.

14. **A compiler feature is switched on for every project without a note in the architecture pages** — **Low**, kind: documentation.
    - **Status:** the SDK half of this finding is done: #887 added `global.json` with `11.0.100` and `rollForward` `latestFeature`, the workflows read it, and `Tools/ensure-sdk.sh` and `.ps1` install a missing SDK.
    - **Where:** [Directory.Build.props:8](../../Directory.Build.props) (`runtime-async=on`). No page in `Documentation/architecture/` mentions it, and `build-and-packaging.md` does not mention `global.json` either (finding 41).
    - **Problem:** `runtime-async` changes how every async method runs: stack traces, profiler output, and the `Job` and `TaskManager` behaviour the threading rules rely on. A developer who reads a strange stack trace has no page that says why. Whether the current SDK still needs the switch was not checked: **unverified**.
    - **Improvement:** add one paragraph to `ui-framework.md` (threading) that says runtime async is on, why, and how to turn it off for a diagnosis, and one line to `build-and-packaging.md` on `global.json`.
    - **Effort:** S.
    - **Risk of the change:** none (text only).

15. **The packaging files and pages disagree on the default version, the licence page, arm64 and macOS** — **Low**, kind: documentation.
    - **Where:**
      - The default version: [Directory.Build.props:4](../../Directory.Build.props) (`0.0.0.0`); [iTerminal.Installer/iTerminal.Installer.wixproj:22](../../iTerminal.Installer/iTerminal.Installer.wixproj) and [iTerminal.Packaging.Linux/iTerminal.Packaging.Linux.proj:27](../../iTerminal.Packaging.Linux/iTerminal.Packaging.Linux.proj) (`1.0.0`); [build-and-packaging.md:10](../architecture/build-and-packaging.md) ("default `1.0.0`").
      - The licence: [Package.wxs:38](../../iTerminal.Installer/Package.wxs) says "the repository has no licence text", while [build-and-packaging.md:12](../architecture/build-and-packaging.md) says the `LICENSE` file is MIT.
      - arm64: [build-and-packaging.md:58](../architecture/build-and-packaging.md) says "`linux-arm64` is mapped but has not been built here", while the release workflow builds it.
      - macOS: the release workflow has published `osx-arm64` and `osx-x64` archives since #850 ([release.yml:125](../../.github/workflows/release.yml)); `build-and-packaging.md` does not name them.
    - **Problem:** one number has three defaults, two sentences are no longer true, and the page does not list one release form. Releases always pass `-p:Version`, so only local builds and readers are affected.
    - **Improvement:** keep the default in `Directory.Build.props` only, give the Linux `.proj` (not an SDK project) the same `0.0.0.0`, correct the `Package.wxs` comment and the two sentences, and add the macOS archives to `build-and-packaging.md`.
    - **Effort:** S.
    - **Risk of the change:** a local `.deb` built without `-p:Version` gets version `0.0.0.0`, which dpkg accepts.

25. **`OpenMcdf` is held at 3.3.0 for a known defect that is recorded only in commit messages** — **Low**, kind: dependency, documentation.
    - **Where:** [iTerminal.Application.Formats/iTerminal.Application.Formats.csproj:21](../../iTerminal.Application.Formats/iTerminal.Application.Formats.csproj) has no comment, while the references beside it each have one. The reason is in the message of `74982a77` (#777): 3.4.0 throws "Commit or revert the changes to a transacted storage before consolidating it" when the `.msg` and legacy Office readers dispose their read-only storage. #880's message says it again ("3.4.0 breaks MSG reading"). `dotnet list --outdated` still reports 3.4.0 as the latest.
    - **Problem:** the next update pass, by hand or by automation (finding 6), sees an outdated package and no reason not to take it. Principle: a pin says why.
    - **Improvement:** add an XML comment above the reference with the error text, the two readers, and the condition for lifting the pin: a release after 3.4.0 that disposes a read-only storage without committing, checked with the `.msg`, `.doc`, `.xls` and `.ppt` fixtures.
    - **Effort:** S.
    - **Risk of the change:** none (a comment).

40. **The notice generator is outside the solution, has no test, and a package with no licence is only a warning** — **Low**, kind: dependency.
    - **Where:**
      - `iTerminal.slnx` does not list `iTerminal.ThirdPartyNotices`, so `dotnet build iTerminal.slnx` in CI never compiles it. It is first compiled by `dotnet run` inside a publish ([ThirdPartyNotices.targets:28](../../iTerminal/Build/ThirdPartyNotices.targets)).
      - A package without a licence statement is reported with `Warn`, and the publish goes on ([iTerminal.ThirdPartyNotices/Program.cs:244](../../iTerminal.ThirdPartyNotices/Program.cs)).
      - [Overrides.txt](../../iTerminal.ThirdPartyNotices/Licenses/Overrides.txt) is keyed by package id and version, so an update of `iMobileDevice-net` or `K4os.Compression.LZ4` makes its line stop matching.
      - [build-and-packaging.md:38](../architecture/build-and-packaging.md) documents the warning.
    - **Problem:** a change that breaks the generator shows only in a release build, and a package update can ship a notice that says "not stated" for an LGPL library without failing anything. Principle: explicit contracts for the release.
    - **Improvement:** add the project to `iTerminal.slnx`, and add a `--strict` switch that makes a missing licence an error, passed by the release workflow's publish (local publishes keep the warning).
    - **Effort:** S.
    - **Risk of the change:** a release fails on a new package with no licence statement until its override line is added, which is the intent.

**Package table**

- "Used by" is the number of source files, in all projects with tests included, that have a `using` of the package's namespace (counted with `git grep` at `eb72e733`, and for the new SDK at `4af5bc13`). "native" means the package carries native files only; "build only" means a package used by the build.
- "Latest" is the latest stable version on nuget.org on 2026-12-02, from `dotnet list --outdated`, which reported updates for `Microsoft.Playwright`, `SkiaSharp` with its Linux natives, `Serilog` and `OpenMcdf`.
- "Licence" is the nuspec's statement, and `—` for a build-only or test-only package.
- "Advisories" is the result of `--vulnerable --include-transitive`.

| Package | Project | Current | Latest | Major change | Licence | Advisories | Used by (count) | Action |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Microsoft.Extensions.Hosting | iConsole | 11.0.0 | 11.0.0 | No | MIT | none | 14 | Keep (the host builder) |
| Microsoft.FeatureManagement | iConsole | 4.8.0 | 4.8.0 | No | MIT | none | 0 | Remove (finding 9) |
| HtmlAgilityPack | iTerminal.Application.Formats | 1.13.1 | 1.13.1 | No | MIT | none | 2 | Keep |
| Iced | iTerminal.Application.Formats | 1.22.0 | 1.22.0 | No | MIT | none | 1 | Keep |
| JetDatabaseReader | iTerminal.Application.Formats | 3.0.0 | 3.0.0 | No | MIT | none | 1 | Keep |
| DocumentFormat.OpenXml | iTerminal.Application.Formats | 3.5.1 | 3.5.1 | No | MIT | none | 5 | Keep |
| OpenMcdf | iTerminal.Application.Formats | 3.3.0 | 3.4.0 | No | MPL-2.0 | none | 3 | Hold, write the reason down (finding 25) |
| PdfPig | iTerminal.Application.Formats | 0.1.16 | 0.1.16 | No | Apache-2.0 | none | 1 | Keep |
| SkiaSharp | iTerminal.Application.Formats | 4.158.0 | 4.159.0 | No | MIT | none | 19 | Update with its natives in its own pull request; the decoder and image tests verify it |
| SkiaSharp.NativeAssets.Linux.NoDependencies | iTerminal.Application.Formats | 4.158.0 | 4.159.0 | No | MIT | none | native | Update together with SkiaSharp |
| Svg.Skia | iTerminal.Application.Formats | 5.2.4 | 5.2.4 | No | MIT | none | 1 | Keep |
| System.Security.Cryptography.Pkcs | iTerminal.Application.Formats | 11.0.0 | 11.0.0 | No | MIT | none | 5 | Keep |
| Tomlyn | iTerminal.Application.Formats | 2.11.1 | 2.11.1 | No | BSD-2-Clause | none | 2 | Keep |
| YamlDotNet | iTerminal.Application.Formats | 18.1.0 | 18.1.0 | No | MIT | none | 2 | Keep |
| PureHDF | iTerminal.Application.Formats | 2.2.0 | 2.2.0 | No | MIT | none | 2 | Keep; 3.0.0-beta.1 exists, watch it |
| Parquet.Net | iTerminal.Application.Formats | 6.1.0 | 6.1.0 | No | MIT | none | 3 | Keep |
| Microsoft.Data.Sqlite | iTerminal.Application.Formats, iTerminal.Core | 11.0.0 | 11.0.0 | No | MIT | none | 13 | Keep in both (the comment says why); centralize (finding 5) |
| NLayer | iTerminal.Application.Media.Audio | 3.0.1 | 3.0.1 | No | MIT | none | 1 | Keep |
| Whisper.net | iTerminal.Application.Media.Speech | 1.9.1 | 1.9.1 | No | MIT (licence file) | none | 1 | Keep |
| Whisper.net.Runtime | iTerminal.Application.Media.Speech | 1.9.1 | 1.9.1 | No | MIT | none | native | Keep |
| System.CommandLine | iTerminal.Core | 3.0.0 | 3.0.0 | No | MIT | none | 1 | Keep |
| FluentFTP | iTerminal.Core | 55.1.0 | 55.1.0 | No | MIT | none | 2 | Keep |
| NfsSharp.Client | iTerminal.Core | 1.4.0 | 1.4.0 | No | MIT | none | 2 | Keep (a small project, so watch its releases) |
| Microsoft.AspNetCore.DataProtection | iTerminal.Core | 11.0.0 | 11.0.0 | No | MIT | none | 2 | Optional drop (brought by .Extensions) |
| Microsoft.AspNetCore.DataProtection.Extensions | iTerminal.Core | 11.0.0 | 11.0.0 | No | MIT | none | 2 | Keep |
| Microsoft.EntityFrameworkCore | iTerminal.Core | 11.0.0 | 11.0.0 | No | MIT | none | 40 | Keep |
| Microsoft.EntityFrameworkCore.Sqlite | iTerminal.Core | 11.0.0 | 11.0.0 | No | MIT | none | provider of EF | Keep |
| Microsoft.Extensions.AI | iTerminal.Core | 11.0.1 | 11.0.1 | No | MIT | none | 15 | Keep |
| Microsoft.Extensions.AI.OpenAI | iTerminal.Core | 11.0.1 | 11.0.1 | No | MIT | none | with Microsoft.Extensions.AI | Keep |
| imobiledevice-net | iTerminal.Core | 1.3.17 | 1.3.17 (deprecated) | No | URL only (LGPL-2.1 by override) | none | 2 | Decide the platform contract (finding 4) |
| Microsoft.Mxc.Sdk | iTerminal.Core | 1.1.0 | 1.1.0 | No | MIT (licence file) | none | 2 | Keep |
| Microsoft.Playwright | iTerminal.Core | 1.65.1 | 1.65.2 | No | MIT | none | 2 | Update all four references in one pull request; each update makes every user download the driver again (finding 12) |
| MonoTorrent | iTerminal.Core | 3.0.2 | 3.0.2 | No | MIT (licence file) | none | 1 | Keep |
| Serilog | iTerminal.Core | 4.4.0 | 4.4.1 | No | Apache-2.0 | none | 68 | Update with finding 3 (finding 75) |
| Serilog.Sinks.File | iTerminal.Core | 8.0.0-dev-02318 | stable 7.0.0 or later (unverified) | Yes (to stable) | Apache-2.0 | none | 1 | Move to stable (finding 3) |
| SharpZipLib | iTerminal.Core | 1.4.2 | 1.4.2 | No | MIT | none | 10 | Keep |
| SMBLibrary | iTerminal.Core | 1.5.8.1 | 1.5.8.1 | No | LGPL-3.0-or-later | none | 2 | Keep; notice shipped since #789 |
| SSH.NET | iTerminal.Core | 2026.0.1 | 2026.0.1 | No | MIT | none | 1 | Keep |
| ZstdSharp.Port | iTerminal.Core | 0.9.1 | 0.9.1 | No | MIT | none | 3 | Keep |
| GitHub.Copilot.SDK | iTerminal.Application.DevelopmentStudio.Copilot | 1.0.34 | 1.0.34 (deprecated) | Yes (another id: Microsoft.Copilot.SDK) | MIT | none | 1 | Record the deprecation, then move (finding 78) |
| Packaging.Targets | iTerminal (Linux packaging only) | 0.1.232 | unverified | Unknown | — | not checked | build only | Check by hand |
| WixToolset.Sdk, .UI.wixext, .Util.wixext | iTerminal.Installer | 7.0.1 | unverified | Yes (5 to 7, in #880) | — | not checked | build only | Record the EULA decision (finding 75); one version property (finding 5) |
| SonarAnalyzer.CSharp | 22 non-test project files | 10.37.0.15768 | 10.37.0.15768 | No | — | none | build only | Keep; one line in `Directory.Build.props` (finding 5) |
| MSTest.TestFramework | 21 project files | 4.5.3 | 4.5.3 | No | — | none | all tests | Keep; centralize (finding 5) |
| MSTest.TestAdapter | 20 test projects | 4.5.3 | 4.5.3 | No | — | none | all tests | Keep; centralize (finding 5) |
| Microsoft.NET.Test.Sdk | 20 test projects | 18.12.0 | 18.12.0 | No | — | none | all tests | Keep; centralize (finding 5) |
| coverlet.collector | 18 test projects | 10.1.1 | 10.1.1 | No | — | none | coverage | Keep |
| Moq | 6 test projects | 4.21.0 | 4.21.0 | No | — | none | 558 | Keep |
| ZXing.Net | iConsole.Test | 0.16.11 | 0.16.11 | No | — | none | 1 | Keep |
| Reqnroll.MSTest | iTerminal.Specifications.Test | 3.3.4 | 3.3.4 | No | — | none | 76 | Keep |
| Microsoft.Playwright | iTerminal.Core.Test, iTerminal.Presentation.Widgets.Test, iTerminal.Application.DevelopmentStudio.Test | 1.65.1 | 1.65.2 | No | — | none | test helper | Same version as Core, in the same pull request (finding 5) |

Which check found what:

- The vulnerability check found no advisory for any package.
- The deprecation check named `GitHub.Copilot.SDK` (finding 78) and `imobiledevice-net` (finding 4).
- The outdated check named `Microsoft.Playwright`, `SkiaSharp` with its Linux natives, `Serilog` and `OpenMcdf`. With `--include-prerelease` it also listed pre-releases of `Parquet.Net`, `PdfPig`, `PureHDF`, `Whisper.net`, `MonoTorrent` and `Serilog.Sinks.File`. None of them is a reason to move.
- The licence check found the LGPL, MPL-2.0 and URL-only statements in the table and the summary, and MIT for the new SDK. `imobiledevice-net` was named by both the deprecation check and the licence check (URL only).
- The WiX EULA was found by reading the project file, not by a check.

**What works well**

- The Copilot project keeps the SDK's build-time CLI download off with one property and says why in the project file, and the package's `build` assets do not flow to the projects that reference the component (NuGet's default `PrivateAssets` for `build`), so only that one project needed the switch. `runtime-dependencies.md` gained a Copilot CLI section in the same change.
- The one package added in this period came with the feature that uses it, behind a seam of the feature's own (`ICopilotRuntime`), in one file.
- Since #789 every installable form carries `THIRD-PARTY-NOTICES.txt` and `LICENSE.txt`, generated per runtime from `project.assets.json` and the nuspecs, with hand-checked overrides that name their source; the new MIT package needs no override.
- `global.json` and the workflows agree on the SDK, and a missing SDK has a script that installs it (#887).
- The Playwright references are on one version (1.65.1 in all four projects), so the driver the tests use is the one the app installs. The library is shipped and its 130 MB driver is not ([iTerminal.Core/iTerminal.Core.csproj:28](../../iTerminal.Core/iTerminal.Core.csproj)).
- The Whisper model is pinned by commit URL, size and SHA-256 and written through `VerifiedDownload`, and every GitHub download refuses an asset without a published digest ([GitHubReleaseFeed.cs:46](../../iTerminal.Core/Services/RuntimeDependencies/GitHubReleaseFeed.cs)).
- Each native-heavy package has one owner, and each project file says why: `iTerminal.Application.Formats` for SkiaSharp and the format libraries, `iTerminal.Application.Media.Speech` for Whisper, `iTerminal.Application.Media.Audio` for NLayer.
- Every one of the 43 C# project files targets `net11.0`, and the Microsoft packages that move with the runtime are on 11.0.0 or its first patch. The NuGet audit is not silenced anywhere (no `NuGetAuditMode`, `NuGetAuditLevel` or `NoWarn` for `NU1901` to `NU1904`).

**Research cross-reference**

- Security overview, item 27 (TUF signed metadata for self-update): confirmed, and finding 7 extends the same weakness to the Ollama and PowerShell downloads.
- Security overview, "security-tools 3.6" (OSV package check): finding 6 is the same check for iTerminal's own build; it would also have flagged finding 78's deprecation on the pull request that added the package.
- Dev-features overview: the Copilot chat of #923 is the studio's AI agent; finding 78 is about the package under it, not the feature.
- No research document covers the release workflows; findings 29, 40 and 75 are the items on that pipeline.

**Suggested order**

1. Quick wins, no dependencies: finding 78 step 1; findings 9, 25, 29, 40, 14 and 15; findings 3 and 75 together (the log packages), and the WiX note of finding 75; the `Microsoft.Playwright` 1.65.2 and `SkiaSharp` 4.159.0 updates, each in its own pull request.
2. Finding 78 step 2 (the successor SDK), after its API is checked.
3. Finding 5 step 1 (the analyzer line in `Directory.Build.props`), then steps 2 and 3 (Central Package Management and the shared test block), then finding 6 (audit, lock files, source mapping, Dependabot with the `OpenMcdf` ignore).
4. Finding 4 (the iPhone drive's platform contract) and finding 7 (pinned runtime downloads), which need a decision from the maintainer first.

## Duplication and refactoring

Reviewed on 2026-11-22, scope "Duplication and refactoring" (asked for by name), on branch `feature/ai-panel-tools-more-operations` at commit `cf844281`. No review branch was cut, because the branch is not `main`. Re-checked on 2026-11-24 in the whole-repository pass at `c5c693b3`: every open finding below still holds, and its file and line references were moved to that commit (files that #822 moved now point into `iTerminal.Presentation.Widgets`). Two findings gained copies in this pass (42: the `PATH` updates; 43: the command-line fallback), finding 44 lost two unused copies (#840), and finding 45 has a better target since #835 (`FormPanel`). Re-checked on 2026-11-29 at `6e467c64` in the whole-repository pass: the open findings still hold, finding 48 gained a seventh copy in the studio, and findings 66, 70, 71 and 73 were added (the studio's dialog, its two runners and two transports, and the test settings fakes). Re-checked on 2026-12-02 at `4af5bc13` in the whole-repository pass: the open findings still hold. Findings 44 and 48 each gained a copy that earlier counts missed (the recipe manager's `Put`, Ollama's PATH scan), finding 66 was measured again (the studio dialog grew from 4 267 to 5 088 lines), and the links of findings 48, 70 and 71 were moved to the files' new places in the shared workload layer. New copies of this period are reported in their own scopes: the two pseudo-terminal back ends in finding 79 ("Threading and state"). The five language workloads were compared and hold no copy worth a finding (2 236 lines in all, each toolchain written against `IDevelopmentToolchain`).

Read: `CLAUDE.md`; `ui-framework.md`, `runtime-dependencies.md` and `testing.md`; the design-features, profiling and security overviews and the earlier sections of this document. In the source: the runtime-dependency classes, `SystemPackageInstallPlan`, `ExternalProcessRunner` and `IExternalProcessRunner`, `GitService`, `PackageManagerProcess` and `DefenderScanService`; the dialogs that hand-paint their rows (Contacts, Environment Variables, Online Radio, To-Do, Calendar, Mail, Password Manager, Remote Connections, Workspaces, Access Control, Print, Scanner, Streams, Torrents); `SplitPaneDialog`; `TextWidth`, `StringHelper`, `FileSizeHelper`, `TextEncodings`, `ProgressGroup`, `StreamCopyHelper` and `UrlPath`; `WeatherJob` and `OpenMeteoForecastProvider`; the settings-backed JSON stores; the stream-copy loops of the drive services; and the new AI panel tools.

Method: candidate blocks were found with `grep` on a distinctive line, the bodies were cut out with `awk` and compared by hash and `diff`, and the helpers that already exist were searched for by name and by job. Not done: no build, no test run, no run-time check. `dotnet list package` was not run, because no finding in this scope rests on a package. The `.claude/worktrees` folder holds copies of the source and was left out of every count.

**Summary**

- The strongest findings are drifted copies, where one copy has the fix and the others do not:
  - git and yt-dlp do not accept WinGet's "already installed" answer that ffmpeg and rar accept (finding 42);
  - `GitService` decodes git's output in the console code page, while the shared runner reads UTF-8 (finding 43);
  - the F3 viewer, the file comparison and the document index decode the same file differently (finding 46).
- In most cases the helper already exists and the copies do not use it: `TextWidth.Fit`, `ProgressGroup.FormatDuration`, `StreamCopyHelper`, `SystemPackageInstallPlan`, `IExternalProcessRunner`, `UrlPath.Child`. The cheapest fixes point copies at the helper that is already there.
- The largest families are hand-copied dialogs: 14 copies of the same 14-line `Put` (finding 44), and three record-manager dialogs written three times (finding 45).
- New on 2026-11-29, in the Development studio: two process runners (finding 70) and two JSON-RPC transports (finding 71) one copy apart with drift, and one dialog class that holds the whole studio (finding 66). In the tests, 15 settings fakes, of which the shared one ignores stored booleans (finding 73).
- No finding in this section is High. None loses data, and each refactoring can be done one behaviour-preserving step at a time; the run lifecycle copied five times in the studio, which does race, is finding 67 in "Threading and state".
- Strong parts: the remote content models, the cloud services and the split-pane dialogs each share one base class. The AI panel tools added on this branch reuse the properties, checksum and search services instead of copying them.

**Findings**

42. **ffmpeg, git and yt-dlp are hand copies of `SystemToolRuntimeDependency`, and git and yt-dlp lost the WinGet "already installed" rule** — **Medium**, kind: duplication, consistency.
    - **Where:**
      - The base, used only by rar and unrar: [SystemToolRuntimeDependency.cs:14](../../iTerminal.Core/Services/RuntimeDependencies/SystemToolRuntimeDependency.cs). Its comment calls it "the same contract as `FfmpegRuntimeDependency` for one program", but it hard-codes RAR: version 5 at `:72` and `:74`, `https://www.rarlab.com/` at `:115`.
      - The copies: [FfmpegRuntimeDependency.cs:19](../../iTerminal.Core/Services/RuntimeDependencies/FfmpegRuntimeDependency.cs), [GitRuntimeDependency.cs:14](../../iTerminal.Core/Services/RuntimeDependencies/GitRuntimeDependency.cs) and [YtDlpRuntimeDependency.cs:16](../../iTerminal.Presentation.Widgets/Services/RuntimeDependencies/YtDlpRuntimeDependency.cs). Each repeats the cache tuple, `InstalledVersion`, `InstallAsync`, `Activate`, `Invalidate`, `ListVersionsAsync`, `FindTool` and `SafeWriteTime`. The `InstalledVersion` bodies differ only in a variable name. `SafeWriteTime` is byte-identical in these four files and in [PowerShellRuntimeDependency.cs:405](../../iTerminal.Core/Services/RuntimeDependencies/PowerShellRuntimeDependency.cs).
      - The drift: [SystemToolRuntimeDependency.cs:119](../../iTerminal.Core/Services/RuntimeDependencies/SystemToolRuntimeDependency.cs) and [FfmpegRuntimeDependency.cs:132](../../iTerminal.Core/Services/RuntimeDependencies/FfmpegRuntimeDependency.cs) treat WinGet's "no applicable update" and "already installed" exit codes (`:151`) as success. [GitRuntimeDependency.cs:116](../../iTerminal.Core/Services/RuntimeDependencies/GitRuntimeDependency.cs) and [YtDlpRuntimeDependency.cs:128](../../iTerminal.Presentation.Widgets/Services/RuntimeDependencies/YtDlpRuntimeDependency.cs) test `exitCode != 0` only. yt-dlp's messages are also English-only (`:124`, `:126`), while the other three use the `Dep.NoPackageManager` and `Dep.InstallingWith` keys.
      - `GitInstallPlan` ([GitRuntimeDependency.cs:280](../../iTerminal.Core/Services/RuntimeDependencies/GitRuntimeDependency.cs) to `:343`) is a line-for-line copy of [SystemPackageInstallPlan.cs:19](../../iTerminal.Core/Services/RuntimeDependencies/SystemPackageInstallPlan.cs), with "git" written in where the general one takes `SystemPackageNames`.
      - Added in this pass (2026-11-24): `Activate` in five of these classes prepends the tool's folder to the process-wide `PATH` with an unguarded read-modify-write ([SystemToolRuntimeDependency.cs:145](../../iTerminal.Core/Services/RuntimeDependencies/SystemToolRuntimeDependency.cs), [GitRuntimeDependency.cs:145](../../iTerminal.Core/Services/RuntimeDependencies/GitRuntimeDependency.cs), [FfmpegRuntimeDependency.cs:172](../../iTerminal.Core/Services/RuntimeDependencies/FfmpegRuntimeDependency.cs), [PowerShellRuntimeDependency.cs:392](../../iTerminal.Core/Services/RuntimeDependencies/PowerShellRuntimeDependency.cs) and [YtDlpRuntimeDependency.cs:154](../../iTerminal.Presentation.Widgets/Services/RuntimeDependencies/YtDlpRuntimeDependency.cs)). Two installs that finish together can drop one folder; one shared `ToolPath.Prepend(string folder)` under a lock, in the base class of step 2, removes the race with the copies.
      - yt-dlp moved to `iTerminal.Presentation.Widgets` in #822 and reaches `PackageManagerProcess` through `InternalsVisibleTo` ([AssemblyInfo.cs:4](../../iTerminal.Core/AssemblyInfo.cs)). A shared base in `iTerminal.Core` is visible to it the same way.
    - **Problem:** on Windows, Tools > Runtime Dependencies reports a failed install of git or yt-dlp when WinGet answers that the package is already installed. ffmpeg and rar report success in the same case. The fix exists in the base class, but the copies never received it. The next system tool will copy whichever class its author opens first. Principle: one solution per problem (DRY), consistency. The failure is **unverified** at run time; it is read from the exit-code checks.
    - **Improvement:** two steps.
      1. (S) Delete `GitInstallPlan` and use `SystemPackageInstallPlan.For(GitPackageNames, …)`, with `new SystemPackageNames("Git.Git", "git", "git", "git", "git", "git", "git")`. Add the WinGet exit-code check to git and yt-dlp, and the two localized keys to yt-dlp.
      2. (M) Turn the RAR constants of the base into data and derive the three classes from it:

         ```csharp
         internal sealed record SystemToolSpec(
             string Id, string Name, string PurposeKey, string PurposeFallback,
             string UnixTool, string WindowsTool, IReadOnlyList<string> AlsoRequired, // ffprobe
             SystemPackageNames Packages, string DownloadPage, Version Minimum,
             IReadOnlyList<string> VersionArguments, Func<string, string?> ParseVersion);

         public abstract class SystemToolRuntimeDependency(SystemToolSpec spec, /* the existing seams */) : IRuntimeDependency
         ```

         The base becomes `public abstract`, because `public sealed` subclasses cannot derive from an `internal` base. No caller outside `iTerminal.Core` uses these classes, and `InstantiateAllTypesTest` skips abstract types ([InstantiateAllTypesTest.cs:62](../../iTerminal.Core.Test/Generated/InstantiateAllTypesTest.cs)). Move `FindOnPath` out of the git class as part of finding 48.
    - **Copies:** 4 classes (3 copies of the base), 1 copied plan record; about 300 lines would go (63 lines of `GitInstallPlan` and about 80 per class). Drifted: yes (exit codes, localization).
    - **Effort:** S for step 1, M for step 2.
    - **Risk of the change:** a changed install plan or exit-code rule. `GitRuntimeDependencyTest` (it asserts on `GitInstallPlan`, which moves to `SystemPackageInstallPlan`), `FfmpegRuntimeDependencyTest`, `YtDlpRuntimeDependencyTest`, `RarRuntimeDependencyTest` and `RuntimeDependencyServiceTest` cover each class through the existing constructor seams.

43. **Nine hand-written process runs beside `IExternalProcessRunner` differ on UTF-8, standard input and cancellation** — **Medium**, kind: duplication, consistency, testability.
    - **Where:**
      - The shared runner: [ExternalProcessRunner.cs:12](../../iTerminal.Core/Services/Processes/ExternalProcessRunner.cs). It drains both pipes, reads UTF-8 (`:143`), kills the process tree on its 30 s timeout, and rethrows when the caller cancels (`:66`). It is injected in 30 files.
      - [GitService.cs:462](../../iTerminal.Core/Services/Git/GitService.cs) (the Git client dialog) is the same method again, down to `GIT_TERMINAL_PROMPT` (`:480`) and the 30 s timeout. It sets no output encoding, and it returns "git command timed out" when the caller cancels (`:499` to `:504`). The git drive beside it uses the shared runner. Because `GitService` builds its process itself, its 13 tests need a real git (`GitServiceTest`).
      - [PackageManagerProcess.cs:23](../../iTerminal.Core/Services/PackageManager/PackageManagerProcess.cs): the same again with a timeout parameter, and the same "timed out" answer for a cancellation (`:53` to `:58`). It has 7 callers (apt, WinGet, yt-dlp).
      - Five version probes with a 5 s timeout: [GitRuntimeDependency.cs:225](../../iTerminal.Core/Services/RuntimeDependencies/GitRuntimeDependency.cs), [FfmpegRuntimeDependency.cs:255](../../iTerminal.Core/Services/RuntimeDependencies/FfmpegRuntimeDependency.cs), [SystemToolRuntimeDependency.cs:206](../../iTerminal.Core/Services/RuntimeDependencies/SystemToolRuntimeDependency.cs), [PowerShellRuntimeDependency.cs:329](../../iTerminal.Core/Services/RuntimeDependencies/PowerShellRuntimeDependency.cs), and [OllamaRuntimeDependency.cs:257](../../iTerminal.Core/Services/RuntimeDependencies/OllamaRuntimeDependency.cs), which blocks in `WaitForExit(3000)` with no token. The git and ffmpeg probes redirect standard error but never read it.
      - [DefenderScanService.cs:55](../../iTerminal.Core/Services/Defender/DefenderScanService.cs): the same capture without a timeout.
      - Added in this pass (2026-11-24): `RunTerminalCommandAsync`, the command-line fallback used when no shell session is available (called from [ExecuteCommandTask.cs:85](../../iTerminal.Core/Tasks/ExecuteCommandTask.cs)), in [ContentModelFileSystem.cs:458](../../iTerminal.Core/Model/ContentModels/ContentModelFileSystem.cs). It is synchronous behind an `async` name, calls `WaitForExit()` with no timeout or token (`:507`) and reads standard output and standard error only after the exit (`:510` and `:511`), and redirects standard input without closing it (`:498`). It starts `powershell` for a `.ps1` on Linux (`:478`), where the drive actions look for `pwsh` ([DriveActionsService.cs:342](../../iTerminal.Core/Services/Drives/DriveActionsService.cs)).
    - **Problem:** each copy settles the same questions differently.
      - Encoding: on Windows, a non-ASCII commit message or author shown by the Git client is decoded in the console code page, because nothing in the app sets the console to UTF-8.
      - Cancellation: closing the Git client or the package manager mid-command is reported as a timeout.
      - Standard input: the probes redirect it and close it, so a tool that waits for input ends. The shared runner does not redirect it unless a writer is given (`:140`), so its child inherits the terminal that the TUI is reading.

            - Deadlock: the command-line fallback waits for the exit before it drains the pipes, so a command that writes more than the pipe buffer (64 KB on Linux) blocks for ever, and nothing can cancel it.

      Which copy a caller gets decides its behaviour. Principle: one solution per problem; testability seams. The mis-decoding, the inherited input and the fallback's hang are **unverified** at run time.
    - **Improvement:** the shared runner is the right copy, except on standard input, where the probes are right. Three steps:
      1. (S) In `ExternalProcessRunner.Start`, always redirect standard input and close it when no writer is given. Add an options overload with a default body, so the two test fakes (`FakeProcessRunner`, and the one in `PrintServiceTest`) keep compiling:

         ```csharp
         public sealed record ProcessRunOptions(
             string? WorkingDirectory = null,
             TimeSpan? Timeout = null,                              // null: ExternalProcessRunner.Timeout
             IReadOnlyDictionary<string, string>? Environment = null);

         // IExternalProcessRunner (new)
         Task<ProcessOutput> RunAsync(string fileName, IReadOnlyList<string> arguments, ProcessRunOptions options, CancellationToken cancellationToken = default)
             => RunAsync(fileName, arguments, options.WorkingDirectory, cancellationToken);
         ```

      2. (M) `GitService(IExternalProcessRunner runner)`: there are 14 `new GitService()` calls in the tests, and the registration resolves the runner already. `PackageManagerProcess.RunCaptureAsync` becomes a call to the runner with `Timeout = timeout`.
      3. (S) One `internal static Task<string?> ToolVersionProbe.ReadAsync(IExternalProcessRunner runner, string path, IReadOnlyList<string> arguments, TimeSpan timeout, Func<string, string?> parse)` for the five probes. It also removes the blocking Ollama wait.
    - **Copies:** 9 (GitService, PackageManagerProcess, five probes, Defender, the command-line fallback) in 9 files; about 340 lines would go. Drifted: yes (encoding, cancellation, stdin, stderr drained or not, output read before or after the exit). The fallback in `ContentModelFileSystem` is the most urgent copy: step 4 (S) makes it a call to the runner with the token of `ExecuteCommandTask` (`BackgroundTask.CancellationToken`) and no timeout.
    - **Effort:** M in total.
    - **Risk of the change:** the Git client's output changes from the console code page to UTF-8, which is what git writes. A tool that relied on reading the terminal (none was found among the runner's callers) would see end of input. `GitServiceTest` keeps its real-git tests and gains fakes. `GitDriveServiceTest`, `DockerDriveServiceTest`, the package-manager tests and the `*RuntimeDependencyTest` classes (which inject `readVersion`) cover the callers.

44. **Fifteen dialogs carry the same private `Put`, and about 24 private clip helpers sit beside `TextWidth.Fit`** — **Medium**, kind: duplication, consistency.
    - **Where:**
      - `private void Put(IBuffer buffer, int x, int y, int width, string text, Color foreground, Color background)`, which writes one row inside the border. Compared by hash, four variants:
        - byte-identical in 9 dialogs (the ninth, [RecipeManagerDialog.cs:497](../../iTerminal.Core/Dialogs/Recipes/RecipeManagerDialog.cs), was there at `6e467c64` and missed by the earlier counts; found on 2026-12-02): [AccessControlDialog.cs:920](../../iTerminal.Core/Dialogs/AccessControlDialog.cs), [ContactManagerDialog.cs:647](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs), [EnvironmentVariablesDialog.cs:1105](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs), [MailDialog.cs:1144](../../iTerminal.Core/Dialogs/Mail/MailDialog.cs), [PasswordManagerDialog.cs:648](../../iTerminal.Core/Dialogs/PasswordManager/PasswordManagerDialog.cs), [OnlineRadioDialog.cs:870](../../iTerminal.Presentation.Widgets/Dialogs/Radio/OnlineRadioDialog.cs), [RemoteConnectionManagerDialog.cs:822](../../iTerminal.Core/Dialogs/Remote/RemoteConnectionManagerDialog.cs) and [ToDoListDialog.cs:670](../../iTerminal.Core/Dialogs/ToDo/ToDoListDialog.cs);
        - the same with `string` for `var` in 3: [PrintDialog.cs:626](../../iTerminal.Core/Dialogs/PrintDialog.cs), [ScannerDialog.cs:775](../../iTerminal.Core/Dialogs/Scanning/ScannerDialog.cs) and [StreamsDialog.cs:691](../../iTerminal.Core/Dialogs/StreamsDialog.cs);
        - with an ellipsis in 2: [WorkspaceManagerDialog.cs:751](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) and [TorrentManagerDialog.cs:706](../../iTerminal.Core/Dialogs/Torrents/TorrentManagerDialog.cs);
        - with a row-bounds check in 1: [CalendarDialog.cs:602](../../iTerminal.Core/Dialogs/Calendar/CalendarDialog.cs) ("a row below the inner area would be drawn on the bottom border").

        All 15 cut by `string.Length`, not by columns.
      - The column-aware helper already exists: [TextWidth.cs:95](../../iConsole/Display/TextWidth.cs) (`Fit`). It is called 4 times. Its sibling for the split-pane dialogs is [SplitPaneDialog.cs:73](../../iTerminal.Core/Dialogs/SplitPaneDialog.cs) (`WriteLine`).
      - Private clip helpers, one or two lines each:
        - `Clip` in 6 dialogs, for example [MailDialog.cs:1159](../../iTerminal.Core/Dialogs/Mail/MailDialog.cs). The two copies in `TorrentManagerDialog` and `StreamsDialog` that had no caller were removed in #840.
        - `Ellipsize` in 4 places, among them [Toast.cs:79](../../iConsole/Controls/Toast.cs) and [SplitPaneDialog.cs:71](../../iTerminal.Core/Dialogs/SplitPaneDialog.cs). Mail and Remote Connections each hold both a `Clip` and an `Ellipsize` that differ.
        - `Fit` in 13 places, for example [ComboBox.cs:295](../../iConsole/Controls/ComboBox.cs), [PopupListView.cs:201](../../iConsole/Controls/PopupListView.cs) and [ImageFileViewerDialog.cs:603](../../iTerminal.Core/Dialogs/Video/ImageFileViewerDialog.cs).
    - **Problem:** each dialog decides again how a row is cut, padded and kept off the border. The fixes so far landed in one copy each: the bounds check in Calendar, the ellipsis in Workspaces and Torrents. A row with CJK text or emoji is cut by characters, so it overflows its column in every one of these dialogs (design review, finding 4). Principle: DRY, consistency with the framework (the column-aware primitive is in `iConsole` and unused).
    - **Improvement:** two additive members in `iConsole`, then one dialog per commit:

      ```csharp
      // iConsole/Display/TextWidth.cs (new)
      public static string Ellipsize(string? text, int columns);   // Fit, with "…" in the last column when cut

      // iConsole/Dialogs/Dialog.cs (new, protected)
      /// <summary>One row inside the border at (x, y) of the inner area, cut or padded to width columns;
      /// a row outside the inner area is not drawn.</summary>
      protected void WriteInnerRow(IBuffer buffer, int x, int y, int width, string? text, Color foreground, Color background, bool ellipsis = false);
      ```

      Each of the 14 `Put` bodies becomes a call to `WriteInnerRow`; `Clip` and `Ellipsize` become `TextWidth.Ellipsize`. Both new members are additive. A dialog outside the solution that already has a member of that name gets a hiding warning, not a break (the `dotnet-breaking-changes` concern), so a distinct name is used rather than `Put`.
    - **Copies:** 14 `Put` copies (about 196 lines, down to 14 calls) and about 24 clip helpers in 22 files (two unused copies went in #840). One of the 14 copies, in `OnlineRadioDialog`, is now in `iTerminal.Presentation.Widgets`, so the shared member belongs in `iConsole`'s `Dialog`, which both projects see. Drifted: yes (bounds check, ellipsis).
    - **Effort:** M (S for the two members; S per dialog).
    - **Risk of the change:** a row that was drawn on the border is no longer drawn, and a wide character now takes two columns. The `ScreenBuffer` tests of each dialog (`ContactManagerDialogTest`, `MailDialogTest`, `TorrentManagerDialogTest`, `CalendarDialogTest` and the others) compare the drawn text, and the end-to-end `DialogsTest` opens each dialog.

45. **The contact manager, the environment-variable editor and the radio station list are one dialog written three times** — **Medium**, kind: duplication.
    - **Where:**
      - The same `private enum Mode { Browse, Form, Filter, ConfirmDelete }`: [ContactManagerDialog.cs:53](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs), [EnvironmentVariablesDialog.cs:67](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and [OnlineRadioDialog.cs:47](../../iTerminal.Presentation.Widgets/Dialogs/Radio/OnlineRadioDialog.cs).
      - The same delete question: `case Mode.ConfirmDelete` at `ContactManagerDialog.cs:130`, `EnvironmentVariablesDialog.cs:298` and `OnlineRadioDialog.cs:152`.
      - The same filter editor, 53 to 57 lines (`HandleFilterKey` at `:306`, `:508` and `:351` of the same three files).
      - The same form editor, 72 to 73 lines (`HandleFormKey` at `:231`, `:417` and `:276`). The contact and radio copies are identical; the environment-variable copy adds a locked name field.
      - The same `Fit` and `Put` (finding 44).
    - **Drift:** the environment-variable filter caps typed text at a literal `200` ([EnvironmentVariablesDialog.cs:568](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs)), not at its `MaxFieldLength` of 4 000. Its paste has no cap at all (`:537`). The contact and radio copies cap both with `MaxFieldLength` (`ContactManagerDialog.cs:320` and `:352`, `OnlineRadioDialog.cs:365` and `:397`). The radio dialog moved to `iTerminal.Presentation.Widgets` in #822, so the three copies are now in two projects.
    - **Problem:** a change to how a field edits (a new key, Ctrl+Left, wide characters, an undo) is made three times or drifts, as the paste cap already has. The same y/n delete question is hand-written in To-Do ([ToDoListDialog.cs:222](../../iTerminal.Core/Dialogs/ToDo/ToDoListDialog.cs)) and Calendar ([CalendarDialog.cs:172](../../iTerminal.Core/Dialogs/Calendar/CalendarDialog.cs)) too. Principle: DRY. This is the code side of design review finding 68 and of the Tui comparison item 72 ("form bound to a model").
    - **Improvement:** since #835 the target exists in the code. The remote connection manager's edit form is a `FormPanel` of `TextBox` fields ([RemoteConnectionManagerDialog.cs:119](../../iTerminal.Core/Dialogs/Remote/RemoteConnectionManagerDialog.cs)), so the text editing, paste and caps are the `TextBox`'s. Do the same in the three dialogs, one per pull request, starting with the environment-variable editor (the copy that drifted): the form becomes a `FormPanel`, the filter a single `TextBox` with `MaxLength`, and `HandleFormKey` and `HandleFilterKey` go. This revises the step the pass of 2026-11-22 proposed. The line editor below is the fallback only if a dialog cannot host child controls:

      ```csharp
      // iTerminal.Core/Controls/InlineTextField.cs (uses PasteHelper, which is in iTerminal.Core)
      internal sealed class InlineTextField(int maxLength)
      {
          public string Text { get; set; }
          public bool IsLocked { get; set; }
          /// <summary>Backspace, Ctrl+W, Ctrl+U, paste and printable keys; true when the key was used.</summary>
          public bool HandleKey(KeyEvent keyEvent, Action changed);
      }
      ```

      `HandleFilterKey` keeps only Enter and Esc, and `HandleFormKey` keeps only field navigation and saving. A `RecordListDialog<TRecord>` base for the four modes is a second, separate decision; do it only if a fourth dialog of this shape appears.
    - **Copies:** 3 dialogs; about 250 lines would go (the two key handlers). Drifted: yes (paste and typing caps).
    - **Effort:** M.
    - **Risk of the change:** a key that one dialog handled differently changes, and the focus moves into child controls, so the `Dialog` Esc rule and the footer hints must follow (#835 shows how). `ContactManagerDialogTest`, `EnvironmentVariablesDialogTest` and `OnlineRadioDialogTest` (now in `iTerminal.Presentation.Widgets.Test`), and the end-to-end `EnvVarsFooterTest`, type into the fields.

46. **Three decoders and three binary checks for "text of unknown encoding" give three different answers** — **Medium**, kind: duplication, consistency.
    - **Where:**
      - Decoding:
        - [TextEncodings.cs:127](../../iConsole/Helper/TextEncodings.cs) reads the byte-order mark, then UTF-8, then the system's ANSI code page (`:160`). The F3 viewer, the CSV, Markdown and HAR viewers and the format readers use it (10 callers).
        - [PlainTextExtractor.cs:66](../../iTerminal.Core/Documents/Extractors/PlainTextExtractor.cs), for the document index, falls back to Latin-1 instead (`:89`).
        - [FileDiffDialog.cs:255](../../iTerminal.Core/Dialogs/FileDiffDialog.cs), for file comparison, also falls back to Latin-1 (`:275`).
      - Binary checks:
        - [FileDiffDialog.cs:246](../../iTerminal.Core/Dialogs/FileDiffDialog.cs) looks for a NUL in 8 192 bytes;
        - [FilePreviewService.cs:332](../../iTerminal.Core/Services/Preview/FilePreviewService.cs) looks for a NUL or more than a tenth control characters in 8 000 bytes;
        - [FileSearch.cs:332](../../iTerminal.Core/Services/Search/FileSearch.cs) looks for a NUL in 8 000 bytes.

        All three repeat the UTF-16 byte-order-mark test.
    - **Problem:** on a Windows machine whose ANSI code page is 1250, a Hungarian text file without a byte-order mark shows "ő" in F3. The comparison shows "õ", and the document index stores "õ", so searching the index for the word finds nothing. Preview can call a file binary that search still searches. One question gets three answers, and the user sees the difference between features. Principle: one solution per problem, consistency with the framework (`iConsole` has the decoder). **Unverified** at run time; the difference is read from the fallbacks.
    - **Improvement:** one decision, then two moves:
      1. Decide the fallback. `TextEncodings` states why it uses ANSI, and the index and the comparison give no reason for Latin-1.
      2. Point `PlainTextExtractor.Decode` and `FileDiffDialog.Decode` at `TextEncodings.Decode(bytes, out _)`. Keep the extractor's partial-UTF-8 trimming by moving it into `TextEncodings`, so the shared decoder gains it.
      3. Add `public static bool LooksBinary(ReadOnlySpan<byte> head)` to `TextEncodings`, with the preview rule (NUL or control characters, the byte-order mark excepted), and call it from the three places.
    - **Copies:** 3 decoders and 3 binary checks in 5 files; about 70 lines would go. Drifted: yes (fallback, control-character rule, sample size).
    - **Effort:** S once the fallback is decided.
    - **Risk of the change:** text already in the document index keeps its old decoding until the file is indexed again, so old and new entries can differ until a rescan. `PlainAndMarkupExtractorTest`, `FileDiffDialogTest`, the preview and search tests, and the `TextEncodings` tests in `iConsole.Test` cover each path.

66. **`DevelopmentStudioDialog` is one class of 5 088 lines and 120 fields: explorer, editor, output, commands, debugger, coverage, analysis, SDKs, worktrees and the background build** — **Medium**, kind: duplication, testability (cohesion).
    - **Where:** [DevelopmentStudioDialog.cs:45](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.cs) (4 118 lines, 3 639 on 2026-11-29; the largest file in the repository, the next is `GitClientDialog` at 1 774), [DevelopmentStudioDialog.AutoBuild.cs](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.AutoBuild.cs) (631), [DevelopmentStudioDialog.MenuBar.cs](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.MenuBar.cs) (178) and, new since #923, [DevelopmentStudioDialog.Worktrees.cs](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.Worktrees.cs) (161). 100 private fields in the main file, 14 in the background-build partial and 6 in the worktrees partial (counted with `grep`; 101 in all on 2026-11-29), one `_stateLock` taken in 86 places (64 before), and regions in the main file for lifecycle, keys, explorer and views ([DevelopmentStudioDialog.cs:1196](../../iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.cs), 1 156 lines), breakpoints, commands (`:2449`, 884 lines), debugging (`:3333`, 312 lines), drawing, editing and layout. The constructor takes 19 parameters (`:395`). 18 of the 63 commits since 2026-11-29 edited the main file.
      - Progress since 2026-11-29: the Copilot chat went into its own control, [StudioCopilotView.cs](../../iTerminal.Application.DevelopmentStudio/Dialogs/StudioCopilotView.cs) (329 lines, #927), beside the earlier `StudioSourceEditor` (#872); that is the shape the steps below ask for. The output log, the run lifecycle and the debug state are still in the dialog.
    - **Problem:** 24 commits between 2026-11-26 and 2026-11-29, and 18 more by 2026-12-02, edited this one file, so two studio changes in flight conflict in the same file, and the threading contract (which field which thread writes, which lock guards it) is spread over 100 fields with per-field comments that have already drifted (finding 41, finding 67). The tests can only reach a part through the whole dialog, so `DevelopmentStudioDialogTest` builds the full studio for each case. Principle: single responsibility and cohesion, testability seams.
    - **Improvement:** extract one part per pull request, behaviour-preserving, starting where the state is already separate:
      1. (S) The output log: `_output`, `_diagnostics`, `_diagnosticTexts`, the cap and `AppendOutput` into a `StudioOutputLog` class in `Model/` that owns its lock and exposes a `Version` the idle pass compares, as `CSharpLanguageServer.Version` does. This is also the fix of finding 68.

         ```csharp
         public sealed class StudioOutputLog
         {
             /// <summary>Any thread.</summary> public void Append(string line);
             /// <summary>Any thread. Moves on every change, so the UI thread rebuilds once per change.</summary> public long Version { get; }
             /// <summary>Any thread. A copy.</summary> public IReadOnlyList<string> Lines();
             public IReadOnlyList<BuildDiagnostic> Diagnostics();
         }
         ```
      2. (S) The run lifecycle of finding 67 into a `StudioRun` that the background coordinator of finding 65 can also use.
      3. (M) The debug state (`_session`, `_stack`, `_locals`, the watches and the stop line) into a `StudioDebugState` beside `DebugSession`.
      4. (M) The coverage, analysis and profile views (each a result plus its lines) into one view class each, behind the output panel's tab.
      Each step moves fields and their methods unchanged; the dialog keeps its public members, which the tests use.
    - **Copies:** not a copy; the class is reported here because the remedy is a series of extractions. Finding 67 is the one block that is copied.
    - **Effort:** M in total; S for each of steps 1 and 2.
    - **Risk of the change:** a field moved out of `_stateLock` into a part with its own lock changes the lock order; `DevelopmentStudioDialogTest`, `DevelopmentStudioAnalysisDialogTest` and `JavaToolchainTest` drive every view through the fakes.

47. **The status-bar weather calls Open-Meteo itself beside `IForecastProvider`, so the end-to-end suite has to leave the job out** — **Low**, kind: duplication, testability.
    - **Where:**
      - [WeatherJob.cs:15](../../iTerminal.Presentation.Widgets/Jobs/WeatherJob.cs): a static `HttpClient` with the default 100 s timeout and no User-Agent. The same forecast endpoint is called at `:96` and parsed at `:127`.
      - [OpenMeteoForecastProvider.cs:44](../../iTerminal.Presentation.Widgets/Services/Weather/OpenMeteoForecastProvider.cs): the Weather dialog's client, with a 15 s timeout and a User-Agent. Its `FetchAsync` (`:49`) already returns `CurrentConditions` ([WeatherModels.cs:18](../../iTerminal.Presentation.Widgets/Services/Weather/WeatherModels.cs)).
      - [iTerminal.Test/TerminalApp.cs:39](../../iTerminal.Test/TerminalApp.cs) omits `WeatherJob`, while the provider has a sandbox replacement (`:247`).
    - **Problem:** two clients and two parsers for one API have already drifted on timeout and identification. The job has no seam, so the end-to-end suite cannot run it, and the status-bar weather is untested in the app. Principle: DRY, testability seams.
    - **Improvement:** let `WeatherJob` take `IForecastProvider` and read `Forecast.Current`, or add `Task<CurrentConditions> FetchCurrentAsync(SavedPlace, CancellationToken)` to the interface if the full forecast is too heavy for a 15-minute poll. Keep the IP lookup in the job behind its own small interface, so the sandbox can answer both.
    - **Copies:** 2 clients, 2 parsers; about 40 lines would go. Drifted: yes (timeout, User-Agent).
    - **Effort:** S.
    - **Risk of the change:** the status bar's request gets the provider's 15 s timeout. `WeatherJobTest` tests the parser it would lose and needs a fake provider. The job could then be run in the end-to-end suite against `SandboxServices.WeatherForecasts`.

48. **Eight PATH searches, and the shared one lives in the git dependency** — **Low**, kind: duplication, consistency.
    - **Where:**
      - [GitRuntimeDependency.cs:198](../../iTerminal.Core/Services/RuntimeDependencies/GitRuntimeDependency.cs) (`FindOnPath`, with `PATHEXT` and quoted entries) is used by ffmpeg, PowerShell, rar, unrar and yt-dlp, by `YtDlpYouTubeService`, and by the microphone registration ([iTerminalApplicationBuilderExtension.cs:700](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs)).
      - Its siblings:
        - [ShellLaunch.cs:157](../../iTerminal.Core/Services/Shell/ShellLaunch.cs), with no `PATHEXT`, so its callers pass `pwsh.exe` themselves;
        - [ElevationService.cs:282](../../iTerminal.Core/Services/Elevation/ElevationService.cs), which does not strip quotes;
        - [RarArchiveWriter.cs:162](../../iTerminal.Core/Services/Archives/RarArchiveWriter.cs) (`RarTools.Find`) and [SevenZipArchiveWriter.cs:34](../../iTerminal.Core/Services/Archives/SevenZipArchiveWriter.cs);
        - [DriveActionsService.cs:339](../../iTerminal.Core/Services/Drives/DriveActionsService.cs), which returns the bare name, not the path (`:351`).
        - new since 2026-11-24, in the studio: [LanguageServerLauncher.cs:37](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Lsp/LanguageServerLauncher.cs) (`Locate`), with a hard-coded `.exe` instead of `PATHEXT` and no quote stripping (moved to the shared workload layer in #908).
        - found on 2026-12-02: [OllamaRuntimeDependency.cs:207](../../iTerminal.Core/Services/RuntimeDependencies/OllamaRuntimeDependency.cs) (`DefaultSearchDirectories` and `FindExistingBinary`, `:233`), which splits the PATH itself, adds the usual install folders, and strips no quotes. The extra folders are a real need; the PATH part is a copy.
    - **Problem:** whether a program "is installed" depends on which feature asks. A quoted PATH entry on Windows finds `pwsh` for the shell but not for elevation. A helper used by the speech registration sits in the git dependency class. Principle: DRY, cohesion.
    - **Improvement:** `internal static class ExecutableSearch { public static string? Find(string program); public static string? FindAny(params string[] names); }` in `iTerminal.Core/Helper`, with the git copy's rules (quotes, `PATHEXT`, a malformed entry skipped). The other six call it, and the remaining delegate parameters take `ExecutableSearch.Find`. The studio has no access to Core's internals (only `iTerminal.Presentation.Widgets` is in `InternalsVisibleTo`), so the class must be `public`, or the studio keeps its copy.
    - **Copies:** 8 in 8 files; about 115 lines would go. Drifted: yes (quotes, `PATHEXT`, return value). Not copies: `PythonEnvironment` reads `PATH` to prepend a virtual environment, not to search it.
    - **Effort:** S.
    - **Risk of the change:** the elevation check starts finding `sudo` in a quoted entry. `ElevationServiceTest`, `ShellLaunchTest` and the archive-writer tests show any change.

49. **Six stream-copy loops with progress beside `StreamCopyHelper`** — **Low**, kind: duplication.
    - **Where:** [StreamCopyHelper.cs:12](../../iTerminal.Core/Helper/StreamCopyHelper.cs) (`CopyWithProgressAsync`, used by the local, memory and archive drives). The same eight-line loop is written out at [HttpFileSystemServiceBase.cs:209](../../iTerminal.Core/Services/Cloud/HttpFileSystemServiceBase.cs), [WebDavFileSystemService.cs:522](../../iTerminal.Core/Services/WebDavFileSystemService.cs), [ShellMtpBackend.cs:194](../../iTerminal.Core/Services/Mtp/ShellMtpBackend.cs) and `:219`, [RecycleBinService.cs:199](../../iTerminal.Core/Services/Recycle/RecycleBinService.cs) and [EvidenceNotebookService.cs:266](../../iTerminal.Core/Services/Evidence/EvidenceNotebookService.cs).
    - **Problem:** the copies report no initial 0 and use a 64 KB buffer where the helper uses 128 KB. A change to progress pacing (design review finding 17 asks for long copies to report through `TaskManager`) has seven places to go. Principle: DRY; the helper exists.
    - **Improvement:** replace each loop with `await StreamCopyHelper.CopyWithProgressAsync(source, destination, progress, cancellationToken, 1 << 16);`. The SMB loop ([SmbFileSystemService.cs:548](../../iTerminal.Core/Services/SmbFileSystemService.cs)) writes in the server's chunk size and stays as it is.
    - **Copies:** 6 in 5 files; about 45 lines would go. Drifted: slightly (the initial report).
    - **Effort:** S.
    - **Risk of the change:** progress gets one more report at 0. The cloud and WebDAV service tests, `ContentModelCopyPipelineTest` and `FileTransferTest` cover the copies.

50. **Sizes and durations are formatted in about 15 private copies beside the two shared helpers** — **Low**, kind: duplication, consistency.
    - **Where:**
      - Sizes: [FileSizeHelper.cs:5](../../iConsole/Helper/FileSizeHelper.cs) (`ToFileSize`, 32 users) formats every value without decimals, because all three branches of `ThreeNonZeroDigits` (`:26`) use `"0"` (1.5 MB shows as "2 MB"). Five dialogs and models wrote their own one-decimal version, with different unit lists and decimal rules:
        - [DiskManagerDialog.cs:479](../../iTerminal.Core/Dialogs/DiskManagerDialog.cs);
        - [DocumentManagerDialog.cs:934](../../iTerminal.Core/Dialogs/Documents/DocumentManagerDialog.cs);
        - [MusicFileViewerDialog.cs:658](../../iTerminal.Core/Dialogs/Music/MusicFileViewerDialog.cs);
        - [TorrentManagerDialog.cs:587](../../iTerminal.Core/Dialogs/Torrents/TorrentManagerDialog.cs), which uses `0.0`;
        - [WebBrowserModel.cs:1021](../../iTerminal.Core/Model/Web/WebBrowserModel.cs), which stops at MB.

        A one-line `Megabytes` is in four files ([VerifiedDownload.cs:102](../../iTerminal.Core/Services/RuntimeDependencies/VerifiedDownload.cs), `GitHubReleaseFeed.cs`, `NuGetPackageFeed.cs`, `OllamaServer.cs`). [FilePropertiesService.cs:263](../../iTerminal.Core/Services/Properties/FilePropertiesService.cs) is the copy that builds on the shared helper.
      - Durations: [ProgressGroup.cs:302](../../iConsole/Controls/Progress/ProgressGroup.cs) (`FormatDuration`, public) is written again in [MusicFileViewerDialog.cs:646](../../iTerminal.Core/Dialogs/Music/MusicFileViewerDialog.cs), [VideoFileViewerDialog.cs:558](../../iTerminal.Core/Dialogs/Video/VideoFileViewerDialog.cs), [ContentModelMusicBase.cs:197](../../iTerminal.Core/Model/ContentModels/ContentModelMusicBase.cs), [YouTubeDialog.cs:411](../../iTerminal.Presentation.Widgets/Dialogs/YouTube/YouTubeDialog.cs), [FilePreviewService.cs:488](../../iTerminal.Core/Services/Preview/FilePreviewService.cs) and [OnlineRadioDialog.cs:863](../../iTerminal.Presentation.Widgets/Dialogs/Radio/OnlineRadioDialog.cs). A zero length shows as `--:--` in the music copies, `0:00` in YouTube and preview, and `00:00` in the radio.
    - **Problem:** the same file has a different size in the panel, the disk manager and the torrent list, and the same track length looks different in three places. The copies exist because the shared size helper rounds away the decimal, and because the duration helper sits on a progress control where nobody looks. Principle: DRY, consistency with the framework.
    - **Improvement:** in `iConsole/Helper`, add `public static string ToFileSize(this long value, int decimals)` beside the existing overload (additive), and move `FormatDuration` to a `DurationText` helper, keeping a forwarding member on `ProgressGroup` because it is public. Add a `zeroAsUnknown` flag for the music rule. Point the copies at them, and remove the dead branch of `ThreeNonZeroDigits`. The panel's size column keeps its whole-number format, which is tested ([FileSizeHelperTest.cs:13](../../iConsole.Test/Helper/FileSizeHelperTest.cs)).
    - **Copies:** 5 size and 4 megabyte formatters, 6 duration formatters, in 14 files; about 90 lines would go. Drifted: yes (units, decimals, zero).
    - **Effort:** S.
    - **Risk of the change:** displayed numbers change by one decimal in some dialogs. `TorrentManagerDialogTest` and `FilePropertiesServiceTest` assert on formatted sizes, and the music viewer tests on times.

51. **Two copies of one test assertion that MSTest already has** — **Low**, kind: duplication (tests).
    - **Where:** [AssertAsync.cs:6](../../iTerminal.Core.Test/Helper/AssertAsync.cs) (25 uses in 10 files) and [AsyncAssert.cs:4](../../iTerminal.Core.Test/Helper/AsyncAssert.cs) (13 uses in 6 files), in the same folder with the same body. Both say "this MSTest version has no" awaitable assertion, but the test projects use MSTest 4.5.3, and its `Assert.ThrowsAsync<T>` and `Assert.ThrowsExactlyAsync<T>` are already called 154 times.
    - **Problem:** two helpers and the framework method do the same job, and the comments state something that is no longer true. Principle: DRY.
    - **Improvement:** replace the 38 calls with `Assert.ThrowsAsync<T>`, which also accepts derived exceptions as both helpers do, and delete both files.
    - **Copies:** 2 helpers, about 45 lines. Drifted: no.
    - **Effort:** S (mechanical).
    - **Risk of the change:** none at run time; the build shows a missed call. **Unverified** that `Assert.ThrowsAsync` in 4.5.3 matches derived types exactly as the helpers do; check one test that expects a subclass.

52. **Sixteen stores read and write a JSON list in `Settings` with the same ten lines** — **Low**, kind: duplication, persistence.
    - **Where:** `Get(key)`, `JsonSerializer.Deserialize`, `catch (JsonException)`, then `Set` and `Write()`, in [ToDoTask.cs:275](../../iTerminal.Core/Model/ToDo/ToDoTask.cs), [Contact.cs:147](../../iTerminal.Core/Model/Contacts/Contact.cs), [Meeting.cs:218](../../iTerminal.Core/Model/Calendar/Meeting.cs), [MailModels.cs:106](../../iTerminal.Core/Model/Mail/MailModels.cs), [RadioStationStore.cs:147](../../iTerminal.Presentation.Widgets/Model/Radio/RadioStationStore.cs), [WebBrowserStore.cs:150](../../iTerminal.Core/Services/Web/WebBrowserStore.cs), [WorkspaceService.cs:190](../../iTerminal.Core/Services/Workspaces/WorkspaceService.cs), [WatchStore.cs:172](../../iTerminal.Core/Services/Watch/WatchStore.cs), [TorrentService.cs:458](../../iTerminal.Core/Services/Torrents/TorrentService.cs), [RemoteConnectionService.cs:251](../../iTerminal.Core/Services/Remote/RemoteConnectionService.cs), [StockService.cs:174](../../iTerminal.Presentation.Widgets/Services/Stocks/StockService.cs), [PluginManagerService.cs:366](../../iTerminal.Core/Services/Plugins/PluginManagerService.cs), [NetworkProfileService.cs:56](../../iTerminal.Core/Services/NetworkProfileService.cs), [MapStore.cs:106](../../iTerminal.Presentation.Widgets/Services/Map/MapStore.cs), [FileAssociationService.cs:153](../../iTerminal.Core/Services/FileAssociations/FileAssociationService.cs) and [ForecastService.cs:235](../../iTerminal.Presentation.Widgets/Services/Weather/ForecastService.cs). The last one already has a generic `Load<T>`. Some copies log a damaged value and some do not.
    - **Problem:** each store decides again what a damaged value means, whether to log it, and whether to clear it. Finding 33 shows that where user data is stored decides whether it survives an upgrade, and today that decision is spread over 16 classes. Principle: DRY, one place per decision.
    - **Improvement:** one helper, beside `ISettingsService` rather than on it, so the interface does not change:

      ```csharp
      internal static class SettingsJson
      {
          public static T? Read<T>(ISettingsService settings, string key, JsonSerializerOptions? options = null, ILogger? logger = null);
          public static void Write<T>(ISettingsService settings, string key, T value, JsonSerializerOptions? options = null);
      }
      ```

      Move the stores one at a time, starting with `ForecastService` ([ForecastService.cs:235](../../iTerminal.Presentation.Widgets/Services/Weather/ForecastService.cs)), whose `Load<T>` is the model. Four of the 16 stores (`ForecastService`, `StockService`, `MapStore`, `RadioStationStore`) moved to `iTerminal.Presentation.Widgets` in #822; an `internal` helper in `iTerminal.Core` still reaches them through the existing `InternalsVisibleTo`. Keep each store's own clean-up of null entries.
    - **Copies:** 16 in 16 files; about 120 lines would go. Drifted: slightly (logging, clearing).
    - **Effort:** S per store, M in total.
    - **Risk of the change:** a store that threw on a damaged value now starts empty. Each store's test (`ToDoTaskTest`, `ContactTest`, `RadioStationStoreTest`, `WorkspaceServiceTest` and the others) covers its load path.

53. **The folder-URL idiom is written 13 times, three times as the join `UrlPath.Child` exists to replace** — **Low**, kind: duplication, consistency.
    - **Where:**
      - "Add a trailing slash unless there is one" as a one-line expression in 10 places, among them [TransferCommand.cs:165](../../iTerminal.Core/Commands/TransferCommand.cs) (the only one that also accepts `\`), `:237` and `:336`, [ContentModelRemoteDrive.cs:74](../../iTerminal.Core/Model/ContentModels/ContentModelRemoteDrive.cs), [MemoryFolder.cs:189](../../iTerminal.Core/Model/ContentModels/MemoryFolder.cs), [FtpFileSystemService.cs:202](../../iTerminal.Core/Services/FtpFileSystemService.cs) and [WebDavFileSystemService.cs:271](../../iTerminal.Core/Services/WebDavFileSystemService.cs).
      - The join that `CLAUDE.md` forbids, `FullUrl.TrimEnd('/') + "/" + name`, at [SmbFileSystemService.cs:192](../../iTerminal.Core/Services/SmbFileSystemService.cs) and `:352`, and [IPhoneFileSystemService.cs:210](../../iTerminal.Core/Services/IPhoneFileSystemService.cs). The helper is [UrlPath.cs:40](../../iTerminal.Core/Helper/UrlPath.cs), with 21 callers.
    - **Problem:** the three joins are correct today only because an SMB share and an iPhone always have a segment after the scheme. The rule exists because the same join broke `memdrive://`. The trailing-slash copies disagree on `\`. Principle: consistency with the framework; one way to build a child URL.
    - **Improvement:** add `public static Url AsFolder(Url url)` to `UrlPath`, with the `TransferCommand` rule for both separators, and replace the 10 expressions. Replace the three joins with `new Url(UrlPath.Child(url.FullUrl, name, isFolder))`.
    - **Copies:** 13 in 10 files; one line each. Drifted: yes (the `\` case).
    - **Effort:** S.
    - **Risk of the change:** a Windows path ending in `\` gets no extra `/`. `UrlPathTest`, `ContentModelSmbDriveTest`, the memory-drive tests and `FileTransferTest` cover the paths.

**Candidates checked and not reported**

- The 88 `ShowDialogCommand<T>` subclasses (most are 13 or 14 lines) differ in key, title, description and `CanExecute`, and the base class already holds the shared part. Their construction cost is finding 32.
- The remote and cloud drive models are already factored: each subclass of `ContentModelRemoteDrive` is 32 to 64 lines and only resolves credentials, and the three cloud services share `HttpFileSystemServiceBase`, including its throttling retry ([HttpFileSystemServiceBase.cs:98](../../iTerminal.Core/Services/Cloud/HttpFileSystemServiceBase.cs)).
- The two `ProgressStream` classes ([ProgressStream.cs:7](../../iTerminal.Core/Helper/ProgressStream.cs) and the private one in `WebDavFileSystemService`) look alike but count writes and reads respectively; merging them would join two things that change for different reasons.
- The ffmpeg processes in `iTerminal.Application.Media.Audio` and `iTerminal.Application.Media.Video` stream for the life of a playback. They are not run-to-completion calls and are outside finding 43.
- The three file-name sanitisers ([EvidenceNotebookService.cs:427](../../iTerminal.Core/Services/Evidence/EvidenceNotebookService.cs), [WebBrowserModel.cs:993](../../iTerminal.Core/Model/Web/WebBrowserModel.cs), [RenderingDumpHelper.cs:198](../../iConsole/Helper/RenderingDumpHelper.cs)) differ in what they keep. They are short, and the web copy's caller handles the empty result. Use the evidence copy if a fourth is ever needed.
- The six `.resx` files and their checklist are guarded by `LocalizationResourcesTest`; the URL-scheme checklist is finding 37.

70. **The studio's two process runners are copies, and the NuGet copy reports a failed add or remove as a failed listing** — **Low**, kind: duplication, consistency.
    - **Where:** [DevelopmentProcessRunner.cs:13](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/DevelopmentProcessRunner.cs) (`RunAsync`, 70 lines) and [NuGetPackageService.cs:73](../../iTerminal.Application.DevelopmentStudio.Workloads.DotNet/NuGet/NuGetPackageService.cs) (a private static `RunAsync`, 88 lines). Both build a redirected `ProcessStartInfo` with UTF-8, wire `Exited` to a `TaskCompletionSource`, cancel before killing the process tree, and wait up to two seconds for the readers to drain.
    - **Copies:** 2 in 2 files; about 60 lines would go. Drifted: yes.
      - Messages: the runner writes English text ("Could not start {0}.", "(cancelled)", `:49`, `:80`); the NuGet copy localizes, but writes `NuGet.CouldNotRun`, "Could not run dotnet to list the packages.", for every start failure (`:115`), including `AddAsync` and `RemoveAsync`.
      - Drain: the NuGet copy skips the drain on a cancelled or failed start (`:148`); the runner never drains after a cancel either, by a different route.
      - Environment: the runner applies `ProcessCommand.Environment` (the SDK pin of #888); the NuGet copy cannot take one, so `dotnet add package` does not run on the SDK the studio chose for the build.
      - The NuGet copy captures standard output for the JSON listing; that is the one real difference.
      - Neither is `IExternalProcessRunner` (finding 43), which buffers instead of streaming lines, so a third family is justified; a second copy inside the studio is not.
    - **Problem:** a user whose `dotnet` cannot start is told that the listing failed when they asked to add a package, and a fix to the runner (the environment, a drain rule) does not reach NuGet. `NuGetPackageService` has no seam: its process start is a private static, so its tests can cover the parser and the command lines but not the run. Principle: DRY, testability seams.
    - **Improvement:** let `NuGetPackageService` take `IDevelopmentProcessRunner` and add the one missing capability to the interface:

      ```csharp
      // before
      Task<int> RunAsync(ProcessCommand command, Action<string> onOutputLine, CancellationToken cancellationToken = default);
      // after (added; the existing member calls it with onStandardOutputLine: null)
      Task<int> RunAsync(ProcessCommand command, Action<string> onOutputLine, Action<string>? onStandardOutputLine, CancellationToken cancellationToken);
      ```

      Implementations: `DevelopmentProcessRunner` and `FakeProcessRunner` in the test project. Callers of the new member: the three in `NuGetPackageService`. Use the localized messages in the runner. The interface is public in the studio project, which no project outside the solution uses.
    - **Effort:** S.
    - **Risk of the change:** the NuGet listing reads standard output only; the new callback keeps standard error out of the JSON. `NuGetListParserTest`, `NuGetCommandsTest` and `NuGetManagerDialogTest` cover the parser, the arguments and the dialog; a runner test with `FakeProcessRunner` can then cover the service.

71. **The debugger and language-server clients are two copies of one `Content-Length` transport, and the debugger copy leaks a request when a write fails** — **Low**, kind: duplication.
    - **Where:** [DapClient.cs](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs) (235 lines) and [LspClient.cs](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Lsp/LspClient.cs) (200 lines). Both keep a `ConcurrentDictionary<int, TaskCompletionSource<…>>` of pending requests, frame each message with a `Content-Length` header, read headers one byte at a time, and fail the pending requests when the read loop ends. Since #919 (2026-11-30) they read differently: the DAP client reads on a dedicated thread with synchronous reads ([DapClient.cs:44](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs)), because an asynchronous read of an anonymous pipe holds a pool thread on Windows and the parallel studio tests starved the pool (#919's message); the LSP client still reads with `ReadAsync` on a pool task ([LspClient.cs:37](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Lsp/LspClient.cs), `:130`, `:141`).
    - **Copies:** 2 in 2 files; about 80 lines would go (framing, header read, pending map, read loop). Drifted: yes, in four places:
      - the DAP request registers its pending entry (`:52`) and then awaits the write outside the `try` that removes it (`:62`, `:64`), so a cancelled or failed write leaves the entry until the adapter stops; the LSP copy writes inside the `try` (`:47`). The LSP copy is the correct one;
      - the DAP copy parses the length with the current culture (`:184`) and does not catch `FormatException` in its loop; since #919 that ends the process, not a task (finding 79). The LSP copy parses with `InvariantCulture` (`:124`) and catches it (`:100`). The LSP copy is the correct one;
      - the DAP copy writes with a synchronous `Write` inside `Task.Run` under a `lock`, the LSP copy with `WriteAsync` under a `SemaphoreSlim`;
      - reading: the DAP copy's dedicated thread is the correct one on Windows, by #919's evidence, and the LSP copy has the pool-thread exposure that #919 removed from the debugger (**unverified** for the language server: no failure has been recorded for it).
    - **Problem:** a fix to framing or shutdown in one client does not reach the other: #919 fixed the read path of one, and the other kept it. Principle: DRY.
    - **Improvement:** one internal transport in the shared layer (`iTerminal.Application.DevelopmentStudio.Workloads/Services/JsonRpc/`), used by both clients, that takes each rule from the copy that has it right: the reader thread and synchronous reads from the DAP copy, the parsing, the catch and the write inside the `try` from the LSP copy. Each client keeps its own message shapes (DAP's `seq` and `request_seq`, JSON-RPC's `id`) and dispatch.

      ```csharp
      internal sealed class ContentLengthTransport(Stream input, Stream output, Action<JsonNode> onMessage, Action onClosed) : IAsyncDisposable
      {
          public void Start();                                                        // starts the reader thread
          public Task WriteAsync(JsonNode message, CancellationToken cancellationToken);
      }
      ```

      Do not merge the two clients: they speak different protocols and change for different reasons.
    - **Effort:** S.
    - **Risk of the change:** the debugger's events arrive on the reader thread today and must stay there; `DapClientTest`, `DebugSessionTest` (through `FakeDapAdapter`) and `CSharpLanguageServerTest` (through `FakeLanguageServer`) show a change of thread or framing.

73. **Fifteen in-memory settings fakes in the tests, and the shared one ignores stored booleans** — **Low**, kind: duplication (tests).
    - **Where:** 15 test classes implement `ISettingsService` in memory (counted with `grep` on 2026-11-29), among them [MemorySettings.cs:6](../../iTerminal.Core.Test/Helper/MemorySettings.cs) (the shared one, 43 uses, also used by the widget tests), [FakeSettingsService.cs:6](../../iTerminal.Application.DevelopmentStudio.Test/FakeSettingsService.cs) and private ones in `CommandPaletteDialogTest`, `SortAndOpenWithDialogTest`, `WebBrowserModelTest`, `TorrentSourceTest`, `SdkManagerTest` and eight widget tests.
    - **Copies:** 15, about 10 lines each; about 130 lines would go. Drifted: yes. `MemorySettings.GetAsBool` returns `defaultValue` whatever was stored (`:11`), so a test that sets a boolean through it and reads it back through the code under test always sees the default; `FakeSettingsService` parses the stored value, as `SettingsService` does. `FakeSettingsService` is the correct copy.
    - **Problem:** a test of a boolean setting written with `MemorySettings` passes or fails for the wrong reason. Principle: DRY in test support, a fake behaves like the real thing.
    - **Improvement:** fix `MemorySettings.GetAsBool` to parse the stored value (as `FakeSettingsService` does), move it to the test-support project of finding 38 so the studio tests can use it, and replace the private copies when their files are touched. It is also the in-memory half of finding 34.
    - **Effort:** S.
    - **Risk of the change:** a test that passed only because `GetAsBool` ignored a stored value starts to fail, which is the point.

**What works well**

- `ContentModelRemoteDrive` and `ContentModelAsyncDrive` hold the listing, caching and stale-result logic once for 13 drive models, so the per-drive classes stay small.
- `IExternalProcessRunner` and `ProcessOutput` give the drives one process seam, with arguments passed through `ArgumentList`, and 30 files use it. Finding 43 extends it rather than adding another.
- `SplitPaneDialog` gives 16 dialogs one header, footer and status row. It is the model for the inner-row helper of finding 44.
- The AI panel tools of this branch (`AiPanelTools.MorePanelOperations.cs`) call `FilePropertiesService`, `ChecksumService`, `FileSearch` and the content-model service instead of copying them.
- `ArchivePaths.Inside` (finding 16, resolved) and `UrlPath.Child` show the pattern that works here: one helper, with a comment that names the bug it prevents.

**Research cross-reference**

- Design review, finding 4 (wide characters counted as one column): finding 44 fixes it for 14 dialogs at once, through `TextWidth.Fit`.
- Design review, finding 68 (hand-painted tables), and the Tui comparison item 72 (a form bound to a model): finding 45 is the first step. Finding 19 (the worker-to-UI hand-off) is the same problem on the threading side and is still open.
- Earlier findings of this document that are duplications: finding 28 (the WinGet hint built in three consumers), finding 35 (three lists of dialogs) and finding 37 (the URL scheme in six places). Finding 30 (SSH quoting) can reuse `ShellLaunch.QuotePosix` ([ShellLaunch.cs:155](../../iTerminal.Core/Services/Shell/ShellLaunch.cs)) instead of adding a third quoting function.
- Profiling overview: no item measures any of these paths, so no finding here claims a speed gain.

**Suggested order**

1. Quick wins, S, no dependencies: finding 51 (test helpers), finding 42 step 1 (one install plan and the WinGet rule), finding 48 (one PATH search), finding 49 (copy loops), finding 53 (folder URLs) and finding 47 (weather).
2. Finding 43, step 1 then 2 then 3. Do it before finding 42 step 2, because the version probes move to the runner and the base class then takes the probe as data.
3. Finding 44 (the inner-row helper and `TextWidth.Ellipsize`), then finding 45 (the line editor), because the three dialogs of 45 use the `Put` that 44 replaces.
4. Finding 46 after a maintainer decision on the fallback encoding, then findings 50 and 52, one store or dialog at a time when it is touched anyway.
5. Findings 70, 71 and 73 (S each, independent). Finding 66 step 1 together with finding 68, then step 2 together with finding 67, then steps 3 and 4.

## Rendering pipeline

Reviewed on 2026-11-22, scope "Rendering pipeline". No review had covered this scope; the caller asked for a full review, and the whole-repository pass of 2026-11-21 had already refreshed the other scopes a day earlier, so this run takes the one scope never reviewed. Branch `docs/architecture-review-rendering-pipeline`, cut from `main` at `b9b81269`. Read: `CLAUDE.md`, `ui-framework.md`, `ui-framework/rendering-pipeline.md`, the profiling and design-review overviews; in the source `ControlRendererJob`, `ConsoleBufferRendererJob`, `Job`, `Desktop`, `IDesktop`, `Buffer`, `BufferLayer`, `IBuffer`, `OffscreenBuffer`, `RenderingDumpHelper`, `Cursor`, `Position`, the render and invalidation members of `Control`, `IConsoleDriver` and the two drivers' frame methods, `TerminalScreen.OnWindowSizeChanged`, the rendering registrations in `iConsoleApplicationBuilderExtension`, and the names of the rendering tests in `iConsole.Test/Jobs` and `iConsole.Test/Buffers`. Run: `dotnet list iTerminal.slnx package` with `--vulnerable --include-transitive`, `--outdated` and `--deprecated` (read-only, nuget.org reachable), to check that the "Dependencies and packages" section still holds: no advisory, `OpenMcdf` 3.4.0 the only update (finding 25), `imobiledevice-net` still deprecated (finding 4); that section is not rewritten. Not done: no build, no test run, no run-time check, no render dump, no resize or clock change tried on a running app. Re-checked on 2026-11-24 in the whole-repository pass at `c5c693b3`: every open finding below still holds, and its file and line references were moved to that commit (files that #822 moved now point into `iTerminal.Presentation.Widgets`). The rendering files changed only through the warning fixes of #840, #841 and this branch; no finding changed in substance. Re-checked on 2026-11-29 at `6e467c64` in the whole-repository pass: in the pipeline only `Desktop.cs` changed (#892, ten lines that let a control which takes all input win the key routing); findings 54 to 60 still hold and their line references were moved to that commit.

**Summary**

- The two render jobs split the work well (compose on one thread, diff and write on the other), and the diff writer is careful: byte compare per row, runs of changed cells per write, synchronized output, Sixel under the same lock.
- The largest structural risk: on a terminal resize the writer thread lays the control tree out and renders the whole screen, while the control renderer draws into the same layers without the lock (finding 54). The lock rule in `CLAUDE.md` is kept on the resize side only.
- The writer loop times its resize check with the wall clock, so after the clock goes back an hour, window resizes are not seen for an hour (finding 55).
- Nothing tells the loops that something changed. Four loops poll, and two independent one-second fallbacks repaint the whole screen (finding 56, the structure behind profiling item 1).
- An exception in `Draw` is swallowed in five places under four policies, and none reaches the log in a release build (finding 57).

**Findings**

54. **On a resize the writer thread lays out and renders the control tree, beside the control renderer, and `Buffer.SyncLock` does not cover the writes** — **Medium**, kind: concurrency.
    - **Where:** [ConsoleBufferRendererJob.cs:209](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) (`DetectWindowSizeChanges`, on the writer thread) resizes the buffer under the lock (line 225) and then raises `WindowSizeChanged` (line 241). [Desktop.cs:270](../../iConsole/Desktops/Desktop.cs) handles it: `Screens[0].OnWindowSizeChanged`, which in [TerminalScreen.cs:181](../../iTerminal.Core/Screens/TerminalScreen.cs) sets `ViewSize` and runs the whole layout, then `RenderInitialState` ([Desktop.cs:276](../../iConsole/Desktops/Desktop.cs)), which calls `Buffer.UpdateLayers` and `screen.Render(Buffer)` for the whole tree. At the same time `ControlRendererJob` calls `UpdateLayers` ([ControlRendererJob.cs:81](../../iConsole/Jobs/ControlRendererJob.cs)) and `control.Render` (line 101) outside the lock; it takes the lock only around `Merge` (line 130) and the layer wipe (line 180). `Buffer.Write` resizes the layer it writes to without the lock ([Buffer.cs:140](../../iConsole/Buffers/Buffer.cs)), and `BufferLayer.Resize` replaces `Size` and `Content` in two steps ([BufferLayer.cs:88](../../iConsole/Buffers/BufferLayer.cs)). [rendering-pipeline.md:13](../architecture/ui-framework/rendering-pipeline.md) says the lock "guards the layer array", which `UpdateLayers` changes without it.
    - **Problem:** two threads draw into the same layers and one of them moves controls while the other draws them. The rule "don't mutate the control tree from a worker thread" is broken by the framework itself, and the code knows it: the comment at [ConsoleBufferRendererJob.cs:234](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) says the layout handler can throw because "the tree can change under it", and retries it up to five times. A user who resizes the window can see a frame mixed from the old and new layout until the next full repaint, and an `IndexOutOfRangeException` in a write lands in an empty `catch` (finding 57). Principles: ownership (one thread owns the tree), explicit contracts.
    - **Improvement:** keep the writer thread to "measure and report". It records the new size in `_layoutPending` (already there) and stops; `ControlRendererJob` applies it at the start of its next pass, on the thread that owns the tree:

      ```csharp
      // IDesktop (iConsole), called by ControlRendererJob at the top of Render()
      void ApplyPendingResize();   // Buffer.Resize under SyncLock, screen.OnWindowSizeChanged, then RepaintFromScratch
      ```

      `ConsoleBufferRendererJob` keeps reading `MergedLayer` under the lock and keeps its own `LastBuffer` resize (line 281). Then correct the sentence on the architecture page: the lock guards the merged layer and the layer set against the writer; drawing is single-threaded by design.
    - **Effort:** M.
    - **Risk of the change:** a resize that is applied one pass later (about a millisecond). The resize tests in `ConsoleBufferRendererJobRunTest` and `DesktopTest`, which drive `WindowSizeChanged` directly, need to move to the new entry point; the end-to-end suite resizes the virtual terminal.
    - **unverified:** no torn frame or exception was observed; the race is read from the code.

55. **The writer loop uses the wall clock, so after the clock goes back the resize check stops** — **Medium**, kind: consistency.
    - **Where:** [ConsoleBufferRendererJob.cs:116](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) and line 128 take `DateTime.Now`; `DetectWindowSizeChanges` returns early while `now - _lastWindowSizeCheck < 100 ms` (line 211). This is the only place that notices a resize (`RefreshWindowSize()` is called from here and once in `Desktop.RunAsync`). The sibling job uses `Environment.TickCount64` ([ControlRendererJob.cs:22](../../iConsole/Jobs/ControlRendererJob.cs)), and `MainLoopWatchDog` uses `ITimeProvider` ([ITimeProvider.cs](../../iConsole/Services/ITimeProvider.cs)).
    - **Problem:** `DateTime.Now` is local time. When daylight saving ends (or the clock is set back), `now - _lastWindowSizeCheck` is negative for an hour, so for that hour a resized window keeps its old layout and the one-second fallback repaint (line 129) stops too. Lending the terminal (Ctrl+O) resets the check (line 96), which hides the fault for a user who happens to do that. Principle: consistency with the framework (two clocks in two sibling loops).
    - **Improvement:** use `Environment.TickCount64` for `lastRedraw`, `_lastWindowSizeCheck` and `_lastStatisticsDate`, as `ControlRendererJob` does, or take `ITimeProvider` through the constructor (it is registered already) so a test can move the clock back. `_lastWindowSizeCheck = DateTime.MinValue` becomes `long.MinValue / 2` or a "check now" flag.
    - **Effort:** S.
    - **Risk of the change:** none beyond the timing tests in `RendererJobRedrawTimingTest` and `ConsoleBufferRendererJobRunTest`; with `ITimeProvider` a new test can set the clock back and assert that a resize is still seen.
    - **unverified:** not reproduced by changing the clock of a running app.

56. **No change signal: four loops poll, and two independent one-second fallbacks repaint the whole screen** — **Medium**, kind: performance, consistency.
    - **Where:** profiling item 1 (measured: 25 % of a core and 6.9 kB/s of output at idle). `Thread.Sleep(1)` in [ControlRendererJob.cs:36](../../iConsole/Jobs/ControlRendererJob.cs), [ConsoleBufferRendererJob.cs:151](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) and [KeyboardEventPublisherJob.cs:45](../../iConsole/Jobs/KeyboardEventPublisherJob.cs); `Thread.Sleep(10)` on a thread-pool thread for the whole life of the app in [Desktop.cs:205](../../iConsole/Desktops/Desktop.cs). The fallbacks: `FullRedrawFallbackInterval` in [ControlRendererJob.cs:10](../../iConsole/Jobs/ControlRendererJob.cs) marks the whole tree changed, and the one in [ConsoleBufferRendererJob.cs:19](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) clears `LastBuffer` (line 187), so every cell is written again. The Sixel code has to work around the second one ([ConsoleBufferRendererJob.cs:404](../../iConsole/Jobs/ConsoleBufferRendererJob.cs)). On Windows the 1 ms sleeps need the machine-wide timer resolution raised for the life of the app ([Desktop.cs:72](../../iConsole/Desktops/Desktop.cs)). The tree version that the renderer compares is one process-wide static ([Control.cs:43](../../iConsole/Controls/Control.cs)). The tests that pin the fallback are named `TriggersRedrawEvery500ms` ([RendererJobRedrawTimingTest.cs:12](../../iConsole.Test/Jobs/RendererJobRedrawTimingTest.cs), line 34) for an interval of one second.
    - **Problem:** the pipeline does not trust its own change tracking, so it pays for it twice: every millisecond on three threads, and a full repaint once a second, which over SSH is a frame of traffic per second for nothing. The same "has anything changed" question is answered three ways (`HasStateChanged`, `TreeVersion`, the fallback timers). The whole-repository section gave the decision (one signal owned by `Desktop`); this finding turns it into steps. Principle: performance structure, consistency.
    - **Improvement:** add one small primitive in `iConsole` and move the loops onto it one at a time:

      ```csharp
      // iConsole/Jobs/RenderSignal.cs, one per Desktop
      public sealed class RenderSignal
      {
          public void Set();                                         // any thread
          public bool Wait(TimeSpan timeout, CancellationToken token); // the loop's thread
      }
      ```

      Step 1 (S): `Control.StateHasChanged`, `InvalidateTree` and `Refresh` set it; `ControlRendererJob` waits on it with a timeout of one second instead of `Sleep(1)`, and keeps `OnIdle` on the timeout. Step 2 (S): `Buffer.Merge` sets a second signal that `ConsoleBufferRendererJob` waits on (with its 100 ms resize check as the timeout). Step 3: lengthen both fallbacks (the profiling item suggests 30 s), drop the Sixel workaround if it is no longer needed, rename the two tests. Step 4: replace the `Desktop.RunAsync` loop with `await Task.Delay(Timeout.Infinite, token)`, and drop `TimerResolution` once no loop sleeps 1 ms (the key reader has to be on its own signal first; the Posix publisher also sleeps 1 ms). Step 5, after finding 54: a tree version per root instead of the static.
    - **Effort:** M overall; steps 1, 2 and 4 are S each.
    - **Risk of the change:** a path that changes the screen without setting the signal shows the change only at the fallback. `ControlRendererJobTest`, `ConsoleBufferRendererJobRunTest` and the end-to-end suite (which waits on drawn text) catch a missed wake-up; keep the fallback at one second until the suite is green with the signal.

57. **A failing `Draw` is swallowed in five places under four policies, and none reaches the log** — **Medium**, kind: consistency, testability.
    - **Where:** [ControlRendererJob.cs:40](../../iConsole/Jobs/ControlRendererJob.cs) (empty `catch`); [Control.cs:379](../../iConsole/Controls/Control.cs) (`Debug.WriteLine`, compiled out of a release build; the call uses the `(message, category)` overload, so the text is never formatted); [Control.cs:438](../../iConsole/Controls/Control.cs) (written to the render dump, which is off unless `ITERMINAL_RENDER_DUMPS` is set); [ConsoleBufferRendererJob.cs:361](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) (`Debug.WriteLine`); [Job.cs:23](../../iConsole/Jobs/Job.cs) (empty `catch` around the whole job). The only diagnostic that reaches Serilog from the render path is the stall report: `MainLoopWatchDog` raises `Stalled` and `Recovered`, and [MainLoopWatchDogLoggingHostedService.cs](../../iTerminal.Core/Services/Diagnostics/MainLoopWatchDogLoggingHostedService.cs) logs them.
    - **Problem:** a control whose `Draw` throws keeps `HasStateChanged` set, so `GetControlsToRender` picks it up again and it throws on every pass, about a thousand times a second, while its rectangle shows whatever was there before. In a release build nothing is written anywhere, so a user report "this panel stopped updating" has no trace in the log. Principle: explicit contracts (error behaviour), consistency.
    - **Improvement:** one reporting path in `iConsole`, logged by the app the same way as the stalls:

      ```csharp
      // iConsole/Diagnostics/MainLoopWatchDog.cs (or a separate RenderErrors class, registered beside it)
      public event EventHandler<RenderErrorEventArgs>? RenderFailed;   // raised once per control type until it draws again
      public void ReportRenderError(IControl control, Exception exception);
      ```

      `Control.Render`, `Control.Draw` and both render jobs call it (keeping the dump line where there is one), and `MainLoopWatchDogLoggingHostedService` writes it with Serilog. `Control` reaches it the way it reaches `Dump` today, through the property the desktop sets.
    - **Effort:** S to M.
    - **Risk of the change:** a log flood if the once-per-type rule is wrong; a unit test that makes a control throw twice and asserts one log entry covers it. `ControlRendererJobTest` covers the loop.

58. **`IBuffer` is the drawing surface and the compositor in one interface, so `OffscreenBuffer` stubs half of it** — **Low**, kind: interface.
    - **Where:** [IBuffer.cs:6](../../iConsole/Buffers/IBuffer.cs) has 11 members. Controls use `Size`, `Cursor`, `Write` and `SetCursorPosition`; `SyncLock`, `Layers`, `MergedLayer`, `Merge`, `UpdateLayers` and `Resize` are used only by the two jobs, `Desktop` and `Buffer` itself, plus `ScreenRecorder.Capture` ([ScreenRecorder.cs:37](../../iConsole/Diagnostics/ScreenRecorder.cs)), which reads `MergedLayer`. `OffscreenBuffer` (the `ScrollView` target) implements the compositor half as stubs: an empty `Layers`, a `MergedLayer` that allocates a new blank layer on every read, an empty `Merge` and an `UpdateLayers` that returns nothing ([OffscreenBuffer.cs:32](../../iConsole/Buffers/OffscreenBuffer.cs), lines 34, 96 and 100). `IBuffer` appears on 386 lines in 205 files of the three product projects, nearly all of them `Draw(IBuffer buffer)`.
    - **Problem:** a new offscreen or recording target has to invent answers for members it has no meaning for, and a control can reach `Layers` or `Merge` from `Draw`, which would break the single-merge rule of the control renderer. Principle: interface segregation.
    - **Improvement:** split the interface; `Draw(IBuffer)` keeps its signature.

      ```csharp
      public interface IBuffer            // what a control draws on
      {
          Size Size { get; }
          Cursor Cursor { get; set; }
          void Write(int zOrder, Position position, Size size, ConxelString conxelString);
          void SetCursorPosition(Position position, bool isVisible);
          void Clear();
      }

      public interface ICompositeBuffer : IBuffer   // what the desktop and the render jobs compose
      {
          Lock SyncLock { get; }
          ConcurrentList<BufferLayer> Layers { get; }
          BufferLayer MergedLayer { get; }
          void Resize(Size newSize);
          void Merge();
          IEnumerable<int> UpdateLayers(int maxZOrder);
      }
      ```

      `Buffer`, `MockBuffer` and `ScreenBuffer` implement `ICompositeBuffer`; `OffscreenBuffer` only `IBuffer`. `IDesktop.Buffer`, `ConsoleBufferRendererJob.Buffer` and `ScreenRecorder.Capture` take `ICompositeBuffer`. Register `Buffer` once and forward both interfaces to it, so `InstantiateAllTypesTest` still resolves every constructor.
    - **Effort:** M (mechanical; most of the work is in tests that call `Merge` through an `IBuffer`, to be counted with `Grep` first).
    - **Risk of the change:** breaking for any project outside the solution that calls a compositor member through `IBuffer` or implements `IDesktop` (none is known in this repository; **unverified** for the other users of iConsole). The compiler finds every caller inside the solution.

59. **Two `RenderingDumpHelper` instances, and the second deletes what the first wrote** — **Low**, kind: lifetime, cohesion.
    - **Where:** `IRenderingDumpHelper` is not registered (no line in [iConsoleApplicationBuilderExtension.cs:86](../../iConsole/Application/iConsoleApplicationBuilderExtension.cs) or elsewhere), so `Desktop` ([Desktop.cs:40](../../iConsole/Desktops/Desktop.cs)) and `ConsoleBufferRendererJob` ([ConsoleBufferRendererJob.cs:77](../../iConsole/Jobs/ConsoleBufferRendererJob.cs)) each build their own. `Desktop.RunAsync` starts the session (line 152) and writes the initial-state dumps (line 168); then the render job starts, and its `OnStart` (line 100) starts a second session, which deletes every file in the folder ([RenderingDumpHelper.cs:54](../../iConsole/Helper/RenderingDumpHelper.cs)). The folder is the same for every process ([RenderingDumpHelper.cs:43](../../iConsole/Helper/RenderingDumpHelper.cs)). The dump text is built in two classes: five public static methods, about 150 lines, sit in [ConsoleBufferRendererJob.cs:597](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) to line 767 beside `RenderingDumpHelper`, and `MaxDumpHeight` and `MaxDumpWidth` are declared in both (line 22 and [RenderingDumpHelper.cs:16](../../iConsole/Helper/RenderingDumpHelper.cs)).
    - **Problem:** the developer who sets `ITERMINAL_RENDER_DUMPS=1` to debug a blank start-up screen does not get the `buffer-initial-state` files that exist for that case, and two instances append to one `session` trace under two different locks. The render job is a third of a frame-dump formatter. Principle: ownership (one instance per session), single responsibility.
    - **Improvement:** register `services.AddSingleton<IRenderingDumpHelper, RenderingDumpHelper>()` in `AddiConsoleCore` (both constructors already take it as an optional argument), and move the five static methods and the two constants into `RenderingDumpHelper`. Callers to move: [Desktop.cs:303](../../iConsole/Desktops/Desktop.cs) and nine calls in `iConsole.Test/Jobs/RenderingJobsTest.cs`.
    - **Copies:** 2 helper instances; 2 pairs of constants; about 150 lines move, none are deleted. Not drifted.
    - **Effort:** S.
    - **Risk of the change:** `RenderingJobsTest` (the dump formatting); a dump run by hand confirms that the initial-state files survive.
    - **unverified:** read from the start-up order, not from a dump folder.

60. **The desktop keeps a list of screens, but only the first is ever used** — **Low**, kind: interface.
    - **Where:** `Screens` is a `ConcurrentList<IScreen>` on `IDesktop` ([IDesktop.cs:16](../../iConsole/Desktops/IDesktop.cs)), filled only in the constructor ([Desktop.cs:60](../../iConsole/Desktops/Desktop.cs)). Key routing takes `screens[0]` (line 337), resize takes `Screens[0]` (line 272), and three prompt services do the same. `ControlRendererJob` loops over all screens ([ControlRendererJob.cs:76](../../iConsole/Jobs/ControlRendererJob.cs)) and merges each into the one `MergedLayer`, so a second screen would overwrite the first.
    - **Problem:** the type promises several screens and the pipeline supports one; a developer who adds a second gets a screen that is drawn and then overdrawn. Principle: explicit contracts.
    - **Improvement:** state the single-screen contract: add `IScreen Screen { get; }` to `IDesktop`, move the `First()` callers to it, and keep `Screens` (used by the screen manager dialog) with an XML comment that it holds one entry. Removing `Screens` is a breaking change and is not needed.
    - **Effort:** S.
    - **Risk of the change:** none in behaviour; the compiler finds the callers.

**What works well**

- The split of the two jobs: controls draw into per-Z-order layers on one thread, and the writer only reads the merged layer under `Buffer.SyncLock`, so the terminal is never written from a key handler.
- The diff writer: a SIMD byte compare per row, one write per run of changed cells, synchronized output bracketing each frame, and `LastBuffer` marked unknown (not blank) after a resize or a lend, so a matching blank never hides a cell ([ConsoleBufferRendererJob.cs:289](../../iConsole/Jobs/ConsoleBufferRendererJob.cs), line 93).
- Compositing by the cells each row actually wrote (`BufferLayer` row extents), with a comment that names the two bugs it fixed. `RepairWideCharacters` runs once on the merged layer, the one place it can see both halves.
- The Sixel overlay is drawn only while the cells under it are still the blank the control painted, so a toast or a menu over it never leaves pixels behind.
- `IConsoleDriver` is small, and the frame, graphics and cursor-shape members have default bodies, so a test driver needs only the basics. The loops that write to the terminal bracket each pass with `ConsoleOwnership`.
- The second start-up wave (background jobs after `FirstFrameRendered`) and the per-pass reuse of the collections in both jobs.

**Research cross-reference**

- Profiling overview, item 1: finding 56 is its structural side and gives the steps; the measured cost is the profiling item's. Ranked Medium here because it costs CPU and traffic, not data; it is still the first change to make in this scope.
- The whole-repository pass of 2026-11-21, research cross-reference (the per-root change signal and the static `Control._treeVersion`, [Control.cs:43](../../iConsole/Controls/Control.cs)): finding 56 step 5 is that decision, and it waits for finding 54 so that one thread owns the tree.
- Design review, finding 25 (folder selector rows cut once at a width and not again after a resize): a control-level resize gap; finding 54 does not fix it, but after 54 a resize reaches every control on the render thread, where a re-cut can run safely.
- Console features overview: synchronized output and diff rendering are recorded as built; this review agrees.

**Suggested order**

1. Quick wins, S: finding 55 (one clock), finding 59 (one dump helper), finding 60 (single-screen contract).
2. Finding 57 (render errors reach the log) before finding 54, so that the change of thread in 54 has a log that shows what breaks.
3. Finding 54 (resize on the render thread).
4. Finding 56, steps 1 and 2, then 3 and 4; step 5 after 54.
5. Finding 58 when the buffer types are touched anyway; it does not depend on the others.

## Interfaces and seams

Reviewed on 2026-11-24, scope "Interfaces and seams", within the whole-repository pass at `c5c693b3` on `fix/build-warnings-3` (see that section). No review had covered this scope. Read: the central contracts of `iConsole` (`IContentModel` with `IFileSystem`, `IContentModelService`, `IDesktop`, `IBuffer`, `IControl`, `ICommand`), the eight contracts in `iTerminal.Core/Extensions` with their one implementation each (`WidgetContributions.cs`) and their consumers (`ToolsMenuItem`, `HotKeys`, `TerminalMenuBar`, `UiService`, `StartupWarmUp`), `ISettingsService`, `IExternalProcessRunner`, and the tests that touch the contracts (`WidgetsApplicationBuilderExtensionTest`, `ToolsMenuItemTest`). Counted with `grep` across the eight product projects: the clock, process and HTTP seams, the literal panel names, and the members of each interface. Not done: no build, no test run, no run-time check. Re-checked on 2026-11-29 at `6e467c64` in the whole-repository pass: findings 62 and 64 still hold; the studio is a second implementer of the contracts (finding 62), and its `ISolutionDialogFactory` is the factory-shaped contract that finding 62 proposes. Re-checked on 2026-12-02 at `4af5bc13` in the whole-repository pass: findings 62 and 64 still hold. Read for this pass: `IPseudoTerminalService` and its tests, `IBottomBar`, `IBottomBarContribution` and their consumers (`Content`, `SwitchBottomBarCommand`, `WorkspaceLayoutService`, `UiService`), and `ICopilotRuntime`. Findings 80 and 82 were added.

**Summary**

- The seams to the outside world exist and are mostly used. Processes go through `IExternalProcessRunner` in 30 files, but 18 files of `iTerminal.Core` still start 39 processes themselves (finding 43 names the copies that matter). The 21 `HttpClient`s in 17 files each have a constructor seam (an injected client or handler), which is what the tests and the sandbox use; no `IHttpClientFactory` is needed for that. `DateTime.Now` and `UtcNow` appear 87 times in `iTerminal.Core` against 23 files that take `ITimeProvider` or `TimeProvider`; the one place where that causes a fault is finding 55.
- The large or leaky interfaces already have findings: `IFileSystem` and `IContentModel` (36), `IBuffer` (58), `IFileToTextConverterService` (20), `IUiService` (35), `IUpdateService` (28).
- New on 2026-12-02: the pseudo-terminal and the Copilot SDK each sit behind a small seam the tests use (`IPseudoTerminalService`, `ICopilotRuntime`), but the Windows output path behind the first has no running test (finding 80), and the bottom slot's contract no longer matches what plugs into the slot (finding 82).
- New in this pass: the extension contracts of #824 carry built dialogs and a free-string menu group (finding 62), and a panel is named by a string defined in two classes (finding 64).

**Findings**

62. **The extension contracts hand over built dialogs and a free-string menu group, so one widget dialog exists three times and a mistyped group drops its entry without a word** — **Medium**, kind: interface, lifetime.
    - **Where:**
      - [IToolsMenuContribution.cs:11](../../iTerminal.Core/Extensions/IToolsMenuContribution.cs): `string Group`. Its comment (`:7`) lists five names; the menu knows six ([ToolsMenuItem.cs:94](../../iTerminal.Core/Controls/MenuBar/ToolsMenuItem.cs), with "media"), and two widgets use the sixth ([WidgetsApplicationBuilderExtension.cs:115](../../iTerminal.Presentation.Widgets/Application/WidgetsApplicationBuilderExtension.cs) and `:116`). A contribution whose group is not in the dictionary is skipped ([ToolsMenuItem.cs:140](../../iTerminal.Core/Controls/MenuBar/ToolsMenuItem.cs)), and no test asserts that each contribution lands in a submenu (`WidgetsApplicationBuilderExtensionTest` has two tests, neither about groups).
      - Built commands, not factories: `AddToolsMenuEntry` resolves the dialog when the contribution is resolved ([WidgetsApplicationBuilderExtension.cs:141](../../iTerminal.Presentation.Widgets/Application/WidgetsApplicationBuilderExtension.cs)), and the three hot keys resolve the same transient dialogs again (`:118` to `:123`; registrations at `:55`, `:83` and `:88`).
      - New since 2026-11-24: the Development studio contributes a Tools entry the same way, with the group as the free string `"sys"` and the dialog resolved when the contribution is resolved ([DevelopmentStudioApplicationBuilderExtension.cs:46](../../iTerminal.Application.DevelopmentStudio/Application/DevelopmentStudioApplicationBuilderExtension.cs) and `:47`). The same project's `ISolutionDialogFactory` ([ISolutionDialogFactory.cs:9](../../iTerminal.Core/Extensions/ISolutionDialogFactory.cs)) builds its dialog only when called, so the two shapes now sit side by side.
      - [IOpenableDialogContribution.cs:12](../../iTerminal.Core/Extensions/IOpenableDialogContribution.cs): `Dialog Resolve(IServiceProvider services)`. The only implementation calls `GetRequiredService` ([WidgetContributions.cs:23](../../iTerminal.Presentation.Widgets/Application/WidgetContributions.cs)), so the contract passes the container to the plug-in, and [UiService.cs:72](../../iTerminal.Core/AI/UiService.cs) gets a new transient instance on every AI call.
    - **Problem:** the contracts exist so that a feature can plug in without Core naming it, but they copy the two weaknesses of finding 32 into a public seam. `TranslatorDialog`, `CurrencyConverterDialog` and `StockBrowserDialog` are built before the first frame, twice each, and a third time when the AI opens one, so the text typed into the translator from its hot key is not there when the menu or the AI opens it. A widget that writes "network" instead of "net" never appears in the menu, and nothing fails. `Resolve(IServiceProvider)` lets an implementer do anything with the container, which makes the contract hard to fake and hides what it needs. Principle: explicit contracts, ownership and lifetime, interface segregation.
    - **Improvement:** two steps, each one pull request. Both change only `iTerminal.Core.Extensions`, which has two implementers (`iTerminal.Presentation.Widgets` and, since #854, `iTerminal.Application.DevelopmentStudio`) and no caller outside the solution, so nothing outside breaks.
      1. (S) Type the group and test it:

         ```csharp
         // before
         public interface IToolsMenuContribution { string Group { get; } ICommand Command { get; } }
         // after
         public enum ToolsMenuGroup { Files, Media, Network, Office, Games, System }
         public interface IToolsMenuContribution { ToolsMenuGroup Group { get; } ICommand Command { get; } }
         ```

         `ToolsMenuItem` keys its dictionary by the enum; the nine `AddToolsMenuEntry` calls and the studio's `DevelopmentStudioToolsMenuEntry` change their group argument.
      2. (M) Share one command per dialog and resolve it on first use. Register each widget command once (`services.AddSingleton<TranslatorDialogCommand>()`), let the Tools entry and the hot key take that instance, and give the command the dialog factory of finding 32 (`IDialogFactory<TDialog>`) instead of the dialog. Replace `Resolve` by a type:

         ```csharp
         // before
         Dialog Resolve(IServiceProvider services);
         // after
         Type DialogType { get; }   // UiService resolves it once and runs the shared command
         ```

         Callers: 1 (`UiService`); implementations: 1 (`OpenableWidgetDialog<TDialog>`).
    - **Effort:** S for step 1, M for step 2.
    - **Risk of the change:** step 2 moves a dialog's construction to its first open, so a constructor that does I/O shows on the key path; the end-to-end `DialogsTest` opens the widget dialogs by key, and `ToolsMenuItemTest` and `TerminalMenuBarTest` (which build widget dialogs today) need the factory.

80. **The Windows embedded terminal's output and input have no running test, while its page says the Windows CI job verifies it** — **Medium**, kind: testability, documentation.
    - **Where:**
      - [WindowsPseudoTerminalTest.cs:43](../../iConsole.Test/Pty/WindowsPseudoTerminalTest.cs) and `:60`: `[Ignore]` on `Output_IsDeliveredAndTheExitCodeIsReported` and `Input_ReachesTheProgram` since #953 (2026-12-01). Its message: on the Windows runner "the pseudo-console never renders the program's text", "the failure is in the rendering, which has not been traced yet". The three tests left (`:77`, `:90`, `:97`) cover disposal and the command-line quoting, not the bytes.
      - `[Ignore]` skips the two tests on every machine, so a developer on Windows does not run them either. The Linux back end and the emulator have their own tests, which pass on Linux only.
      - [embedded-terminal.md:42](../architecture/ui-framework/embedded-terminal.md): "Verified by the Windows CI job only (`WindowsPseudoTerminalTest`); the Linux development machine cannot run it."
      - #948 to #951 (the ConPTY back end, its queries and the output drain) landed in the three days before; the drain of #951 is exactly the path the ignored output test checks.
    - **Problem:** the shell pane ships in the Windows MSI, and its central path, program output reaching the screen and keys reaching the program, is checked by no test anywhere. Whether the CI failure is the runner (no interactive session) or a defect in the back end is unknown, and the page tells a reader the opposite of the state. Principle: testability seams, explicit contracts.
    - **Improvement:** in one pull request: replace the two `[Ignore]` attributes with a skip for the CI runner only (`if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true") Assert.Inconclusive(reason)`), so they run on a Windows developer machine; add a pane test that feeds a recorded ConPTY output stream (bytes captured once on Windows, kept as a test fixture) through a fake `IPseudoTerminalService`, so the Windows output path of the emulator runs on every platform; and correct `embedded-terminal.md:42` to say which tests run where and that the CI failure is open.
    - **Effort:** S.
    - **Risk of the change:** none at run time. If the two tests fail on a developer's Windows machine too, the back end has a defect, which is what they are for.

64. **A panel is named by a string, defined in two classes in `iTerminal.Core` and in none in the framework whose interface takes it** — **Low**, kind: interface, consistency.
    - **Where:** [IContentModelService.cs:10](../../iConsole/Interfaces/IContentModelService.cs) and `:11` (`string FocusedPanel`, `string LastFocusedPanel`), `:16`, `:17` and `:21` (`AddContentBrowser(string name, …)`, `AddContentModel(string name, Url url)`, `SetUrlAsync(string name, Url …)`). The values are defined twice, as `Content.Left`/`Right` ([Content.cs:18](../../iTerminal.Core/Controls/Contents/Content.cs), 20 uses) and `ContentModelService.Left`/`Right` ([ContentModelService.cs:508](../../iTerminal.Core/Services/ContentModelService.cs), 23 uses), and written out as `"RightPanel"` in [WorkspaceManagerDialog.cs:685](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs). The tests write the literals 104 times in 27 files. [AiPanelTools.cs:145](../../iTerminal.Core/AI/AiPanelTools.cs) maps the names to "left" and "right" for the model, and `:110` back.
    - **Problem:** a mistyped name compiles and finds no panel, the two constant pairs can drift, and `iConsole`, which owns the interface, has no name to pass. Principle: explicit contracts, one place per decision.
    - **Improvement:** one constant class beside the interface, and the two existing pairs forward to it (additive, so no public member goes):

      ```csharp
      // iConsole/Interfaces/PanelNames.cs (new)
      public static class PanelNames
      {
          public const string Left = "LeftPanel";
          public const string Right = "RightPanel";
      }
      // Content and ContentModelService
      public const string Left = PanelNames.Left;
      public const string Right = PanelNames.Right;
      ```

      Replace the literal in `WorkspaceManagerDialog` and the test literals when the files are touched. Keep the strings rather than an enum: workspace layouts store `FocusedPanel` as text ([WorkspaceLayoutService.cs:65](../../iTerminal.Core/Services/Workspaces/WorkspaceLayoutService.cs)), and an enum would change both `IContentModelService` and the saved files.
    - **Effort:** S.
    - **Risk of the change:** none in behaviour; the values stay the same. `WorkspaceLayoutServiceTest` and `AiPanelToolsTest` cover the two places that read the names.

82. **The bottom slot's contract carries one bar, its only implementation is in Core, and the shell pane bypasses it as a concrete optional parameter** — **Low**, kind: interface, consistency.
    - **Where:**
      - [IBottomBarContribution.cs:7](../../iTerminal.Core/Extensions/IBottomBarContribution.cs) says it is the bar "a feature outside iTerminal.Core adds under the content", with one `Bar`. Its only implementation is Core's AI bar, [AiBottomBarContribution.cs:11](../../iTerminal.Core/Controls/Terminals/AiBottomBarContribution.cs), registered in Core ([iTerminalApplicationBuilderExtension.cs:147](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs)).
      - The shell pane of #947 is a second bar in the same slot. It reaches `Content` as a concrete optional constructor parameter, `EmbeddedTerminalPane? embeddedTerminal = null` ([Content.cs:53](../../iTerminal.Core/Controls/Contents/Content.cs)), beside `IBottomBarContribution? bottomBar = null` (`:49`).
      - The slot is a closed three-way enum, [BottomBarMode.cs:7](../../iTerminal.Core/Controls/Contents/BottomBarMode.cs) (`Ai`, `Terminal`, `Shell`), used 27 times in `Content`: the cycle (`:144`), the switch (`:192`), the visibility (`:413` to `:415`) and the workspace projection (`:123`). The switcher lists the three by hand ([SwitchBottomBarCommand.cs:53](../../iTerminal.Core/Commands/SwitchBottomBarCommand.cs) to `:72`), and workspaces store the choice in their own `WorkspaceBar` ([WorkspaceLayoutService.cs:26](../../iTerminal.Core/Services/Workspaces/WorkspaceLayoutService.cs), which finds `Content` through the service provider).
      - The contract also closes a construction cycle that `UiService` breaks with the service provider: "Content → IBottomBarContribution (the AI bar) → IAiChatService → IUiService → Content" ([UiService.cs:14](../../iTerminal.Core/AI/UiService.cs)).
    - **Problem:** the contract promises an extension point that cannot be used: a feature outside Core cannot add a fourth bar (the studio's Copilot chat, a log tail) without editing the enum, `Content` in four places, the switcher and the workspace model, about five files. The two bars Core does have arrive by two different routes, and a missing registration of either is a silent `null`. Principle: interface segregation and explicit contracts (a contract matches its use), evolution cost.
    - **Improvement:** pick one of two, and write it down in `ui-framework.md`:
      1. (S) Admit that the slot is Core's: inject `AiPromptBar` and `EmbeddedTerminalPane` directly (both are Core types), drop `IBottomBarContribution` and `AiBottomBarContribution`, and keep `IBottomBar` as the shared shape. Nothing outside the solution implements the contract.
      2. (M) Make it a real extension point: `IBottomBarContribution` returns a list of `(string Id, string Title, IBottomBar Bar)`, `Content` cycles through the registered bars in registration order with the command line kept as Core's own, and `WorkspaceBar` stores the id. The shell pane and the AI bar register as contributions like any other.
      ```csharp
      // option 2: before
      public interface IBottomBarContribution { IBottomBar? Bar { get; } int BarHeight { get; } }
      // after
      public sealed record BottomBarEntry(string Id, string Title, IBottomBar Bar, int BarHeight);
      public interface IBottomBarContribution { IEnumerable<BottomBarEntry> Bars { get; } }
      ```
    - **Effort:** S (option 1); M (option 2).
    - **Risk of the change:** saved workspaces hold `WorkspaceBar` values, so option 2 needs a mapping from the old names; `WorkspaceLayoutServiceTest`, `ContentBehaviourTest` and `SwitchBottomBarCommand`'s tests cover the slot.

**What works well**

- `ICommand.CanExecute` states its contract in the type since #831: answer from memory, no I/O, no process, no wait ([ICommand.cs:20](../../iConsole/Commands/ICommand.cs)).
- `ISettingsService` is five members, and `IConsoleDriver`, `IExecutableDisassembler` and `IStructuredDocumentParser` give default bodies or state their threading in the type, so a fake implements only what it needs.
- The extension contracts are small (one to three members each) and owned by the layer that consumes them, which is the right direction; finding 62 is about what they carry, not about where they are.
- Every outside-world service the end-to-end suite must not reach has an interface and a `SandboxServices` replacement, including the widget providers added in #822.

**Research cross-reference**

- Design review, finding 36 (resolved in #835 with `FormPanel`): the same release shows that a shared control removes hand-written key handling; finding 45 now builds on it.
- AI overview: no item covers the AI's dialog tool; findings 35 and 62 together decide which dialogs the AI can open and which instance it gets.

**Suggested order**

1. Finding 80 (S), then finding 62 step 1 and finding 64 (S each, no dependencies).
2. Finding 62 step 2 together with the factory of finding 32, after finding 18.
3. Finding 82: option 1 (S), unless the maintainer wants the bottom slot to be an extension point (option 2, M).

## Resolved

- **Finding 87 (two untracked draft folders, `iTerminal.DevelopmentStudio/` and `iTerminal.DevelopmentStudio.Test/`)** — removed from the working tree on 2026-12-12. Each held one `.cs` file and build output: `SolutionFilePickerDialog` and its test. Neither was committed, the history has no commit that adds them, and no tracked file names them; `OpenSolutionDialog` covers the same job. Verification: `git status` is clean.
- **Finding 65 (closing the Development studio leaves its background build and test running)** — resolved in #900 (`20b23f93`), merged to `main`. `CloseAsync` cancels `_backgroundCts` and clears the pending request, as a forced command does, so a studio closed during a build no longer leaves that build running when it is reopened.
  - `DevelopmentStudioDialogTest.ClosingTheStudioCancelsTheBackgroundRunSoReopeningDoesNotBuildTwice` holds a background build open with `FakeProcessRunner.HoldUntilCancelled`, presses Ctrl+W and checks the build is cancelled and nothing starts after it. It failed before the change.
  - Verification: `DevelopmentStudioDialogTest` 66 of 66 passed with the change. Not run: the full suite and the end-to-end suite.
  - Still open from the finding, not done by #900: step 2 (one `StudioRunCoordinator` per folder, which also covers a second studio opened while the first is still open) and the cancellation of background runs at application shutdown (`IHostApplicationLifetime.ApplicationStopping`).
- **Finding 63 (`Svg.Skia` 5.2.4 and `ZstdSharp.Port` 0.9.1 waiting)** — resolved in #880 (`619ece9d`), merged to `main` on 2026-11-28, together with `SkiaSharp` 4.158.0 and the WiX 7 move that finding 75 is about. Checked on 2026-11-29: both are on the latest stable version and have no advisory. Not checked here: the archive and decoder tests that the finding asked for; the commit's own verification is in its pull request.
- **Finding 31 (`CanExecute` reaches the network on every draw; the contract is not on `ICommand`)** — resolved in #831 (`076107da`), merged to `main` on 2026-11-23.
  - The F3 and F4 gates (`ViewFileDialogCommand`, `EditTextFileDialogCommand`) and the F6 rename gate (`RenameDialogCommand`, through `FocusedEntry.ActionableUrl(model, fromListing: true)`) ask `ContentModelListing`. A remote drive answers from its listing with no I/O; the other drives answer as before.
  - `ContentModelAsyncDrive` uses the same `ContentModelListing.FindListed`, so the lookup exists once.
  - The contract is on `ICommand.CanExecute`: answer from memory, with no I/O, no process and no wait.
  - `IRuntimeDependencyService.IsReady` lets `RuntimeDependencyDialog.HasWork` answer `false` until the first probe has landed, so the Tools command no longer waits for it.
  - Changed from the finding: `ContentModelRemoteDrive.ExistsFile` and `ExistsFolder` still ask the server. The copy, move and compress tasks read them on a background task as the overwrite check; answering from the listing would let a file made after the last listing be overwritten without a prompt. The gates above are the only callers that changed.
  - Not run: a real SSH, SMB, FTP or WebDAV server, so the draw-time cost is confirmed by reading the code, not measured.
  - Verification: the solution builds (0 errors); `iTerminal.Core.Test` 5896 passed, 51 skipped; `iTerminal.Test` 482 passed, 2 skipped.
- **Finding 30 (the SSH drive puts unquoted paths into shell commands)** — resolved in #831 (`076107da`), merged to `main` on 2026-11-23.
  - `iTerminal.Core/Services/SshCommands.cs` builds every remote command line. `Quote` puts each path in POSIX single quotes (an embedded `'` becomes `'\''`), and `--` ends the options before each path.
  - Folder deletes without recursion use `rmdir`, so a folder with contents is refused instead of being removed by a bare `rm` that failed on it. The `cd` before a user's command quotes the working folder too.
  - The user's own command text is not quoted; it stays the user's shell text.
  - Verification: `SshCommandsTest` covers the quoting, the dashed and the spaced names, and the copy and move flags. Not run: an SSH server, so the remote behaviour is confirmed by the strings only.
- **Finding 10 (`iTerminal.Core` references the Windows input plug-in)** — resolved in #805 (`8724e369`): the `ProjectReference` to `iConsole.Inputs.Windows` is removed from `iTerminal.Core.csproj`. Nothing in `iTerminal.Core` used it. Verification: `dotnet build iTerminal.slnx` succeeds (0 errors, 12 warnings); the test suites and the end-to-end suite were not run.
- **Finding 24 (`Svg.Skia` repeated in `iTerminal.Core`)** — resolved in #805 (`8724e369`), with the first option. The `Svg.Skia` line is removed from `iTerminal.Core.csproj`, with a comment that SkiaSharp and Svg.Skia arrive through `iTerminal.Application.Media.Video` and `iTerminal.Application.Formats`, which own their versions and natives. The version stays 5.2.3 in `iTerminal.Application.Formats`. Verification: the solution build succeeds; the decoder tests were not run.
- **Finding 26 (unused `ZXing.Net` in `iTerminal.Application.Formats.Test`)** — resolved in #805 (`8724e369`): the `PackageReference` is removed from `iTerminal.Application.Formats.Test.csproj`. Verification: the solution build succeeds; the tests were not run.
- **Finding 16 (one "stays inside the folder" check for archives)** — resolved in #803 (`8cedca9a`). `iTerminal.Core/Helper/ArchivePaths.Inside` is the single check, and `ArchiveExtractionService` (the former `SafePath`), `ReleaseArchive` and `UpdateService` (which still throws on a refused entry) all call it; both libraries are kept.
  - The rule is the `ArchiveExtractionService` rule: backslashes are separators, leading slashes are dropped (the entry stays inside), names with a colon are refused, and case is ignored on Windows only.
  - Behaviour changes on the two BCL extractors: a case-only folder difference on Linux now counts as a different folder (the update check was looser), and a colon in a release entry name is refused on Linux too.
  - The escape cases are covered by `ArchiveExtractionServiceTest.OnlyPathsInsideTheTargetAreSafe`, which now calls the helper.
  - Run on Linux: the `iTerminal.Core.Test` tests whose names match `Archive`, `ReleaseArchive` or `UpdateService` (256 passed, 0 failed). Not run: the Windows path (the case-insensitive branch), which the Windows CI job covers.
- **Finding 23 (the host is never disposed, and `--update` ignores Ctrl+C)** — resolved in #804 (`d158ad1c`; the same change as `38ed0b4b` on `fix-application-lifetime`).
  - `iConsoleApplication` implements `IAsyncDisposable` and disposes the host without stopping it.
  - `Program.cs` disposes the app on the `--update` path and on the run path, after `RunAsync` has stopped the host and before `PendingRelaunch` can replace the process.
  - `--update` takes Ctrl+C through `Console.CancelKeyPress`: the first press cancels the check or the download, a second one ends the process. `UpdateCommandLine` reports a cancelled run as a failure (exit code 1, "The update was cancelled") instead of "up to date".
  - Verification: `iConsole.Test` (5073) and `iTerminal.Core.Test` (6341) pass; the end-to-end suite and a real Ctrl+C during a download were not run.
- **Finding 2 (third-party notices in the releases)** — resolved in #789 (`a8cd3721`). `iTerminal/Build/ThirdPartyNotices.targets` runs after `Publish` and calls `iTerminal.ThirdPartyNotices`. That tool writes `THIRD-PARTY-NOTICES.txt` for the runtime being published, with packages from `project.assets.json`, licences from the nuspecs, and `Licenses/Overrides.txt` for the two packages that state none, and copies the project `LICENSE` beside it. Every installable form publishes first, so the MSI, the deb, the rpm, the tarballs and the portable archives carry both files, and the RPM licence field is `MIT`. What remains around it is finding 40 (the generator outside the solution, warnings only) and the `Package.wxs` comment in finding 15.
- **Finding 22 (launch-option contract and mistyped switches)** — resolved in #788.
  - `LaunchOptions.UnknownSwitches` lists the unmatched tokens that start with `-`; `Program.cs` writes one warning line per switch to standard error and still starts the interface.
  - `ElevationService.SelfCommand` drops `--wait-for-parent` together with its value.
  - The `LaunchOptions` XML comment and `build-and-packaging.md` now give the true reason.
  - Left as it is, and documented on that page: `iConsoleApplication.CreateBuilder(string[] args)` does not read `args`.
  - Not checked at run time: whether the warning stays visible once the interface takes over the screen (**unverified**).
- **Finding 21 (namespaces of `iTerminal.Application.Formats`)** — resolved in #787: the format implementations moved from `iConsole.*` to `iTerminal.Application.Formats.*`, and their tests to `iTerminal.Application.Formats.Test.*`. The contracts that `iConsole` declares keep their namespaces, so a `using iConsole.Services;` now names the assembly that holds it.
- **Finding 17 (format implementations in two homes)** — resolved in #781: the Parquet, HDF5 and SQLite readers, the executable analyzer with its PE, ELF and Mach-O parsers, and their packages moved from `iTerminal.Core` to `iTerminal.Application.Formats`. Their tests moved to `iTerminal.Application.Formats.Test`, and their registrations into `AddFileFormats`. #802 later moved the remaining readers and parsers.
- **Finding 1 (`Svg.Skia` at two major versions)** — resolved by finding 8: `Svg.Skia` is 5.2.3 everywhere, and since #805 it is in one project file.
- **Finding 8 (`iConsole` carries the file-format packages)** — resolved in #779: the format readers, renderers, converter and their packages moved to `iTerminal.Application.Formats`, and their unit tests to `iTerminal.Application.Formats.Test`. `iConsole` keeps only the interfaces its dialogs use, and the readers of formats with no third-party package (Csv, Dbf, Har, Json, Xml, Markdown and the XPS document model).
- **Finding 11 (patch and minor updates waiting)** — resolved in #777: `coverlet.collector` 10.1.1, `Microsoft.Extensions.AI` and `.OpenAI` 11.0.1, `SSH.NET` 2026.0.1, `SkiaSharp` and its Linux natives 4.157.0, and `Tomlyn` 2.11.1. `OpenMcdf` stays at 3.3.0 on purpose (finding 25).
- **Finding 12 (Playwright 1.65 makes every user download the driver again)** — resolved in #777: both references are on 1.65.1 together.
- **Finding 13 (YamlDotNet two major versions behind)** — resolved in #777: 18.1.0, now in `iTerminal.Application.Formats`.

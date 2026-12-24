# Feature proposals

> Rounds 1 and 2 were written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. Their text keeps the names of that time; the "Re-check" line under each gives the present state.

## How to use this document

Each proposal is one slice that can be delivered as one `/incremental-improvement` pull request. Statuses are Proposed, Planned, Built and Rejected. The planner appends one round per run. Built proposals are removed; their ids are not used again (next free id: P62). Sources are the documents in `Documentation/research/`, `Documentation/QA/qa-overview.md`, and the source tree, which is the authority when they disagree.

## Proposal index

In rank order: defects (ranks 1 to 25, data loss first), then revisions and new features, then build and test upkeep. Defects were read in the source unless the entry says otherwise; nothing was built or run for this round.

| Rank | Id | Title | Kind | Size | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | P24 | F4 save keeps the file encoding | Revision | S | Proposed |
| 2 | P53 | Office editor keeps pictures, links and formulas on save | Revision | M | Proposed |
| 3 | P25 | Replacing a folder on move or rename asks first and keeps the old folder | Revision | M | Proposed |
| 4 | P26 | Every failed file operation is reported | Revision | S | Proposed |
| 5 | P27 | Esc on the progress window really stops the copy | Revision | M | Proposed |
| 6 | P28 | Back up the database before it is recreated | Revision | S | Proposed |
| 7 | P29 | A second Enter cannot start a wipe at once | Revision | S | Proposed |
| 8 | P30 | SQL studio keeps the database per query window | Revision | S | Proposed |
| 9 | P31 | SQL studio asks before unsaved query text is lost | Revision | S | Proposed |
| 10 | P32 | Restore the start-up steps in `Program.cs` | Revision | M | Proposed |
| 11 | P33 | Say when a folder listing is cut or unreadable | Revision | M | Proposed |
| 12 | P34 | SQL studio leaves "running" after a failed or cancelled run | Revision | S | Proposed |
| 13 | P35 | Reader threads cannot end the process | Revision | S | Proposed |
| 14 | P36 | Free-space check before a copy | Revision | S | Proposed |
| 15 | P37 | Marks survive a file operation | Revision | S | Proposed |
| 16 | P54 | A second Copilot approval request waits its turn | Revision | S | Proposed |
| 17 | P55 | Closing the Office editor during a save does not block or throw | Revision | S | Proposed |
| 18 | P56 | A downloaded archive entry is never skipped silently | Revision | S | Proposed |
| 19 | P57 | Exceptions from idle handlers are logged | Revision | S | Proposed |
| 20 | P59 | Time-outs on regular expressions that read file content | Revision | S | Proposed |
| 21 | P38 | Bracketed paste | New | M | Proposed |
| 22 | P39 | F3 and F4 read off the key path, with a size limit | Revision | M | Proposed |
| 23 | P40 | List a folder off the key path | Revision | M | Proposed |
| 24 | P41 | Focus visible in the Dark and Mainframe themes | Revision | M | Proposed |
| 25 | P42 | Scroll SQL results and the debugger variables | Revision | S | Proposed |
| 26 | P7 | Commit signature status in the Git client dialog | Revision | S | Proposed |
| 27 | P43 | Break all and remove a watch in the debugger | Revision | S | Proposed |
| 28 | P44 | Test results per test in the studio | Revision | M | Proposed |
| 29 | P45 | Choose the JDK in the studio | Revision | S | Proposed |
| 30 | P46 | A background build keeps the output on screen | Revision | S | Proposed |
| 31 | P47 | Translate the file-operation warnings and the menu titles | Revision | M | Proposed |
| 32 | P60 | Add the missing resource keys and restore their order | Revision | S | Proposed |
| 33 | P48 | Code pages in the F3 text viewer | Revision | M | Proposed |
| 34 | P4 | WinGet "already installed" for git | Revision | S | Proposed |
| 35 | P5 | Idle render, key and repaint polling | Revision | M | Proposed |
| 36 | P11 | Redaction helper before text goes to a model | New | S | Proposed |
| 37 | P49 | Conditional WebDAV overwrite with If-Match | New | M | Proposed |
| 38 | P50 | Resumed downloads for the HTTP drives | New | M | Proposed |
| 39 | P51 | WebDAV free space and quota | New | S | Proposed |
| 40 | P52 | Regular expression replace in multi-rename | New | S | Proposed |
| 41 | P16 | Run to cursor in the debugger | New | S | Proposed |
| 42 | P17 | Python debugging stays in project code by default | Revision | S | Proposed |
| 43 | P12 | Token counts in the AI bar | New | S | Proposed |
| 44 | P14 | `NO_COLOR` and colour-depth fallback | New | M | Proposed |
| 45 | P18 | Model metadata and licence from a GGUF header | New | S | Proposed |
| 46 | P19 | A choice of Whisper model size | New | M | Proposed |
| 47 | P13 | Reranker for the meaning search | New | M | Proposed |
| 48 | P15 | Wait dialog primitive | New | S | Proposed |
| 49 | P58 | The Linux job runs every unit test project | Revision | S | Proposed |
| 50 | P61 | Make the music folder test independent of the account | Revision | S | Proposed |
| 51 | P22 | NuGet audit warnings fail the build | Revision | S | Proposed |
| 52 | P2 | Remove the 30 s race in `BlockingCompletionModelTest` | Revision | S | Proposed |
| 53 | P3 | Injectable `aplay` timeout | Revision | S | Proposed |
| 54 | P21 | Analyzer line into `Directory.Build.props` | Revision | S | Proposed |
| 55 | P23 | Unused panel layout type in the workload layer, and the Rust doc list | Revision | S | Proposed |

## Round 1: 2026-11-22 everything

Scope: all research overviews (console, security, AI, architecture, design review, profiling, promotion), the QA overview, and the source. Branch searched: `docs/compare-console-survey-6`, commit `b9b81269`. "Not found" lists case-insensitive `*.cs` greps over `iConsole/`, `iTerminal.Application.Formats/` and `iTerminal.Core/` that returned no file. The research documents were read for their rankings and item numbers; each proposal below was re-checked against the source where a search term is given. Items marked **unverified** rest on a research or QA document and were not re-read in the source.

### P2. Remove the 30 s race in `BlockingCompletionModelTest`  (Revision)

- **Why**: the test sometimes waits a full 30 s gate, 66 % of the `iConsole.Test` span, and it is flaky in CI.
- **Evidence**: profiling finding 14; `iConsole.Test/Controls/BlockingCompletionModelTest.cs:183` (`OpeningGate.Wait(TimeSpan.FromSeconds(30))`, found). Related QA-3, QA-5 on flaky tests.
- **Where**: that test file only.
- **Slice**: block the call by identity, or use a two-call `CountdownEvent`; keep 30 s as a safety timeout. No production change.
- **Risks**: the cause is partly unverified (order of two threads inferred).
- **Size**: S.
- **Re-check 2026-12-24**: open. The gate is still at line 183; profiling P3 finding 14 measured 32 s in 3 of 3 runs.

### P3. Injectable `aplay` timeout  (Revision)

- **Why**: one audio test waits out a real 5 s timeout.
- **Evidence**: profiling finding 16. Source: `WaitForExit(5000)` in `iTerminal.Application.Media.Audio/Sinks/AplayAudioSink.cs` (read). The parallel test projects of finding 15 are built.
- **Where**: the `AplayAudioOutputBackend` constructor and `AplayAudioOutputBackendTest.cs`.
- **Slice**: an optional timeout parameter (default 5 s), 200 ms in the test.
- **Risks**: none in production.
- **Size**: S.

### P4. WinGet "already installed" for git  (Revision)

- **Why**: on Windows a git install is reported failed when WinGet says the package is already installed.
- **Evidence**: architecture finding 42. Source: `iTerminal.Application/Services/RuntimeDependencies/GitRuntimeDependency.cs` throws on any non-zero exit code and keeps its own `GitInstallPlan`. ffmpeg, rar and unrar already accept the codes.
- **Where**: `GitRuntimeDependency`, `SystemPackageInstallPlan`.
- **Slice**: move the code predicate from `FfmpegRuntimeDependency` (Infrastructure) to `SystemPackageInstallPlan`, use it for git, replace `GitInstallPlan`, unit tests on the exit codes.
- **Risks**: the failure is unverified at run time.
- **Size**: S.

### P5. Idle render, key and repaint polling  (Revision)

- **Why**: the idle app uses 27 to 31 % of a core, rising to 43 to 46 % with a 10 001-entry folder open, which matters on laptops and over SSH (7 kB/s of output at idle).
- **Evidence**: profiling P1 finding 1 and P2 status ("Open"), finding 17. Source: `Thread.Sleep(1)` at `iConsole/Jobs/ControlRendererJob.cs:36`, `ConsoleBufferRendererJob.cs:155`, `KeyboardEventPublisherJob.cs:45`.
- **Where**: `iConsole/Jobs/*`, `iConsole.Inputs.Posix` input job.
- **Slice**: first measure which loop costs what; then replace the 1 ms sleeps with an event or a longer idle back-off, and stop the once-a-second full repaint when nothing changed. Folder-size gap (finding 17) stays out until re-measured.
- **Risks**: rendering (layers are never cleared; a missed repaint shows stale text), the 200 ms key budget, `ConsoleOwnership` loops, and the end-to-end suite timings. Needs `ITERMINAL_RENDER_DUMPS=1` checks.
- **Size**: M.
- **Re-check 2026-12-24**: open. `Thread.Sleep(1)` remains in `iConsole/Jobs/ControlRendererJob.cs`, `ConsoleBufferRendererJob.cs` and `KeyboardEventPublisherJob.cs`; profiling P3 measured 38 % of a core at idle. Design finding 209 (key bar rebuilt on every idle pass) belongs to the same measurement.

### P7. Commit signature status in the Git client dialog  (Revision)

- **Why**: the Git client dialog shows commits but not whether they are signed and verified.
- **Evidence**: security item 10. Source: `GitService` reads `%G?` and `%GS` and the `git://` drive shows the status, but `iTerminal.Presentation.Xaml/Models/GitModel.cs` lists only hash and subject (read).
- **Where**: `GitModel`, the Git client dialog.
- **Slice**: one status column; no key trust management, no network.
- **Risks**: a bad signature must render, not throw; six `.resx` files.
- **Size**: S.

### P11. Redaction helper before text goes to a model  (New)

- **Why**: terminal output and logs sent to an AI provider can carry tokens and keys; redaction is a precondition of every other AI feature that sends output.
- **Evidence**: AI survey 6 item 30. Not in source.
- **Where**: `iTerminal.Core` AI services (one class with a pattern list).
- **Slice**: a function over a string that masks key-like and password-like patterns, wired into one caller (the AI bar's terminal-output attachment); a count shown to the user. Leaves the other callers.
- **Risks**: false negatives; the user must be told the filter is best effort.
- **Size**: S.
- **Not found**: `Redact`.
- **Re-check 2026-12-24**: open. No `Redact` function in the source. AI item 79 (gitleaks rules) is a possible pattern source.

### P12. Token counts in the AI bar  (New)

- **Why**: the bulk approvals and long histories give the user no size to judge before sending.
- **Evidence**: AI survey 2 item 13. Not in source.
- **Where**: the AI bar and its chat service.
- **Slice**: show an approximate count (from the provider's usage field where returned, else a length estimate); no limit enforcement.
- **Risks**: an estimate labelled as such; localisation.
- **Size**: S.
- **Not found**: `TokenCount`, `CountTokens`, `EstimateTokens`.
- **Re-check 2026-12-24**: open. No `TokenCount`, `CountTokens`, `EstimateTokens` or `UsageDetails` use.

### P13. Reranker for the meaning search  (New)

- **Why**: the document index's meaning search returns first-pass hits only.
- **Evidence**: AI survey 7 item 32 (ranked first of survey 7). Not in source.
- **Where**: `iTerminal.Core/Services/Documents`; a runtime dependency per `runtime-dependencies.md`.
- **Slice**: a local reranker step over the top results, behind a setting, off by default. Leaves chunking (item 31).
- **Risks**: download and licence; the 200 ms budget (run on a background task and land through the stale-result check).
- **Size**: M.
- **Not found**: `Rerank`.
- **Re-check 2026-12-24**: open. No `Rerank`.

### P14. `NO_COLOR` and colour-depth fallback  (New)

- **Why**: users on 16-colour or monochrome terminals and users who set `NO_COLOR` get no adaptation.
- **Evidence**: console survey items 2, 3 and 34 (status re-check 2026-11-22: no `NO_COLOR`, `38;5`, `38;2` found).
- **Where**: `iConsole` drivers and `AnsiRenderer`; the `Color` mapping.
- **Slice**: honour `NO_COLOR` and `COLORTERM` detection with a fallback table; no new palette work and no true-colour theme.
- **Risks**: rendering of every control; `ScreenBuffer` tests; the end-to-end virtual terminal needs a case.
- **Size**: M.
- **Not found**: `NO_COLOR`, `38;5`, `38;2`.
- **Re-check 2026-12-24**: open. No `NO_COLOR` or `COLORTERM`; `38;5` appears only where `iConsole/Helper/AnsiSgr.cs` parses input.

### P15. Wait dialog primitive  (New)

- **Why**: wait popups are rebuilt per dialog.
- **Evidence**: console item 94. `iTerminal.Presentation.Xaml/Dialogs/MessageDialog.cs` exists; no wait dialog was found.
- **Where**: a XAML dialog beside `MessageDialog`.
- **Slice**: a wait dialog where Esc cancels, with one existing caller converted.
- **Risks**: modal removal and Esc layering.
- **Size**: S.
- **Not found**: `WaitDialog`, `BusyDialog`.

## Round 2: 2026-11-29 everything

Scope: the research overviews refreshed on 2026-11-29 (AI survey 11, architecture seventh pass, dev survey 5) and the source. Branch searched: `docs/review-agents-refresh`, commit `eb72e733`. "Not found" lists case-insensitive greps of `*.cs`, `*.csproj` and `*.props` over `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Application.DevelopmentStudio*/` that returned no file. Round 1 proposals are unchanged; none was found built.

### P16. Run to cursor in the debugger  (New)

- **Why**: a user who wants to reach one line has to set a breakpoint and remove it by hand.
- **Evidence**: dev items 70 and 71 (VS Ctrl+F10, PyCharm Alt+F9); `iTerminal.Application.DevelopmentStudio/` `BreakpointStore` and `DebugSession.SetBreakpointsAsync` (found).
- **Where**: `DebugSession`, `BreakpointStore`, the studio's debug key handling and a menu entry.
- **Slice**: one extra breakpoint line that is removed when hit or when the session ends. The force variant (item 71) is left out.
- **Risks**: a hot key (function key or Ctrl chord, no Alt+letter); six `.resx` strings; stale-result check on the stop event.
- **Size**: S.
- **Not found**: `RunToCursor`, `TemporaryBreakpoint`, `temporary break`.
- **Re-check 2026-12-24**: open. No `RunToCursor` or `TemporaryBreakpoint`.

### P17. Python debugging stays in project code by default  (Revision)

- **Why**: F11 on a library call enters library code in the Python debugger, where VS and PyCharm stay in the user's code.
- **Evidence**: dev item 76; `iTerminal.Application.DevelopmentStudio.Workloads.Python/PythonWorkload.cs:88` (`["justMyCode"] = false`).
- **Where**: `PythonWorkload` debug plan and a studio setting.
- **Slice**: default `justMyCode` to true, with a setting to turn it off. .NET step filters (item 74) are left out.
- **Risks**: the choice may be deliberate (item 76 says so); unverified at run time.
- **Size**: S.
- **Re-check 2026-12-24**: open. `["justMyCode"] = false` is still in `PythonWorkload.cs`.

### P18. Model metadata and licence from a GGUF header  (New)

- **Why**: a user cannot see the architecture, size or licence of a local model file.
- **Evidence**: AI item 55 (survey 11), items 24 and 52 for the licence label and signatures.
- **Where**: a `Gguf` header reader in `iTerminal.Application.Formats/` behind an `iConsole` interface; `AiModelDialog` shows the result.
- **Slice**: read the magic, version and metadata pairs only, never the tensors; show them in the F3 viewer or the dialog. The safetensors check (item 56) is left out.
- **Risks**: untrusted input, so bound every length and count; six `.resx` files; a unit test with a crafted short file.
- **Size**: S.
- **Not found**: `gguf`, `safetensors`, `ModelMetadata`.
- **Re-check 2026-12-24**: open. No GGUF header reader.

### P19. A choice of Whisper model size  (New)

- **Why**: voice input is fixed on one model, so a user cannot trade speed for accuracy.
- **Evidence**: AI item 57; `iTerminal.Core/Services/RuntimeDependencies/WhisperRuntimeDependency.cs` (one pinned `ggml-base.bin`, found).
- **Where**: `WhisperRuntimeDependency`, `IWhisperModelLocator`, a setting and the voice settings dialog.
- **Slice**: one more size (small) with its own pack folder, size and SHA-256 per `runtime-dependencies.md`, selected by a setting. Other sizes are left out.
- **Risks**: download size; the hash for each size must be checked at the source; the sandbox dependency replacement must cover it.
- **Size**: M.
- **Not found**: `ModelSize`, `ggml-small`, `ggml-tiny`.
- **Re-check 2026-12-24**: open. `iTerminal.Infrastructure/Services/RuntimeDependencies/WhisperRuntimeDependency.cs` pins one model.

### P21. Analyzer line into `Directory.Build.props`  (Revision)

- **Why**: `SonarAnalyzer.CSharp` is written in 21 project files, and each new project copies it.
- **Evidence**: architecture finding 5, step 1; `Directory.Build.props` (found), 21 project files with the reference.
- **Where**: `Directory.Build.props` and the 21 project files.
- **Slice**: one conditioned item group, with the copies removed. Central package versions (step 2) are left out.
- **Risks**: `WorkloadTestBase` is not a test project and must keep the analyzer; restore output must match before and after.
- **Size**: S.
- **Re-check 2026-12-24**: open. 31 project files now reference `SonarAnalyzer.CSharp`; `Directory.Build.props` does not. Architecture finding 5, step 1.

### P22. NuGet audit warnings fail the build  (Revision)

- **Why**: a future advisory only warns today, so a pull request can merge with a vulnerable package.
- **Evidence**: architecture finding on supply chain; no `NuGetAudit*` in any project file or props file (not found: `NuGetAudit`, `NuGetAuditLevel`).
- **Where**: `Directory.Build.props`.
- **Slice**: audit mode `all` and `NU1901` to `NU1904` as errors in CI builds. Lock files and source mapping are left out.
- **Risks**: an advisory on a transitive package can block unrelated work; the CI feed must be reachable.
- **Size**: S.
- **Re-check 2026-12-24**: open. No `NuGetAudit` setting or `NU190x` rule. Architecture finding 6.

### P23. Unused panel layout type in the workload layer, and the Rust doc list  (Revision)

- **Why**: `StudioPanelLayout` makes every workload compile against `iConsole.Controls` and nothing in the product uses it.
- **Evidence**: architecture finding 76. Source: `iTerminal.Application.DevelopmentStudio.Workloads/Model/StudioPanelLayout.cs` has no caller outside itself (grep).
- **Where**: that file, its tests, the comment in `StudioSettings`; `Documentation/architecture/testing.md`.
- **Slice**: delete the type and add Rust to the list in `testing.md`.
- **Risks**: a stored panel setting is then ignored.
- **Size**: S.

## Round 3: 2026-12-24 everything

Scope: the research overviews (several refreshed on 2026-12-24), the QA overview (through Q6), `Documentation/mc-parity.md`, `Documentation/file-manager-comparison.md` and the source. Branch searched: `docs/research-security-survey-15`, commit `ecd1c8c3`, with uncommitted documentation changes. "Not found" lists case-insensitive `*.cs` greps over `iConsole/`, `iTerminal.Application*/`, `iTerminal.Presentation*/`, `iTerminal.Infrastructure/` and `iTerminal.Domain/`, leaving out tests. "Read" means the source lines were opened; nothing was built or run.

Removed because the source implements them: P6 (the recorder's early exit is reported when recording stops; the partial take is still discarded), P8 (`SecurityHeaderGrader`), P9 (`ShellLinkReader`), P10 (`AuthenticationResultsReader`), P20 (`Serilog.Sinks.File` 8.0.0, `Serilog` 4.4.2). P1 had been removed earlier. QA-29, QA-30, QA-31, QA-33 and QA-36 to QA-39 are recorded as fixed or obsolete by the QA overview (Q6) and have no proposal.

### P24. F4 save keeps the file encoding  (Revision)

- **Why**: saving a Windows-1250, Latin-1 or UTF-16 file in F4 writes replacement characters over the original bytes.
- **Evidence**: design finding 201. Source: `EditorModel.LoadAsync` uses `Encoding.UTF8.GetString` and `SaveAsync` writes UTF-8 (`iTerminal.Presentation.Xaml/Models/EditorModel.cs`, read).
- **Where**: `EditorModel`, `EditorDialog`.
- **Slice**: open a file that does not round-trip as UTF-8 read-only or in hex, and say why. Keeping and saving the detected code page (`TextEncodings`) is a second pull request.
- **Risks**: byte-order mark and line endings must round-trip; six `.resx` files; a test with non-UTF-8 bytes.
- **Size**: S.

### P25. Replacing a folder on move or rename asks first and keeps the old folder  (Revision)

- **Why**: F6 or rename onto an existing folder asks the same question as for a file, then deletes the target folder for good before the move.
- **Evidence**: design finding 184. Source: `FileSystemService.MoveAsync` calls `Directory.Delete(target, recursive: true)` then `Directory.Move` (`iTerminal.Infrastructure/Services/FileSystemService.cs`, read).
- **Where**: `FileSystemService`, `FileConflictResolver`, `ShellViewModel`, the conflict texts.
- **Slice**: say that a folder and its content will be deleted; rename the old folder aside and delete it only after the move succeeded, else restore it. Merge as a choice and the Recycle Bin are later slices.
- **Risks**: a move across volumes fails in `Directory.Move` (unverified at run time); the sandbox Recycle Bin; six `.resx` files.
- **Size**: M.

### P26. Every failed file operation is reported  (Revision)

- **Why**: a copy or delete that fails with anything but an I/O or access error ends without a message, and the user may delete the source.
- **Evidence**: architecture finding 89; design finding 188. Source: the filter in `RunReportingAsync` (`iTerminal.Presentation.Xaml/Commands/FileCommands.cs`, read).
- **Where**: `FileCommands`, `ShellViewModel`.
- **Slice**: catch all but cancellation, log with Serilog, show the message dialog, and list both panels again in a `finally`. Skip and Retry per row (design 188) are left out.
- **Risks**: the dialog is raised from a worker; a test with a drive that throws `InvalidOperationException`.
- **Size**: S.

### P27. Esc on the progress window really stops the copy  (Revision)

- **Why**: Esc on a large folder or file closes the window, the copy runs to the end and the status says "Copied"; a move still removes the source.
- **Evidence**: design findings 185 and 189. Source: `ShellViewModel` checks the token once per top-level row; `FileSystemService` does not override the token overloads of `IFileSystem` (read). Related architecture finding 36 (remote drives).
- **Where**: `FileSystemService`, `ShellViewModel`, `TransferProgressDialog`.
- **Slice**: token-aware local copy (stream, per file) that removes a partial file; the window says "Stopping" until the work ends. The stop question, hide-and-continue and the finer progress bar are left out.
- **Risks**: attributes and time stamps that `File.Copy` keeps today must be kept; cancellation mid-folder; the status line must not claim success.
- **Size**: M.

### P28. Back up the database before it is recreated  (Revision)

- **Why**: a release that touches an entity, or one passing start-up error, deletes labels, recipes, breakpoints and the playing queue without a word.
- **Evidence**: architecture finding 33, steps 1 and 2. Source: `catch (Exception) { await RecreateAsync(); }` in `iTerminal.Infrastructure/Hosting/DatabaseInitializationHostedService.cs` (read; no `.bak` in that folder).
- **Where**: `DatabaseInitializationHostedService`, `SettingsService`, the start-up warning service.
- **Slice**: copy the file to `iTerminal.sqlite.bak` before any delete, log it, add a start-up warning, and mark settings dirty after a recreate. Splitting user data into its own database (steps 3 and 4) is left out.
- **Risks**: the backup must not overwrite a good one on a second failing start; `-wal` files; tests with user rows.
- **Size**: S.

### P29. A second Enter cannot start a wipe at once  (Revision)

- **Why**: a repeated or held Enter arms and runs the wipe before the warning and the total are read.
- **Evidence**: design finding 191. Source: `Confirm()` has no time or count guard (`iTerminal.Presentation.Xaml/Models/ProtectModels.cs`, read).
- **Where**: the wipe model and dialog.
- **Slice**: ignore Enter within 400 ms of arming and until the count has ended, with an injected `ITimeProvider`.
- **Risks**: do not block the key handler; test both conditions.
- **Size**: S.

### P30. SQL studio keeps the database per query window  (Revision)

- **Why**: expanding another database in the object tree changes where the next F5 runs.
- **Evidence**: dev item 126. Source: `SqlStudioModel` calls `ChangeDatabaseAsync` on the shared session when the tree loads (`iTerminal.Application.DevelopmentStudio.Xaml/Models/SqlStudioModel.cs`, read).
- **Where**: `SqlStudioModel`, `SqlQueryWindow`.
- **Slice**: each query window stores its database and switches to it, inside the same gate, before it runs.
- **Risks**: SQL Server only; a fake `ISqlDatabase` test.
- **Size**: S.

### P31. SQL studio asks before unsaved query text is lost  (Revision)

- **Why**: Esc closes the SQL studio and discards every query window without a question.
- **Evidence**: dev item 127. Source: `SqlStudioDialog.Close` disposes the model (`iTerminal.Application.DevelopmentStudio.Xaml/Dialogs/SqlStudioDialogs.cs`, read).
- **Where**: that dialog and model.
- **Slice**: a y/n question when any window holds text. Saving and opening query files (item 116) is left out.
- **Risks**: Esc layering; six `.resx` files.
- **Size**: S.

### P32. Restore the start-up steps in `Program.cs`  (Revision)

- **Why**: restart as administrator closes the app and nothing starts it again; `--update` and `--help` start the interface; the password store is not opened at start-up, so saved cloud credentials look missing.
- **Evidence**: architecture findings 88 and 18. Source: `iTerminal/Program.cs` (read) calls none of `PendingRelaunch`, `LaunchOptions`, `UpdateCommandLine` or a warm-up; `3e8376ad^:iTerminal/Program.cs` is the earlier sequence.
- **Where**: a `StartupSequence` class in `iTerminal.Composition`; `Program.cs`.
- **Slice**: restore parse, wait for parent, `--update`, unlock, warm-up and relaunch, with a test for `--help`, `--update` and a pending relaunch. A container build test (finding 18) is a follow-up.
- **Risks**: start-up order; the database lock of an elevated copy; no password prompt on the key path.
- **Size**: M.

### P33. Say when a folder listing is cut or unreadable  (Revision)

- **Why**: a folder with more than 10 000 entries shows a part of them without saying so, and an unreadable folder looks empty; Mark all and delete act on the cut set.
- **Evidence**: design finding 202. Source: `MaxEntries = 10_000` in `iTerminal.Presentation.Xaml/Models/ShellViewModel.cs`; `iTerminal.Application/Services/DirectoryLister.cs` swallows read errors (read).
- **Where**: `IDirectoryLister`, `ShellViewModel`, the panel frame.
- **Slice**: the lister reports "cut" and the error; the panel shows both. Removing the cap is left out until finding 2 (`ListBox.Draw` copies) is fixed.
- **Risks**: six `.resx` files; completion uses the same lister.
- **Size**: M.

### P34. SQL studio leaves "running" after a failed or cancelled run  (Revision)

- **Why**: after a failed or cancelled run every later F5 answers "A batch is already running".
- **Evidence**: architecture finding 93. Source: `_run` is cleared only at the end of a successful pass in `SqlStudioModel.Execute` (read).
- **Where**: `SqlStudioModel`.
- **Slice**: clear `_run` and `IsRunning` in a posted `finally`; a fake database that throws `OperationCanceledException`.
- **Risks**: order of status messages.
- **Size**: S.

### P35. Reader threads cannot end the process  (Revision)

- **Why**: one malformed terminal sequence or debugger header ends iTerminal with unsaved text and running copies.
- **Evidence**: architecture finding 79, step 1. Source: `ReadLoop` has `try`/`finally` without `catch` (`iConsole/Pty/WindowsPseudoTerminal.cs`); the filter in `iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs` omits `FormatException` and `OverflowException` (read).
- **Where**: those two files.
- **Slice**: catch, log and end the session, as `LinuxPseudoTerminal` does. The shared base class is left out.
- **Risks**: Windows path cannot be run on Linux.
- **Size**: S.

### P36. Free-space check before a copy  (Revision)

- **Why**: a copy larger than the free space runs until the disk is full.
- **Evidence**: design finding 187; `Documentation/mc-parity.md`. Source: `TransferSpaceGuard` is used only by the retired transfer tasks in `iTerminal.Presentation/Tasks/` (grep).
- **Where**: `ShellViewModel`, `TransferSpaceGuard`.
- **Slice**: compare the measured total with `IFreeSpaceFileSystem` and ask before starting.
- **Risks**: a UNC or remote target may report no free space: then do not ask.
- **Size**: S.

### P37. Marks survive a file operation  (Revision)

- **Why**: rows skipped at a conflict or left by a cancel lose their mark, as do the marks in the other panel.
- **Evidence**: design finding 53. Source: `PanelModel.Relist` keeps only the cursor (`iTerminal.Presentation.Xaml/Models/PanelModel.cs`, read).
- **Where**: `PanelModel`, `ShellViewModel`.
- **Slice**: carry marks over by name and clear only the rows the operation finished.
- **Risks**: name comparison on case-sensitive file systems.
- **Size**: S.

### P38. Bracketed paste  (New)

- **Why**: a terminal paste arrives as keys, so a newline presses the default button of a dialog.
- **Evidence**: design finding 5; console item 2; security item 81.
- **Where**: the input plug-ins, the key router, `TextBox.InsertText`, `IInputInjector`.
- **Slice**: enable mode 2004 in the POSIX input and deliver a paste as one event to the focused control. Windows console input is left out.
- **Risks**: `ConsoleOwnership` must switch the mode off for a child shell and back on; an end-to-end test.
- **Size**: M.
- **Not found**: `BracketedPaste`, `2004h` outside the terminal emulator and its tests.

### P39. F3 and F4 read off the key path, with a size limit  (Revision)

- **Why**: F3 or F4 on a large log or disk image freezes the screen and can fail without a message.
- **Evidence**: design finding 204. Source: `FileSystemService.ReadFileAsync` is `File.ReadAllBytes` returned as a finished task (read).
- **Where**: `ViewerModel`, `EditorModel`, `MainScreen`.
- **Slice**: read on a background task with a "Reading" state, and open above a size limit in hex over a stream (or refuse). Paging is left out.
- **Risks**: stale-result check; 200 ms budget; P24 touches the same model.
- **Size**: M.

### P40. List a folder off the key path  (Revision)

- **Why**: entering a folder on a slow share stops the whole screen until the listing returns.
- **Evidence**: design finding 203. Source: `ShellViewModel.Navigate` reads directly (read).
- **Where**: `ShellViewModel`, the file panel.
- **Slice**: list on a background task, keep the old rows with a busy mark, apply only when the panel still shows that folder.
- **Risks**: stale results; many tests assume a synchronous listing.
- **Size**: M.

### P41. Focus visible in the Dark and Mainframe themes  (Revision)

- **Why**: in Dark and Mainframe the focused check box, the menu letters and in Mainframe the focused button are black on black.
- **Evidence**: design finding 205. Source: `SelectedFocusedForeground = Color.Black` with a black `Background` (`iConsole/Display/ColorScheme.cs`, `iConsole/Services/ThemeService.cs`, read).
- **Where**: `ColorScheme`, `ThemeService`, `CheckBox`, `Button`, `MenuItem` and the other users of the role.
- **Slice**: add an accent colour role and a contrast test per theme.
- **Risks**: every control that uses the role; `ScreenBuffer` tests.
- **Size**: M.

### P42. Scroll SQL results and the debugger variables  (Revision)

- **Why**: result rows and locals below the pane cannot be seen.
- **Evidence**: dev items 125 and 130. Source: `iTerminal.Presentation.Xaml/Controls/LinesControl.cs` draws the first lines that fit and has no scrolling (read); used by `SqlStudioDialog.xaml` and `DebugDialog.xaml`.
- **Where**: `LinesControl` or a scrolling subclass; the two dialogs.
- **Slice**: vertical scroll with the focus keys, and horizontal scroll for SQL results. A grid control is left out.
- **Risks**: the control is also used by the music viewer, Office editor and studio output: keep their behaviour.
- **Size**: S.

### P43. Break all and remove a watch in the debugger  (Revision)

- **Why**: a running program cannot be stopped to look at it, and an added watch cannot be removed.
- **Evidence**: dev item 77 and survey 9 status (item 79). Source: `DebugSession.PauseAsync` has no caller; no `_watches.Remove` in the studio (grep).
- **Where**: `DebugModel`, `DebugDialog`.
- **Slice**: one key for break all and one to remove the selected watch.
- **Risks**: function keys or plain letters; six `.resx` files.
- **Size**: S.

### P44. Test results per test in the studio  (Revision)

- **Why**: after a test run the studio shows a count and raw text, not which test failed.
- **Evidence**: dev items 15, 16 and 102, changed for the worse in the XAML port (survey 9 status). `TestOutputParser` has no caller outside tests (survey statement, unverified here).
- **Where**: `StudioModel`, `StudioDialog`.
- **Slice**: a flat list of tests with their outcome from the last run; Enter opens the failure. The test tree is left out.
- **Risks**: output parsing per language; stale runs.
- **Size**: M.

### P45. Choose the JDK in the studio  (Revision)

- **Why**: an installed JDK cannot be chosen, so Java builds use whatever the environment gives.
- **Evidence**: dev item 113. Source: `StudioModel.ToolchainFor` passes no `JavaHome`; `UseJavaHome` has no caller outside `SdkManager` (read).
- **Where**: `StudioModel`, `SdkDialog`.
- **Slice**: pass `ActiveJavaHome` in `WorkloadSettings` and set it from the SDK dialog.
- **Risks**: a stored path that no longer exists.
- **Size**: S.

### P46. A background build keeps the output on screen  (Revision)

- **Why**: saving a file outside the studio can replace a test log and error list while they are read.
- **Evidence**: dev item 114. Source: `StudioModel` starts "Background build" through the path that clears `_output` and `_errors` (read).
- **Where**: `StudioModel`.
- **Slice**: a background run writes to its own buffer and leaves the shown one until the user starts a command.
- **Risks**: which errors the `e` list shows must be stated on screen.
- **Size**: S.

### P47. Translate the file-operation warnings and the menu titles  (Revision)

- **Why**: a German or Hungarian user reads English titles, errors and the warning that a wipe cannot be undone.
- **Evidence**: design findings 192 and 207; QA-42 (61 of 139 menu titles have no `Menu.<title>` key; 123 literal page attributes).
- **Where**: `FileOperationModels`, `ProtectModels`, `FileOperationDialogs`, `TransferProgressModel` in `iTerminal.Presentation.Xaml`.
- **Slice**: file-operation titles, errors, warnings and the menu keys first, with a test that every literal menu title has a key. A lookup for literal page attributes is the next slice.
- **Risks**: six `.resx` files at sorted positions; width in German.
- **Size**: M.

### P48. Code pages in the F3 text viewer  (Revision)

- **Why**: a file that is not UTF-8 cannot be read correctly in F3, which the console application could.
- **Evidence**: design finding 206. Source: `iTerminal.Presentation.Xaml/Models/ViewerModel.cs` (survey statement).
- **Where**: `ViewerModel`, `ViewerDialog`.
- **Slice**: code page choice and line wrap with `TextEncodings`. Follow, log history and the query line are later slices.
- **Risks**: key choice; `media-and-documents.md` describes features that are not yet back.
- **Size**: M.

### P49. Conditional WebDAV overwrite with If-Match  (New)

- **Why**: a save over a WebDAV file that someone else changed overwrites their change silently.
- **Evidence**: network item 25.
- **Where**: `iTerminal.Infrastructure/Services/WebDavFileSystemService.cs` and the save path.
- **Slice**: read `getetag` with the listing, send `If-Match` on overwrite, report 412. Locking (item 24) is left out.
- **Risks**: servers without entity tags; the fake server test.
- **Size**: M.
- **Not found**: `getetag`; `If-Match` only in the Azure signature string.

### P50. Resumed downloads for the HTTP drives  (New)

- **Why**: an interrupted download from a cloud or WebDAV drive starts again from byte zero.
- **Evidence**: network item 11; `Documentation/mc-parity.md` item 13.
- **Where**: `iTerminal.Infrastructure/Services/Cloud/HttpFileSystemServiceBase.cs`, `WebDavFileSystemService`.
- **Slice**: resume with a `Range` request only when the entity is unchanged. Uploads and FTP `REST` (item 17) are left out.
- **Risks**: a server that ignores `Range` must not append a whole file to a part.
- **Size**: M.
- **Not found**: `RangeHeaderValue` for a request (only `ContentRangeHeaderValue` on uploads).

### P51. WebDAV free space and quota  (New)

- **Why**: the WebDAV drive shows no free space, so no copy guard can check it.
- **Evidence**: network item 23.
- **Where**: `WebDavFileSystemService`.
- **Slice**: request the quota properties and implement `IFreeSpaceFileSystem`. Depends on P36 for the guard to use it.
- **Risks**: servers that omit the property.
- **Size**: S.
- **Not found**: `quota-available`, `quota-used`.

### P52. Regular expression replace in multi-rename  (New)

- **Why**: multi-rename has plain Find and Replace only.
- **Evidence**: `Documentation/mc-parity.md` P1 item 1; `Documentation/file-manager-comparison.md` item 11.
- **Where**: `iTerminal.Presentation.Xaml/Models/MultiRenameModel.cs` and its page.
- **Slice**: a regular-expression check box with a match time-out. Case and date tokens are left out.
- **Risks**: catastrophic patterns on the key path; six `.resx` files.
- **Size**: S.
- **Not found**: `Regex` in `MultiRenameModel.cs`.

### P53. Office editor keeps pictures, links and formulas on save  (Revision)

- **Why**: editing one paragraph or cell and pressing F2 can remove pictures, links, footnotes and fields, or break a shared formula, in the original file.
- **Evidence**: QA-41. Source: `SetText` removes all children but the paragraph or cell properties in `WordOfficeDocument.cs`, `PresentationOfficeDocument.cs` and `SpreadsheetOfficeDocument.cs` under `iTerminal.Application.Formats/Office/` (read; not reproduced in Office).
- **Where**: those three classes and `OfficeEditorDialog`.
- **Slice**: refuse, with the reason, to edit a paragraph that holds non-text content or a shared-formula master; one round-trip test per case. Editing around such content is a later slice.
- **Risks**: calculation chain part; six `.resx` files.
- **Size**: M.

### P54. A second Copilot approval request waits its turn  (Revision)

- **Why**: when the agent asks twice before an answer, the first request is never answered and the turn hangs.
- **Evidence**: QA-46. Source: a single `_asked` field in `iTerminal.Application.DevelopmentStudio.Xaml/Models/CopilotModel.cs` (read; concurrent calls by the SDK unverified).
- **Where**: `CopilotModel`.
- **Slice**: queue the requests and show them one at a time; a test with two concurrent calls.
- **Risks**: cancel must complete every queued request.
- **Size**: S.

### P55. Closing the Office editor during a save does not block or throw  (Revision)

- **Why**: Esc during a save can freeze the screen for 5 s, and a failed save throws before the dialog closes.
- **Evidence**: QA-47; design finding 215. Source: `_save?.Wait(TimeSpan.FromSeconds(5))` in `iTerminal.Presentation.Xaml/Models/OfficeEditorModel.cs` (read).
- **Where**: `OfficeEditorModel`, `OfficeEditorDialog`.
- **Slice**: stay open while saving and close from `Tick` when it ends.
- **Risks**: Esc layering; P53 touches the same editor.
- **Size**: S.

### P56. A downloaded archive entry is never skipped silently  (Revision)

- **Why**: a runtime download can be incomplete while the install reports success.
- **Evidence**: QA-11. Source: `iTerminal.Application/Helper/ArchivePaths.cs` refuses a name with `:`; `iTerminal.Infrastructure/Services/RuntimeDependencies/ReleaseArchive.cs` skips a refused entry (read).
- **Where**: `ReleaseArchive`.
- **Slice**: fail with the entry name; tests for `a:b.txt` and `../x`.
- **Risks**: a real archive with a colon on Linux would then fail to install: decide whether to allow it outside Windows.
- **Size**: S.

### P57. Exceptions from idle handlers are logged  (Revision)

- **Why**: a dialog whose `OnIdle` throws stops updating and nothing says why.
- **Evidence**: QA-15. Source: an empty `catch` around `control.OnIdle()` in `iConsole/Controls/Control.cs` (read).
- **Where**: `Control`, the diagnostics service.
- **Slice**: record the exception once per control. The other silent catches are left out.
- **Risks**: the idle loop runs often: no log flood.
- **Size**: S.

### P58. The Linux job runs every unit test project  (Revision)

- **Why**: 16 test projects are never run on Linux, and a new one is left out unless the list is edited.
- **Evidence**: QA-48. Source: `.github/workflows/build.yml` names the projects one by one (read).
- **Where**: the workflow only.
- **Slice**: run a solution filter without the Windows-only projects.
- **Risks**: the first run may show Linux failures; longer job.
- **Size**: S.

### P59. Time-outs on regular expressions that read file content  (Revision)

- **Why**: a crafted mail header or bibliography file may stall a viewer.
- **Evidence**: QA-52. Source: `Regex` calls without a time-out in `iTerminal.Application.Formats/Mail/MailHeaderSummary.cs` and `Bibliography/BibTexSummary.cs` (read; a stall was not shown).
- **Where**: those two files.
- **Slice**: add a match time-out and show what could not be read. The other new warnings are left out.
- **Risks**: a time-out must not end the viewer.
- **Size**: S.

### P60. Add the missing resource keys and restore their order  (Revision)

- **Why**: six strings show English in translated screens and some entries break the sorted order.
- **Evidence**: QA-54 (survey statement, not re-read).
- **Where**: the six `AppStrings*.resx` files.
- **Slice**: add the keys, move the entries, and add a test for both.
- **Risks**: merge conflicts with other string work.
- **Size**: S.

### P61. Make the music folder test independent of the account  (Revision)

- **Why**: one unit test fails on the developer account and passes in CI.
- **Evidence**: QA-49. Source: `iTerminal.Core.Test/Services/Music/` (survey statement).
- **Where**: that test.
- **Slice**: compare with the system music folder or its documented fallback.
- **Risks**: none beyond the test.
- **Size**: S.

### Order and dependencies

The order is the rank column of the index. Reasons: ranks 1 to 9 can lose or destroy data; 10 to 25 break or block a function; the next group restores what the XAML port dropped; the rest adds or tidies. P24 comes before P39 and P48 (same models), P53 before P55, P26 before P27 (same loop), P36 before P51.

### Skipped

- QA-35 (required check on `main`): a repository setting, a decision for the user. The QA overview (Q6) reports `main` red on both jobs.
- QA-40, QA-44, QA-45: Q6 reports open pull requests #1106 and #1109 that fix them; landing those is not new work.
- QA-50, QA-51, QA-53, QA-32, QA-9, QA-34, the rest of QA-52: test and build upkeep; after `main` is green.
- Architecture 90 (delete the retired screen, about 7,000 lines): wanted, but three pull requests of its own; plan it after the defects. It makes P36 cheaper.
- Architecture 37 (drive registry), 72 (WebDAV locking), 4 (`imobiledevice-net`), 5 steps 2 and 3, 7: larger, or a maintainer's decision.
- Design findings on table layouts, contact list cost (86, unverified), Disk usage actions (111), viewer follow and query line: after the defects above.
- Dev items 109 to 111 (new project, solution tree, gutter): larger than one slice. Items 98, 100, 105, 106, 122 to 124: low fit or need adapter support.
- mc-parity panel tabs and undo journal: large; need a design first.
- Network items 2, 4 to 7, 26, 28, 29: larger or niche. Item 10 (SSH agent): the library question is open. Item 27 (keyboard-interactive): check the SSH.NET API first.
- Security items 101 to 106 and BLAKE3, Argon2id, C2PA, RFC 3161, Sigma, TUF, Landlock: network, native bridge, licence or trust decision. Item 47 (escape neutralisation in the text viewer): not re-verified here.
- AI items on new engines and services (73 to 80, A2A, Docling): dependency or licence questions.
- XAML schema, generator and control work: in progress in another worktree, not judged here.

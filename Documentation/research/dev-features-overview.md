# Development IDE features compared with the Development studio

This document compares Visual Studio (VS), Visual Studio Code (VS Code), Eclipse and PyCharm with the iTerminal Development studio (Tools > Development studio, F3 on a `.sln` or `.slnx`, and Tools > SQL studio; projects `iTerminal.Application.DevelopmentStudio*`). The IDEs are the reference; the studio is the comparison target. It proposes; it does not decide what gets built. macOS Finder is compared with the file manager elsewhere; it is not a development IDE and is not covered here.

It holds only what is still open. Item numbers are never reused, so gaps are normal; the highest number used is **146**.

## Method

- IDE behaviour comes from official documentation, not from running the IDEs. The pages and their dates are listed under "Sources"; a claim known only from a search result is marked **unverified**.
- iTerminal status was re-checked on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`) by grep and by reading the studio source. Nothing was run, so a "finding" is read from the source and not verified at run time.
- "Not found" means a case-insensitive grep of `*.cs` and `*.xaml` in the studio and workload projects (test projects excluded) found nothing that implements the listed terms.
- The studio's windows were ported to XAML after much of the research was done (`StudioDialog`, `DebugDialog`, `ErrorsDialog`, `SqlStudioDialog` in `iTerminal.Application.DevelopmentStudio.Xaml`). Several items are features the earlier window had.

## Already at or ahead of the IDEs

- **One tool for several languages**: .NET, Python, PowerShell, Java and Rust projects in one list, with build, run, clean, test and analysis (`DevelopmentWorkloads`), and `.sql` scripts listed beside them.
- **Coverage totals** per file and in total (`v`, `CoberturaParser`), and a **profiler** for Python and Java (`p`).
- **Debugging over the Debug Adapter Protocol** (`DebugSession`, `DapClient`), with breakpoints kept between sessions (`BreakpointStore`).
- **A SQL Server and SQLite studio in a terminal**: saved connections without passwords, an object tree, query windows, `GO` batches, estimated plans, script templates and CSV export (`SqlStudioDialog`).
- **Python virtual environments found without setup** (`PythonEnvironment`).
- **NuGet packages and SDK downloads** (`n`, `k`), **specification and XML documentation outlines** (`f`, `x`), and **Git worktrees and a Copilot chat beside the projects** (`w`, `i`).

## Missing features

| Feature (items) | Seen in | Status in iTerminal | Fit |
| --- | --- | --- | --- |
| Breakpoint condition, hit count, log message (1 to 3, 7) | VS, VS Code, Eclipse | Missing: lines only | High |
| Test list with results, rerun, filter (15 to 21, 102) | VS, VS Code, Eclipse, PyCharm | Partly: `l` prints a count and the raw names | High |
| Solution tree; new project, file and reference (109, 110) | VS, VS Code, Eclipse, PyCharm | Partly: flat project and file lists | High |
| Marks in the edited source (111) | VS, VS Code | Partly: breakpoints show in the debug window only | High |
| Expand a variable (78) | VS, VS Code, Eclipse, PyCharm | Partly: top level of the first scope | High |
| SQL completion, script files, data editing (115 to 117) | VS, VS Code, Eclipse, PyCharm (per item) | Missing | High |
| Search the solution's files (95) | Eclipse, PyCharm | Partly: the file manager's Find Files, outside the studio | High |
| .NET profiler (82) | VS | Missing for .NET | High |
| Jump from a stack trace in the output (136) | VS Code, PyCharm | Missing | Medium |
| Program arguments and environment for Java and Rust (139) | VS, Eclipse, PyCharm | Missing | High |
| Publish or package a project (142) | VS, VS Code, Eclipse | Missing | Medium |
| Reopen recent solutions and the last state (143) | VS, VS Code, PyCharm | Missing | Medium |
| Symbol navigation (23, 62) | VS, VS Code | Missing: no symbol request is sent to the language server | Medium |

## Improvement opportunities

| Area | Existing type or command | Items | Expected benefit |
| --- | --- | --- | --- |
| SQL studio safety and results | `SqlStudioDialog`, `SqlStudioModel` | 125 to 129 | No lost queries, no wrong database, all rows visible |
| Debugger | `DebugDialog`, `DebugModel`, `PythonWorkload` | 76, 89, 112, 130 | Faster start, readable variables |
| Running programs | `DevelopmentProcessRunner`, `StudioModel` | 114, 134, 135, 137 | Output that can be read and kept; input that goes to the right place |
| Settings that do nothing | `StudioSettingsModel`, `CopilotSettings`, `ISdkManager` | 113, 132, 133 | What the user sets takes effect |
| Keys and discovery | `StudioDialog`, `KeyMapFile`, `CommandPaletteDialog` | 58, 88, 107 | Keys can be moved and found |
| Starting .NET and Python programs | `DotNetToolchain`, `DebugModel`, `PythonToolchain` | 138, 140, 141 | F5 and Ctrl+F5 start the same program; tests can be debugged |

## Suggested order

1. Correctness and data loss: items 127, 126, 134 and 125.
2. Small fixes: items 113, 112, 114 and 132.
3. SQL files and completion: items 116 and 115.
4. Marks in the editor, then richer breakpoints: items 111, then 1, 2, 3 and 7.
5. Test results: items 15, 102, 17, 16 and 20; then the solution tree (110) and project creation (109).
6. Variables in full: items 78, 130, 79 and 80.
7. Output navigation: items 136, 24 and 135.
8. Items 95 (search from the studio), 82 (.NET profiler), 70 (run to cursor) and 76 (Python Just My Code).

## Active items

### Solution and projects

- **27. Custom build configurations.** Seen in VS. `g` switches Debug and Release (`BuildConfiguration`). Missing: a custom configuration name and a mapping of configurations to projects. Not found: `Configuration Manager`.
- **28. Multiple startup projects and saved launch profiles.** Seen in VS. `m` marks one Startup project (`StartupProjectStore`). Missing: several projects started together, in order, saved per solution. Not found: `slnLaunch`, `launchSettings`, `Multiple startup`. Related to item 12.
- **29. Batch build of several configurations.** Seen in VS. Not found: `BatchBuild`, `Batch build`. Depends on item 27.
- **40. Keep the Startup project between restarts.** `StartupProjectStore` is in memory only; a folder with exactly one startable project gets it automatically (`StudioModel.Tick`). Missing: persisting an explicit choice. Proposal: what the IDEs store was not read.
- **44. Create a Python virtual environment**, from a base interpreter or a requirements file. Seen in PyCharm. Not found: `-m venv`, `ensurepip`, `virtualenv`, `uv venv`.
- **45. Choose the Python interpreter.** Seen in PyCharm. `PythonEnvironment` picks a `pyvenv.cfg` environment or `VIRTUAL_ENV` by itself. Missing: an explicit choice and the conda and Poetry kinds. Not found: `SelectInterpreter`, `conda`, `poetry`, `.python-version`.
- **59. Recognise virtual environments by content.** `PythonWorkload` tests `PythonEnvironment.IsVirtualEnvironment` but still also skips the names `venv` and `env`; `StudioModel.Ignored`, `BuildFingerprint` and `DevelopmentWorkspaceScanner` hold further name lists, and `StudioModel.ListFiles` never tests the content. PyCharm treats an environment as an interpreter, not as a folder name. Proposal: one rule in place of several lists.
- **63. Working sets: show and act on a named subset of a large solution.** Seen in Eclipse. Not found: `WorkingSet`, `ProjectFilter`. Fit: low to medium.
- **109. Create a project, add it to a solution, add a file from a template, add a project reference.** Seen in VS, VS Code (2023 page), Eclipse, PyCharm. `n` adds package references only. Not found: `dotnet new`, `dotnet sln`, `NewProject`, `ProjectTemplate`, `AddReference`, `NewFile`, `AddNewItem`, `FileTemplate`. The `dotnet` commands would be the console route; their documentation was not read (unverified). Fit: high.
- **110. Solution tree** with solutions, projects, folders and files that expand and collapse. Seen in VS, VS Code (2023 page). `StudioDialog.xaml` shows a flat `ProjectList` and a flat `FileList` (capped at 2000). `DevelopmentProject.SolutionPath` and `StudioSettings.ExpandedFoldersKey` exist and the window reads neither. Not found in the window: `TreeNode`, `IsExpanded`. Fit: high.

### Editor

- **30. Format document and clean up code**, including removing unused usings and imports. Seen in VS, Eclipse, VS Code (organize imports; Format Document unverified). The editor has line tools only. Not found: `dotnet format`, `FormatDocument`, `CodeCleanup`, `OrganizeImports`. `dotnet format` through `DotNetToolchain` is a cheap start.
- **31. Format or fix on save.** Seen in VS, VS Code. Not found: `codeActionsOnSave`, `FormatOnSave`. Depends on item 30.
- **32. Code actions and quick fixes at the cursor.** Seen in VS, VS Code; Eclipse unverified. Not found: `codeAction`, `QuickFix`, `LightBulb`, `Refactor`. Needs a `textDocument/codeAction` request on `LspClient`.
- **33. Apply `.editorconfig` in the editor** (indent, tab width, line ending, charset). Seen in VS. `EditorDialog` keeps a file's own encoding and line ending, but no code reads `.editorconfig` for editing. Build-time enforcement is present (`a`, `EnforceCodeStyleInBuild`). Not found: `editorconfig` in the studio.
- **34. Snippets, templates and Surround With.** Seen in Eclipse (Surround With; templates unverified), VS Code (unverified). Not found: `snippet`, `Surround`.
- **35. Multiple cursors.** Unverified (search result for VS Code). Not found: `multicursor`, `MultiCaret`, `AddCursor`.
- **55. Refactoring with preview, conflict list and undo (Python).** Seen in PyCharm (preview, conflicts and undo verified; rename and extract method unverified). Not found: `Refactor`, `RefactorPreview`. Needs items 23 and 54.
- **111. Breakpoints, diagnostics and coverage shown in the source being edited.** Seen in VS, VS Code. `DebugDialog` marks breakpoints and the current line; Enter on a file opens `EditorDialog`, which shows no marks. Coverage is a text list and diagnostics appear only in the Error list (`e`). Not found: `GutterMark`, `EnableFolding` in the studio. Fit: high.

### Debugging

- **1. Conditional breakpoints.** Seen in VS, VS Code, Eclipse. `DebugSession.SetBreakpointsAsync` sends `{ line }` only. Not found: `hitCondition`, `SourceBreakpoint`, `BreakpointCondition`.
- **2. Hit-count breakpoints.** Seen in VS, VS Code; Eclipse unverified. Not found: `hitCondition`, `HitCount`.
- **3. Logpoints.** Seen in VS, VS Code. Not found: `logMessage`, `logpoint`, `tracepoint`.
- **4. Exception breakpoints.** Unverified on the IDE side (no page read). Not found: `setExceptionBreakpoints`, `ExceptionBreakpoint`, `exceptionOptions`.
- **5. Function breakpoints.** Seen in VS Code. Not found: `setFunctionBreakpoints`, `FunctionBreakpoint`.
- **6. Edit a variable while stopped.** Seen in VS Code. Not found: `setVariable`, `SetVariableAsync`.
- **7. Triggered breakpoints.** Seen in VS Code, VS. Not found: `EnableWhen`, `triggered`, `only enable`.
- **8. Attach to a running process.** Seen in VS Code. `DebugSession.Attach` connects to an adapter process, not to a debuggee. Not found: `"attach"`, `AttachAsync`.
- **9. Choose a stack frame.** Seen in VS Code. The stack is listed, but locals and watches use `frames[0]` only (`DebugModel.Inspect`). Not found: `SelectFrame`, `StackFrameSelected`.
- **10. Debug console.** Seen in VS Code. Watches can be added (`w`); there is no free-form expression line that answers once. Not found: `DebugConsole`.
- **70. Run to cursor.** Seen in VS, PyCharm, Eclipse. Not found: `RunToCursor`, `TemporaryBreakpoint`. `SetBreakpointsAsync` could carry one extra line, removed when hit.
- **71. Force run to cursor** (ignore other breakpoints on the way). Seen in VS, PyCharm. Not found: `ForceRun`. Depends on item 70.
- **72. Move the execution pointer to the cursor line.** Seen in VS, PyCharm. Not found: `gotoTargets`, `"goto"`, `SetNext`. Adapter support for DAP `goto` was not checked. Fit: low.
- **73. Step into a chosen call on a line.** Seen in PyCharm, Eclipse. Not found: `stepInTargets`, `SmartStepInto`, `StepIntoSelection`.
- **74. Step only through the project's own code.** Seen in VS, PyCharm, Eclipse. No studio setting exists; see item 76. Not found: `StepFilter`, `skipFiles`, `Just My Code`.
- **75. Threads: choose, suspend and resume one.** Seen in Eclipse (unverified). `DebugSession` holds one thread id. Not found: `"threads"`, `SelectThread`, `ThreadList`.
- **76. Python debugging steps into library code.** `PythonWorkload` sets `["justMyCode"] = false`; VS defaults to Just My Code and PyCharm has a separate Step Into My Code. Finding; the value may be deliberate. Benefit: F11 on a library call stays in the user's code.
- **77. Break all: pause a running program.** Seen in VS, VS Code. `DebugSession.PauseAsync` exists and has no caller; F5 on a running program only reports that it is running.
- **78. Expand the children of a variable.** Seen in VS, VS Code, Eclipse, PyCharm. `DebugModel.Inspect` reads the top level of the first scope only and never follows a variable's own `variablesReference`; other scopes are not read. Finding. `DebugSession.VariablesAsync` already does the request. Fit: high.
- **79. Edit, remove, disable and keep watches.** Seen in Eclipse, VS Code, VS. `_watches` in `DebugModel` is only appended to and lasts as long as the window. Not found: `EditWatch`, `DisableWatch`.
- **80. Copy a variable's value or name.** Seen in PyCharm. The variables pane is a `LinesControl` with no copy. Not found: `Clipboard` in the studio. Fit: medium.
- **81. Hot Reload for a running .NET program.** Seen in VS (Debug configuration only; not with trimming, ReadyToRun or Attach). Not found: `hot reload`, `HotReload`, `dotnet watch`, `MetadataUpdate`, `EditAndContinue`, `applyChanges`. Whether netcoredbg or `dotnet watch` gives the same result is unverified. Fit: low to medium.
- **83. PerfTips: time spent between debugger steps.** Seen in VS. Not found: `PerfTip`. Fit: low.
- **85. Open a solution on a remote host over SSH.** Seen in VS Code. `DevelopmentProcessRunner` starts local processes only. Not found in the studio: `ssh`, `Sftp`. Fit: low.
- **86. Dev containers.** Seen in VS Code, PyCharm. Not found: `devcontainer`, `Dockerfile`, `docker-compose`. Fit: low.
- **89. Show the stop location before the values.** `DebugModel.Inspect` reads the stack, the locals and every watch in sequence before anything is shown. Proposal; no measurement was taken.
- **91. Watch list: refresh a stale value, search it, pin members.** Seen in VS. Not found: `Pin`, `Favorite`, `WatchSearch`.
- **92. Object ID: keep a reference to an object after it leaves scope.** Seen in VS. Not found: `Make Object ID`. Fit: low.
- **98. Data breakpoints (stop when a value changes).** Seen in VS; the DAP has `dataBreakpointInfo` and `setDataBreakpoints`. Not found: `setDataBreakpoints`, `Watchpoint`, `supportsDataBreakpoints`. Adapter support is unverified. Needs item 78. Fit: low to medium.
- **99. Temporary breakpoint: stop once, then switch off.** Seen in VS. `BreakpointStore` keeps only path and line. Not found: `OneShot`, `RemoveOnHit`. Shares the flag with item 70. Fit: medium.
- **100. Disassembly of the line being debugged.** Seen in VS; the DAP lists `disassemble` (definition unverified). Not found: `disassemble`, `readMemory`. See item 108. Fit: low.
- **112. F5 starts debugging with one press.** `StudioDialog` F5 or `d` opens `DebugDialog`, which waits with "F5 starts debugging." VS Code starts on the first F5. Finding.
- **130. Scroll the variables pane.** `DebugDialog.VariablesView` is a `LinesControl` holding watches, call stack and locals, with no scrolling, so a deep stack pushes the locals out of sight. Finding. Related to item 78.

### Testing

- **15. Per-test list and results.** Seen in VS, VS Code, Eclipse, PyCharm. `l` prints the raw list in the output pane and a count (`TestDiscoveryParser`). There is no test list, per-test state, duration, message or totals; `TestOutputParser.ParseOutcomes` has no caller outside tests. Not found: `TestResult`, `trx`.
- **16. Filter and search tests** by name or state. Seen in VS, VS Code. Not found: `TestFilter`, `FilterTests`.
- **17. Rerun failed tests.** Seen in Eclipse, VS, PyCharm. Not found: `RerunFailed`, `FailedTests`. Depends on item 15.
- **18. Group tests by state or duration.** Seen in VS. Not found: `TestState`, `Group By`. Depends on item 15.
- **19. Test playlists.** Seen in VS. Not found: `Playlist` in the studio. Depends on item 15.
- **20. Next and previous failed test.** Seen in Eclipse. Not found: `NextFailed`, `PreviousFailed`. Depends on item 15.
- **21. Run the test under the source cursor.** Seen in VS, VS Code. Not found: `RunTestAtCursor`, `TestInContext`. Depends on item 15.
- **52. Stop the debugger when a test fails.** Seen in PyCharm. `PythonToolchain.PlanDebug` can start `pytest` under debugpy, but `DebugModel.Start` always passes `debugTests` false, so the window cannot debug tests at all. Not found: `--pdb`. Related to item 4.
- **101. Run only the tests the last edit can affect.** Seen in VS (Enterprise, .NET only). The background build covers the project under the cursor (item 13). Not found: `LiveUnit`, `ImpactedTest`, `TestImpact`. Selecting test projects by project reference is a cheap form. Fit: low to medium.
- **102. Show a failed test at the line where it failed.** Seen in VS Code. A test failure never becomes an Error list row (`BuildDiagnosticParser` parses build messages). Not found: `FailureMessage`, `FailedLine`. Fit: medium to high.

### Build, tasks and run output

- **11. User-defined tasks** with a default build task, `dependsOn` and output parsing. Seen in VS Code. Not found: `tasks.json`, `dependsOn`, `problemMatcher`, `DefaultBuildTask`.
- **12. Pre-launch and post-debug tasks, compound launch configurations.** Seen in VS Code. The one fixed case is the build before .NET and Rust debugging. Not found: `preLaunchTask`, `postDebugTask`, `launch.json`, `compounds`.
- **13. Run tests after every build.** Seen in VS. `StudioModel.Watch` builds, and tests a test project, only for the project under the cursor when its sources change on disk. Missing: the other projects of the solution, and tests after a manual build. `ConflictFreeScheduler` exists and no studio code calls it.
- **14. Repeat the last run.** Seen in VS, VS Code. Not found: `RepeatLast`, `RerunLast`, `LastCommand`.
- **48. Per-script run settings**: arguments, environment variables, interpreter options, working directory. Seen in PyCharm. `ProcessCommand` carries environment and working directory, but Python run and debug pass the script path only. Not found: `ScriptArguments`, `PYTHONUNBUFFERED`, `Run configuration`. Related to items 11 and 12.
- **49. Run a Python module with `-m`** from a run setting. Seen in PyCharm. Not found: `ModuleName`.
- **50. Feed standard input from a file.** Seen in PyCharm. Not found: `Redirect input`; `DevelopmentProcessRunner` does not set `RedirectStandardInput`. See item 134.
- **51. Framework run tasks** (Django `manage.py`). Seen in PyCharm. Not found: `manage.py`, `django`, `flask`, `uvicorn`. Fit: low; items 48 and 49 cover it.
- **58. Open a shell from the studio in the project's folder and environment.** The application has Ctrl+O and a terminal (`ConsoleOwnership`, `TerminalPanel`); no studio key hands over the project folder or puts the interpreter first on `PATH`. Proposal.
- **60. A useful Build for Python.** `PythonToolchain.Build` runs `py_compile`; PyCharm has no compile step and reports problems by inspection. Proposal: list lint findings in the Error list.
- **64. Dependency view for Maven and Gradle.** Seen in VS Code (2021 page, unverified for current versions). Not found: `dependency:tree`.
- **65. Maven goals and Gradle tasks as a list, with history.** Seen in VS Code (2021 page). `JavaToolchain` runs a fixed goal per key. Not found: `tasks --all`, `help:effective-pom`. Overlaps item 11.
- **113. Choose the JDK that builds Java.** `k` installs JDKs and `ISdkManager.UseJavaHome` stores a choice, but no studio code calls it, and `StudioModel.ToolchainFor` creates `WorkloadSettings` without `JavaHome`. Eclipse chooses a JRE per project. Finding: an installed JDK cannot be chosen.
- **114. A background build must not replace what is on screen.** `StudioModel.Watch` uses `Start`, which clears the output and the error list; VS keeps a pane per source. Finding: saving a file can replace a test log while it is being read.
- **134. Input for a running program.** Seen in Eclipse (the Process Console takes keyboard input); VS Code (integrated terminal) and PyCharm are unverified here. The studio's output pane takes none, and `DevelopmentProcessRunner` leaves standard input un-redirected, so a child started with `r` would share the application's own terminal input. Finding, not run; whether keystrokes are actually lost is unverified. Benefit: a program that asks a question does not hang or take the studio's keys.
- **135. Find, wrap and scroll in the output.** Seen in VS (word wrap), VS Code (find in the terminal), PyCharm (soft wrap). `LinesControl` cuts every line at the pane's width; the only movement is PgUp and PgDn by five lines; there is no search. The pane keeps 2000 lines. Finding. Benefit: long compiler and test messages can be read.
- **136. Jump from a file and line in the run output.** Seen in VS Code (file links with line and column), PyCharm (up and down the stack trace), VS (next build message; build errors only, see item 24). The studio turns only build diagnostics into rows; a runtime stack trace cannot be opened. Benefit: from a crash to its line with one key.
- **137. Copy or save the output.** Seen in VS Code (copy from the terminal), PyCharm (print and share). The output pane offers neither. Proposal. Benefit: a log can be pasted into a report.

### Packages

- **46. Install, list and update Python packages.** Seen in PyCharm (tool window unverified). `n` does this for .NET only. Not found: `pip install`, `pip list`, `pip freeze`, `PyPI`.
- **47. Requirements file check** with Install. Seen in PyCharm. Not found: `requirements.txt`, `pyproject`. Depends on item 46.
- **93. Report known vulnerabilities in NuGet packages**, direct and transitive. Seen in VS. The NuGet window lists versions and updates one package (`u`). Not found: `--vulnerable`, `NU1901`, `NuGetAudit`. Python and Java audits were not read.
- **94. Show why a transitive package is present.** Seen in VS (`dotnet nuget why`). Not found: `nuget why`, `--include-transitive`.
- **131. SBOM export is not reachable.** VS comparison not read; this is a lost iTerminal feature. `IDotnetSolutionService.GenerateSbom` has no caller in the studio and `s` opens settings, yet the settings page still offers an SBOM format.

### Version control

- **37. Changed-line marks in the editor.** Unverified on the IDE side (search result for VS Code). The studio editor has no gutter (item 111). Not found: `changed line`, `GitDiff`.
- **38. Blame for the cursor line.** Seen in VS Code. Not found: `blame`, `Annotate`.
- **39. Stage selected lines of a diff.** Seen in VS Code. The Git client (`GitDialog`) has no line or hunk staging. Not found: `hunk`, `StageLines`.
- **42. Open a diff or the Git client from the studio.** `GitDialog` (Ctrl+G) and `FileDiffDialog` exist in the application; no studio key opens them. Proposal.
- **66. Local history**: a copy at each save, compare, replace, restore. Seen in Eclipse; PyCharm unverified. Not found: `LocalHistory`, `SaveHistory`. The editor's backup (`EditorBackupStore`) protects unsaved text only. Fit: medium.

### Navigation

- **23. Symbol navigation** (go to symbol, references, rename). Seen in VS, VS Code. `CSharpLanguageServer` sends only `didOpen` and `didChange` and reads diagnostics. Not found: `definition`, `references`, `documentSymbol`, `rename`.
- **61. Bookmarks across files, in lists.** Seen in PyCharm; Eclipse (mention only). The editor has per-file bookmarks (`TextEditorControl.ToggleBookmark`). Missing: a list over files, persistence, numbered marks.
- **62. Symbols of the open file and a breadcrumb.** Seen in VS Code. `x` outlines XML documentation of built projects, without jumping to source. Not found: `DocumentSymbol`, `GoToSymbol`.
- **95. Find in the solution's files, with replace.** Seen in PyCharm, Eclipse (replace unverified). The application's Find Files (`FindFilesDialog`) searches names and content with regular expressions and keeps results, but has no replace and is not opened from the studio with the solution as scope. Not found in the studio: `FindFilesDialog`, `FindInFiles`, `SearchText`. Fit: high.
- **97. Quick text search in the studio.** Eclipse's Quick Text Search, known from a search result only. Proposal, unverified; builds on item 95.
- **103. Back and forward through the places visited.** Seen in VS Code, PyCharm. Closing an editor returns to the list it came from, but no history of places is kept. Not found: `NavigateBack`, `BackStack`, `NavigationHistory`, `LastEdit`. Fit: medium.
- **104. Recent files.** Seen in PyCharm. Not found: `RecentFile`, `OpenRecent`. `CommandPaletteDialog` shows the same pattern for commands. Fit: medium.
- **105. Call hierarchy.** Seen in Eclipse. Not found: `callHierarchy`. Depends on item 23.
- **106. Type hierarchy.** Seen in Eclipse. Not found: `typeHierarchy`, `Supertype`. Depends on item 23.

### Diagnostics

- **24. Next and previous problem keys.** VS Code and VS step through problems without returning to the list. In the studio `e` opens the list and Enter opens one file. Proposal; a severity filter is also absent.
- **36. Task list of TODO comments**, with project, file and scope views. Seen in VS, PyCharm. Not found: `TODO`, `HACK`, `UNDONE`, `TaskList`.
- **41. Send each edit to the language server.** A `.cs` file is sent when the cursor lands on it and when its editor closes (`StudioModel.Check`), not while it is edited. Proposal; the IDEs' behaviour was not read.
- **54. A Python language server.** Seen in PyCharm (live inspections). Not found: `pylsp`, `pyright`, `python-lsp-server`. Depends on item 41.
- **82. Profile a .NET project.** Seen in VS. `p` works for Python and Java; the .NET toolchain returns no `Profile` command. Not found: `dotnet-trace`, `dotnet-counters`, `nettrace`, `speedscope`. Fit: high.
- **108. Show the IL of the built assembly.** `IExecutableDisassembler` (`iTerminal.Application.Formats`) is registered, and no caller outside that project was found. Proposal, unverified: a key on a .NET project that shows it. VS shows disassembly only while debugging.

### Database (SQL studio)

- **115. SQL completion and syntax colouring.** Seen in VS, VS Code, Eclipse. The query editor is a plain `TextEditorControl`; its `Syntax` property is not set, although iConsole has SQL highlighting. Not found: `IntelliSense`, `ContentAssist`. `ISqlDatabase` already reads the metadata. Fit: high.
- **116. Open and save query files, and open a `.sql` row in the SQL studio.** Seen in Eclipse, PyCharm. Enter opens `EditorDialog`, and `SqlQueryWindow.Path` is never set. Fit: high.
- **117. Edit table data in a grid**, review, then save. Seen in VS, VS Code, PyCharm. The `i`, `u`, `d` keys write statement templates. Not found: `EditData`. Fit: medium to high.
- **118. Actual execution plan.** Seen in VS Code, PyCharm. F6 shows the estimated plan of the first batch. Not found: `STATISTICS XML`, `STATISTICS PROFILE`, `EXPLAIN ANALYZE`. Fit: medium.
- **119. Manual transaction mode with commit and rollback.** Seen in PyCharm. Not found: `BeginTransaction`, `Rollback`. Fit: medium.
- **120. Filter or search the object tree.** Seen in VS Code. Not found: `FilterText`, `SearchObjects`, `ObjectFilter`. Fit: medium.
- **121. Import CSV, and export other formats.** Seen in VS Code, PyCharm (export). F11 writes CSV only. Not found: `BulkCopy`, `ToJson`, `xlsx`. Fit: low to medium.
- **122. Schema compare.** Seen in VS, VS Code. Not found: `SchemaCompare`, `dacpac`. Fit: low.
- **123. Table designer.** Seen in VS, VS Code. `c` scripts `CREATE TABLE`. Not found: `TableDesigner`. Fit: low.
- **124. Prompt for statement parameters.** Seen in PyCharm. Fit: low.
- **125. Scroll results and messages.** `LinesControl` draws the lines that fit, cut at the width, and no key scrolls them; cells are also cut at 40 characters (`SqlGridText`). Finding: the rest is seen only after an F11 export.
- **126. Keep a database per query window.** `SqlStudioModel.LoadDatabase` and `Script` call `ChangeDatabaseAsync` on the one shared connection, so expanding a database changes where the next F5 runs. Finding (SQL Server).
- **127. Keep or confirm unsaved query text.** `SqlStudioDialog.Close` disposes a model that is created anew on each opening, so Esc discards every query window without a question. Finding.
- **128. Reuse the query history.** F12 shows up to 200 entries, one cut line each, in memory only; an entry cannot be filtered or pasted back.
- **129. Error lines of a run selection.** `RunText` passes line 1 for a selection, so a message counts lines from the selection and cannot be opened. Proposal, unverified.

### HTTP and consoles

- **56. Python console on the project interpreter.** Seen in PyCharm. Ctrl+O gives a shell, not in the project's environment. Not found: `python -i`, `PythonConsole`. Related to items 10 and 58.
- **57. Run `.http` request files** with environments and history. Seen in PyCharm. Not found: `.http`, `http-client.private.env.json`. Fit: medium.

### Layout, settings and safety

- **67. Workspace trust: ask before building or running code of an unknown folder.** Seen in VS Code. Building runs the project's own scripts, and the background build starts on a source change without asking. Not found: `WorkspaceTrust`, `TrustedFolder`. Fit: medium.
- **88. The studio's keys cannot be rebound.** They are a `switch` in `StudioDialog.HandleListKeyAsync` and `DebugDialog`; the application's key map (`KeyMapFile`, `keymap.json`) does not reach them. VS Code rebinds any command. Finding; whether it matters is a proposal.
- **107. Studio actions in a command palette or menu.** PyCharm's Search Everywhere finds actions. The studio lists its actions only in three footer lines. Proposal; whether `CommandPaletteDialog` can run inside the studio was not tested.
- **132. Settings that nothing reads.** "SBOM format", "Explorer tab at start" and "Output tab at start" are written by `StudioSettingsModel` and read by nothing else; "F6 forget analysis times" clears a value that no code reads. Finding: remove them or honour them.
- **133. No studio page sets the Copilot approval mode, provider, model or folders.** `CopilotSettings.Read` uses these keys, and only the default agent and disabled skills are ever written. Finding. Compare `Documentation/research/ai-features-overview.md`.

## Surveys

### Survey 11: Visual Studio, Visual Studio Code, Eclipse and PyCharm: launch settings, publishing, reopening work, test debugging

Read on 2027-01-01: Visual Studio documentation (pages dated 2026-10-08), Visual Studio Code documentation, Eclipse help "latest" (undated) and PyCharm 2026.3 help, plus the .NET CLI reference; the basis is official documentation, not run-time behaviour. "Not found" means a case-insensitive grep of the studio and workload projects on branch `feature/sun-quake-swiss-air-widgets` at commit `56c1c4fc` found nothing that implements the terms. Since `61bf425c` the studio gained a problem count in the status line, the build configuration in front of it and a better choice of the file the debugger shows first (`StudioModel.DebugSource`); no earlier item changed status, and item 24 (next and previous problem keys) stays open.

**Running and debugging**

- **138. F5 applies the .NET launch profile.** Existing: `DotNetToolchain.PlanDebug` starts the built DLL with an empty `args` array and no environment, while Run and Ctrl+F5 use `dotnet run`, which applies the first supported profile of `Properties/launchSettings.json` (arguments, environment variables, `applicationUrl`). Visual Studio debugs with launch profiles, and VS Code's `coreclr` debugger reads the first `Project` profile. Finding, read from the source and not run. Benefit: an ASP.NET Core program starts under F5 with the same environment and address as under Ctrl+F5. Related to items 12 and 28.
- **139. Program arguments and environment for Java and Rust, and a choice of .NET profile.** `JavaToolchain.Run` and `RustToolchain.Run` pass no program arguments, both Rust and .NET debug plans send empty `args`, and no .NET profile can be chosen. **Seen in** VS (launch profile), Eclipse (Arguments tab), PyCharm (item 48). Not found: `commandLineArgs`, `launchProfile`, `ProgramArguments`, `RunArguments`. Fit: high.
- **140. Run and debug a multi-targeted .NET project.** Existing: `DotNetToolchain.Run` passes no `--framework`, and the .NET reference says `dotnet run` then fails for a project with several frameworks; `FindBuiltAssembly` takes the newest DLL of any framework for the debugger. Finding, not run; what the IDEs offer for choosing a framework is unverified. Benefit: such a project can be started, and the debugger starts a known framework.
- **141. Debug a Python test file as a test.** Existing: `PythonToolchain.PlanDebug` starts `pytest` when `debugTests` is true, but `DebugModel` always passes false, so `d` on a test file runs it as a plain script and its test functions are not called. **Seen in** VS Code (Debug Test). Finding, not run. Benefit: breakpoints inside tests are reached. The same cause is noted in item 52; this item covers debugging a test, item 52 stopping on a failure.

**Build and delivery**

- **142. Publish or package a project.** The studio has no key for `dotnet publish`, a Maven `package` (`JavaToolchain.Build` runs `compile`) or `cargo package`. **Seen in** VS (Publish to a folder, among other targets), Eclipse (JAR export), VS Code (Export Jar). Not found: `dotnet publish`, `cargo package`, `PublishProfile`, `ExportJar`. A folder or archive target fits a terminal; cloud and IIS targets do not. Fit: medium.

**Projects and files**

- **143. Reopen recent solutions and the last state.** `StudioModel.Create` starts in the application's start folder each time; the folder, project and file of the last visit are not kept, and `StudioSettings.SelectedPathKey` is read by nothing in the studio. **Seen in** VS (recent list, open the most recent solution), VS Code (restores folder, layout and files), PyCharm (recent projects, reopens the last). Not found: `RecentSolution`, `RecentFolder`, `RecentProject`, `LastFolder`, `ReopenLast`. Related to items 40 and 104. Fit: medium.
- **144. Manage .NET user secrets.** **Seen in** VS (Manage User Secrets). Not found: `user-secrets`, `UserSecrets`. `dotnet user-secrets` is the console route; the Secret Manager does not encrypt its values. Fit: low to medium.

**Diagnostics**

- **145. Open the help for an error code.** **Seen in** VS (Show Error Help, a web search for the code). `ErrorsDialog` offers only Enter, which opens the file. Not found: `ErrorHelp`, `HelpLink`, `helpLinkUri`. Fit: low.

**Packages**

- **146. Add a dependency to a Java project.** `n` serves .NET only, and item 46 covers Python. **Seen in** VS Code (2022 page). Not found: `AddDependency`, `dependency:`. Related to items 64 and 65. Fit: low.

**Suggested order for these items**: 138, 141, 139, 140, 143, 142, then 144, 145 and 146.

**Candidates already covered**: a severity filter in the error list (24), debugging a .NET test or the test at the cursor (21, 52), saved launch configurations and compounds (12, 28), recent files (104), Python run settings (48), requirements and package installs for Python (46, 47).

## Sources

"Undated" means the page shows no date or version.

| IDE | Feature (items) | Source | Version or date |
| --- | --- | --- | --- |
| VS Code | Breakpoint kinds, stack frames, Set Value, Debug Console, F5 (1 to 10, 77, 112) | https://code.visualstudio.com/docs/debugtest/debugging | 2026-12-15 |
| VS Code | Launch configurations, pre-launch tasks, compounds (12) | https://code.visualstudio.com/docs/debugtest/debugging-configuration | 2026-11-25 |
| VS Code | Tasks, Rerun Last Task (11, 14) | https://code.visualstudio.com/docs/debugtest/tasks | 2026-11-25 |
| VS Code | Test Explorer, failure overlay (15, 16, 21, 102) | https://code.visualstudio.com/docs/debugtest/testing | 2026-12-09 |
| VS Code | Symbols, breadcrumbs, back and forward, problems (23, 24, 62, 103) | https://code.visualstudio.com/docs/editing/editingevolved | 2026-12-09 |
| VS Code | Code actions, actions on save (31, 32) | https://code.visualstudio.com/docs/editing/refactoring | 2026-11-25 |
| VS Code | Source control, blame, stage lines (38, 39, 42) | https://code.visualstudio.com/docs/sourcecontrol/overview | 2026-11-25 |
| VS Code | Multiple cursors, snippets (34, 35; unverified) | https://code.visualstudio.com/docs/editing/codebasics | not fetched |
| VS Code | Workspace Trust (67) | https://code.visualstudio.com/docs/editing/workspaces/workspace-trust | 2026-11-25 |
| VS Code | Maven and Gradle views (64, 65) | https://code.visualstudio.com/docs/java/java-build | 2021-12-10 |
| VS Code | Dev containers (86) | https://code.visualstudio.com/docs/devcontainers/containers | 2026-12-02 |
| VS Code | Remote over SSH (85) | https://code.visualstudio.com/docs/remote/ssh | 2026-12-02 |
| VS Code | Key bindings (88) | https://code.visualstudio.com/docs/configure/keybindings | 2026-12-02 |
| VS Code | Project creation and solution tree (109, 110) | https://code.visualstudio.com/docs/csharp/project-management | 2023-06-06 |
| VS Code | Terminal links, find, copy (134 unverified, 135 to 137) | https://code.visualstudio.com/docs/terminal/basics | 2026-12-15 |
| VS Code | MSSQL extension (115 to 118, 120 to 123) | https://learn.microsoft.com/en-us/sql/tools/visual-studio-code-extensions/mssql/mssql-extension-visual-studio-code | 2026-11-17 |
| VS | Test Explorer (13, 14, 17 to 19, 21) | https://learn.microsoft.com/en-us/visualstudio/test/run-unit-tests-with-test-explorer | 2026-03-06 |
| VS | Tracepoints, dependent breakpoints (3, 7) | https://learn.microsoft.com/en-us/visualstudio/debugger/using-tracepoints | 2025-09-03 |
| VS | Breakpoints: data, temporary, hit count (1, 2, 98, 99, 111) | https://learn.microsoft.com/en-us/visualstudio/debugger/using-breakpoints | 2026-10-08 |
| VS | Stepping, run to cursor, Just My Code, Break All (70 to 72, 74, 76, 77) | https://learn.microsoft.com/visualstudio/debugger/navigating-through-code-with-the-debugger | 2026-10-13 |
| VS | Watch window, Object ID (78, 79, 91, 92) | https://learn.microsoft.com/en-us/visualstudio/debugger/watch-and-quickwatch-windows | 2026-10-08 |
| VS | Hot Reload (81) | https://learn.microsoft.com/en-us/visualstudio/debugger/hot-reload | 2026-10-08 |
| VS | Profiling, PerfTips (82, 83) | https://learn.microsoft.com/en-us/visualstudio/profiling/profiling-feature-tour | 2026-03-13 |
| VS | Disassembly (100) | https://learn.microsoft.com/en-us/visualstudio/debugger/how-to-use-the-disassembly-window | 2026-10-08 |
| VS | Live Unit Testing (101) | https://learn.microsoft.com/en-us/visualstudio/test/live-unit-testing-intro | 2026-10-08 |
| VS | Build configurations, batch build (27, 29) | https://learn.microsoft.com/en-us/visualstudio/ide/understanding-build-configurations | 2025-08-07 |
| VS | Multiple startup projects (28) | https://learn.microsoft.com/visualstudio/ide/how-to-set-multiple-startup-projects | 2026-02-25 |
| VS | Task List (36) | https://learn.microsoft.com/en-us/visualstudio/ide/using-the-task-list | 2025-11-17 |
| VS | Format, cleanup, EditorConfig, quick actions (30 to 33) | https://learn.microsoft.com/en-us/visualstudio/ide/code-styles-and-code-cleanup | 2026-01-06 |
| VS | NuGet audit (93, 94) | https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages | 2026-07-07 |
| VS | Solutions and projects (109, 110) | https://learn.microsoft.com/en-us/visualstudio/ide/solutions-and-projects-in-visual-studio | 2026-10-08 |
| VS | Output window (114, 135) | https://learn.microsoft.com/en-us/visualstudio/ide/reference/output-window | 2026-10-08 |
| VS | SQL Server Data Tools (115, 117, 122) | https://learn.microsoft.com/en-us/sql/ssdt/sql-server-data-tools | 2026-10-19 |
| VS | Table designer, table data (117, 123) | https://learn.microsoft.com/en-us/visualstudio/data-tools/create-a-sql-database-by-using-a-designer | 2026-10-08 |
| Eclipse | Conditional breakpoint (1, 3) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/tasks/task-manage_conditional_breakpoint.htm | undated |
| Eclipse | Hit count (2; unverified) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/breakpoints/ref-hitcount_option.htm | not fetched |
| Eclipse | JUnit view (15, 17, 20) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/ref-view-junit.htm | undated |
| Eclipse | Source menu (30, 34) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/ref-menu-source.htm | undated |
| Eclipse | Quick Fix (32; unverified) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/ref-java-editor-quickfix.htm | not fetched |
| Eclipse | Working sets, bookmarks mention (61, 63) | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/concepts/cworkset.htm | undated |
| Eclipse | Local History (66) | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/concepts/concepts-17a.htm | undated |
| Eclipse | Stepping and step filters (70, 73, 74) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/tasks/task-stepping.htm | undated |
| Eclipse | Threads in the Debug view (75; unverified) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/debug/ref-usestepfilters.htm | not fetched |
| Eclipse | Variables view (78) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/variables/ref-variables_view.htm | undated |
| Eclipse | Expressions view (79) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/expressions/ref-expressions_view.htm | undated |
| Eclipse | File search (95) | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/reference/ref-45.htm | undated |
| Eclipse | Quick Text Search (97; unverified) | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/gettingStarted/qs-36c.htm | not fetched |
| Eclipse | Call hierarchy (105) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/ref-call-hierarchy.htm | undated |
| Eclipse | Type hierarchy (106) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/ref-type-hierarchy.htm | undated |
| Eclipse | New Java Project wizard (109, 113) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/ref-wizard-java-project.htm | undated |
| Eclipse | SQL File Editor (115, 116) | https://help.eclipse.org/latest/topic/org.eclipse.datatools.sqltools.doc.user/doc/html/asc1229700453997.html | undated |
| Eclipse | Process Console input (134) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/console/ref-process_console.htm | undated |
| PyCharm | Interpreters (44, 45, 59) | https://www.jetbrains.com/help/pycharm/configuring-python-interpreter.html | 2026.3, 2026-11-17 |
| PyCharm | Run configurations (48 to 50) | https://www.jetbrains.com/help/pycharm/run-debug-configuration-python.html | 2026.3, 2026-11-17 |
| PyCharm | Rerun tests, debug on failure (17, 52) | https://www.jetbrains.com/help/pycharm/rerunning-tests.html | 2026.3, 2026-02-13 |
| PyCharm | Requirements file (47) | https://www.jetbrains.com/help/pycharm/managing-dependencies.html | 2026.3, 2026-08-17 |
| PyCharm | Packages window (46; unverified) | https://jetbrains.com/help/pycharm/available-packages.html | not fetched |
| PyCharm | Refactoring (55) | https://www.jetbrains.com/help/pycharm/refactoring-source-code.html | 2026.3, 2026-08-17 |
| PyCharm | Inspections (54, 60) | https://www.jetbrains.com/help/pycharm/code-inspection.html | 2026.3, 2026-10-05 |
| PyCharm | Django (51) | https://www.jetbrains.com/help/pycharm/django-support7.html | 2026.3, 2026-10-16 |
| PyCharm | HTTP client (57) | https://www.jetbrains.com/help/pycharm/http-client-in-product-code-editor.html | 2026.3, 2026-09-25 |
| PyCharm | Python console (56) | https://www.jetbrains.com/help/pycharm/python-console.html | 2026.3, 2026-10-24 |
| PyCharm | Terminal (58) | https://www.jetbrains.com/help/pycharm/terminal-emulator.html | 2026.3, 2026-10-23 |
| PyCharm | TODO window (36) | https://www.jetbrains.com/help/pycharm/todo-tool-window.html | 2026.3, 2024-03-20 |
| PyCharm | Bookmarks (61) | https://www.jetbrains.com/help/pycharm/bookmarks.html | 2026.3, 2026-10-15 |
| PyCharm | Stepping, run to cursor (70 to 74) | https://www.jetbrains.com/help/pycharm/stepping-through-the-program.html | 2026.3, 2026-11-01 |
| PyCharm | Variables pane (78, 80) | https://www.jetbrains.com/help/pycharm/debug-tool-window-variables.html | 2026.3, 2026-08-17 |
| PyCharm | Services, dev containers (86) | https://www.jetbrains.com/help/pycharm/services-tool-window.html | 2026.3, 2026-11-11 |
| PyCharm | Find in files (95) | https://www.jetbrains.com/help/pycharm/finding-and-replacing-text-in-project.html | 2026.3, 2026-09-29 |
| PyCharm | Back and forward (103) | https://jetbrains.com/help/pycharm/navigating-with-bookmarks.html | 2026.3, 2026-11-12 |
| PyCharm | Recent files, Search Everywhere (104, 107) | https://www.jetbrains.com/help/pycharm/part-1-finding-a-file-class-or-symbol-by-name.html | 2026.3, 2025-06-02 |
| PyCharm | New files from templates (109) | https://www.jetbrains.com/help/pycharm/populating-projects.html | 2026.3, 2026-11-06 |
| PyCharm | Run queries, history (116, 124, 128) | https://www.jetbrains.com/help/pycharm/run-a-query.html | 2026.3, 2026-10-30 |
| PyCharm | Data editor (117, 121, 125) | https://www.jetbrains.com/help/pycharm/data-editor-and-viewer.html | 2026.3, 2026-11-04 |
| PyCharm | Explain plan (118) | https://www.jetbrains.com/help/pycharm/query-execution-plan.html | 2026.3, 2026-10-23 |
| PyCharm | Sessions and transactions (119, 126) | https://www.jetbrains.com/help/pycharm/managing-connection-sessions.html | 2026.3, 2026-10-30 |
| PyCharm | Run tool window (134 unverified, 135 to 137) | https://www.jetbrains.com/help/pycharm/run-tool-window.html | 2026.3, 2026-11-04 |
| DAP | Data breakpoints (98, 100) | https://microsoft.github.io/debug-adapter-protocol/specification | undated |
| VS | Debug launch profiles (138, 139) | https://learn.microsoft.com/en-us/visualstudio/debugger/project-settings-for-csharp-debug-configurations-dotnetcore | 2026-10-08 |
| VS Code | Launch profiles when debugging C# (138, 139) | https://code.visualstudio.com/docs/csharp/debugger-settings | undated |
| .NET CLI | `dotnet run` profiles and frameworks (138, 140) | https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-run | 2026-09-08 |
| Eclipse | Execution arguments (139) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/tasks/tasks-executionArgs.htm | undated |
| VS Code | Debug a Python test (141) | https://code.visualstudio.com/docs/python/testing | undated |
| VS | Publish (142) | https://learn.microsoft.com/en-us/visualstudio/deployment/quickstart-deploy-aspnet-web-app | 2026-10-08 |
| .NET CLI | `dotnet publish` (142) | https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish | 2026-07-27 |
| Eclipse | Creating a JAR file (142) | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/tasks/tasks-33.htm | undated |
| VS Code | Java project: Export Jar, dependencies (142, 146) | https://code.visualstudio.com/docs/java/java-project | 2022-04-25 |
| VS | Startup experience (143) | https://learn.microsoft.com/en-us/visualstudio/ide/customizing-the-start-page-for-visual-studio | 2026-10-08 |
| VS Code | Restoring the last session (143) | https://code.visualstudio.com/docs/getstarted/userinterface | undated |
| PyCharm | Recent projects (143) | https://jetbrains.com/help/pycharm/open-projects.html | 2026.3, 2026-10-29 |
| VS | User secrets (144) | https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets | 2026-12-04 |
| VS | Error List and error help (145) | https://learn.microsoft.com/en-us/visualstudio/ide/find-and-fix-code-errors | 2026-10-08 |

## Considered and skipped

- Memory snapshots and their diff (VS): needs `dotnet-gcdump` and a viewer; not recommended now.
- A list of long-running services (PyCharm Services): the studio runs one command at a time; not recommended now.
- GUI-bound features: designers, XAML, Blazor and CSS Hot Reload, GPU and UI timelines, DataFrame and image viewers, schema diagrams, graphical query builder, Jupyter notebook views, mouse-driven run-to-click and Sticky Scroll.
- Windows or CLR-only debugger features: Dynamic View, Object ID format specifiers, decompiling external code, Memory and Registers windows.
- Hosted or remote services: Qodana and CI gates, remote interpreters, Codespaces, Kubernetes windows.
- Server administration and deployment: database projects, DACPAC and BACPAC, Query Store, Extended Events, backup and restore, stored procedure debugging.
- Project authoring: custom project templates, project file nesting, Eclipse build path pages, Maven archetypes, editing `pom.xml`.
- Features of extension hosts and AI assistants: the studio has no extension host; AI features are in `Documentation/research/ai-features-overview.md`.
- Database engines other than SQL Server and SQLite: no page listing them was read.
- A separate Rebuild command (VS): `c` then `b` does it.
- Publishing to cloud services, container registries and IIS (VS): hosted or Windows targets; item 142 keeps the folder and archive cases.

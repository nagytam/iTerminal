# Development IDE features compared with the Development studio

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

This document compares Visual Studio, Visual Studio Code, Eclipse and PyCharm with the iTerminal Development studio (`iTerminal.Application.DevelopmentStudio`, Tools > Development studio, F3 on a `.sln` or `.slnx`, and Tools > SQL studio). The IDEs are the reference; the Development studio is the comparison target. It proposes; it does not decide what gets built. Item numbers are unique across the whole document and are never reused. Items the source implements are removed and listed under "Removed items". The summary below was last checked at commit `ecd1c8c3`; a survey keeps the wording of its date, and a later status block supersedes it.

## Already at or ahead of the IDEs

- **One tool for several languages**: .NET, Python, PowerShell, Java and Rust projects in one explorer, with build, run, clean, test, analysis and coverage (`DevelopmentWorkloads`), and `.sql` scripts listed beside them.
- **Debugging over the Debug Adapter Protocol** (`DebugSession`, `DapClient`), the same protocol VS Code uses, with breakpoints kept between sessions (`BreakpointStore`).
- **A SQL Server and SQLite studio in a terminal**: saved connections without passwords, an object tree, query windows, `GO` batches, estimated plans, script templates and CSV export (`SqlStudioDialog`).
- **Python virtual environments found without setup** (`PythonEnvironment`), and lint through the same key for Python, PowerShell and Rust (`Analyze`).
- **Git worktrees and a Copilot chat beside the projects** (`WorktreesDialog`, `CopilotDialog`).

## Missing features

| Feature | Seen in | Status in iTerminal | Fits |
| --- | --- | --- | --- |
| Conditional, hit-count and logpoint breakpoints (items 1 to 3, 7) | VS, VS Code, Eclipse | Missing: `BreakpointStore` keeps lines only | High: one data change plus the DAP fields |
| Test tree, results, rerun and filter (items 15 to 21, 102) | VS, VS Code, Eclipse, PyCharm | Missing: `l` prints a count and a list | High |
| Solution tree, new project, file and reference (items 109, 110) | VS, VS Code, Eclipse, PyCharm | Partly: a flat project list and file list | High |
| Marks in the edited source (item 111) | VS, VS Code | Partly: breakpoints show in the debugger only | High |
| Expand a variable (item 78) | VS, VS Code, Eclipse, PyCharm | Partly: one level of the first scope | High |
| SQL completion, script files, data editing (items 115 to 117) | VS, VS Code, Eclipse, PyCharm (per item) | Missing | High |
| Symbol navigation (items 23, 62) | VS, VS Code | Missing: the language server client sends no symbol request | Medium |

## Improvement opportunities

| Area | Existing type or command | What the IDEs do | Expected benefit |
| --- | --- | --- | --- |
| SQL results | `LinesControl` in `SqlStudioDialog` | Scrollable, sortable grid (item 125) | See every row and column of a result |
| SQL database context | `SqlStudioModel.LoadDatabase` | Each editor has its chosen database (item 126) | A query does not run against another database by accident |
| SQL query text | `SqlStudioDialog.Close` | Not compared (item 127) | Typed queries survive Esc |
| Debugger start | `StudioDialog` F5, `DebugDialog` | One press starts (item 112) | Fewer keys to the first breakpoint |
| Java builds | `ISdkManager.UseJavaHome` | A JDK per project (item 113) | An installed JDK can be used |
| Error list | `ErrorsDialog` | Next and previous problem keys (item 24) | Fix errors without reopening the list |

## Suggested order

1. Items 127, 126 and 125: the SQL studio can lose text, run against an unexpected database and hide result rows.
2. Items 113, 112 and 114: three small studio fixes.
3. Items 116, 115 and 117: SQL script files, completion and data editing.
4. Item 111, then items 1 to 3: marks in the editor, then richer breakpoints.
5. Items 110 and 15: the solution tree and per-test results.
6. Items 78 and 130: see variables in full.

### Removed items

Removed from the surveys because a source search and reading at commit `ecd1c8c3` show them implemented. Their numbers are not reused.

| Item | Title | Where it is implemented |
| --- | --- | --- |
| 22 | Go to line in the editor | Studio files open in `EditorDialog` (`GoToLineCommand`, Ctrl+G) |
| 25 | Keep breakpoints between sessions | `BreakpointStore` over `IBreakpointRepository` |
| 26 | Edit the cursor line in the studio | Enter on a file opens `EditorDialog`, saved with Ctrl+S |
| 43 | Use the project's Python virtual environment | `PythonEnvironment` (an explicit choice and conda or Poetry are in item 45) |
| 53 | Static analysis for Python | `PythonWorkload` `Analyze` runs `ruff` (`a` key) |
| 68 | Editor bookmark keys clash with the studio | The editor is its own dialog, so the studio no longer takes F9 |

### Surveys

#### Survey 1: Visual Studio, Visual Studio Code and Eclipse: debugging, tasks and launch, testing, navigation

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com; Visual Studio Code from code.visualstudio.com (pages dated 2026-11-25, no product version shown); Eclipse JDT from help.eclipse.org (pages carry no version or date). Surveyed on 2026-11-26 at branch `docs/compare-dev-ide-features`, commit `fdea1d4c` (cut from `main`). "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio/`, `iTerminal.Core/` and `iConsole/` on that commit found nothing for the listed terms; a "partly present" item says what exists.

Sources (every IDE named under "Seen in" appears here):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS Code | Conditional, hit count, logpoint, data, function, inline and triggered breakpoints | Debugging | https://code.visualstudio.com/docs/debugtest/debugging | 2026-11-25 | Breakpoint kinds the debugger extension may support. |
| VS Code | Call stack frame select, Set Value, Debug Console REPL | Debugging | https://code.visualstudio.com/docs/debugtest/debugging | 2026-11-25 | Inspect any frame, edit a variable, evaluate expressions in the frame. |
| VS Code | Launch, attach, preLaunchTask, postDebugTask, compounds | Launch | https://code.visualstudio.com/docs/debugtest/debugging-configuration | 2026-11-25 | A launch configuration runs a task first, can attach, and can start several sessions together. |
| VS Code | tasks.json, default build task, dependsOn, problem matchers, Rerun Last Task | Build and tasks | https://code.visualstudio.com/docs/debugtest/tasks | 2026-11-25 | User-defined commands with dependencies and output parsing. |
| VS Code | Test Explorer: filter by status, run and debug from the gutter, coverage | Testing | https://code.visualstudio.com/docs/debugtest/testing | 2026-11-25 | A test tree with filters and coverage views. |
| VS Code | Go to Symbol, Open Symbol by Name, Peek, Rename Symbol, Problems stepping | Navigation | https://code.visualstudio.com/docs/editing/editingevolved | 2026-11-25 | Symbol-level navigation from language support. |
| VS | Test Explorer: group by state and duration, search filter, playlists, run after build, repeat last run, run in context | Testing | https://learn.microsoft.com/en-us/visualstudio/test/run-unit-tests-with-test-explorer | ms.date 2026-03-06 | Test list organised and run by group, filter or cursor position. |
| VS | Tracepoints, hit-count and "only enable when another breakpoint is hit" | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/using-tracepoints | ms.date 2025-09-03 | A breakpoint that logs a message and continues. |
| VS | Go To All, Go to line (Ctrl+G), type, member, symbol filters | Navigation | https://learn.microsoft.com/en-us/visualstudio/ide/go-to | ms.date 2025-04-03 | One search box for lines, files, types and members. |
| Eclipse | Conditional breakpoint: suspend on true or on value change | Debugging | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/tasks/task-manage_conditional_breakpoint.htm | no date shown | Java condition on a line breakpoint, which may have side effects. |
| Eclipse | JUnit view: rerun failures first, failures only, next and previous failed test, run history | Testing | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/ref-view-junit.htm | no date shown | A view of one run with failure navigation and history. |
| Eclipse | Hit count breakpoints (line, exception, watchpoint, method) | Debugging | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/breakpoints/ref-hitcount_option.htm | not fetched | Known from a search snippet only: unverified. |

Features considered and skipped: data breakpoints (VS Code; adapter-dependent, and netcoredbg and debugpy support is not documented in the sources read), inline breakpoints (columns on a line; low value in a line-based source view), Test Explorer audio cues (VS; Windows sound scheme, not applicable), Test Explorer columns and drag reordering (VS; mouse driven), Go to Implementation, Peek and Call Hierarchy (need a language server, see item 23), Debug with Copilot suggestions (VS; out of scope here, see `Documentation/research/ai-features-overview.md`).

**Debugging**

1. **Conditional breakpoints.** A breakpoint stops only when an expression is true. Seen in VS, VS Code, Eclipse. Not found: `hitCondition`, `condition`, `SourceBreakpoint`, `BreakpointCondition` (`BreakpointStore` stores line numbers only, and `DebugSession.SetBreakpointsAsync` sends `{ line }` only).
2. **Hit-count breakpoints.** Stop on the Nth, or every Nth, hit. Seen in VS, VS Code; Eclipse is unverified (search snippet). Not found: `hitCondition`, `HitCount`, `hit count`.
3. **Logpoints (tracepoints).** Print a message with expressions and continue, without editing the code. Seen in VS (tracepoints), VS Code (logpoints); Eclipse reaches it with a condition that prints and returns false. Not found: `logMessage`, `logpoint`, `tracepoint`.
4. **Exception breakpoints.** Stop when an exception is thrown. **Unverified**: no page for it was read for any IDE (the VS Code debugging page says it does not cover it). Not found: `setExceptionBreakpoints`, `ExceptionBreakpoint`, `exceptionOptions`.
5. **Function breakpoints.** Stop on entering a named function without opening its source. Seen in VS Code. Not found: `setFunctionBreakpoints`, `FunctionBreakpoint`.
6. **Edit a variable while stopped.** Seen in VS Code (Set Value). Not found: `setVariable`, `Set Value`, `SetVariableAsync` (only `EvaluateAsync` for watches exists).
7. **Triggered breakpoints.** A breakpoint armed only after another one is hit. Seen in VS Code, VS ("only enable when the following breakpoint is hit"). Not found: `triggered`, `only enable`, `EnableWhen`.
8. **Attach to a running process.** Seen in VS Code (`request: attach`). Not found: `"attach"`, `AttachAsync`, `attach to process`; `DebugSession` only launches.
9. **Choose a stack frame.** Partly present: `DebugSession.StackTraceAsync` and the Debug view list the stack, but locals and watches are read for the top frame only (`frameId` comes from `frames.FirstOrDefault()`). Seen in VS Code. Missing: selecting another frame to see its source, locals and watch values. Not found: `SelectFrame`, `StackFrameSelected`.
10. **Debug console.** Partly present: `DebugSession.EvaluateAsync` evaluates watch expressions. Seen in VS Code (REPL in the selected frame). Missing: a free-form expression line.

**Build and tasks**

11. **User-defined tasks.** A named command with a default build task and `dependsOn`, plus output parsing. Seen in VS Code. Partly present: `BuildDiagnosticParser` parses the built-in commands' output. Not found: `tasks.json`, `dependsOn`, `problemMatcher`, `DefaultBuildTask`.
12. **Pre-launch and post-debug tasks, and compound launch configurations.** Seen in VS Code. Not found: `preLaunchTask`, `postDebugTask`, `launch.json`, `compounds`, `launchSettings`. .NET debugging already builds first, which is the one fixed case.
13. **Run tests after every build.** Seen in VS (Test Explorer setting). Partly present: `StudioModel.Watch` builds, and tests a test project, when the sources of the project under the cursor change (`StudioSettings.AutoBuildTestKey`). Missing: the other projects of the solution, and tests after a manual build (`b`).
14. **Repeat the last run.** Seen in VS (`TestExplorer.RepeatLastRun`, Ctrl+R, L), VS Code (Rerun Last Task). Not found: `RepeatLastRun`, `RerunLast`, `LastCommand`. `b`, `c`, `t`, `r` must be pressed again on the right item.

**Testing**

15. **Per-test discovery and results.** Partly present: the Test Explorer lists test items (projects and files, `DevelopmentProject.IsTest`) and `TestOutputParser` sums pass, fail and skip counts. Seen in VS, VS Code, Eclipse (a tree of individual tests with a result each). Missing: individual test rows, their duration, message and stack trace. Not found: `TestCase`, `TestResult`, `DiscoverTests`, `trx`.
16. **Filter and search the test list.** By name or by state. Seen in VS, VS Code. Not found: `TestFilter`, `FilterTests`, `filter` in the studio.
17. **Rerun failed tests.** Seen in Eclipse ("Rerun Test - Failures First"), VS (run the Failed Tests group). Not found: `RerunFailed`, `FailedTests`, `run failed`. Depends on item 15.
18. **Group tests by state or duration.** Seen in VS. Not found: `GroupBy`, `Group By`, `TestState`. Depends on item 15.
19. **Test playlists.** A saved list of tests run as a group. Seen in VS. Not found in the studio: `Playlist` (all matches in `iTerminal.Core` are the music queue). Depends on item 15.
20. **Next and previous failed test.** Seen in Eclipse ("Next Failed Test"). Not found: `NextFailed`, `PreviousFailed`. Depends on item 15.
21. **Run the test under the source cursor.** Seen in VS (the cursor in a method, class or namespace picks the scope), VS Code (the gutter control). Not found: `RunAllTestsInContext`, `RunTestAtCursor`, `TestInContext`. Depends on item 15.

**Navigation**

23. **Symbol navigation (Go To All, Open Symbol, Find All References, Rename).** Seen in VS, VS Code. **Not applicable until a language server client exists**: the studio ships none. Not found: `LanguageServer`, `omnisharp`, `GoToSymbol`, `WorkspaceSymbol`, `FindAllReferences`, `RenameSymbol`. A cheaper partial step is a name search over the solution's files (`FindFilesDialog` already supports a Containing text).

**Improvement opportunities**

24. **Step through the Error List.** Existing: the Error List panel (`StudioPanelKind.Errors`; Enter opens the file at the line). VS Code steps to the next or previous problem with a key (Alt+F8) without moving focus to the list. Benefit: a fix-build loop with two keys. Not a defect: the current behaviour works; this is a proposal. Filtering by severity is not found (`filter`, `Severity` apply to the status line only).

**Suggested order** (new items only, by value to iTerminal)

1. Items 1, 2, 3 and 7 together: extend `BreakpointStore` with a condition, a hit count and a log message, and send them in `SetBreakpointsAsync`.
2. Item 15, then 17, 16, 20: per-test results are the base for the other test items.
3. Item 14: repeat the last run.
4. Item 24: next and previous error.
5. Items 9, 10, 6: inspect another frame, a debug console, edit a value.
6. Items 11, 12, 13: user tasks, pre-launch tasks, run tests after build.
7. Items 8, 5, 4, 18, 19, 21.
8. Item 23 last: it needs a language server client.

**Candidates already covered**

- Breakpoints, step over, into and out, watches, locals: present (F9, F10, F11, Shift+F11, `w`, `DebugSession`).
- Code coverage with a source gutter: present (`o`, `CoberturaParser`, F7 Coverage view); VS Code's coverage overlay and VS's coverage window are matched for .NET and Python.
- Running a test, a project or a script, and cancelling: present (`t`, `r`, `x`).
- Text search inside files across a folder: present in the file manager (`FindFilesDialog`, F7), outside the studio.
- Solution, test and file trees with a layout of dockable panels: present.

#### Status after the pull of 2026-11-28

Re-checked against branch `main`, commit `4b2323ea`, by a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio/`, `iTerminal.Core/` and `iConsole/`. Survey 1 is not edited; these lines supersede its statements.

- Item 23 (symbol navigation): **partly changed**. The "studio ships no language server" premise no longer holds: `LspClient`, `CSharpLanguageServer` and `LanguageServerLauncher` exist, but only `textDocument/didOpen`, `didChange` and `publishDiagnostics` are used. Still not found: `definition`, `references`, `documentSymbol`, `rename`, `hover`, `completion`, `codeAction`. The item stays missing, and its "not applicable" label should read "needs requests on the existing client".
- Item 27 (build configurations): **built** on branch `feature/devstudio-build-configuration`. `D` switches Debug and Release; every .NET command passes `-c`; Release refuses to debug (`DotNetToolchain.Configuration`, `Model/BuildConfiguration.cs`). Still missing: a custom configuration name, and a Configuration Manager that maps configurations to projects.
- Items 1 to 21, 24: unchanged; the terms listed in survey 1 still find nothing in `iTerminal.Application.DevelopmentStudio/`.

#### Survey 2: Visual Studio, Visual Studio Code and Eclipse: configurations and startup, editor actions, tasks, version control

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com; Visual Studio Code from code.visualstudio.com (pages dated 2026-11-25, no product version shown); Eclipse JDT from help.eclipse.org (pages carry no version or date). Surveyed on 2026-11-28 at branch `main`, commit `4b2323ea`, edited in the working tree because the user asked for no branch switch. "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio/`, `iTerminal.Core/` and `iConsole/` on that commit found nothing for the listed terms; a "partly present" item says what exists.

Sources (every IDE named under "Seen in" appears here; rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | Solution and project configurations, Configuration Manager, Batch Build | Solution and projects | https://learn.microsoft.com/en-us/visualstudio/ide/understanding-build-configurations | ms.date 2025-08-07 | Named sets of build settings, one active, with a project mapping per solution configuration; Batch Build builds several at once. |
| VS | Multiple startup projects and multi-project launch profiles (`.slnLaunch`) | Solution and projects | https://learn.microsoft.com/visualstudio/ide/how-to-set-multiple-startup-projects | ms.date 2026-02-25 | Per project Start, Start without debugging or None, ordered, saved as a shareable profile. |
| VS | Task List: TODO, HACK, UNDONE and custom comment tokens, task shortcuts, next and previous task | Diagnostics | https://learn.microsoft.com/en-us/visualstudio/ide/using-the-task-list | ms.date 2025-11-17 | A list of tagged code comments that opens the file at the line. |
| VS | Format Document, Code Cleanup profiles, cleanup on save, EditorConfig precedence, Quick Actions | Editor | https://learn.microsoft.com/en-us/visualstudio/ide/code-styles-and-code-cleanup | ms.date 2026-01-06 | Style rules from an EditorConfig file win over user options; Cleanup applies chosen fixes, optionally on save. |
| VS Code | Source Control view, diff editor, blame, graph, stage selected lines, merge editor, stash | Version control | https://code.visualstudio.com/docs/sourcecontrol/overview | 2026-11-25 | Git work inside the editor, down to single lines in a diff. |
| VS Code | Code Actions, Quick Fix, Refactor Preview, `editor.codeActionsOnSave` | Editor | https://code.visualstudio.com/docs/editing/refactoring | 2026-11-25 | Fixes and refactorings at the cursor, previewed by change, and source actions on save. |
| Eclipse | Source menu: Format, Organize Imports, Clean Up, Surround With, Toggle Comment, Generate and Override methods | Editor | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/ref-menu-source.htm | no date shown | Whole-file and selection edit commands with a key each. |
| Eclipse | Quick Fix (Ctrl+1), Java templates | Editor | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/ref-java-editor-quickfix.htm | not fetched | Known from a search snippet only: unverified. |
| VS Code | Multi-cursor editing, snippets, Format Document | Editor | https://code.visualstudio.com/docs/editing/codebasics | not fetched | Known from a search snippet only: unverified. |

Features considered and skipped: Docker Compose launch profiles (VS; needs a container tool the studio does not drive), the Toolbox filtering by configuration (VS; GUI designer), Project Rank column in the Task List (VS; only meaningful with a project dependency graph, which the explorer does not build), the Source Control Graph and worktrees (VS Code; the Git client dialog in `iTerminal.Core` is the place for them, not the studio), the 3-way merge editor (VS Code; a file manager feature, see `iTerminal.Core`).

**Solution and projects**

27. **Custom build configurations.** Seen in VS. Debug and Release are built (`BuildConfiguration`, the `g` key, `-c` on the .NET commands). Missing: a custom configuration name, and a mapping of configurations to projects. Not found: `Configuration Manager`.
28. **Multiple startup projects and saved launch profiles.** Start several projects together, each with or without the debugger, in an order, saved per solution. Seen in VS. Not found: `slnLaunch`, `StartupProject`, `launchSettings`, `Multiple startup`. Partly present: `MainProgramStore` holds one Main program. Related to item 12.
29. **Batch build of several configurations.** Seen in VS. Not found: `BatchBuild`, `Batch build`. Depends on item 27.

**Editor**

30. **Format document and clean up code.** One command that applies white space and style fixes, and Organize Imports that removes unused usings or imports. Seen in VS (Format Document, Code Cleanup), Eclipse (Format, Organize Imports, Clean Up); VS Code is unverified for Format Document (search snippet) and verified for the organize-imports source action. Partly present: `TextEditorControl` has line tools (trim trailing spaces, join, remove blank lines). Not found: `dotnet format`, `FormatDocument`, `CodeCleanup`, `OrganizeImports`. A cheap start for .NET is the `dotnet format` command through `DotNetToolchain`.
31. **Run format or fixes on save.** Seen in VS (Run Code Cleanup profile on save), VS Code (`editor.codeActionsOnSave`). Not found: `codeActionsOnSave`, `FormatOnSave`, `OnSave` as a setting (`SaveSource` only writes the file). Depends on item 30.
32. **Code actions and quick fixes at the cursor.** A key lists the fixes for the problem under the cursor, with a preview for refactorings. Seen in VS (Quick Actions), VS Code (Quick Fix, Refactor Preview); Eclipse is unverified (Ctrl+1, search snippet). Not found: `codeAction`, `QuickFix`, `LightBulb`, `Refactor`. Needs a `textDocument/codeAction` request on the existing `LspClient` (see the status note on item 23).
33. **EditorConfig applied to the editor.** Indent style, tab width, line ending and charset taken from the file's `.editorconfig`, which wins over the user's options. Seen in VS. Not found in the studio or `iConsole/Controls/Editors`: `editorconfig` (the only matches are the file-type lists in `SyntaxHighlighter` and `EditTextFileDialogCommand`). Build-time enforcement is already present: `DotNetToolchain.Analyze` passes `EnforceCodeStyleInBuild`.
34. **Snippets, templates and Surround With.** Insert a named template, or wrap the selection in one. Seen in Eclipse (Surround With, verified; templates unverified), VS Code (snippets, unverified). Not found: `snippet`, `Surround`, `Template` in the editor.
35. **Multiple cursors.** **Unverified**: known from a search snippet of the VS Code editing page. Not found: `multicursor`, `MultiCaret`, `AddCursor`.

**Diagnostics**

36. **Task List of TODO comments.** A panel (here, an output tab) listing comments tagged `TODO`, `HACK`, `UNDONE` or custom tokens, with Enter opening the file at the line and next and previous task keys. Seen in VS. Not found: `TODO`, `HACK`, `UNDONE`, `TaskList`, `comment token`. A cheap start: a scan of the solution's source files, in the style of the Errors tab (`BuildDiagnostic`, `OpenDiagnostic`).

**Version control**

37. **Changed-line markers in the editor gutter.** **Unverified**: the fetched VS Code overview page did not describe them; a search snippet of it did. Partly present: `StudioSourceEditor` has a mark column (`GutterMark`) used for the breakpoint, stop, diagnostic and coverage marks. Not found: `GitStatus`, `GitDiff`, `changed line` in the studio.
38. **Blame for the cursor line.** Seen in VS Code. Not found: `blame`, `git blame`, `Annotate`.
39. **Stage selected lines of a diff.** Seen in VS Code. Partly present: `GitClientDialog` (`iTerminal.Core/Dialogs/Git/`) stages whole files (`Unstaged` and `Staged` lists) and `DiffFilesDialogCommand` compares two files; neither is wired to the studio's editor. Not found: `hunk`, `StageLines`. Also not found in the studio: `GitClientDialog`.

**Improvement opportunities**

40. **Keep the Main program between restarts.** Existing: `MainProgramStore`, an in-memory singleton ("survives closing the studio", per its summary) with no persistence, where `BreakpointStore` now persists. **Proposal, unverified**: no page on where the IDEs keep the startup project was read in this survey. Benefit: F5 starts the same program after a restart. Search terms: `ISettingsService`, `DbContext` found nothing in `MainProgramStore.cs`; `StudioSettings` has no key for it.
41. **Send each edit to the language server.** Existing: `CSharpLanguageServer.OpenFile`, `SaveFile` and the diagnostics marks (`!`, `~`); the architecture document lists "the server hears of a save, not of each keystroke" as a known limit. **Proposal, unverified**: the IDEs' behaviour here was not read in this survey. Benefit: the gutter marks follow typing, not only Ctrl+S. `DidChangeAsync` exists, so the work is calling it from the editor's change event, rate limited.
42. **Open a diff or the Git client from the studio.** Existing: `GitClientDialog` and `DiffFilesDialogCommand` in `iTerminal.Core`. VS Code keeps the Source Control view in the same window as the editor (verified, overview page). Benefit: review the change to the open file without leaving the studio. Not found in the studio: `GitClientDialog`, `DiffFiles`. This is a proposal; the dialogs work as built.

**Suggested order** (new items only, by value to iTerminal)

1. Item 27, then 29: build configurations are one argument on the .NET commands and apply to build, run, test and debug.
2. Item 30, then 31: `dotnet format` as a command, then on save.
3. Item 36: the Task List, built on the Errors tab's machinery.
4. Items 28 and 40: launch profiles and a persisted Main program.
5. Items 42, 37, 38: Git in the studio, starting with opening the existing Git client.
6. Items 41 and 32: language server follow-ups on the existing client.
7. Items 33, 34, 39, 35.

**Candidates already covered**

- Enforce code style at build: present (`DotNetToolchain.Analyze`, the `n` key and the Analysis tab).
- Cleaning, building, testing from one explorer: present (`b`, `c`, `t`, `r`).
- Git operations and file diff in the file manager: present outside the studio (`GitClientDialog`, `DiffFilesDialogCommand`); items 39 and 42 only concern the studio's editor.
- Toggle comment and line tools in the editor: present (`TextEditorControl`).

#### Survey 3: PyCharm: Python environments, run configurations, packages, tests, inspections, tools

Basis: the official documentation, not run-time behaviour. PyCharm from www.jetbrains.com/help/pycharm (the pages show "PyCharm 2026.3 Help" with page dates between 2026-02-13 and 2026-11-17; the Professional edition is named where a page says so). Surveyed on 2026-11-28 at branch `feature/devstudio-menu-bar`, commit `f40c66ec`, edited in the working tree (no branch switch, no commit). "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio/`, `iTerminal.Core/` and `iConsole/` on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 42 are not repeated: where PyCharm offers what an earlier item already covers, the item number is given instead.

Sources (every IDE named under "Seen in" appears here; rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| PyCharm | Interpreter kinds (system, venv, conda, uv, Poetry, pipenv, Hatch; remote over SSH, Docker, WSL), per-project and per-subproject choice, status bar switcher | Solution and projects | https://www.jetbrains.com/help/pycharm/configuring-python-interpreter.html | 2026.3, updated 2026-11-17 | A project names the interpreter whose packages it uses, and the choice can be changed from the status bar. |
| PyCharm | Python run configuration: script or module, parameters, environment variables, working directory, interpreter options, run with Python console, emulated terminal, redirect input from a file | Build and tasks | https://www.jetbrains.com/help/pycharm/run-debug-configuration-python.html | 2026.3, 2026-11-17 | Saved settings for how one script or module runs. |
| PyCharm | Rerun failed tests, rerun automatically on source change, drop into the debugger on failed tests (also setup and teardown errors) | Testing | https://www.jetbrains.com/help/pycharm/rerunning-tests.html | 2026.3, 2026-02-13 | The test runner repeats failures and can stop the debugger at a failing assertion. |
| PyCharm | requirements.txt: detection, unsatisfied-requirements notification with Install, version specifier policy, creating a virtual environment from the file | Packages | https://www.jetbrains.com/help/pycharm/managing-dependencies.html | 2026.3, 2026-08-17 | The editor checks the interpreter against the requirements file and offers to install what is missing. |
| PyCharm | Python Packages tool window listing installed packages and PyPI and conda repositories, with a search field | Packages | https://jetbrains.com/help/pycharm/available-packages.html | not fetched | Known from a search snippet only: unverified. |
| PyCharm | Refactoring list (Ctrl+Alt+Shift+T), Preview in the Find window, conflict list, undo; Change Signature | Refactoring | https://www.jetbrains.com/help/pycharm/refactoring-source-code.html | 2026.3, 2026-08-17 | Refactorings are previewed, conflicts are listed first, and Ctrl+Z reverts them. The fetched page did not name rename or extract method for Python; those come from a search snippet (Shift+F6, Ctrl+Alt+M): unverified. |
| PyCharm | Code inspections: severities, profiles, scopes (whole project, production code, modified files), Qodana and command-line runs | Diagnostics | https://www.jetbrains.com/help/pycharm/code-inspection.html | 2026.3, 2026-10-05 | Static checks with a severity each, grouped in profiles and run over a chosen scope. The page did not cover quick fixes or suppression. |
| PyCharm | Django: manage.py tasks, run server configuration, debug templates, test runner choice | Frameworks | https://www.jetbrains.com/help/pycharm/django-support7.html | 2026.3, 2026-10-16 | Framework commands run from the IDE with their own run configurations. |
| PyCharm | HTTP Client: `.http` files, requests separated by `###`, environments, response history, response handler scripts, cURL and Postman import | Tools | https://www.jetbrains.com/help/pycharm/http-client-in-product-code-editor.html | 2026.3, 2026-09-25 | Requests written and run from a text file, with variables per environment. |
| PyCharm | Python console: project interpreter, environment variables, starting script, working directory | Tools | https://www.jetbrains.com/help/pycharm/python-console.html | 2026.3, 2026-10-24 | A REPL on the project's interpreter. The page covers its settings only; sending a selection to it and the variables view were not read: unverified. |
| PyCharm | Built-in terminal: tabs, sessions saved between runs, Open in Terminal | Tools | https://www.jetbrains.com/help/pycharm/terminal-emulator.html | 2026.3, 2026-10-23 | Shell sessions inside the IDE. The page did not say the virtual environment is activated, so that is unverified. |

Features considered and skipped: remote interpreters over SSH, Docker, Docker Compose and WSL (PyCharm Professional; the studio runs processes on the local machine, and remote drives belong to `iTerminal.Core`), Qodana and CI quality gates (a hosted service, not a terminal feature), Django template debugging (needs a template debug protocol the studio does not reach), HTTP/2, WebSocket and GraphQL requests of the HTTP Client (only the `.http` file runner is proposed), Python scientific mode and Jupyter notebooks (a GUI notebook view; no PyCharm page for them was read), the Services tool window (a GUI dock), inspection profiles in a settings UI (see item 53 for the cheaper part). Rerun failed tests and auto rerun are covered by items 17 and 13; Python rename is covered by item 23.

**Solution and projects**

44. **Create a virtual environment.** A new venv from a base interpreter, or from a requirements file. Seen in PyCharm. Not found: `-m venv`, `ensurepip`, `virtualenv`, `uv venv`.
45. **Choose the Python interpreter, and switch it from the status line.** Seen in PyCharm (status bar widget; system, venv, conda, uv, Poetry, pipenv, Hatch). Partly present: `PythonEnvironment` picks a `pyvenv.cfg` environment or `VIRTUAL_ENV` by itself. Missing: an explicit choice and the conda and Poetry kinds. Not found: `SelectInterpreter`, `conda`, `poetry`, `.python-version`.

**Packages**

46. **Install, list and update Python packages.** A packages view for the project's interpreter with search. Seen in PyCharm (the tool window is unverified, search snippet). Partly present: `NuGetManagerDialog` and `INuGetPackageService` do this for .NET projects. Not found: `pip install`, `pip list`, `pip freeze`, `pip-audit`, `PyPI`, `pypi.org`. `PackageManagerDialog` in `iTerminal.Core` manages system packages, not Python ones.
47. **Requirements file check.** Opening a project with `requirements.txt` warns when the interpreter lacks a listed package and offers Install requirements. Seen in PyCharm (verified). Not found: `requirements.txt`, `Install requirements`, `pyproject`. Depends on item 46.

**Build and tasks**

48. **Per-script run settings: arguments, environment variables, interpreter options, working directory.** Saved with the project and used by run and debug. Seen in PyCharm (VS Code's launch configuration is item 12). Partly present: `ProcessCommand` carries `Environment` and `WorkingDirectory` (the Java toolchain sets `JAVA_HOME` through it), and `DevelopmentProcessRunner` honours both; `PythonToolchain.Run` passes the script path only and `PlanDebug` sends `args = []`. Not found: `ScriptArguments`, `Parameters`, `PYTHONUNBUFFERED`, `interpreter options`, `Run configuration`. Related to items 11 and 12.
49. **Run a module with `-m`.** The run configuration can name a module instead of a file. Seen in PyCharm. Not found: `ModuleName`, `module name`; only `py_compile`, `pytest`, `coverage` and `cProfile` are fixed module calls in `PythonToolchain`.
50. **Feed standard input from a file.** A script that reads input runs without typing. Seen in PyCharm ("Redirect input from"). Not found in `DevelopmentProcessRunner`: `RedirectStandardInput`, `Redirect input`. Only the debug adapter and language server processes redirect input.
51. **Framework run tasks (Django manage.py and run server; Flask and FastAPI are not covered by any page read).** Seen in PyCharm (Django, verified). Not found: `manage.py`, `django`, `flask`, `fastapi`, `uvicorn`. **Fit: low.** Items 48 and 49 give the same result for a user who types the arguments.

**Testing**

52. **Stop the debugger when a test fails.** "Drop into debugger on failed tests": failures and setup and teardown errors stop at the cause with variables visible. Seen in PyCharm (verified). Partly present: `PythonToolchain.PlanDebug` with `debugTests` starts `pytest` under debugpy. Not found: `--pdb`, `breakOnFailure`, `exceptionBreakpoint`, `setExceptionBreakpoints`. Related to item 4.

**Diagnostics**

54. **A Python language server for the live gutter marks.** Seen in PyCharm (live inspections; the page did not cover quick fixes). Not found: `pylsp`, `pyright`, `python-lsp-server`; `LanguageServerLauncher` and `CSharpLanguageServer` serve C# only. Depends on item 41 and relates to items 23 and 32.
55. **Refactoring with preview, conflict list and undo (Python).** Preview, conflicts and undo are verified for PyCharm; rename and extract method are unverified (search snippet). Needs requests on the language server client (items 23, 32, 54). Not found: `Refactor`, `RefactorPreview`, `Conflicts` in the studio.

**Tools**

56. **Python console (REPL) on the project interpreter.** Seen in PyCharm; the settings page is verified, sending a selection to it is unverified. Not found: `python -i`, `PythonConsole`, `Repl` in the studio. Partly present: Ctrl+O lends the terminal to a shell (`ConsoleOwnership`), where `python` can be typed, but not in the project's environment. Related to item 10.
57. **HTTP request files (`.http`).** Run the requests of a text file, choose an environment, keep the response history. Seen in PyCharm (verified). Not found: `.http`, `http-client.private.env.json`, `HttpRequestFile`. `HarViewerDialog` in `iConsole` reads recorded traffic and sends nothing. **Fit: medium** for a console tool; it needs no language support.

**Improvement opportunities**

58. **Start a shell from the studio in the project's folder and environment.** Existing: `ConsoleOwnership` (Ctrl+O) and the terminal panel in `iTerminal.Core/Controls/Terminals`. PyCharm keeps terminal sessions and opens one at a file's folder (verified); that it activates the virtual environment is unverified. **Proposal, unverified**: no code was read that starts elsewhere. Benefit: a shell opened from the studio starts in the project folder with the project's interpreter first on `PATH`. Search terms: `TerminalPanel`, `WorkingDirectory` found no hand-over from `DevelopmentStudioDialog`.
59. **Recognise virtual environments by content, not by name.** Existing: `DevelopmentWorkspaceScanner` and `PythonWorkload` skip a folder that holds `pyvenv.cfg`, but folder names are still listed in `DevelopmentWorkspaceScanner`, `PythonWorkload` (`venv`, `env`) and `StudioModel.Ignored` (`.venv`, `venv`). PyCharm treats an environment as a project interpreter, not as a folder name (verified, interpreter page). **Proposal, unverified**: a venv with another name would be listed among a project's files; no such case was run. Benefit: one rule in place of several lists.
60. **Python Build with a useful result.** Existing: `PythonToolchain.Build` runs `py_compile` on the project's file. PyCharm has no compile step and reports problems through inspections (verified, inspections page). Benefit: `b` on a Python item would list lint problems in the Errors tab. Proposal; the current command works as built.

**Suggested order** (new items only, by value to iTerminal)

1. Items 47 and 44: requirements check and environment creation; the environment detection is built.
2. Item 60: a more useful Python build.
3. Items 48, 49, 50: run settings (arguments, environment, module, input file); shares work with items 11 and 12.
4. Item 46: pip package view, modelled on `NuGetManagerDialog`.
5. Item 52, with item 4: debug a failing test.
6. Items 56, 58, 59, 45: console and terminal in the project environment.
7. Item 57: `.http` files.
8. Items 54 and 55 last: a Python language server and refactorings; item 51 is low.

**Candidates already covered**

- Rerun failed tests, auto rerun: items 17 and 13 (PyCharm's page matches both).
- Rename and symbol navigation for Python: item 23.
- Test results as a list of tests: item 15 (PyCharm shows a tree with a result each).
- Run configurations saved with the project and shared by VCS: items 11, 12, 28.
- Running a script, pytest, coverage and a profiler: present (`r`, `t`, `o`, `PythonToolchain.Coverage` and `Profile`).
- Debugging a Python script under debugpy: present (`PythonWorkload.PlanDebug`).


#### Survey 4: Visual Studio Code, Eclipse and PyCharm: bookmarks, symbol outline, working sets, local history, workspace trust, Java build tools

Basis: the official documentation, not run-time behaviour. Visual Studio Code from code.visualstudio.com (pages dated 2026-11-25, except the Java page, dated 2021-12-10 and therefore possibly out of date), Eclipse from help.eclipse.org ("latest" Platform User Guide pages, which show no date or version), PyCharm 2026.3 from www.jetbrains.com/help/pycharm. Visual Studio was searched for call hierarchy and code metrics (learn.microsoft.com) but no page was read, so nothing in this survey is "seen in" Visual Studio. Surveyed on 2026-11-28 at branch `fix/screen-saver-keys`, commit `7ce9b55a`, edited in the working tree (no branch switch, no commit). "Not found" means a case-insensitive grep of `*.cs` (and `*.resx` for user-visible names) in `iTerminal.Application.DevelopmentStudio/`, `iTerminal.Core/` and `iConsole/` on that commit found nothing. Item numbers continue after item 60.

Sources (rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| PyCharm | Bookmarks: anonymous and mnemonic (0-9, A-Z), lists, files and folders as well as lines, kept per VCS branch | Navigation | https://www.jetbrains.com/help/pycharm/bookmarks.html | 2026.3, 2026-10-15 | Marks that jump back to a place, grouped in lists. The page does not say whether they survive a restart. |
| Eclipse | Bookmarks view, filterable by working set | Navigation | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/concepts/cworkset.htm | no date | Known only from the working-set page, which names the view: unverified beyond that mention. |
| VS Code | Breadcrumbs, Go to Symbol in file (Ctrl+Shift+O), Open Symbol by Name (Ctrl+T), Go to References and Peek | Navigation | https://code.visualstudio.com/docs/editing/editingevolved | 2026-11-25 | A symbol list of the open file and a path bar above the editor; results of references shown inline. The page documents no separate Outline view. |
| Eclipse | Working sets (resource, Java, help): a named group of elements that limits what views show, what a search covers and what a manual build builds | Solution and projects | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/concepts/cworkset.htm | no date | A saved subset of a large workspace. New resources are not added to a set automatically. |
| Eclipse | Local History: a copy of a file at each save, with compare, replace and restore of a deleted file; files only, not folders | Version control | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/concepts/concepts-17a.htm | no date | A safety net independent of any VCS. The page states no retention limit. |
| PyCharm | Local History tool window, Recent Changes, Put Label | Version control | https://www.jetbrains.com/help/pycharm/todo-tool-window.html | 2026.3 | Known only from a search snippet and a menu mention: unverified. |
| VS Code | Workspace Trust: a new folder opens in Restricted Mode; terminal, tasks, debugging, workspace settings that name executables and extensions are held back until the user trusts the folder; a list of trusted folders (a parent trusts its children) | Settings and safety | https://code.visualstudio.com/docs/editing/workspaces/workspace-trust | 2026-11-25 | A prompt before code from an unknown folder runs. |
| VS Code | Maven explorer (modules, goals, goal history, archetypes, add dependency), Gradle projects view (tasks, pinned and recent tasks, daemons), dependency trees | Build and tasks | https://code.visualstudio.com/docs/java/java-build | 2021-12-10 (old) | Project and task trees for the two Java build tools. |
| PyCharm | TODO tool window: Project, Current File, Scope Based and Current Changelist tabs, filters, grouping | Diagnostics | https://www.jetbrains.com/help/pycharm/todo-tool-window.html | 2026.3, page dated 2024-03-20 | A list of TODO comments. |

Features considered and skipped: AI agent restrictions in Workspace Trust (covered by the AI research, not a Development studio matter), extension trust levels (the studio has no extensions), Codespaces and Docker auto-trust (no equivalent), Eclipse Java-element local history (needs a Java model the studio does not have), Maven archetype project generation and adding dependencies to `pom.xml` (editing build files; a template feature, low fit), Gradle daemon view (low value), peek windows (an inline second editor; the panels already cover the list of references once item 23 exists), Visual Studio code metrics and call hierarchy (no page read).

**Navigation**

61. **Bookmarks across files, in lists.** Mark a line (or a file) and jump back from a list; the IDEs keep named or numbered marks. Seen in PyCharm (verified), Eclipse (a Bookmarks view, unverified beyond the mention). Partly present: `TextEditorControl` has `ToggleBookmark` and `GoToBookmark` (Ctrl+F2 and F9) for the lines of one open file, and `_bookmarks` is cleared on reload. Not found in `iTerminal.Application.DevelopmentStudio/`: `Bookmark`, `BookmarkStore`. Missing: a list over files, persistence between sessions, numbered marks. Related to item 25 (`BreakpointStore` already persists lines), which suggests the same storage.
62. **Symbols of the open file (outline, Go to Symbol) and a breadcrumb of the current symbol.** Seen in VS Code (verified: Go to Symbol, breadcrumbs; no separate Outline page). Not found: `DocumentSymbol`, `documentSymbol`, `GoToSymbol`, `Outline` as a panel (the hits for `Outline` are a text-style resource and a map drawing). `Breadcrumb` in `iConsole/Controls` is a path control, not a symbol one. Needs a request on `LspClient`; same dependency as item 23, but it is the smallest of those requests because it needs no cross-file index.

**Solution and projects**

63. **Working sets: show and act on a named subset of a large solution.** Seen in Eclipse (verified). Not found: `WorkingSet` (the hits are the process memory figure in `ProcessService`), `Working set`, `ProjectFilter`. Partly present: the Solution Explorer lists every project found by `DevelopmentWorkspaceScanner`. **Fit: low to medium**, useful for the monorepos the scanner can find.
64. **Dependency view for Maven and Gradle projects.** Seen in VS Code (the page is from 2021: unverified for current versions). Not found: `dependency:tree`, `dependencies` as a Gradle task, `ProjectReference`, `PackageReference` outside `NuGetManagerDialog`. Partly present: `JavaToolchain` builds, runs, tests and cleans a Maven or Gradle project through `mvn` or `gradle` (or the wrapper), but shows no dependencies.
65. **Maven goals and Gradle tasks as a list, with history.** Seen in VS Code (2021 page, unverified for current versions). Partly present: `JavaToolchain` runs a fixed goal or task per key. Not found: `tasks --all`, `help:effective-pom`, `Goals`. Overlaps item 11 (user-defined tasks); a list of the project's own tasks is the Java form of it.

**Version control**

66. **Local History: a copy at each save, compare, replace and restore a deleted file.** Seen in Eclipse (verified); PyCharm's Local History is unverified. Not found: `LocalHistory`, `Local history`, `SaveHistory`, `Restore deleted`. `SaveSource` writes the file and keeps no earlier copy. Related to item 37 (gutter marks of changed lines), which compares with Git instead. **Fit: medium**: it protects edits made in the studio's editor (item 26) in a folder that is not under Git.

**Settings and safety**

67. **Workspace trust: ask before the studio builds or runs code of an unknown folder.** Seen in VS Code (verified). Not found in `iTerminal.Application.DevelopmentStudio/`: `Trust`, `Untrusted`, `WorkspaceTrust`; `TrustedHostStore` in `iTerminal.Core` trusts SSH hosts, not folders. Building a project runs its own scripts (MSBuild targets, `setup.py`, Gradle and Maven plugins) and `DevelopmentProcessRunner` starts them without a prompt. **Fit: medium**: a console tool opens unknown folders quickly and the opening of a solution already starts the scanner and language server.

**Improvement opportunities**

69. **Task List of TODO comments with scope and tabs.** Existing: item 36 (see the candidates below). PyCharm offers Project, Current File and Scope Based tabs (verified). **Proposal, unverified**: the studio's Task List was not read in this survey, so no change is proposed beyond item 36.

**Suggested order** (new items only, by value to iTerminal)

1. Item 61: cross-file bookmarks, built on `BreakpointStore`'s storage.
2. Item 67: workspace trust prompt before the first build or run of a folder.
3. Item 66: local history for the studio's editor saves.
4. Item 62: file symbols, as the first language-server request beyond diagnostics; item 23 follows.
5. Items 64 and 65 (Maven and Gradle views), then 63.

**Candidates already covered**

- TODO comments list: item 36 (PyCharm's TODO tool window is the same feature; item 69 is the one proposal).
- References and Peek: item 23.
- Next and previous error: item 24; per-file bookmarks within one file: present (`TextEditorControl.ToggleBookmark`).
- Running, testing, cleaning a Maven or Gradle project: present (`JavaToolchain`).
- Git history and diff outside the studio: present (`GitClientDialog`); local copies of unversioned files are not (item 66).

#### Status after the pull of 2026-11-28 (survey 4)

Re-checked at branch `fix/screen-saver-keys`, commit `7ce9b55a`, by grep of `*.cs` in `iTerminal.Application.DevelopmentStudio/`. Earlier text is not edited.

- Items 1 to 3, 14 to 17, 22, 24: unchanged; `Condition`, `HitCount`, `Logpoint`, `RepeatLast`, `LastRun`, `RerunFailed`, `TestFilter`, `GoToLine`, `NextError` still find nothing.
- Item 23: unchanged from the earlier status; only `didChange`, `didOpen` and `publishDiagnostics` are used, and `definition` finds nothing.
- Item 30 (format document): still missing; `FormatDocument` finds nothing.

#### Survey 5: Visual Studio, Visual Studio Code, Eclipse and PyCharm: debugger stepping and execution control

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com (the navigation page carries ms.date 2026-10-13); Visual Studio Code from code.visualstudio.com (page dated 2026-11-25, no product version shown); Eclipse JDT from help.eclipse.org ("latest" pages, no date or version); PyCharm 2026.3 from www.jetbrains.com/help/pycharm. Surveyed on 2026-11-29 at branch `docs/review-agents-refresh`, commit `eb72e733`, edited in the working tree (no commit). "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*` (the studio and its workload projects) on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 69 are not repeated: item 4 (exception breakpoints), 5 (function breakpoints), 9 (choose a frame) and 10 (debug console) already cover other debugger features that the pages repeat. Item numbers continue after item 69.

Sources (rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | Run To Cursor (Ctrl+F10, also from the Call Stack), Force Run To Cursor (skips breakpoints and first-chance exceptions), Run to Click, Break All | Debugging | https://learn.microsoft.com/visualstudio/debugger/navigating-through-code-with-the-debugger | ms.date 2026-10-13 | Run to a line like a temporary breakpoint; the force variant ignores breakpoints on the way. |
| VS | Just My Code (on by default; non-user code is stepped over), step over properties and operators (managed), move the execution pointer | Debugging | https://learn.microsoft.com/visualstudio/debugger/navigating-through-code-with-the-debugger | ms.date 2026-10-13 | Steps skip framework code unless the setting is cleared. The pointer move is named here; its own page was not read. |
| Eclipse | Step Into Selection, Step With Filters, Run to Line; the page does not describe Drop to Frame | Debugging | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/tasks/task-stepping.htm | no date shown | Step into one chosen call, apply step filters, or resume to a chosen line. |
| Eclipse | Use Step Filters (Shift+F5), Edit Step Filters, Suspend and Resume of a selected thread in the Debug view | Debugging | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/debug/ref-usestepfilters.htm | not fetched | Known from a search snippet only: unverified. |
| PyCharm | Run to Cursor (Alt+F9), Force Run to Cursor (Ctrl+Alt+F9), Smart Step Into (Shift+F7), Step Into My Code (Alt+Shift+F7), Jump to Cursor (context menu) | Debugging | https://www.jetbrains.com/help/pycharm/stepping-through-the-program.html | 2026.3, 2026-11-01 | Run to a line, pick the call to enter, step only into project code, move execution to the cursor. The page does not describe Drop Frame, Force Return or Set Next Statement. |
| VS Code | Continue or Pause (F5), Step Into (F11), whole-session Restart; no Run to Cursor, Jump to Cursor, step-into-target or skipFiles on the page | Debugging | https://code.visualstudio.com/docs/debugtest/debugging | 2026-11-25 | The page documents only the basic stepping set. Search results suggest Run to Cursor and skipFiles exist elsewhere in VS Code: unverified. |

Features considered and skipped: Run to Click and Force Run to Click (VS; hover with a mouse, the keyboard form is item 70), compound `if` branch highlighting (VS 18.10; an editor overlay needing expression-level data the DAP does not give), decompiling external .NET code when stepping (VS; the studio ships no decompiler), the Modules window and Disassembly (VS; adapter-dependent, no page read for the terminal case), Drop Frame and Force Return (PyCharm; the fetched page does not describe them), Visual Studio Code debugging without a page (a Julia forum thread in the search results is not a VS Code source).

**Debugging**

70. **Run to cursor.** Resume until a chosen source line, like a temporary breakpoint. Seen in VS (Ctrl+F10, verified), PyCharm (Alt+F9, verified), Eclipse (Run to Line, verified as a stepping action). Not found: `RunToCursor`, `run to cursor`, `TemporaryBreakpoint`, `temporary break`. Partly present: `BreakpointStore` and `DebugSession.SetBreakpointsAsync` could carry one extra line removed when it is hit.
71. **Force run to cursor.** The same, but breakpoints and first-chance exceptions on the way are skipped. Seen in VS, PyCharm (Ctrl+Alt+F9). Not found: `ForceRun`, `Force run`. Depends on item 70.
72. **Jump to the cursor line without running (move the execution pointer).** Seen in VS (named on the navigation page; its own page was not read), PyCharm (Jump to Cursor, verified). Not found: `gotoTargets`, `"goto"`, `SetNextStatement`, `SetNext`, `Jump to`. A debug adapter must offer the DAP `goto` request; whether netcoredbg, debugpy and lldb-dap do was not checked. **Fit: low** until that is known.
73. **Step into a chosen call on a line with several.** Seen in PyCharm (Smart Step Into, verified), Eclipse (Step Into Selection, verified). VS Code is not documented on the page read. Not found: `stepInTargets`, `SmartStepInto`, `StepIntoSelection`. `DebugSession.StepInAsync` always sends a plain `stepIn`.
74. **Step only through the project's own code (Just My Code, step filters).** Seen in VS (on by default, verified), PyCharm (Step Into My Code, verified), Eclipse (step filters, verified for Step With Filters; the filter pages are unverified). Partly present: the debug plans pass adapter options (`PythonWorkload` sets `justMyCode` to false, see item 76). Not found for .NET: `justMyCode`, `StepFilter`, `skipFiles`, `Just My Code`. Not found as a studio setting.
75. **Threads: choose, suspend and resume one.** Seen in Eclipse (Debug view, **unverified**: search snippet). Partly present: `DebugSession` holds one `_threadId` (`ThreadId`, default 1) and every stepping request uses it; `PauseAsync` pauses that thread. Not found: `"threads"` request, `SelectThread`, `ThreadList`. A program that stops on another thread cannot be inspected from the Debug view.

**Improvement opportunities**

76. **Python debugging steps into library code.** Existing: `PythonWorkload` (debug launch arguments, `["justMyCode"] = false`). VS has Just My Code on by default and PyCharm has a separate Step Into My Code command (both verified), so an F11 on a library call there stays in the user's code, where here the debugger enters it. Read from the source, not run: **finding**, not run-time verified; the value may be deliberate. Benefit: F11 on a standard-library call steps over it, with the current behaviour kept as a setting.
77. **Break All for a running program.** Existing: `DebugSession.PauseAsync` and the studio's pause handling (`IsPaused`). VS offers Break All with a fixed key (Ctrl+Alt+Break, verified) and VS Code puts Pause on the Continue key (F5, verified). **Proposal, unverified**: the key the studio uses was not read here, only that the request exists. Benefit: one remembered key pauses and resumes. This is not a defect.

**Suggested order** (new items only, by value to iTerminal)

1. Item 70, then 71: run to cursor reuses the breakpoint request, with one temporary line.
2. Item 76, then 74: Python and .NET step only through project code by default.
3. Item 73: step into a chosen call (needs `stepInTargets` support in the adapters).
4. Item 75: threads view.
5. Item 72 last: depends on adapter support.

**Candidates already covered**

- Break into a running program: present (`DebugSession.PauseAsync`); see item 77.
- Step over, into, out: present (F10, F11, Shift+F11).
- Exception breakpoints, function breakpoints, other frames, debug console: items 4, 5, 9, 10.
- Restart of the whole session: not checked.
- Rust debugging under lldb-dap, Rust coverage with `cargo llvm-cov`: present (`RustToolchain`, `RustWorkload`); none of the four IDEs was compared here.

#### Status after the pull of 2026-11-29

Re-checked at branch `docs/review-agents-refresh`, commit `eb72e733`, by grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*`. Earlier text is not edited.

- Item 60 (Build for Python): unchanged; the documentation comment still names `py_compile` as the build. Related, not compared with the IDEs here: PSScriptAnalyzer for PowerShell (`PowerShellWorkload`) and `cargo clippy` for Rust (`RustToolchain`).
- Item 59 (virtual environments by content): **partly built**. `DevelopmentWorkspaceScanner` and `PythonWorkload` skip a folder holding `pyvenv.cfg` (`PythonEnvironment.IsVirtualEnvironment`). Names are still used in `PythonWorkload` (`venv`, `env`) and `DevelopmentStudioDialog.SkippedFileFolders` (`.venv`, `venv`).
- Item 15 (per-test discovery): **partly built**. `ListTests` on the toolchain, `TestDiscoveryParser` and `DiscoverTestsAsync` keep the test names per project for the Test Explorer. Still not found: `TestResult`, duration, message, `trx`; item 15's "missing: individual test rows" is out of date for the names only.
- Item 8 (attach to a running process): unchanged. `DebugSession.Attach` takes an adapter process that is already running; it is not an attach to a debuggee, and `"attach"` is not sent as a DAP request.
- Items 1 to 3, 9, 10, 14, 16, 17, 22, 44, 46, 47, 48, 50, 52: unchanged; `hitCondition`, `logMessage`, `frameId` from the top frame only, `RepeatLast`, `TestFilter`, `RerunFailed`, `GoToLine`, `ensurepip`, `requirements.txt`, `RedirectStandardInput` (in the process runner) still find nothing relevant.
- Survey 1's "Already at or ahead" list says four languages; the studio now has Rust too (`iTerminal.Application.DevelopmentStudio.Workloads.Rust`: cargo, rustc, clippy, llvm-cov, lldb-dap). `CLAUDE.md` already names Rust; the "Already at or ahead" section above is not edited.

#### Survey 6: Visual Studio, Visual Studio Code, Eclipse and PyCharm: variable inspection, Hot Reload, profiling, containers and remote hosts, key bindings

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com (ms.date shown per row); Visual Studio Code from code.visualstudio.com (pages show 12/2/2026, no product version); Eclipse JDT from help.eclipse.org ("latest" pages, no date or version); PyCharm 2026.3 from www.jetbrains.com/help/pycharm. Surveyed on 2026-12-02 on commit `4af5bc13` of the branch `docs/architecture-review-whole-repository` (the request named `main`; the branch checked out was not `main`, so no new branch was cut and nothing is committed). "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*` (the studio and its workload projects), with `iTerminal.Core/` and `iConsole/` where a term is general, on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 77 are not repeated. Item numbers continue after item 77.

Sources (rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | Watch windows: expressions, search, pinned members, refresh of stale values, side-effect marking, Object IDs, QuickWatch | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/watch-and-quickwatch-windows | ms.date 2026-03-11 | Several watch windows with expression evaluation and object tracking after a variable leaves scope. |
| VS Code | Watch and Variables views, variable filter, hover value, Set Value | Debugging | https://code.visualstudio.com/docs/debugtest/debugging | 12/2/2026 | Watches are evaluated at every pause; the Variables view shows the selected frame's variables. |
| Eclipse | Variables view: expandable objects, detail pane, logical structure, Change Value | Debugging | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/variables/ref-variables_view.htm | no date shown | Fields of an object open as a tree, with a text detail pane. |
| Eclipse | Expressions view: add, edit, enable, disable and re-evaluate a watch, convert an inspect to a watch | Debugging | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/expressions/ref-expressions_view.htm | no date shown | A watch is a managed list entry, not only a line of text. |
| PyCharm | Variables pane: Set Value, copy value and name, view array or DataFrame, add to watches, Jump to Source | Debugging | https://www.jetbrains.com/help/pycharm/debug-tool-window-variables.html | 2026.3, 17 August 2026 | Per-variable actions, including copying a whole subtree with its indentation. |
| VS | Hot Reload (Alt+F10): apply edits to a running app without a restart, Debug configuration only, a dialog when an edit needs a rebuild | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/hot-reload | ms.date 2026-04-13 | Code edits reach the running .NET process; not available for F#, trimmed or ReadyToRun profiles, or Attach to Process. |
| VS | Performance Profiler and Diagnostic Tools: CPU usage, memory snapshots with diff, .NET counters, allocation, async, database, PerfTips, dotnet-trace traces | Diagnostics | https://learn.microsoft.com/en-us/visualstudio/profiling/profiling-feature-tour | ms.date 2026-03-13 | Profiling inside the IDE for Release builds and while debugging. |
| VS Code | Dev Containers: `devcontainer.json`, Open Folder in Container, extensions and terminals run inside | Layout and settings | https://code.visualstudio.com/docs/devcontainers/containers | 12/2/2026 | The whole development environment is a container described by a file in the project. |
| VS Code | Remote - SSH: connect to a host, open a remote folder, commands, terminals and extensions run there, port forwarding | Layout and settings | https://code.visualstudio.com/docs/remote/ssh | 12/2/2026 | A small server on the remote host does the work; the local client only shows it. |
| PyCharm | Services tool window: run configurations, database sessions, Docker (containers, images, networks, volumes, Compose), Kubernetes, Dev Containers | Layout and settings | https://www.jetbrains.com/help/pycharm/services-tool-window.html | 2026.3, 11 November 2026 | One list of long-running services started from the IDE. |
| VS Code | Keyboard Shortcuts editor, `keybindings.json`, `when` clauses, same-key conflict search, keymap migration | Layout and settings | https://code.visualstudio.com/docs/configure/keybindings | 12/2/2026 | Every command can be rebound, per context. |

Features considered and skipped: Object IDs and `ac` format specifiers in the Watch window (VS; need the .NET debugger's own evaluator, netcoredbg support not documented in the pages read), Dynamic View (VS; dynamic objects of the CLR), View as DataFrame and image (PyCharm; needs a Data View and a Plots window, no equivalent in a console), the Memory Usage snapshot diff (VS; no `dotnet-gcdump` command is in the studio, covered by item 83 only for CPU and counters), GPU usage, XAML Application Timeline and UWP UI analysis (VS; GUI and Windows runtimes), Hot Reload for Blazor, XAML and CSS (VS; browser and GUI frameworks), Visual Studio Copilot watch suggestions (out of scope, see `Documentation/research/ai-features-overview.md`), Kubernetes and database tool windows (PyCharm; no page read for them beyond the Services overview, a database client is outside a development studio), the Eclipse "All Instances" and "All References" (depend on JVM support the page names as optional), the publish profile page for VS (HTTP 404 when fetched; not verified).

**Debugging**

78. **Expand the children of a variable.** Seen in VS Code (Variables view), Eclipse (expandable objects), PyCharm (Variables pane), VS (Watch window); all verified. Partly present: `DebugVariable.Reference` is documented as "non-zero when the value has children to expand", and `DebugSession.VariablesAsync(reference)` can read them. Missing: `DevelopmentStudioDialog.RefreshStopAsync` is the only caller and reads the top-level variables of the scope whose name contains "Local" and never calls `VariablesAsync` with a variable's own reference, so a list, an object or a dictionary shows one line and its fields cannot be seen. Other scopes (Globals, Arguments) are also never read. Not found: `Expand` on a variable row, `variablesReference` use beyond the scopes, `Globals` display. This is a finding from the source, not run time verified. **Fit: high**; the DAP request is already implemented.
79. **Edit, disable and keep watches.** Seen in Eclipse (Edit Watch Expression, Enable, Disable, Reevaluate; verified), VS Code (the Watch view keeps expressions across pauses; verified), VS (several named Watch windows; verified). Partly present: `_watchExpressions` is a list of strings in `DevelopmentStudioDialog`, added from the word under the cursor and removed (menu items `MenuWatch` and `MenuRemoveWatch`), and is evaluated at every stop in the top frame. Not found: `EditWatch`, `DisableWatch`, a watch key in `StudioSettings`; the list is held in memory only. Related: item 25 (breakpoints between sessions), item 9 (watches evaluate in the top frame only).
80. **Copy a variable's value or name.** Seen in PyCharm (Copy Value, Copy Name; verified). Not found in the Debug view: `Copy`, `Clipboard` (the editor has its own clipboard keys, `StudioSourceEditor`). A long value or a stack trace string cannot be taken out of the studio. **Fit: medium**; iTerminal has a clipboard service in `iTerminal.Core`.
81. **Hot Reload for a running .NET program.** Seen in VS (Alt+F10, verified). Not found: `hot reload`, `HotReload`, `dotnet watch`, `MetadataUpdate`, `EditAndContinue`. The VS page links `dotnet watch` only; whether `dotnet watch` gives the same result from a console was not read, **unverified**. Debug configuration only (the studio has `BuildConfiguration.Debug`), and not available for Attach to Process, which the studio also lacks (item 8). **Fit: low to medium**; it needs an agreed edit-save cycle in a read-only source view (see item 26).

**Diagnostics**

82. **Profile a .NET project.** Seen in VS (CPU usage, .NET counters, allocation, async, database; verified; `dotnet-trace` traces can be opened, verified). Partly present: `IDevelopmentToolchain.Profile` is implemented for Python (`PythonWorkload.Profile`, `PythonProfileParser`) and Java (`JavaToolchain.Profile`, `JfrProfileParser`); the default returns null, so the .NET solution, the studio's main case, has no Profile tab. Not found: `dotnet-trace`, `dotnet-counters`, `nettrace`, `speedscope`. **Fit: high** in value, medium in effort: the tools are separate downloads like the other SDK helpers (`SdkManagerDialog`).
83. **PerfTips: time spent between debugger steps.** Seen in VS (the time from the previous step to the current one, shown beside the line; verified). Not found: `PerfTip`, `PerfTips`; the debugger keeps no clock between a step and its stop (the only clock is the command clock of the studio). **Fit: low**; a small status line text would carry it.
84. **Memory snapshots and a diff of two snapshots.** Seen in VS (verified). Not found: `gcdump`, `snapshot`, `dotnet-gcdump`. Not recommended now; see the skipped list.

**Layout and settings**

85. **Open a solution on a remote host over SSH.** Seen in VS Code (Remote - SSH, verified). Not found in the studio: `ssh`, `Sftp`, `Remote`; the process runner (`DevelopmentProcessRunner`) always starts a local process in a local folder. `iTerminal.Core` has SSH and SFTP drives and `TrustedHostStore`, so a remote folder can be browsed but not built from the studio. Related: item 67 (workspace trust). **Fit: low**; commands would have to run on the host.
86. **Dev containers.** Seen in VS Code (`devcontainer.json`, verified), PyCharm (Dev Containers in the Services window, verified). Not found: `devcontainer`, `.devcontainer`, `Dockerfile`, `docker-compose`. The Docker drive in `iTerminal.Core` (`Container.DOCKER`, `ContentModelAsyncDrive`) browses containers but the studio never runs a command inside one. **Fit: low**; build and test inside a container would use `docker exec` on the process runner.
87. **A list of long-running services.** Seen in PyCharm (Services tool window; verified). Not found: `Services` panel in the studio; the nearest is the output tabs of the running command. Not recommended now: one running program at a time is what the studio supports.

**Improvement opportunities**

88. **Studio keys can not be rebound.** Existing: `DevelopmentStudioDialog.HandleKeyEventAsync` (a fixed dispatch of keys) and `StudioHotKeys` (buttons); the user key map in `iTerminal.Core` (`KeyMapFile`, `KeyMapStartupHostedService`, `keymap.json`, see `Documentation/architecture/key-patterns.md`) rebinds commands by type. VS Code lets every shortcut be changed, with conflict search (verified). **Proposal, unverified**: the studio actions are not `Command` types (the one `Command` subclass, `StudioActionCommand`, backs settings buttons), so the key map seems not to reach them; whether it does at run time was not tested. Benefit: someone who uses F5 for something else in the main window, or a different terminal host that swallows a key, can move the studio's key.
89. **The locals list on a long run of stops.** Existing: `RefreshStopAsync` re-reads the stack, the locals and every watch after each stop in sequence. VS Code and Eclipse refresh the visible views only. **Proposal, unverified**: with many watches over a slow adapter the stop is slow; no measurement was taken. Benefit: a stop shows its location first and the values as they arrive.

**Suggested order** (new items only, by value to iTerminal)

1. Item 78: expand the children of a variable (the request exists; one more loop and a tree in the Debug view).
2. Item 82: a profile for .NET projects (the Profile tab exists for two other languages).
3. Item 79, then 80: keep and edit watches, copy a value.
4. Item 88: studio keys in the key map.
5. Item 83: PerfTips as a status line.
6. Items 81, 86, 85: Hot Reload, dev containers, remote hosts (each needs a new runner or the CLI behaviour confirmed).

**Candidates already covered**

- Watches evaluated at each stop, locals of the top frame: present (`DevelopmentStudioDialog.RefreshStopAsync`, `DebugSession.EvaluateAsync`).
- Edit a variable's value (Set Value): item 6. Choose a frame: item 9. Debug console: item 10.
- Run configuration or task start from the IDE: items 11, 12, 28.
- Docker containers in a panel: present in `iTerminal.Core` (Docker drive), not the studio.
- Python profiling and a Java flight recorder profile: present (`PythonProfileParser`, `JfrProfileParser`).
- Build configurations: item 27, now built (see below).

#### Status after the pull of 2026-12-02

Re-checked at branch `docs/architecture-review-whole-repository`, commit `4af5bc13`, by grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*`. Earlier text is not edited.

- Item 27 (build configurations): **partly built**. `BuildConfiguration` (Debug, Release), `StudioConfigurationSettingsTabPage` and `StudioSettings.BuildConfigurationKey` exist, and `DotNetWorkload` reads it. Only the two named configurations exist (no custom one); item 29 (batch build) is not found (`BatchBuild`).
- Items 15 and 16 (per-test discovery, test filter): **partly built**. `DevelopmentStudioDialog.BuildTestTree` and `TestNode` build a test tree from the discovered names (commit 3eaad5bf). Still not found: `TestFilter`, `RerunFailed`, `.trx`; `TestResult` appears only as a folder name to skip in `DevelopmentWorkspaceScanner`.
- Items 1 to 3, 6, 9, 10, 14, 22, 61, 62, 66, 67, 70, 73, 75: unchanged; `hitCondition`, `logMessage`, `"condition"`, `setVariable`, `RepeatLast`, `GoToLine`, `Bookmark`, `LocalHistory`, `WorkspaceTrust`, `DocumentSymbol`, `RunToCursor`, `"threads"`, `stepInTargets` still find nothing in the studio.

#### Survey 7: Visual Studio, Visual Studio Code, Eclipse and PyCharm: hot reload, watch values, package vulnerabilities, search in the solution, key customization

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com (pages updated 2026-10-08, and the NuGet audit page ms.date 2025-10-01, updated 2026-07-07); Visual Studio Code from code.visualstudio.com (pages dated 2026-12-02, no product version shown); Eclipse from help.eclipse.org ("latest" pages, no date or version); PyCharm 2026.3 from www.jetbrains.com/help/pycharm. Surveyed on 2026-12-07 at a detached checkout of `main`, commit `839b5bf3`, edited in the working tree (no branch created, no commit). "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*` (the studio and its workload projects), plus `iTerminal.Core/` and `iConsole/` where named, on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 77 are not repeated; item numbers continue after item 77.

Sources (rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | Hot Reload (Edit and Continue): apply edits to the running .NET program with a button or Alt+F10, with or without the debugger on .NET 6 and later, Debug configuration only, a prompt to rebuild when an edit cannot be applied, a Hot Reload output pane | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/hot-reload | updated 2026-10-08 | Code edits reach the running process without a restart. Release builds, trimming, ReadyToRun, F# and Attach to Process are not supported. |
| VS | Watch window: search the Name, Value and Type columns with a depth setting, pin members as favourites, refresh a stale value, side-effect guard, Make Object ID (`$1`), format modifier `ac`, Dynamic View, QuickWatch | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/watch-and-quickwatch-windows | updated 2026-10-08 | Several watch lists, expression results that can be refreshed, and object identity that outlives a variable's scope. |
| VS | NuGet Audit: vulnerability check during restore, warnings NU1901 to NU1904 by severity, `NuGetAuditLevel`, `NuGetAuditMode` (`direct` or `all`), `NuGetAuditSuppress`, `dotnet list package --vulnerable`, `dotnet package update --vulnerable`, `dotnet nuget why` for the path to a transitive package | Packages | https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages | ms.date 2025-10-01, updated 2026-07-07 | Known-vulnerability warnings for direct and transitive packages, and commands to fix or explain them. These are SDK commands, so the studio can run them without Visual Studio. |
| PyCharm | Find in Files: scopes (modules, directories, open files, recent files), file masks with `*`, `?`, `,` and `!` exclusion, regex, whole word, match case, results in a Find window with preview, previous searches (Alt+Down), Replace in Path (Ctrl+Shift+R), Find Usages | Navigation | https://www.jetbrains.com/help/pycharm/finding-and-replacing-text-in-project.html | 2026.3, page dated 2026-09-29 | Text search over the project with a results list, and a replace over the same scope. |
| Eclipse | File Search tab: Containing Text, File Name Patterns (`*`, `?`, `!`), case, regex and whole-word options, scope (workspace, working sets, selected resources, enclosing projects) | Navigation | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/reference/ref-45.htm | no date shown | Search over workspace files. The page does not mention replace; the replace button comes from an older forum answer (unverified). |
| VS Code | `keybindings.json` and the Keyboard Shortcuts editor: `when` clauses, chords, remove a default with a minus sign, Show Same Keybindings for conflicts, keymap extensions and migration of another editor's shortcuts | Layout and settings | https://code.visualstudio.com/docs/configure/keybindings | 2026-12-02 | User-defined key bindings with context conditions and conflict checks. |
| Eclipse | Quick Text Search dialog, an alternative to the Search dialog and view | Navigation | https://help.eclipse.org/latest/topic/org.eclipse.platform.doc.user/gettingStarted/qs-36c.htm | not fetched | Known from a search snippet only: unverified. |
| VS Code | Dev Containers: a `devcontainer.json` defines the container used as the development environment | Extensions | https://code.visualstudio.com/docs/devcontainers/containers | 2026-12-02 | The development tools and runtime live in a container the IDE attaches to. |

Features considered and skipped: Dev Containers (VS Code; needs a container tool the studio does not drive, and remote drives belong to `iTerminal.Core`), Hot Reload for C++, Razor, CSS and XAML (VS; GUI or web specific), Dynamic View and COM objects (VS; Windows and .NET Framework specific), Ask Copilot and Copilot watch suggestions (VS; covered by `Documentation/research/ai-features-overview.md` and the studio's Copilot chat), keymap extensions from the VS Code Marketplace (the studio has no extension host), QuickWatch (VS; a modal dialog, and the Debug view's watch list covers it), Find Usages by symbol (needs the language server requests of item 23), Eclipse working-set scopes for search (see item 63).

**Debugging**

90. **Hot reload: apply edits to the running .NET program.** Save the edited file and the running process takes the change without a restart, or a rebuild is offered when the edit cannot be applied. Seen in VS (verified: Debug configuration only, no trimming or ReadyToRun, and not for Attach to Process). Not found: `hot reload`, `HotReload`, `dotnet watch`, `MetadataUpdate`, `applyChanges`. Whether netcoredbg applies edits was not checked, and `dotnet watch` as the CLI route is not described by the page read: **unverified**. Partly present: `SaveSource` writes the file and the background build and test starts on a save (`DevelopmentStudioDialog.AutoBuild.cs`), but a running program is not touched. **Fit: medium**, only for the .NET workload.
91. **Watch list: refresh a stale value, search it, pin members of an object.** Seen in VS (verified). Partly present: `DevelopmentStudioDialog` keeps `_watchExpressions`, `_watchValues` and `_watchRows`, and `DebugSession.EvaluateAsync` evaluates them. Not found: `Pin`, `Favorite`, `Refresh watch`, `WatchSearch`. Missing: a key that re-evaluates one watch, a search over names and values, a pinned member list. Related to items 9 and 10.
92. **Object ID: keep a reference to an object after its variable is out of scope.** Seen in VS (C# and Visual Basic, verified; the IDE says the ID is a weak reference valid for the session). Not found: `Make Object ID`, `ObjectId`, `$1`. The DAP has no such request that was checked; **Fit: low**.

**Packages**

93. **Report known vulnerabilities in NuGet packages.** The packages with a known advisory, by severity, for direct and transitive references, and an update command for them. Seen in VS (verified). Partly present: `NuGetManagerDialog` lists top-level references with their newest version (`dotnet list package --outdated`, `NuGetCommands.ListArguments`) and updates them (Enter, Shift+U). Not found: `--vulnerable`, `vulnerable`, `NU1901`, `NU1904`, `NuGetAudit`, `NuGetAuditSuppress`. `BuildDiagnosticParser` is not shown to parse the audit warnings; whether they reach the Errors tab was not run. A cheap start: a second list command with `--vulnerable --include-transitive`, shown beside the outdated one. Items 93 and 94 are for the NuGet package manager the studio already has; the Python and Java equivalents (`pip-audit`, Maven and Gradle audits) were not read.
94. **Show why a transitive package is in the project.** Seen in VS (`dotnet nuget why`, and the Dependencies node of Solution Explorer, verified). Not found: `nuget why`, `--include-transitive`, `Transitive` as a feature (the dialog says transitive packages "are left to their owners": `NuGetManagerDialog`, `INuGetPackageService`). Related to item 64 (dependency view for Maven and Gradle).

**Navigation**

95. **Find in the solution's files, with a results list and a replace.** Search text in the solution or one project, filter by file mask with exclusion, open a hit at its line, and replace over the same hits. Seen in PyCharm (verified), Eclipse (File Search verified; replace unverified). Partly present: `FindFilesDialog` (`iTerminal.Core/Dialogs/Search/`, F7 in the file manager) searches a folder for a name and a Containing text and lists hits, outside the studio. Not found in `iTerminal.Application.DevelopmentStudio*`: `FindFilesDialog`, `FindInFiles`, `SearchText`. Not found in `FindFilesDialog`: a replace (no `Replace` outside `ReplaceAll` of a list). Missing: a search from inside the studio that scopes to the solution and opens a hit in the source panel. **Fit: high**: the file manager already has the search, so the work is a call from the studio with the solution's folders as the scope.

**Improvement opportunities**

96. **Let the studio's keys follow the user's key map.** Existing: `KeyMapFile` (`iTerminal.Core/Services/KeyBindings/`, `keymap.json` maps a command's type name to a key, with `KeyBindingRules` refusing a clash and problems reported) and `KeyMap` in `iConsole/Commands`. The studio's keys are built into `StudioHotKeys` and `DevelopmentStudioDialog` (F5, F9, F10, F11 and the letter keys); no studio source mentions `KeyMap`, `KeyMapFile` or `KeyBindingRules`. VS Code lets the user rebind any command, with a conflict listing (verified). Read from the source, not run: **finding** that the studio's keys are not rebindable; whether that matters is a proposal. Benefit: a user whose terminal host reserves F10 or F11 can move the debugger keys, which the file manager already allows.
97. **Quick Text Search in the studio.** Existing: `StudioSourceEditor` and the source panel. Eclipse has a Quick Text Search dialog as a lighter alternative to the Search dialog and view (named on the File Search search result only; the dialog's page was not read): **proposal, unverified**. Benefit: type a word and jump to a hit without leaving the keyboard rhythm; builds on item 95.

**Suggested order** (new items only, by value to iTerminal)

1. Item 95: search from the studio over the solution's folders; the dialog exists in `iTerminal.Core`.
2. Item 93, then 94: a vulnerable-package list in `NuGetManagerDialog`, using the same `dotnet list package` call.
3. Item 96: studio keys read from `keymap.json`.
4. Item 91: refresh and search the watch list.
5. Item 90: hot reload for .NET, once netcoredbg support is known.
6. Items 97 and 92 last.

**Candidates already covered**

- Run tests and build after a change: present (`AutoBuildTest`, `StudioSettings.AutoBuildTestKey`); item 13 should read **built** for the background build and test on save and refresh. The item text asked for tests "after every build"; the studio builds, then tests, on save, on open and on refresh (`DevelopmentStudioDialog.AutoBuild.cs`).
- Key map file for commands of the file manager: present (`KeyMapFile`), but not for the studio (item 96).
- Text search over a folder with a Containing text: present outside the studio (`FindFilesDialog`).
- Outdated package list and update: present (`NuGetManagerDialog`).
- Watch expressions, locals and call stack: present (`DebugSession.EvaluateAsync`).
- Dev Containers: not applicable (see skipped).

#### Status after the pull of 2026-12-07

Re-checked at a detached checkout of `main`, commit `839b5bf3`, by grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*`. Earlier text is not edited.

- Item 13 (run tests after every build): **built in effect**. `DevelopmentStudioDialog.AutoBuild.cs` builds then tests in the background on open, on save and on refresh, controlled by `StudioSettings.AutoBuildTestKey`. The survey 2 text "not found: `RunTestsAfterBuild`" is out of date by name only.
- Items 1 to 3, 14, 16, 17, 22: unchanged; `hitCondition`, `logMessage`, `RepeatLast`, `RerunFailed`, `TestFilter`, `GoToLine` still find nothing in `iTerminal.Application.DevelopmentStudio*`.
- Breakpoint `condition` and `logMessage` fields (items 1 and 3): still not found outside tests.
- Item 8 (attach), 30 (`FormatDocument`), 36 (`TaskList`): not re-searched this run.

#### Survey 8: Visual Studio, Visual Studio Code, Eclipse and PyCharm: breakpoint kinds, disassembly, continuous testing, navigation history, hierarchies

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com (pages updated 2026-10-08); Visual Studio Code from code.visualstudio.com (pages dated 12/9/2026, no product version shown); Eclipse JDT from help.eclipse.org ("latest" pages, no date or version); PyCharm 2026.3 from www.jetbrains.com/help/pycharm (the pages show 12 November 2026, 22 September 2026 and 02 June 2025); the Debug Adapter Protocol specification from microsoft.github.io (no version shown). Surveyed on 2026-12-11 at branch `chore/upgrade-nuget-packages`, commit `11af4df9` (the working tree has unrelated changes to package versions; no branch was cut because the branch is not `main`, and nothing is committed). "Not found" means a case-insensitive grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*` (the studio and its workload projects), plus `iTerminal.Core/` and `iConsole/` where named, on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 97 are not repeated. Item numbers continue after item 97.

Sources (rows marked unverified come from a search result only):

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | Data breakpoints (Break when value changes) for .NET Core 3 and later and .NET 5 and later, from the Autos, Watch or Locals window; native C++ by address and byte count; hardware limit of 4 on x86 and x64; not for static variables, struct fields or classes with a DebuggerTypeProxy | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/using-breakpoints | updated 2026-10-08 | The debugger stops when the value of one object's property changes. |
| VS | Temporary breakpoint ("disable breakpoint once hit" in the settings window, or Shift+Alt+F9, T), dependent breakpoint, hit count and filter conditions | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/using-breakpoints | updated 2026-10-08 | A breakpoint that stops once and then switches itself off. |
| Debug Adapter Protocol | `dataBreakpointInfo` and `setDataBreakpoints` requests, gated by the `supportsDataBreakpoints` capability; a hit sends a `stopped` event with reason `data breakpoint` | Debugging | https://microsoft.github.io/debug-adapter-protocol/specification | no version shown | The protocol the studio already speaks has the request; the `disassemble` and `readMemory` requests are listed in the index but their definitions were not read (unverified). |
| VS | Disassembly window (Ctrl+Alt+D): instructions with optional address, source, code bytes, symbols and line numbers; needs "Enable address-level debugging"; for managed code it shows JIT output limited to one function; Registers and Memory windows beside it | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/how-to-use-the-disassembly-window | updated 2026-10-08 | Machine code of the line being debugged, with a marker at the next instruction. |
| VS | Live Unit Testing: runs the impacted tests as code changes, shows coverage and pass or fail per line in the editor; Enterprise edition only, .NET only; Test > Live Unit Testing > Start | Testing | https://learn.microsoft.com/en-us/visualstudio/test/live-unit-testing-intro | updated 2026-10-08 | Continuous testing while editing. Continuous Testing after every build is a separate setting (search snippet, unverified). |
| VS Code | Testing: run at the gutter, coverage in a view and in the editor, a failed test's message as an overlay at its line, filter by status or current file, `@` status search; no built-in run on file change (tasks can run tests in the background) | Testing | https://code.visualstudio.com/docs/debugtest/testing | 12/9/2026 | A failed test is shown where it failed. |
| VS Code | Go Back and Go Forward between files and edit locations (Alt+Left and Alt+Right on Windows), Go to Symbol, breadcrumbs, inlay hints (need a language extension) | Navigation | https://code.visualstudio.com/docs/editing/editingevolved | 12/9/2026 | A history of cursor positions. |
| PyCharm | Back and Forward to the previous caret position (Ctrl+Alt+Left and Right), last edited location (Ctrl+Shift+Backspace), implementation and base-class jumps | Navigation | https://jetbrains.com/help/pycharm/navigating-with-bookmarks.html (titled "Source code navigation") | 2026.3, 12 November 2026 | The same history, plus a jump to the last edit. |
| PyCharm | Recent Files (Ctrl+E) with speed search, Recently Changed Files, Search Everywhere (files, classes, symbols, actions, settings) | Navigation | https://www.jetbrains.com/help/pycharm/part-1-finding-a-file-class-or-symbol-by-name.html | 2026.3, 02 June 2025 | One popup for files visited last, one search over files and actions. |
| PyCharm | Structure tool window and popup (Alt+7, Ctrl+F12): members, sort, inherited members, narrow while typing | Navigation | https://www.jetbrains.com/help/pycharm/viewing-structure-of-a-source-file.html | 2026.3, 22 September 2026 | Covered by item 62; read only to confirm. |
| Eclipse | Call Hierarchy view: callers and callees of a Java member, search scope and field-access filters, pinning several views, history list, expand with constructors, remove node | Navigation | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/ref-call-hierarchy.htm | no date shown | A tree of who calls a method and what it calls. |
| Eclipse | Type Hierarchy view: supertype, subtype and full hierarchy, a member pane, inherited members, hide fields, static and non-public members, lock view, previous inputs | Navigation | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/views/ref-type-hierarchy.htm | no date shown | A tree of a type's bases and derived types. |

Features considered and skipped: the Memory and Registers windows (VS; native memory, and the adapters of the studio do not name them), Sticky Scroll (VS and VS Code; a mouse-oriented context header, and the studio has no scope data without a language server, see item 23), inlay hints (VS Code; need language-extension data), code folding (present: `StudioSourceEditor` sets `EnableFolding`), Quick Type Hierarchy and implementation gutter icons (Eclipse, PyCharm; need the same data as items 105 and 106), PyCharm Call Hierarchy (the navigation page read says it is not covered there), VS Code Call Hierarchy and Type Hierarchy (the page read does not cover them), Live Unit Testing for languages other than .NET (VS; the page says .NET only), dependent breakpoints (see item 7), Object ID conditions (see item 92).

**Debugging**

98. **Data breakpoints: stop when a value changes.** Seen in VS (verified: managed data breakpoints for .NET Core 3 and later from the Watch or Locals window, with limits: no static variables or struct fields, at most 4 on x86 and x64). The DAP has `dataBreakpointInfo` and `setDataBreakpoints` (verified in the specification). Not found: `dataBreakpoint`, `setDataBreakpoints`, `Watchpoint`, `supportsDataBreakpoints`; `DebugSession` sends only `setBreakpoints` and never reads the adapter's capabilities. Whether netcoredbg, debugpy or lldb-dap advertise the capability was not read (a search result names an lldb-dap change, unverified): **unverified** for each adapter. Needs item 78 first (a variable row to act on). **Fit: low to medium**; the survey 1 note that VS Code data breakpoints are adapter-dependent still holds.
99. **Temporary breakpoint: stop once, then switch off.** Seen in VS (verified: "disable breakpoint once hit", also "remove once hit" in the 2022 page). Not found: `Temporary`, `OneShot`, `RemoveOnHit`. Partly present: `BreakpointStore` keeps only `(path, line)` and is saved in the `DevelopmentBreakpoints` table, so it has no per-breakpoint flag; item 70 (run to cursor) can use the same flag. Related to items 1, 2, 3 and 7 (the other per-breakpoint settings). **Fit: medium**; one flag and one extra write after a stop.
100. **Disassembly of the line being debugged.** Seen in VS (verified: Ctrl+Alt+D, assembly with optional code bytes, symbols, source and line numbers; managed code shows JIT output limited to one function; not for script debugging). The DAP lists a `disassemble` request; its definition was not read: **unverified**. Not found in `iTerminal.Application.DevelopmentStudio*`: `disassemble`, `readMemory`, `supportsDisassembleRequest`, `Disassembly`. Partly present outside the studio: `IExecutableDisassembler` (`iConsole/Executables/`), `ExecutableDisassembler` and `ManagedIlDisassembler` (`iTerminal.Application.Formats/Services/Disassembly/`) list the instructions or IL of a built file in the F3 viewer and `ExecutableAnalysisDialog` (F5), but the studio does not call them and they follow no execution pointer. **Fit: low**; see improvement item 108 for the cheap static step.

**Testing**

101. **Run only the tests the last edit can affect.** Seen in VS (Live Unit Testing, verified: runs the impacted tests on every edit, shows covered and passing lines, Enterprise edition only, .NET only). VS Code's testing page says it has no built-in run on file change (verified); PyCharm was not read for auto-test. Partly present: `AutoBuildTest` (`StudioSettings.AutoBuildTestKey`, `DevelopmentStudioDialog.AutoBuild.cs`) builds and tests the whole solution in the background on open, on save and on refresh (item 13). Not found: `LiveUnit`, `ImpactedTest`, `TestImpact`, `Continuous` (as a test mode). Missing: a test selection from the changed file, and per-line pass or fail marks from tests (the coverage marks come from the `O` key and `CoberturaParser`, not from the background run). **Fit: low to medium**; a selection by project (run only the test projects that reference the changed project) needs only the project references the explorer already holds. The per-line part is a proposal.
102. **Show a failed test at the line where it failed.** Seen in VS Code (verified: the error message is an overlay at the failing line, and selecting a failed test opens its file). Partly present: `TestOutputParser` and `TestCaseOutcome` give each test a passed, failed or skipped state, shown in the Test Explorer rows and the group colours (`DevelopmentStudioDialog`, `FailedStatus`). Not found: `FailureMessage`, `StackTraceLine`, `FailedLine`; `BuildDiagnosticParserTest` states that a test failure is not a diagnostic, so the Errors tab and the source gutter never carry it. Missing: the message and the first stack frame in the project's own source as an Error List row that Enter opens. Related: items 15, 17 and 24. **Fit: medium to high**; the test output already contains the file and line for most frameworks (not run here).

**Navigation**

103. **Go back and forward through the places visited.** Seen in VS Code (Alt+Left and Alt+Right on Windows, verified), PyCharm (Ctrl+Alt+Left and Right, and Ctrl+Shift+Backspace for the last edit, verified). Not found: `NavigateBack`, `GoBack`, `BackStack`, `NavigationHistory`, `LastEdit`. In the studio Enter on an error row, a test row or a coverage row opens a file at a line, and nothing returns to the place left. **Fit: high** for the keyboard-only use: a stack of (path, line) with two keys, kept per dialog session. Related to item 22 (go to line) and item 61 (bookmarks).
104. **List of recently opened files.** Seen in PyCharm (Recent Files, Ctrl+E, with speed search, and Recently Changed Files; verified). Not found: `RecentFile`, `OpenRecent`, `RecentSolutions`. The explorer tabs (Solution, Tests, Files) are the only way to reach a file. `CommandPaletteDialog` keeps a recent list for commands (`CommandPalette.Recent`) and shows the same pattern. **Fit: medium**.
105. **Call hierarchy.** Seen in Eclipse (verified: callers and callees, scope, pinning, history). **Not applicable until a language server request exists**: `LspClient` only sends `initialize`, `didOpen` and `didChange` and reads `publishDiagnostics` (`CSharpLanguageServer`). Not found: `callHierarchy`, `CallHierarchy`, `prepareCallHierarchy`. See item 23.
106. **Type hierarchy.** Seen in Eclipse (verified: supertypes, subtypes, member pane, filters). **Not applicable until a language server request exists**, as item 105. Not found: `typeHierarchy`, `TypeHierarchy`, `Supertype`, `Subtype`. The Document Explorer (`XmlDocumentationScanner`) lists types and members from the XML documentation file but not their base types; whether that file could give them was not checked.

**Improvement opportunities**

107. **Studio actions in a command palette.** Existing: `CommandPaletteDialog` (`iTerminal.Presentation/Dialogs/`, fed by `CommandPaletteDialogCommand`) lists the main application's commands with a recent list; the studio's actions (build, run, test, step, layout, SBOM) are menu items (`DevelopmentStudioDialog.MenuBar.cs`) and fixed keys, and `StudioActionCommand` backs only the settings buttons. PyCharm's Search Everywhere finds actions, files and symbols in one place (verified), so a user does not need to know the key. **Proposal, unverified**: whether the palette can run inside the dialog was not tested (the guidance in `CLAUDE.md` says `GetFocusedModel()` is null inside a dialog). Benefit: the studio's many keys (F5, F9, F10, F11, letter keys) become discoverable; builds on item 88.
108. **Show the IL of the built assembly from the studio.** Existing: `ManagedIlDisassembler` and `ExecutableAnalysisDialog` (F5 shows the disassembly) in the file manager's F3 viewer. VS shows disassembly only while debugging (item 100). **Proposal, unverified**: a key on a .NET project row that opens its output assembly in the viewer. Benefit: check what the compiler produced without leaving the studio; no debugger adapter is needed. Not run; whether the viewer can be opened from a dialog was not tested.

**Suggested order** (new items only, by value to iTerminal)

1. Item 102: a failed test as an Error List row with its file and line.
2. Item 103: back and forward through visited places.
3. Item 99, then 98: temporary breakpoints, then data breakpoints (after item 78).
4. Item 104: recent files.
5. Item 107: studio actions in the palette.
6. Item 101: tests chosen by changed project.
7. Items 108, 100, then 105 and 106 (the last two wait for item 23).

**Candidates already covered**

- Code folding in the source view: present (`StudioSourceEditor.EnableFolding`).
- Symbol outline of the open file: item 62.
- Dependent breakpoints: item 7. Conditions, hit counts, logpoints: items 1 to 3. Run to cursor: item 70.
- Test coverage in the editor gutter: present (`CoberturaParser`, the `O` key); an outline of the failed tests as colours: present (`FailedStatus`).
- Background build and test on save: item 13 (built).
- Structure window (PyCharm): item 62.

#### Status after the pull of 2026-12-11

Re-checked at branch `chore/upgrade-nuget-packages`, commit `11af4df9`, by grep of `*.cs` in `iTerminal.Application.DevelopmentStudio*`. Earlier text is not edited.

- Item 15 (per-test discovery and results): **partly built**. `TestOutputParser` has `TestCaseOutcome` (passed, failed, skipped) and the test rows show it. Not found: message, `.trx`, `Duration` as a field (the test fixtures contain `[1 ms]` text, the parser's use of it was not read).
- Items 1 to 3, 6, 8, 9, 10, 14, 16, 17, 22, 61, 66, 67, 70, 73, 75, 93: unchanged; `hitCondition`, `logMessage`, `"condition"`, `setVariable`, `"attach"`, `RepeatLast`, `TestFilter`, `RerunFailed`, `GoToLine`, `Bookmark`, `LocalHistory`, `WorkspaceTrust`, `RunToCursor`, `stepInTargets`, `"threads"`, `vulnerable` still find nothing in `iTerminal.Application.DevelopmentStudio*`.
- Item 23 and 41: the language server client (`LspClient`, `CSharpLanguageServer`) sends only `initialize`, `didOpen`, `didChange`, `shutdown` and `exit`; no symbol, definition, reference or hierarchy request is sent.

#### Survey 9: Visual Studio, Visual Studio Code, Eclipse and PyCharm: the studio after the XAML port, project and file creation, solution tree, debugger start

Basis: the official documentation, not run-time behaviour. Visual Studio (Windows, 2022 and the current release) from learn.microsoft.com (pages updated 2026-10-08); Visual Studio Code from code.visualstudio.com (the debugging page dated 12/15/2026, the C# project management page dated 6/6/2023 and therefore possibly out of date; no product version shown); Eclipse JDT from help.eclipse.org ("latest" page, no date or version); PyCharm 2026.3 from www.jetbrains.com/help/pycharm (page dated 06 November 2026). Surveyed on 2026-12-24 at commit `dc1afac0` of `main`, on the branch `docs/compare-dev-xaml-studio` cut from it; nothing is committed. Since survey 8 the studio's windows were replaced: commit `3e8376ad` deleted `DevelopmentStudioDialog` and added `iTerminal.Application.DevelopmentStudio.Xaml`. "Not found" means a case-insensitive grep of `*.cs` and `*.xaml` in `iTerminal.Application.DevelopmentStudio*` (without the test projects), with `iTerminal.Application/`, `iTerminal.Presentation*/`, `iTerminal.Infrastructure/` and `iConsole/` where a term is general, on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 108 are not repeated. Item numbers continue after item 108. The status block below this survey records what the port changed in earlier items; read it first.

Sources:

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | New project from a template (File > New > Project); Solution Explorer context menu with add reference, rename and test commands; solution folders | Solution and projects | https://learn.microsoft.com/en-us/visualstudio/ide/solutions-and-projects-in-visual-studio | updated 2026-10-08 | A solution holds projects, which are created from templates and managed in one tree. |
| VS Code | C# Dev Kit Solution Explorer: add a new file from a template, solution folders, add an existing project, remove a folder from the solution; references are changed with the `dotnet` commands | Solution and projects | https://code.visualstudio.com/docs/csharp/project-management | 6/6/2023 (old) | A solution tree with file creation, and the CLI for dependencies. |
| Eclipse | New Java Project wizard: name, location, JRE (default, per project or execution environment), source and class folder layout, working sets, build path | Solution and projects | https://help.eclipse.org/latest/topic/org.eclipse.jdt.doc.user/reference/ref-wizard-java-project.htm | no date shown | A project is created with its runtime chosen. |
| PyCharm | New files from file templates, directories and Python packages, nested paths created on the way | Solution and projects | https://www.jetbrains.com/help/pycharm/populating-projects.html | 2026.3, 06 November 2026 | Content is added to the project from the IDE. |
| VS | Breakpoints set from the editor margin and shown as symbols beside the line | Debugging | https://learn.microsoft.com/en-us/visualstudio/debugger/using-breakpoints | updated 2026-10-08 | The source editor is where breakpoints are set and seen. |
| VS | Output window: panes per source, next and previous message jump to the source line | Build and tasks | https://learn.microsoft.com/en-us/visualstudio/ide/reference/output-window | updated 2026-10-08 | Each tool writes to its own pane. |
| VS Code | F5 starts debugging; during a session F5 is Continue or Pause | Debugging | https://code.visualstudio.com/docs/debugtest/debugging | 12/15/2026 | One key starts, pauses and resumes. |

Features considered and skipped: custom project templates (VS; authoring, not a daily action), Project file editing and file nesting (VS; the file list and the editor already open a project file, and nesting is for ASP.NET Core), Eclipse build path pages for source filters and export order (the studio reads Maven and Gradle files and does not own a build path of its own), PyCharm HTML file templates (web content, low fit), creating a virtual environment with a new project (item 44), rename and delete of files in the studio (the file manager does both; no page read for the IDEs' refactoring-aware rename, see item 23).

**Solution and projects**

109. **Create a project, add it to a solution, add a file from a template, add a project reference.** Seen in VS (new project from a template and add reference, verified), VS Code (add file from a template and add existing project, verified on a 2023 page), Eclipse (New Java Project wizard, verified), PyCharm (files and packages from templates, verified). Partly present: `NuGetDialog` adds a package reference, and the file manager creates and edits files outside the studio. Not found: `dotnet new`, `dotnet sln`, `NewProject`, `ProjectTemplate`, `AddReference`, `ProjectReference`, `NewFile`, `AddNewItem`, `FileTemplate`. `dotnet new`, `dotnet sln` and `dotnet add reference` would be the console route; their documentation was not read, **unverified**. **Fit: high**: a user starting work has to leave the studio.
110. **Solution tree.** Solutions holding projects, projects holding folders and files, expanded and collapsed in place. Seen in VS (verified), VS Code (verified, 2023 page). Partly present: `StudioDialog.xaml` shows a flat `ProjectList` (`ProjectRow`) and a flat `FileList` (`FileRow`, the relative paths of the selected project, capped at 2000). `DevelopmentProject.SolutionPath` and `StudioSettings.ExpandedFoldersKey` remain in the workload project and the window reads neither. Not found in the studio window projects: `TreeNode`, `IsExpanded`, `ExpandedFolders`, `SolutionPath`. The old window had this tree. **Fit: high**.

**Editor**

111. **Breakpoints, diagnostics and coverage shown in the source that is edited.** Seen in VS (breakpoints in the editor margin, verified), VS Code (coverage in the editor, survey 8). Partly present: `DebugDialog` lists source lines (`SourceRow`) with a breakpoint and current-line mark, and F9 toggles there; Enter on a file opens `EditorDialog`, which shows none of them, coverage is a text list in the output pane (`StudioModel.Coverage`), and language server and build diagnostics appear only in `ErrorsDialog`. Not found in the studio projects: `GutterMark`, `StudioSourceEditor`, `EnableFolding`. The old window had a gutter with all of these. **Fit: high**.

**Improvement opportunities**

112. **F5 starts debugging with one press.** Existing: `StudioDialog` (F5 or `d`) opens `DebugDialog`, and `DebugModel` waits with the status "F5 starts debugging." until F5 is pressed again. In VS Code F5 starts the run (verified). **Finding**, read from the source, not run. Benefit: one key from the explorer to the first breakpoint, with the debug window opened by the same press.
113. **Choose the JDK that builds Java.** Existing: `SdkDialog` installs JDKs, `ISdkManager.UseJavaHome` and `ActiveJavaHome` store a choice, and `WorkloadSettings.JavaHome` passes it to `JavaToolchain`; no studio code calls `UseJavaHome` or reads `ActiveJavaHome`, and `StudioModel.ToolchainFor` makes the settings without a `JavaHome`. Eclipse chooses a JRE per project (verified). **Finding**, read from the source, not run: an installed JDK cannot be chosen in the studio, and a choice saved by the old window is ignored. `Documentation/architecture/dialogs.md` still describes Enter on an installed JDK making it the Java in use. Benefit: an installed JDK is usable.
114. **A background build does not replace what is on screen.** Existing: `StudioModel.Watch` starts "Background build" through `Start`, which clears `_output` and `_errors`. VS keeps a separate Output pane per source (verified). **Finding**, read from the source, not run: saving a file outside the studio can replace a test run's log and error list while they are being read. Benefit: the results of the user's own command stay until the user starts another.

**Suggested order** (new items only, by value to iTerminal; restoring what the port dropped is listed in the status block below and ranks with these)

1. Item 113: a small wiring change that makes JDK installs usable.
2. Item 112, then 114: debugger start and background output, both small.
3. Item 111: the gutter, on which items 1, 99 and 102 also depend.
4. Item 110: the solution tree, on which the test tree of items 15 to 18 can be built again.
5. Item 109: new project, file and reference through the `dotnet` command.

**Candidates already covered**

- Adding, updating and removing NuGet packages: present (`NuGetDialog`, `n`).
- Jump from a build message to its line: partly present (`ErrorsDialog`, `e` then Enter); stepping is item 24.
- Creating and renaming files: present in the file manager, outside the studio.
- Dependent and temporary breakpoints named on the Visual Studio page: items 7 and 99. Data breakpoints: item 98.

#### Status after the pull of 2026-12-24

Re-checked at commit `dc1afac0` by grep and by reading `StudioDialogs.cs`, `StudioModel.cs`, `DebugModel.cs` and `SettingsAndOpenModels.cs` in `iTerminal.Application.DevelopmentStudio.Xaml`; nothing was run. Earlier text is not edited; these lines supersede it, including "Already at or ahead of the IDEs" and several "Candidates already covered" lists. `Documentation/architecture/dialogs.md` still describes the old window, and a grep of `Documentation/plans/xaml-parity.md` and `dialog-parity.md` for studio, debugger, SBOM and test explorer finds nothing, so the losses below appear in no parity list that was searched.

Changed for the worse (present or partly present before, less now):

- Item 13 (run tests after every build): **partly built**. `StudioModel.Watch` builds, and tests a test project, only for the project under the cursor when its sources change. The build and test of all solutions on open and refresh, restore, test discovery and parallel runs are gone (`ConflictFreeScheduler` has no caller in the studio).
- Items 15, 16 and 102 (tests): `l` prints a count and the raw list in the output pane. There is no test tree, no per-test state or colour, and no pass and fail totals; `TestOutputParser` (`ParseOutcomes` included) has no caller outside tests. Item 15 is **missing** again apart from the names.
- Item 77 (break all): **missing**. `DebugSession.PauseAsync` has no caller, and F5 on a running program only says it is running.
- Item 79 (keep and edit watches): watches can be added (`w`) but no longer removed; `_watches` in `DebugModel` is only appended to.
- Item 37 (changed-line marks): the studio's mark column is gone (see item 111).
- Item 107 (studio actions in a palette): the studio's menu bar, item menu and hot key buttons are gone; actions are found from three footer text lines (`Keys`, `AnalysisKeys`, `MoreKeys`). Items 88 and 96 are unchanged: the keys are a `switch` in `StudioDialog.HandleListKeyAsync`.
- Item 59 (virtual environments by content): `StudioModel.Ignored` is now a further list of folder names (`.venv`, `venv`).

Features the document listed as present or ahead that no studio code now reaches:

- SBOM export: `IDotnetSolutionService.GenerateSbom` is not called by the studio, and the `s` key opens settings. The settings page still offers an SBOM format.
- The Explorer tabs other than the solution list: the Test and File Explorer trees and the Worktree Explorer as tabs. Specs (`f`), documentation (`x`) and worktrees (`w`) open as dialogs.
- Settings without a reader: "SBOM format", "Explorer tab at start" and "Output tab at start" are written by `StudioSettingsModel` and read by nothing else.
- Copilot settings: `CopilotSettings.Read` is used by `CopilotSessionManager`, and no page writes the approval mode, provider or model.
- Coverage in the source gutter: gone (item 111); the Python and Java profiler (`p`) and the coverage totals remain.

Unchanged: items 1 to 3, 6, 8 to 10, 14, 17, 24, 40 (`StartupProjectStore` is in memory only), 52, 61, 62, 66, 67, 70, 73, 75, 76 (`PythonWorkload` still sets `justMyCode` to false), 78, 82 and 93; the terms `hitCondition`, `logMessage`, `setVariable`, `RepeatLast`, `RerunFailed`, `TestFilter`, `RunToCursor`, `stepInTargets`, `"threads"`, `LocalHistory` and `--vulnerable` still find nothing.

#### Survey 10: Visual Studio, Visual Studio Code, Eclipse and PyCharm: database tools and the SQL studio

Basis: the official documentation, not run-time behaviour. Visual Studio with SQL Server Data Tools from learn.microsoft.com (updated 2026-10-19; the table designer walkthrough updated 2026-10-08); the MSSQL extension for Visual Studio Code from learn.microsoft.com (updated 2026-11-17; no extension version on the page); Eclipse Data Tools Platform (DTP) from help.eclipse.org ("latest" pages, no date or version, and some text is old); PyCharm 2026.3 from www.jetbrains.com/help/pycharm (pages dated 23 October to 04 November 2026; its database tools may need the Professional edition, which the pages read did not say). Surveyed on 2026-12-24 at commit `ecd1c8c3`, edited in the working tree (no commit; the checked-out branch was not `main`). "Not found" means a case-insensitive grep of `*.cs` and `*.xaml` in `iTerminal.Application.DevelopmentStudio.Workloads.Sql` and the `Models` and `Dialogs` folders of `iTerminal.Application.DevelopmentStudio.Xaml`, limited to SQL files, on that commit found nothing for the listed terms; a "partly present" item says what exists. Items 1 to 114 are not repeated. Item numbers continue after item 114.

Sources:

| IDE | Feature | Area | Source | Version or date | Description |
| --- | --- | --- | --- | --- | --- |
| VS | SQL Server Data Tools: SQL Server Object Explorer, Transact-SQL editor with IntelliSense, table designer, edit table data, schema compare | Database | https://learn.microsoft.com/en-us/sql/ssdt/sql-server-data-tools | updated 2026-10-19 | Database work against a project or a live server. |
| VS | Table Designer, Show Table Data, query execution from SQL Server Object Explorer | Database | https://learn.microsoft.com/en-us/visualstudio/data-tools/create-a-sql-database-by-using-a-designer | updated 2026-10-08 | Tables are designed, and rows entered, without writing DML. |
| VS Code | MSSQL extension: IntelliSense, Object Explorer filtering and object search, results grid with sort, copy and save, estimated and actual plans, table designer, edit data, schema compare, flat file import | Database | https://learn.microsoft.com/en-us/sql/tools/visual-studio-code-extensions/mssql/mssql-extension-visual-studio-code | updated 2026-11-17 | A database workbench inside the editor, installed as an extension. |
| Eclipse | SQL File Editor: content assist, syntax colouring, a connection profile per file | Database | https://help.eclipse.org/latest/topic/org.eclipse.datatools.sqltools.doc.user/doc/html/asc1229700453997.html | no date shown | A `.sql` file is edited and run against its connection. |
| Eclipse | SQL Results view with result history | Database | https://help.eclipse.org/latest/topic/org.eclipse.datatools.sqltools.doc.user/doc/html/asc1229700480170.html | no date shown | Each run keeps its status, text, time and messages; the history can be filtered and saved. |
| PyCharm | Running statements in consoles and SQL files, the statement at the caret or the selection, parameter prompts, query history | Database | https://www.jetbrains.com/help/pycharm/run-a-query.html | 2026.3, 30 October 2026 | A history dialog filters and reinserts earlier statements. |
| PyCharm | Data editor: edit, add and delete rows, preview changes, commit or roll back, sort, filter, export | Database | https://www.jetbrains.com/help/pycharm/data-editor-and-viewer.html | 2026.3, 04 November 2026 | A grid over a table or a result. |
| PyCharm | Explain Plan and Explain Analyse, as a tree, diagram, raw text or flame graph | Database | https://www.jetbrains.com/help/pycharm/query-execution-plan.html | 2026.3, 23 October 2026 | Estimated plans, and measured ones where the database supports them. |
| PyCharm | Sessions with a transaction mode | Database | https://www.jetbrains.com/help/pycharm/managing-connection-sessions.html | 2026.3, 30 October 2026 | A session holds one connection and its transaction setting. |

Features considered and skipped: stored procedure debugging (needs a protocol the studio does not speak; the PyCharm and DTP debuggers were not read), database projects and DACPAC or BACPAC deployment (VS and VS Code; a build and release pipeline, not a console query tool), schema diagrams and the graphical query builder (VS Code, Eclipse; drag and drop), Query Store dashboard and Extended Events profiler (VS Code; server administration), backup, restore and container creation (VS Code; administration), other engines such as PostgreSQL and MySQL (no page read that lists them), SQL Copilot features (covered by `Documentation/research/ai-features-overview.md`).

**Database**

115. **SQL completion and syntax colouring.** Table, column and keyword completion while typing. Seen in VS (IntelliSense, verified), VS Code (verified), Eclipse (content assist and colouring, verified). Partly present: the query editor is a plain `TextEditorControl`. Not found: `IntelliSense`, `Completion`, `ContentAssist`, `SyntaxHighlight`. **Fit: high**; the object metadata is already read by `ISqlDatabase`.
116. **Open and save query files, and open a `.sql` row in the SQL studio.** Seen in Eclipse (SQL File Editor, verified), PyCharm (SQL files, verified). Partly present: `DevelopmentWorkspaceScanner` lists `.sql` files and its comment says they open in the SQL studio, but Enter opens `EditorDialog`, and `SqlQueryWindow.Path` is never set. Not found: `ReadAllText`, `.Path =`. Read from the source, not run. **Fit: high**.
117. **Edit table data in a grid.** Change, add and delete rows, review the statements, then save. Seen in VS (verified), VS Code (verified), PyCharm (verified). Partly present: the `i`, `u` and `d` keys write statement templates. Not found: `EditData`, `Edit data`. **Fit: medium to high**.
118. **Actual execution plan.** The plan with measured times and row counts. Seen in VS Code (verified), PyCharm (Explain Analyse, verified). Partly present: F6 shows the estimated plan of the first batch (`ExecutionPlanAsync`). Not found: `STATISTICS XML`, `STATISTICS PROFILE`, `ActualPlan`, `EXPLAIN ANALYZE`. **Fit: medium**.
119. **Manual transaction mode with commit and rollback keys.** Seen in PyCharm (verified). Not found: `BeginTransaction`, `Commit`, `Rollback`; a user writes the statements by hand. **Fit: medium**: it protects data during an `UPDATE` or `DELETE`.
120. **Filter or search the object tree.** Seen in VS Code (verified). Not found: `FilterText`, `SearchObjects`, `ObjectFilter`. **Fit: medium** for a database with many objects.
121. **Import a CSV file into a table, and export other formats.** Seen in VS Code (flat file import and JSON or Excel export, verified), PyCharm (export through data extractors, verified; import not read). Partly present: F11 writes CSV (`SqlCsvWriter`). Not found: `Import`, `BulkCopy`, `ToJson`, `xlsx`. **Fit: low to medium**.
122. **Schema compare.** Seen in VS (verified), VS Code (verified). Not found: `SchemaCompare`, `dacpac`. **Fit: low**.
123. **Table designer.** Seen in VS (verified), VS Code (verified). Partly present: `c` scripts a `CREATE TABLE`. Not found: `TableDesigner`, `ALTER TABLE`. **Fit: low**; scripts serve a console user.
124. **Prompt for statement parameters.** Seen in PyCharm (verified). Not found: `Prompt` in the SQL studio. **Fit: low**.

**Improvement opportunities**

125. **Scroll the SQL results and messages.** Existing: `SqlStudioDialog` shows results and messages in `LinesControl`, which draws the first lines that fit and cuts each at the width; Ctrl+PgUp and Ctrl+PgDn switch query windows, and no key scrolls. VS Code (grid with sort and copy) and PyCharm (data editor) let the whole result be reached (verified). **Finding**, read from the source, not run: rows below the pane and columns right of it can only be seen after an F11 export. Benefit: a result is usable in the studio.
126. **Keep a database per query window.** Existing: `SqlStudioModel.LoadDatabase` and `Script` call `ChangeDatabaseAsync` on the one shared connection, so expanding a database in the tree changes where the next F5 runs; only the connection line shows it. PyCharm resolves a console against its selected schema (verified, run a query page). **Finding**, read from the source, not run (SQL Server; SQLite has one database). Benefit: no statement runs against an unexpected database.
127. **Keep or confirm unsaved query text.** Existing: `SqlStudioDialog.Close` disposes a model that is created anew on each opening (`SqlStudioTool.Create`), so Esc discards every query window without a question; `EditorDialog` protects unsaved text. **Finding**, read from the source, not run; what the IDEs keep was not read. Benefit: typed queries are not lost.
128. **Reuse the query history.** Existing: `SqlQueryHistory` (200 entries in memory) shown by F12 as one cut line each. PyCharm filters the history and pastes an entry back (verified). Benefit: rerun an earlier statement without typing it; keeping it on disk is a further step.
129. **Error lines of a run selection.** Existing: `SqlStudioDialog.RunText` passes line 1 for a selection, so the line in an error message counts from the selection, and a message cannot be opened. **Proposal, unverified**: the IDEs' error navigation was not read. Benefit: jump to the failing statement in the script.

**Debugging**

130. **Scroll the debugger's variables pane.** Existing: `DebugDialog.VariablesView` is a `LinesControl` that holds watches, the call stack and the locals in that order, with no scrolling. VS Code, Eclipse and PyCharm show variables in a tree view (verified in survey 6). **Finding**, read from the source, not run: with a deep stack the locals fall below the pane. Related to item 78. Benefit: every value can be read.

**Suggested order** (new items only, by value to iTerminal)

1. Items 127, 126 and 125: data loss, wrong database, hidden rows.
2. Item 116, then 115: files, then completion.
3. Items 130 and 128.
4. Items 117 and 119: data editing with transactions.
5. Items 118, 120, 121, 129.
6. Items 122 to 124 last.

**Candidates already covered**

- Saved connections and an object tree with columns, indexes and foreign keys: present (`SqlConnectionProfiles`, `SqlExplorer.cs`).
- Running a selection or the whole window, `GO` batches, cancel: present (F5, Shift+F5, `SqlBatchSplitter`).
- Estimated plan: present (F6). CSV export: present (F11). Script as SELECT, CREATE, INSERT, UPDATE, DELETE, DROP and EXEC: present (`SqlScriptBuilder`).
- Explicit Python interpreter choice: item 45.

#### Status after the pull of 2026-12-24 (commit ecd1c8c3)

Re-checked at commit `ecd1c8c3` by grep and by reading `StudioModel.cs`, `DebugModel.cs` and `StudioDialogs.cs`; nothing was run. The two commits since `dc1afac0` (SQL studio, Copilot commands and workflows) implement none of the items that were open.

- Removed as implemented: items 22, 25, 26, 43, 53 and 68 (see "Removed items"). Partly built items 13, 27 and 59 were narrowed to what is missing.
- Item 40: partly built. A workspace with exactly one startable project makes it the Startup project (`StudioModel.Tick`); a choice is still held in memory only.
- Item 52: less than its text says. `DebugModel.Start` always calls `PlanDebug` with `debugTests` false, so the window cannot start `pytest` under the debugger.
- Items 88 and 96 describe one gap (the studio's keys cannot be rebound), and items 81 and 90 one feature (Hot Reload); count each pair once. Item 69 adds nothing beyond item 36.

# QA overview

This document is the current state of the QA agent's findings (`.claude/agents/qa.md`). It holds only active issues. An issue ID (`QA-n`) that another document cites and this one does not list is closed. The highest ID used is **QA-59**; IDs are never reused.

## Scope and method (2026-12-31)

Scope: a full review (pipeline, coverage, build warnings, code review) and a re-check of every open issue. Branch `claude/review-agents-file-managers-3d0dee`, commit `61bf425c`. The pipeline was read again, and QA-35, QA-50 and QA-55 re-checked, at `c6678dab`, now the head of `main`; the build, coverage and code review were not repeated. macOS (Darwin 27.3.0, arm64), `dotnet 11.0.101`, `gh 2.108.0`.

- Pipeline: GitHub returned about 50 workflow runs in total, all from 2026-12-31 (05:59 to about 08:20 UTC), so the window is hours, not 30 days.
- Build and tests ran on `git archive` copies in the session scratchpad, with a temporary `HOME`: `dotnet build iTerminal.slnx -c Release --no-incremental`, then every unit test project with `XPlat Code Coverage`.
- Of the end-to-end suite only `PageSchemaTest` and `Viewer_Video_PlaysAFile` were run here; the rest is read from the CI logs.
- Code review covered the code changed since `ecd1c8c3` in the areas of the Office editor, the F4 editor, saved and kept searches, remote connections, the OFX reader, video sound and the Chromium dependency, and the places the open issues name. It did not read every changed file.
- Not measured: the Windows and Linux builds and coverage; end-to-end coverage; `iConsole.Inputs.Posix.Test` (builds on Linux only); a duration trend (3 successful runs on `main`); re-run flakiness (no run has a second attempt). `ffmpeg` is not installed here, so decoder tests are skipped and the two media rates are low.

## Summary

- Pipeline: `main` is red. The head run 52926822224 (`c6678dab`) fails on Linux and Windows with one test, `Viewer_Video_PlaysAFile` (QA-55). Of 8 runs on `main` with a verdict, 3 passed and 5 failed; 7 more were cancelled.
- 11 of the 15 pull requests merged on 2026-12-31 were merged before their run had finished and 2 more after it had failed; `main` has no branch protection (QA-35).
- Most serious product defect, reproduced: a 300 KB crafted OFX file ends the process with a stack overflow (QA-56).
- Largest coverage gap: the unit tests reach 2.0% of the lines of `iTerminal.Presentation.Xaml` and 0.7% of `iTerminal.Presentation.Widgets.Xaml`.
- Build warnings: 454 unique, 412 of them Sonar and 35 compiler (428 on 2026-12-24).
- Unit tests on macOS: 26 projects, 11,357 passed, 0 failed, 143 skipped.

## Measurements

### Pipeline

| Workflow | Branch | Runs finished | Pass | Fail | Cancelled | Median duration of successful runs |
| --- | --- | --- | --- | --- | --- | --- |
| Build and test | `main` | 15 | 3 | 5 | 7 | 13.0 min |
| Build and test | pull requests | 18 | 8 | 9 | 1 | not measured |
| Release builds | pull requests | 15 | 12 | 0 | 3 | not measured |

| Failure pattern | Failed runs | Runs | Class |
| --- | --- | --- | --- |
| `Viewer_Video_PlaysAFile` | 13 | 5 on `main`, 8 on pull requests; the head run 52926822224 | Test failure, QA-55 |
| `ToolsTheme_MarksTheThemeInUse...`, with the video test | 1 | 52924206503 | Flaky (unverified), QA-50 |
| `InstantiatePublicTypesFromLocalAssemblies` after 1 min, with the video test | 1 | 52928086996 (pull request #1135, self-hosted runner) | Cause not determined, QA-50 |

No compiler error, infrastructure failure or job timeout was found in these failures.

### Coverage

macOS, Release. "Own tests" is the rate from the assembly's own test project; "All unit tests" merges every unit test report. Neither includes the end-to-end suite.

| Assembly | Own tests, line | Own tests, branch | All unit tests, line | All unit tests, branch |
| --- | --- | --- | --- | --- |
| `iConsole` | 90.9% | 84.0% | 91.5% | 84.6% |
| `iConsole.Xaml` | 27.0% | 27.1% | 27.0% | 27.1% |
| `iTerminal.Domain` | no project | no project | 90.6% | 79.7% |
| `iTerminal.Application` | no project | no project | 77.2% | 66.7% |
| `iTerminal.Infrastructure` | no project | no project | 70.8% | 61.8% |
| `iTerminal.Presentation` | no project | no project | 73.4% | 58.7% |
| `iTerminal.Composition` | 91.7% | 17.6% | 94.7% | 35.3% |
| `iTerminal.Presentation.Xaml` | 2.0% | 1.6% | 2.0% | 1.6% |
| `iTerminal.Presentation.Widgets` | 80.2% | 74.4% | 82.4% | 74.5% |
| `iTerminal.Presentation.Widgets.Xaml` | 0.7% | 1.7% | 0.7% | 1.7% |
| `iTerminal.Application.Formats` | 85.2% | 71.3% | 85.6% | 71.5% |
| `iTerminal.Application.Games` | 89.9% | 83.5% | 90.4% | 83.5% |
| `iTerminal.Application.Media.Audio` | 27.9% | 25.3% | 32.1% | 28.1% |
| `iTerminal.Application.Media.Speech` | 48.5% | 41.8% | 48.5% | 41.8% |
| `iTerminal.Application.Media.Video` | 77.3% | 72.4% | 80.6% | 73.3% |
| `iTerminal.Security` | 71.0% | 65.8% | 81.8% | 75.1% |
| `...DevelopmentStudio.Workloads` | 3.0% | 1.3% | 81.4% | 74.2% |
| `...Workloads.DotNet` | 79.0% | 74.6% | 82.5% | 75.9% |
| `...Workloads.Java` | 83.7% | 65.4% | 91.3% | 71.2% |
| `...Workloads.PowerShell` | 73.1% | 100.0% | 80.8% | 100.0% |
| `...Workloads.Python` | 74.0% | 66.1% | 78.1% | 67.9% |
| `...Workloads.Rust` | 90.4% | 77.8% | 90.4% | 77.8% |
| `...Workloads.Sql` | 65.2% | 49.3% | 66.9% | 49.6% |
| `...DevelopmentStudio.Copilot` | 64.0% | 57.1% | 65.0% | 57.8% |
| `...DevelopmentStudio.Xaml` | 25.6% | 12.0% | 25.6% | 12.0% |

### Source files with no type named in any test project

A proxy that overstates the gap, since the end-to-end suite drives dialogs without naming them.

| Source project | Files | With no test | Lines in them | Largest folders (count) |
| --- | --- | --- | --- | --- |
| `iTerminal.Presentation.Xaml` | 279 | 194 | 27,908 | Dialogs 72, Models 62, Controls 47 |
| `iTerminal.Application.Formats` | 181 | 52 | 5,996 | Executables 7, Services 5, Office 4 |
| `iTerminal.Presentation.Widgets.Xaml` | 41 | 33 | 4,925 | Commands 10, Dialogs 10, Models 10 |
| `iTerminal.Presentation` | 254 | 68 | 4,411 | Commands 36, Controls 10 |
| `iTerminal.Infrastructure` | 136 | 29 | 2,849 | Services 14, Documents 8 |
| `iConsole.Xaml.Generator` | 8 | 7 | 2,495 | `PageEmitter.cs` (1,833 lines) |
| `iTerminal.Application` | 323 | 51 | 2,450 | Services 39 |
| `...DevelopmentStudio.Xaml` | 19 | 8 | 1,764 | Models 4, Dialogs 4 |
| `iConsole` | 469 | 25 | 1,380 | Commands 3, Controls 3, Helper 3 |

Test quality counts (grep): `[Ignore]` 8, each with a reason; `Thread.Sleep` in test projects 37 (`iConsole.Test` 16, `iTerminal.Core.Test` 14); `Assert.Inconclusive` calls 140. `iTerminal.Xaml.Test` holds 280 `[TestMethod]`.

### Build warnings

Unique lines. The only error is the known WiX `MSB4057`.

| Project | Unique warnings | Sonar (`S####`) | Compiler (`CS####`) | .NET analyzers (`CA`) | Other |
| --- | --- | --- | --- | --- | --- |
| `iTerminal.Presentation.Xaml` | 311 | 307 | 4 | 0 | 0 |
| `...DevelopmentStudio.Xaml` | 30 | 30 | 0 | 0 | 0 |
| `iConsole` | 24 | 23 | 1 | 0 | 0 |
| `iTerminal.Presentation` | 18 | 5 | 13 | 0 | 0 |
| `iTerminal.Application.Formats` | 15 | 15 | 0 | 0 | 0 |
| `iTerminal.Presentation.Widgets` | 15 | 11 | 4 | 0 | 0 |
| `iTerminal.Presentation.Widgets.Xaml` | 8 | 1 | 7 | 0 | 0 |
| `iTerminal.Infrastructure` | 6 | 6 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Audio.Test` | 5 | 0 | 0 | 5 | 0 |
| `iTerminal.Application` | 5 | 5 | 0 | 0 | 0 |
| 10 other projects | 16 | 9 | 6 | 1 | 0 |
| Installer (`NU1503`) | 1 | 0 | 0 | 0 | 1 |
| Total | 454 | 412 | 35 | 6 | 1 |

| Code | Analyzer | Count | Projects | Class |
| --- | --- | --- | --- | --- |
| `S3358` | Sonar | 135 | 9 | Low (nested ternary) |
| `S2325` | Sonar | 102 | 2 | Low (could be static) |
| `S8949` | Sonar | 53 | 3 | Low (cancellation token not passed on) |
| `S2365` | Sonar | 46 | 10 | Low (property copies a collection) |
| `CS8604` | compiler | 16 | 3 | High (possible null argument) |
| `S8969` | Sonar | 9 | 1 | Low |
| `S3267`, `S3604`, `CS0105` | Sonar, compiler | 8, 7, 7 | 2, 1, 1 | Low |
| `CS8602`, `CS8601`, `CS8619` | compiler | 6, 1, 1 | 3, 1, 1 | Medium (nullability) |
| `S2930` | Sonar | 6 | 1 | Medium (not disposed) |
| `CA1416` | .NET | 6 | 2 | Low (tests) |
| `S6444` | Sonar | 4 | 1 | Medium (regular expression without timeout) |
| `CS0114` | compiler | 1 | 1 | Medium (hides an inherited member) |

Suppressions: 175 `#pragma warning disable`, 0 `[SuppressMessage]`, `NoWarn` for `NETSDK1206` (`Directory.Build.props:6`) and `RS2007;RS2008` (`iConsole.Xaml.Generator.csproj:12`). The only test-side project with an `S####` warning is `...WorkloadTestBase`.

### Localization

The six `AppStrings*.resx` files hold 4,792 keys each and the six `Strings*.resx` 732 each, with no key missing from any language. Gaps are in QA-42 and QA-54.

## Quality issues

Ordered by severity, then by expected impact.

1. **QA-55 `main` is red: the video viewer test waits for a text that the viewer no longer draws**
   - **Severity**: Critical
   - **Category**: pipeline
   - **Area**: `iTerminal.Xaml.Test`, `iTerminal.Presentation.Xaml/Models`
   - **Evidence**: run 52926822224 (`main`, `c6678dab`), both jobs: "Failed Viewer_Video_PlaysAFile"; the earlier runs show "Timed out waiting for '/ 00:02' to appear." and a screen with `00:00 ░░░…` and no `/`. `ProgressText.Line` (`ProgressText.cs`) draws `elapsed bar total` and uses `/` only when fewer than 4 cells are free; `VideoModel.cs:149` calls it. `MainScreenTest.cs:6060` still waits for `/ 00:02`. The change came with #1125 (`16fd196a`), whose own run 52917483863 failed the same way after the merge. The test is skipped without `ffmpeg`, so it passes locally on a machine that lacks it.
   - **Impact**: every run on `main` and on every branch that includes #1125 fails.
   - **Suggested fix**: wait for the length (`00:02`) after the progress bar in the test.
   - **Test that would catch it**: `Viewer_Video_PlaysAFile` (it did).

2. **QA-35 Pull requests are merged before their checks finish**
   - **Severity**: Critical
   - **Category**: pipeline
   - **Area**: repository settings, merge process
   - **Evidence**: of the 15 pull requests merged on 2026-12-31, 11 were merged while their "Build and test" run was unfinished (#1120, #1122, #1124, #1125, #1127, #1128, #1130 to #1134) and 2 after it had failed (#1126, #1129); only #1121 and #1123 were merged after a successful run. `gh api repos/{owner}/{repo}/branches/main/protection` returns 404 "Branch not protected" and `.../rulesets` is empty. Quick merges also leave commits on `main` untested: the runs for #1121, #1124 to #1128 and #1133 were cancelled by a later push. `Documentation/architecture/testing.md` says a merge waits for a green run.
   - **Impact**: a failing change reaches `main` (QA-55), and which merge broke it cannot be read from the `main` runs.
   - **Suggested fix**: a decision for the user: require both jobs of "Build and test" on `main`.
   - **Test that would catch it**: the existing suite does; nothing enforces it.

3. **QA-56 A crafted OFX or QFX file ends the application with a stack overflow**
   - **Severity**: High
   - **Category**: defect
   - **Area**: `iTerminal.Application.Formats/Ofx`
   - **Evidence**: `OfxElement.Build` (`OfxElement.cs:42`) nests every tag that has no text after it, with no depth limit, and `Descendants` (`OfxElement.cs:20-29`) recurses once per level. Reproduced against the built assembly: `OfxDocumentReader.Read("<OFX>" + "<A>" repeated 100,000 times)`, 300 KB, ends the process with "Stack overflow" (exit 134); 20,000 levels still passed on a main thread. The F3 viewer calls the reader at `FormatDocument.cs:75`.
   - **Impact**: viewing such a file closes iTerminal; a `StackOverflowException` cannot be caught.
   - **Suggested fix**: stop nesting past a fixed depth, or walk the tree with an explicit stack.
   - **Test that would catch it**: none; add a deeply nested input to the OFX tests.

4. **QA-42 Much of the XAML user interface is English in every language**
   - **Severity**: High
   - **Category**: localization
   - **Area**: `iTerminal.Presentation.Xaml`, `iTerminal.Presentation.Widgets.Xaml`, `iTerminal.Application.DevelopmentStudio.Xaml`, `iTerminal.Application/Services/Search`
   - **Evidence**: 54 of the 156 menu titles in `MainScreen.xaml` have no `Menu.<title>` key (the lookup of `MenuItem.LocalizationKey`), for example "Disk usage", "Voice recorder", "Mail". The other XAML pages hold 135 literal English `Label`, `Header`, `Text` or `Title` attributes (for example `WorldClockDialog.xaml:10`), and neither `iConsole.Xaml` nor the generator translates a literal. The C# of the three XAML projects has about 145 literal key hints and 233 literal status or message assignments. The new saved searches report errors in English only (`SearchCriteria.cs:30`, `:39`, `:45`; `FileSearchService.cs:110`, `:115`). The counts are from grep and include a few strings that need no translation.
   - **Impact**: a user of one of the five other languages sees a mixed interface.
   - **Suggested fix**: one improvement to make the XAML generator or `XamlDialog` look literals up, then fill the menu keys; after that, one dialog folder at a time.
   - **Test that would catch it**: none; add a test that every literal title has a key.
   - **unverified** (not run with another language).

5. **QA-59 macOS builds are released but never tested by CI**
   - **Severity**: Medium
   - **Category**: pipeline
   - **Area**: `.github/workflows/build.yml`
   - **Evidence**: `build.yml` has a `linux` and a `windows` job only, while "Release builds" publishes macOS archives and disk images (run 52917483863 lists the job). The unit tests passed on macOS here (11,357, none failed); the end-to-end suite was not run on macOS.
   - **Impact**: a macOS-only regression, such as in the CoreAudio sink or the Trash, ships without a test having run.
   - **Suggested fix**: add a macOS job, at least for the unit tests (a decision for the user, since it adds runner time).
   - **Test that would catch it**: the existing suite on a macOS runner.

6. **QA-57 The quote job downloads Chrome without asking**
   - **Severity**: Medium
   - **Category**: defect
   - **Area**: `iTerminal.Presentation.Widgets/Jobs/OnlineQuoteJob.cs`
   - **Evidence**: `RunAsync` calls `RequestChromeInstall` whenever Chromium is not installed (`OnlineQuoteJob.cs:66`), 5 s after start-up (`StartupDelays.cs:10`), and again every 10 minutes; `StartInstall` downloads Chrome for Testing when the machine has no Chrome. The job is registered unconditionally. `runtime-dependencies.md` says such components are downloaded by a setup dialog.
   - **Impact**: on a machine without Chrome, starting iTerminal fetches about 150 MB that the user did not ask for, also on a metered connection.
   - **Suggested fix**: a decision for the user: ask first, or download only after the user turns quotes on.
   - **Test that would catch it**: none; `OnlineQuoteJobTest` checks that a request is made.
   - **unverified** (read, not run on a machine without Chrome; the behaviour may be intended).

7. **QA-46 A second Copilot approval request replaces the first one**
   - **Severity**: Medium
   - **Category**: defect
   - **Area**: `iTerminal.Application.DevelopmentStudio.Xaml/Models/CopilotModel.cs`
   - **Evidence**: `ApproveAsync` assigns the single field `_asked` with no check or queue (`CopilotModel.cs:365-371`). If the agent asks twice before an answer, the first `TaskCompletionSource` is completed only by cancellation. `CopilotModel.cs` has 0% unit coverage.
   - **Impact**: the turn hangs after the user has answered, until `/stop`.
   - **Suggested fix**: queue the requests and show them one at a time.
   - **Test that would catch it**: none; add a model test with two concurrent `ApproveAsync` calls.
   - **unverified** (whether the SDK calls the handler concurrently was not checked).

8. **QA-48 The Linux job runs only part of the unit test projects**
   - **Severity**: Medium
   - **Category**: pipeline
   - **Area**: `.github/workflows/build.yml`
   - **Evidence**: the test step of the `linux` job names its projects one by one and omits 16: `iConsole.Xaml.Test`, `iConsole.Xaml.Generator.Test`, `iTerminal.Composition.Test`, `iTerminal.Presentation.Xaml.Test`, `iTerminal.Presentation.Widgets.Test`, `iTerminal.Presentation.Widgets.Xaml.Test` and the 10 `iTerminal.Application.DevelopmentStudio*.Test` projects. The Linux log of run 52917749480 lists none of them. The Windows job runs `dotnet test iTerminal.slnx`.
   - **Impact**: Linux behaviour of these projects is never checked, and a new project is left out unless someone edits the list.
   - **Suggested fix**: run the solution (or a solution filter without the Windows-only projects) on Linux.
   - **Test that would catch it**: none; a check that every `*.Test` project in the `.slnx` appears in the workflow.

9. **QA-50 Tests that can fail under load or on stale screen text**
   - **Severity**: Medium
   - **Category**: flaky-test
   - **Area**: `iTerminal.Xaml.Test`, `iTerminal.Core.Test`
   - **Evidence**: `ToolsTheme_MarksTheThemeInUse...` failed on a pull request (run 52924206503); it reads "● Default" from the first frame that shows "Mainframe". `InstantiatePublicTypesFromLocalAssemblies` ran out of time on the self-hosted runner tried by open pull request #1135 (run 52928086996). `AFolderWithThousandsOfSubfolders_WarmsTheCacheForOnlyTheFirstFew` failed once here ("131 listings were queued for a folder with 192 subfolders") and passed on the second run. `CopyAndMove_BetweenTheDiskAndTheMemoryDrive_BothWays` waits for "Copied 1 file." a second time while the first message can still be on screen; the listing wait that follows can pass on the old listing. `MoveAsync_OfAFolderOntoASiblingWithTheSamePrefix...` failed once on Windows with "The parameter is incorrect" (cause not determined).
   - **Impact**: single random red runs.
   - **Suggested fix**: wait for the state that the step changes, one test at a time.
   - **Test that would catch it**: the tests themselves, repeated under load.
   - **unverified** for the causes; the `CopyAndMove` and `MoveAsync` cases rest on earlier runs that GitHub no longer returns and on reading the tests.

10. **QA-49 `MusicFolder_IsNeverAHardCodedDeveloperPath` fails on the developer's Linux machine**
    - **Severity**: Medium
    - **Category**: test-quality
    - **Area**: `iTerminal.Core.Test/Services/Music`
    - **Evidence**: `MusicLibraryServiceTest.cs:97-98` asserts that the resolved folder contains neither "nata" nor "/home/tamas", which is true of the real system music folder of that Linux account. It failed there on 2026-12-24 with `/home/tamas/Music`; it passes on macOS and on CI.
    - **Impact**: the suite is red on that machine.
    - **Suggested fix**: assert that the result equals `Environment.GetFolderPath(SpecialFolder.MyMusic)` or its documented fallback.
    - **Test that would catch it**: the test itself.
    - **unverified** on 2026-12-31 (no Linux run).

11. **QA-52 454 build warnings hide the ones that matter**
    - **Severity**: Medium
    - **Category**: defect
    - **Area**: `iTerminal.Presentation.Xaml` first, then the others
    - **Evidence**: the tables above (428 on 2026-12-24, 64 before the XAML rewrite). Notable: 16 `CS8604` (for example `HotKeys.cs:50`, `ContentBrowser.cs:236`, `DiskUsageDialog.cs:185`); 4 `CS8602` at `OnlineQuoteJob.cs:131-134`; `CS0114` at `iConsole/Controls/HoverPanelHost.cs:154`, where a private `Close()` hides the virtual `Control.Close()`; `S2930` at `PanelModel.cs:159`, `PropertiesModel.cs:26`, `ProtectModels.cs:196` and `:425`, `ManifestModel.cs:190`, `TransferProgressModel.cs:13`; `S6444` in `MailHeaderSummary.cs:132,133,328` and `BibTexSummary.cs:76`, which run on the content of any opened file.
    - **Impact**: a new warning that matters is not seen among the others; a crafted file may stall a viewer (unverified).
    - **Suggested fix**: fix the compiler warnings, `S2930` and `S6444` first; then one folder per improvement.
    - **Test that would catch it**: the build, if warnings in clean projects are errors.

12. **QA-53 The XAML screens have no coverage number**
    - **Severity**: Medium
    - **Category**: test-gap
    - **Area**: `.github/workflows/build.yml`, `iTerminal.Presentation.Xaml`, `iTerminal.Presentation.Widgets.Xaml`
    - **Evidence**: 2.0% and 0.7% line coverage from unit tests; 194 of 279 files of `iTerminal.Presentation.Xaml` are named in no test. The workflow runs `iTerminal.Xaml.Test` without `--collect:"XPlat Code Coverage"`, so the coverage report leaves out the only tests that reach most dialogs.
    - **Impact**: nobody can tell which dialogs and commands (`FileCommands.cs`, 1,059 measured lines, 0% from unit tests) have no test at all.
    - **Suggested fix**: collect coverage in the Linux end-to-end step.
    - **Test that would catch it**: not applicable.

13. **QA-11 `ReleaseArchive` silently skips archive entries that contain a colon**
    - **Severity**: Medium
    - **Category**: defect
    - **Area**: `iTerminal.Infrastructure/Services/RuntimeDependencies/ReleaseArchive.cs`, `iTerminal.Application/Helper/ArchivePaths.cs`
    - **Evidence**: `ArchivePaths.cs:19` refuses any name with `:` on every system; `ReleaseArchive.cs:35` and `:55` continue without a message when `Inside` returns null (the zip and the tar path).
    - **Impact**: a downloaded runtime dependency can be incomplete while the install reports success.
    - **Suggested fix**: fail with the entry name when `Inside` returns null, or allow `:` outside Windows.
    - **Test that would catch it**: none; add an entry `a:b.txt` and an entry `../x`.
    - **unverified**.

14. **QA-15 An exception in a control's idle handler is still discarded without a trace**
    - **Severity**: Medium
    - **Category**: error-handling
    - **Area**: `iConsole/Controls/Control.cs:1049-1063`
    - **Evidence**: `control.OnIdle()` is wrapped in a `catch` with no log. The comment "Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort." appears 68 times in the source.
    - **Impact**: a dialog whose `OnIdle` throws stops updating, and nothing says why. The XAML dialogs do their background hand-over in `OnIdle`.
    - **Suggested fix**: record the exception through the diagnostics service, once per control.
    - **Test that would catch it**: none; a control whose `OnIdle` throws.

15. **QA-9 Three of the four audio sinks are barely tested**
    - **Severity**: Low
    - **Category**: test-gap
    - **Area**: `iTerminal.Application.Media.Audio/Sinks`
    - **Evidence**: line coverage on macOS: `CoreAudioSink.cs` 67%, `WinMmAudioSink.cs` 2%, `AplayAudioSink.cs` 1%, `PulseAudioSink.cs` 1%. The last two are platform code that this run cannot exercise; on Linux on 2026-12-24 they were at 33% and 31%. The assembly is at 27.9% from its own tests.
    - **Impact**: playback regressions are found by users.
    - **Suggested fix**: sink tests against a fake process runner and a fake native layer.
    - **Test that would catch it**: none.

16. **QA-32 The process and language-server launchers are not run by any CI test**
    - **Severity**: Low
    - **Category**: test-gap
    - **Area**: `iTerminal.Application.DevelopmentStudio.Workloads`
    - **Evidence**: `DevelopmentProcessRunner.cs` (45 measured lines) and `LanguageServerLauncher.cs` (41) are at 0% in the unit tests; the end-to-end tests that construct them are `RealTools_*` tests, which CI logs as skipped.
    - **Impact**: a hung child process after cancel, or a launch failure, is not found.
    - **Suggested fix**: a runner test with a child that succeeds, fails, is missing and is cancelled.
    - **Test that would catch it**: none.

17. **QA-58 Some tests fail when the build output is outside the source tree**
    - **Severity**: Low
    - **Category**: test-quality
    - **Area**: `iTerminal.Architecture.Tests`, `iTerminal.Application.Formats.Test`, `iTerminal.Core.Test`, `iConsole.Xaml.Generator.Test`, `iTerminal.Xaml.Test`
    - **Evidence**: with `--artifacts-path` outside the tree, 4 architecture tests, 5 format tests, `Cancellation_IsPassedOn`, 4 generator tests and 6 `PageSchemaTest` cases failed ("iTerminal.slnx was not found above the test assembly", "Test/FileTypes ... was not found above the test output folder"). All passed with the output inside the tree.
    - **Impact**: a developer or an agent who redirects the build output sees failures that are not real.
    - **Suggested fix**: pass the repository root into the tests through an MSBuild property.
    - **Test that would catch it**: the tests themselves.

18. **QA-51 Building the Linux packages failed once in the XZ compressor**
    - **Severity**: Low
    - **Category**: pipeline
    - **Area**: `iTerminal.Packaging.Linux`
    - **Evidence**: run 51517232300: `MSB4018`, `System.ArgumentException: Specified preset is not supported` in `XZOutputStream.Write` of `Packaging.Targets` 0.1.232. No commit since changes the packaging, and the Linux package jobs seen on 2026-12-31 passed.
    - **Impact**: a release can fail for reasons unrelated to the change.
    - **Suggested fix**: if it recurs, pin the `liblzma` the task loads (cause not determined).
    - **Test that would catch it**: not applicable.
    - **unverified** (GitHub no longer returns the run).

19. **QA-54 Three resource entries are out of order, and seven keys used in code do not exist**
    - **Severity**: Low
    - **Category**: localization
    - **Area**: `iTerminal.Application/Localization/Resources`
    - **Evidence**: no `<data>` entry exists for `Hints.WeatherSearchXaml` (`WeatherModel.cs:120`), `Hints.YouTubeXaml` (`YouTubeModel.cs:96`), `Weather.ConfirmRemoveXaml` (`WeatherModel.cs:278`), `Weather.FoundXaml` (`WeatherModel.cs:368`), `Network.NoAddress` (`NetworkDialog.cs:378`), `Progress.CancelFooter` (`TransferProgressModel.cs:46`) or `Field.Name` (`FindFilesDialog.cs:51`), so each shows the English fallback. All six files have `DevelopmentStudio.MenuGoToCoverage`, `HotKey.Hints.Terminal` and `HotKey.Hints.Shell` before a key that sorts earlier, against the ordering rule in `CLAUDE.md`.
    - **Impact**: seven English strings in translated screens; merge conflicts are more likely.
    - **Suggested fix**: add the seven keys at their sorted positions and move the three entries.
    - **Test that would catch it**: none; scan literal `UiText.Get` keys and the order of the `.resx` files.

20. **QA-34 One suppression without a reason**
    - **Severity**: Low
    - **Category**: test-quality
    - **Area**: `iTerminal.Test.Support`
    - **Evidence**: `Helper/MarkableTestModel.cs:30`, `#pragma warning disable CS0067` with no comment. Nothing checks that a new pragma has one.
    - **Impact**: small.
    - **Suggested fix**: add the reason.
    - **Test that would catch it**: none.

## What is in good shape

- All 26 unit test projects that ran pass on macOS, a platform CI does not test.
- `iConsole` is at 91.5% lines and 84.6% branches; `iTerminal.Domain` 90.6%, `iTerminal.Application.Games` 90.4%.
- The architecture tests (18) and `PageSchemaTest` (6) pass.
- All resource files are complete in the six languages.
- The Office editor now changes only the edited text of a Word or slide paragraph, refuses to edit a shared or array formula, and writes beside the file before renaming.
- The F4 editor keeps a file's encoding, byte order mark and line ending, and refuses a save that would lose a character (`EditorModel.cs`).

## Suggested order

1. QA-55 (one line), then QA-35 (decision for the user).
2. QA-56, QA-42.
3. The flaky and machine-dependent tests: QA-50, QA-49.
4. QA-59 and QA-48, then QA-57, QA-46, QA-11, QA-15, QA-52.
5. Coverage: QA-53, QA-32, QA-9. Then QA-58, QA-51, QA-54, QA-34.

## How to reproduce

```bash
# Pipeline
gh run list --limit 100 --json databaseId,workflowName,conclusion,headBranch,headSha,createdAt,updatedAt
gh run view <id> --json jobs
gh api --allow-escape-sequences repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -E "  Failed |Failed!|Timed out"
gh pr list --state merged --limit 14 --json number,headRefName,mergedAt

# Build and coverage, on a clean copy; keep the artifacts inside the copy (QA-58)
git archive HEAD | tar -x -C <scratch>/src && cd <scratch>/src
dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n --artifacts-path <scratch>/src/artifacts > build.log 2>&1
grep -E ": warning " build.log | sed -E 's/^ *[0-9]+>//; s/^[[:space:]]+//' | sort -u > warnings-unique.txt
dotnet test <project>.csproj -c Release --artifacts-path <scratch>/src/artifacts --settings coverage.runsettings \
  --collect:"XPlat Code Coverage" --results-directory <scratch>/results/<project>
```

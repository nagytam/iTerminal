# QA overview

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

This document is the running record of the QA agent (`.claude/agents/qa.md`). Each run appends a section. Solved issues (QA-1, QA-2, QA-14, QA-16) have been removed from the document, and so have QA-3, QA-19, QA-20, QA-21, QA-22, QA-23, QA-25 and QA-26, fixed in #827, QA-18, fixed in #826, QA-5 (the identity probe is gated; 30 of 30 runs of `SystemSamplerTest` pass), QA-6 (fixed in #785: the test waits for the exported file) and QA-8 (the two untested jobs, `ToDoReminderJob` and `CalendarIdentityJob`, have tests; the other files it named are covered by differently named tests, so the name-pairing count is not a measure of gaps) (the voice recorder has no hot key; `VoiceRecorderDialogCommand.Key` is null). Issue IDs (`QA-n`) are unique across the whole document, and older sections are not edited. A later run records the new state of an earlier issue in its own "Status of earlier issues" list.

## Q1 2026-11-21: all (pipeline, coverage, code review)

Scope `all`, chosen because the request named none. Branch `add-sonar-analyzer-qa-agent`, commit `744f5990` (the run started on `52abb3f1`; the next commit only adds SonarAnalyzer and the QA agent), Linux 7.3.0-11, `dotnet 11.0.100`, `gh 2.46.0`. Pipeline history is the last 50 runs of "Build and test" on `main` (2026-11-21 08:37 to 19:55 UTC). Failure patterns also use the 21 older runs back to 2026-11-20 20:41 UTC, which is every run `main` has in GitHub Actions (71 in total; 200 were requested). Coverage was measured with the `XPlat Code Coverage` collector (`coverlet.collector` 10.1.1, `coverage.runsettings`) on six unit test projects on Linux. Not measured: `iTerminal.Test` and `iTerminal.Specifications.Test` coverage (the end-to-end suite was not run; another process on this machine was already running it), `iConsole.Inputs.Windows.Test` and `iConsole.Inputs.Posix.Test` (Windows-only and non-building in the `.slnx`), and the Windows-only code paths. The three newest `main` commits seen by CI (`2c75c4fe`, `df0fc527`, `25ba25f5`) are not in the local clone, so for those the evidence is the CI log and `gh api` commit patches.

### Summary

- Pipeline: of the last 50 "Build and test" runs on `main`, 15 passed, 19 failed and 16 were cancelled (a failure rate of 38% of all runs, 56% of completed runs). The longest red streak is 12 failed runs with no success in between. The 3 newest completed runs are red. "Release builds" has no run on `main` (it runs on closed pull requests; its last 50 runs all passed).
- Largest coverage gap: 153 of 908 `iTerminal.Core` source files have no test that mentions their type (11 987 lines), and `iTerminal.Application.Media.Audio` is covered at 31.2% lines. 605 of 627 BDD scenarios in `iTerminal.Specifications.Test` are skipped as `@ignore` stubs.
- Most serious open defect at the time: directory completion failed intermittently in the end-to-end suite. Removed from this document with the fix in #827. A 12-run red streak on one Windows test showed that failing tests were merged repeatedly (the test is fixed; the process point is now written down in `Documentation/architecture/testing.md`).

### Measurements

Pipeline, workflow "Build and test", branch `main`, 50 runs:

| Workflow | Runs | Pass | Fail | Cancelled | Failure rate (completed) | Median duration (successful runs) |
| --- | --- | --- | --- | --- | --- | --- |
| Build and test | 50 | 15 | 19 | 16 | 55.9% (19 of 34) | 16.7 min, the newest 9 of 18 successes, against 16.9 min for the 9 before (flat) |
| Release builds | 0 on `main` | n/a | n/a | n/a | n/a | not measured (no run on `main`; 50 of 50 pull-request runs passed) |

Fewer than 40 successful runs exist, so the 20-against-20 comparison was done with 9 against 9. The end-to-end step takes 3.5 to 4.5 min on the Linux job and 9 to 10 min on the Windows job (runs 44943515522, 44939633048, 44915127385).

Failure patterns over all 71 runs (24 failed runs; each failed run counted once under its first failing test):

| Pattern | Failed runs | First run | Last run | Class |
| --- | --- | --- | --- | --- |
| `ShowsMemoryAndProcessorUseForEachProcess` (Windows, Core.Test) | 12 | 44891874408 (11-21 09:55) | 44907848614 (13:14) | Test failure, fixed |
| `TabCompletesAFolderTypedInTheCopyDialog` / `...MoveDialog` / `CtrlPageUpGoesToTheParentFolder` (end-to-end, 30 s timeout) | 4 | 44813675241 (11-20 20:41) | 44879680992 (11-21 07:19) | Flaky (timeout) |
| `Draw_LoadsThePictureAndShowsItAsAscii` (NullReferenceException) | 2 | 44915127385 (14:40) | 44925547090 (16:36) | Flaky |
| `ThePaletteFooterAndSixMoreDialogsInGerman_AreGerman("Passwords", ...)` (both OS) | 2 | 44942013183 (19:38) | 44943515522 (19:55) | Test failure, open |
| `F2InTheCsvViewerAsksForAFileNameAndWritesTheRowsOnScreen` | 1 only as first failure (2 runs in all) | 44882901966 (08:01, Linux) | 44905768469 (12:49, Windows) | Flaky |
| `Identity_IsReadOnce_UntilItAnswers` (2 runs, both also in the first pattern) | 0 as first failure (2 runs in all) | 44897329529 (11:04) | 44900935517 (11:49) | Flaky |
| `CtrlShiftDShowsTheFocusedFolderInTheOtherPanel`, `ShrinkingTheTerminalLeavesNothingOffScreen`, `CtrlShiftF8_AnyOtherKeyAfterTheFirstEnter_WithdrawsIt` (end-to-end, Windows, 30 s or 16 s timeout) | 3 (one run each) | 44924437491 (16:24) | 44942013183 (19:38) | Timeout, possibly load |
| `ASlowListingIsNotCachedAsEmpty_ItFillsTheCacheWhenItEnds_AndIsNotStartedTwice` (Windows, Core.Test) | 1 | 44939633048 (19:11) | 44939633048 | Test failure |

No build errors, no infrastructure failures and no job timeouts were found. In every failed run the failing step was the test step. The log text of run 44936425002 and the other runs was read with `gh api repos/{owner}/{repo}/actions/jobs/<id>/logs`, because `gh run view --log-failed` returned no text for 18 of the 24 failed runs (the reason was not determined).

Coverage per project, line and branch rates of the assembly under test, from the Cobertura files (Linux, Release):

| Test project | Assembly measured | Line rate | Branch rate | Tests passed / skipped |
| --- | --- | --- | --- | --- |
| `iConsole.Test` | `iConsole` | 91.5% | 83.5% | 5073 / 0 |
| `iTerminal.Application.Formats.Test` | `iTerminal.Application.Formats` | 87.2% | 75.3% | 576 / 0 |
| `iTerminal.Core.Test` | `iTerminal.Core` | 82.5% | 68.7% | 6346 / 54 (2 tests failed under the collector, 0 in a rerun without it; the names were not captured) |
| `iTerminal.Application.Games.Test` | `iTerminal.Application.Games` | 89.7% | 83.3% | 164 / 0 |
| `iTerminal.Application.Media.Video.Test` | `iTerminal.Application.Media.Video` | 89.5% | 76.7% | 113 / 1 |
| `iTerminal.Application.Media.Speech.Test` | `iTerminal.Application.Media.Speech` | 48.7% | 37.1% | 26 / 1 |
| `iTerminal.Application.Media.Audio.Test` | `iTerminal.Application.Media.Audio` | 31.2% | 27.0% | 38 / 0 |
| `iTerminal.Test` (end-to-end) | all | not measured | not measured | CI: 481 to 483 passed, 1 to 2 skipped of 484 |
| `iTerminal.Specifications.Test` | all | not measured | not measured | CI: 22 passed, 605 skipped of 627 |

Untested source types (no test file with the type's name, and no mention of the name in any test file of the paired project; a proxy, since a type can be covered indirectly):

| Source project | Files | With no test | Lines in them | Folders (count) |
| --- | --- | --- | --- | --- |
| `iConsole` | 512 | 53 | 3 472 | Controls 10, Services 7, Diagnostics 5, Interfaces 5 |
| `iTerminal.Application.Formats` | 66 | 23 | 4 199 | Executables 6, Services 5, IWork 3, Fonts 3 |
| `iTerminal.Core` | 908 | 153 | 11 987 | Commands 67, Services 42, Dialogs 13, Model 11, Tasks 5, Jobs 3 |
| `iTerminal.Application.Games` | 12 | 1 | 683 | `ChessEngine.cs` |
| `iTerminal.Application.Media.Audio` | 13 | 9 | 1 521 | Sinks 4 (`WinMmAudioSink`, `PulseAudioSink`, `AplayAudioSink`, `AudioOutputBackends`) |
| `iTerminal.Application.Media.Speech` | 11 | 3 | 37 | interfaces only |
| `iTerminal.Application.Media.Video` | 18 | 3 | 95 | small types |
| `iConsole.Inputs.Posix` | 3 | 1 | 49 | `Interop/LinuxStdin.cs` |
| `iConsole.Inputs.Windows` | 12 | 3 | 740 | `Data/VKey.cs` (730 lines of constants) |

The biggest `iTerminal.Core` files with no test that names them: `Services/Scanning/Twain/TwainScannerBackend.cs` 660 lines, `Commands/Evidence/EvidenceCommands.cs` 558, `Services/Cloud/GoogleDriveFileSystemService.cs` 531, `AI/AiPanelTools.ArchivesAndFolders.cs` 520, `Services/Recycle/RecycleBinStores.cs` 452, `Services/Cloud/OneDriveFileSystemService.cs` 447, `Tasks/ContentModelFolderTransferTask.cs` 242, `Tasks/FolderCopyPipeline.cs` 191, `Jobs/CalendarIdentityJob.cs` 41, `Jobs/ToDoReminderJob.cs` 40.

Test quality counts (grep): `[Ignore]` 6 (all in `iTerminal.Core.Test`; the reasons are a live Swissquote page and Playwright, a running Ollama, an SSH server, and a 360 MB Playwright download); `Thread.Sleep` in tests 28 (12 in `iConsole.Test`, 12 in `iTerminal.Core.Test`, 2 in `iTerminal.Test`, 2 in `iTerminal.Application.Media.Speech.Test`); `Task.Delay` of 1 s or more 13; `Assert.Inconclusive` 120 (101 in `iTerminal.Core.Test`, 8 in `iTerminal.Test`), which CI reports as skipped. Localization: 3 860 keys in each of the six `AppStrings*.resx` files and 727 in each of the six `Strings*.resx`, all sorted, no missing key, no duplicate.

### Quality issues


1. **QA-4 `Draw_LoadsThePictureAndShowsItAsAscii` throws a NullReferenceException on Windows from time to time**
   - **Severity**: Medium
   - **Category**: flaky-test
   - **Area**: `iTerminal.Core.Test/Dialogs/Video/ImageFileViewerDialogTest.cs`
   - **Evidence**: runs 44915127385 and 44925547090, both Windows, `NullReferenceException` at `DrawUntilLoadedAsync` (`ImageFileViewerDialogTest.cs:41`). The test already carries diagnostic output ("intermittent NullReferenceException seen only on the Windows CI runner", lines 41-52 region); the second failure came after commit `df1be23b` (14:35, "Fix two Windows-only test failures"), so the fix did not stick. The full exception text is in the log of job 136911314693. The test draws on a `MockBuffer`, which the testing rules say to avoid in favour of `ScreenBuffer`.
   - **Impact**: a random red Windows run; the cause may be a real race in the dialog (`dialog.Picture` or `Parent` read before the load ends).
   - **Update (Q4)**: the test now draws on a `ScreenBuffer`, and keeps its diagnostic output. The cause is **not proven**: the CI log of job 136911314693 has expired, and the dialog code read in this run has no null source of its own (`PictureFolder.PicturesBeside` never returns null). A `MockBuffer` is the only thing the failing runs had that other tests do not. Open until the Windows runner has stayed green; the diagnostics print the stack if it recurs.
   - **Suggested fix**: if it recurs, read the stack from the diagnostic output and fix the null source.
   - **Test that would catch it**: the same test, run in a loop.

2. **QA-7 Windows end-to-end tests time out singly under load**
   - **Severity**: Medium
   - **Category**: flaky-test
   - **Area**: `iTerminal.Test`
   - **Evidence**: `CtrlShiftDShowsTheFocusedFolderInTheOtherPanel` (44936425002, 30 s), `ShrinkingTheTerminalLeavesNothingOffScreen` (44924437491, 16 s), `CtrlShiftF8_AnyOtherKeyAfterTheFirstEnter_WithdrawsIt` ("Timed out waiting for 'Enter:continue'", 44942013183, `iTerminal.Test/SecureWipeAndSignaturesTest.cs:53`). Each failed once and passed on the next run. The Windows end-to-end step takes 9 to 10 min against 3.5 to 4.5 min on Linux, and the step limit is 20 min (`.github/workflows/build.yml`, step "Tests (including end-to-end suite)").
   - **Update (Q3)**: `CtrlShiftF8_AnyOtherKeyAfterTheFirstEnter_WithdrawsIt` was not a load timeout but a real race in `SecureWipeDialog`: `UpdateLines` ran on both the key thread and the idle thread, so the idle thread could store stale "armed" lines after a key had withdrawn the arming (the failure screen in job 136961068636 shows the Choosing footer over the Armed body). Fixed by serializing `UpdateLines` and reading `Phase` once. `CtrlShiftDShowsTheFocusedFolderInTheOtherPanel` (job 136951812852) was also a real defect, not load: the right panel showed the left folder's path with only the `..` row. `ContentModelFileSystem.Refresh(forceRefresh: true)`, called by the file-watcher debounce, cancelled every refresh task for the URL, whichever panel owned it. With both panels on one folder, the left panel's watcher cancelled the right panel's listing, and nothing started it again. Fixed by cancelling only the tasks of the panel's own name; `AForcedRefresh_DoesNotCancelTheOtherPanelsListingOfTheSameFolder` fails without the fix. `ShrinkingTheTerminalLeavesNothingOffScreen` (job 136907314107, a test of the sample app in `iConsole.Test`, 60x12 screen with the hint row never drawn) was not reproduced in about 100 local runs, including 8 in parallel. The render code has one lost-update race that fits it: `Control.Render` cleared `HasStateChanged` after `Draw`, so a layout set by the renderer thread (a resize) while the control drew was never painted. `Control.Render` now keeps the flag when another thread invalidated the control during `Draw` (`ControlTest.AnInvalidationFromAnotherThreadDuringDraw_IsKeptForTheNextFrame` fails without it). This is a fix by reasoning, not a verified one; `ScrollView.Render` has the same pattern and is unchanged. Open until a run on the Windows runner stays green.
   - **Impact**: one random red Windows run per few merges; the Windows suite is 2 to 3 times slower than the Linux one.
   - **Suggested fix**: profile the Windows suite (the `profiler` agent) before raising any timeout.
   - **Test that would catch it**: none; these tests are the detectors.

3. **QA-9 `iTerminal.Application.Media.Audio` is 31.2% covered and its sinks have no tests**
   - **Severity**: Medium
   - **Category**: test-gap
   - **Area**: `iTerminal.Application.Media.Audio/Sinks`
   - **Evidence**: coverage 31.2% lines, 27.0% branches; `WinMmAudioSink.cs` (497 lines), `PulseAudioSink.cs` (397), `AplayAudioSink.cs` (303), `Decoders/Mp3AudioDecoder.cs` (127) have no test naming them; on the Windows runner 17 to 19 of the 38 to 40 tests in this project are skipped (run 44943515522: 21 passed, 19 skipped). Commit `25ba25f5` ("Probe audio devices on a background task") changed `AplayAudioSink.cs` and `PulseAudioSink.cs` (`gh api` file list), the two sinks with no test.
   - **Impact**: audio playback regressions are found by users.
   - **Suggested fix**: add sink tests against a fake process runner (the `AplayAudioOutputBackendTest` already does this for the backend) and un-skip the tests that need only a decoder.
   - **Test that would catch it**: none.

4. **QA-10 605 of 627 BDD scenarios are skipped**
    - **Severity**: Medium
    - **Category**: test-gap
    - **Area**: `iTerminal.Specifications.Test`
    - **Evidence**: run 44939633048: "Passed: 22, Skipped: 605, Total: 627". 75 `@ignore` tags in `Features/**/*.feature`; the generated files call `testRunner.SkipScenarioAsync()` when the tag is set (for example `Features/Compare/Compare.CompareFolders.feature.cs:149-152`). `Documentation/architecture/testing.md` describes the tag as the stub marker, so this is by design, but the skipped scenarios show nothing.
    - **Impact**: 96% of the documented behaviour has no executable check; the pass count of the project is not a measure of anything.
    - **Suggested fix**: bind the steps for one feature folder per improvement, starting with `Files` and `Archives`.
    - **Test that would catch it**: the scenarios themselves.

5. **QA-11 `ReleaseArchive` silently skips archive entries that contain a colon, and has no test**
    - **Severity**: Medium
    - **Category**: defect
    - **Area**: `iTerminal.Core/Services/RuntimeDependencies/ReleaseArchive.cs`, `iTerminal.Core/Helper/ArchivePaths.cs`
    - **Evidence**: commit `8cedca9a` (#803) merged three checks into `ArchivePaths.Inside`. It refuses any name with `:` on every OS (`ArchivePaths.cs:18`), and strips leading slashes, so `/etc/x` now lands inside the folder instead of being refused. `ReleaseArchive` calls it at `ReleaseArchive.cs:34` and `:54` and does `continue` on null, with no message, so a file with a colon in a Playwright, Ollama or ffmpeg package is left out and the install reports success. `UpdateService` (`UpdateService.cs:625`) throws instead, which is correct. `iTerminal.Core.Test` has no test that names `ReleaseArchive`; `ArchiveExtractionServiceTest` covers `Inside` through a single entry list, and `UpdateServiceTest.cs:496-503` covers `../escape.txt` only.
    - **Impact**: a downloaded runtime dependency may be incomplete on Linux or macOS without any message; an archive that escaped before is now extracted.
    - **Suggested fix**: allow `:` on non-Windows systems, or make `ReleaseArchive` log and fail when `Inside` returns null.
    - **Test that would catch it**: none; add a `ReleaseArchive` test with an entry `a:b.txt` and an entry `../x`.
    - **unverified** (read, not reproduced).

6. **QA-12 Fix that did not stick: the picture dialog and the Tab completion**
    - **Severity**: Low
    - **Category**: pipeline
    - **Area**: process
    - **Evidence**: `Draw_LoadsThePictureAndShowsItAsAscii` failed again 2 h after commit `df1be23b`, which claimed to fix two Windows-only failures (QA-4); the Tab completion commit `693956d2` adds diagnostics only (QA-3). Recorded here so the next run checks whether each stays green for 10 runs.
    - **Impact**: a fix that only adds diagnostics is counted as a fix.
    - **Suggested fix**: none; track in the next run.
    - **Test that would catch it**: not applicable.

7. **QA-13 No end-to-end scenario for the screen saver**
    - **Severity**: Low
    - **Category**: test-gap
    - **Area**: `iTerminal.Test`, `iTerminal.Core/ScreenSavers`
    - **Evidence**: `grep -rli ScreenSaver iTerminal.Test` finds 0 files; the settings page `iTerminal.Core/Dialogs/SettingsScreenSaverTabPage.cs` (111 lines) has no test that names it.
    - **Impact**: a screen saver that never starts or never stops is not found before release.
    - **Suggested fix**: one end-to-end scenario that sets a one-second timeout, waits for the saver, and presses a key.
    - **Test that would catch it**: none.

### What is in good shape

- `iConsole` is covered at 91.5% lines and 83.5% branches by 5 073 tests that run in about 45 s; `iTerminal.Application.Games` 89.7%, `iTerminal.Application.Media.Video` 89.5%, `iTerminal.Application.Formats` 87.2%.
- Localization: 3 860 `AppStrings` keys and 727 `Strings` keys are identical and sorted in all six languages.
- No `[Ignore]` without a reason (6 of 6 have one), no `__` key written to `Settings` by the code in `iTerminal.Core` and `iConsole` (grep for a `Set`/`Save` call with a `"__` literal found none).
- The 18 one-line empty `catch { }` blocks in `iTerminal.Core` are all best-effort cleanup (`process.Kill`, `Disconnect`, `Dispose`, deleting a pid file); none hides a failure from the user.
- The recent `Program.cs` change (#804) disposes the host, removes the `CancelKeyPress` handler in a `finally`, and has a unit test for the cancelled path (`UpdateCommandLineTest`).
- "Release builds": 50 of 50 pull-request runs passed.

### Suggested order

1. QA-6 and QA-7 (flaky tests in the end-to-end suite erode trust in every run), then QA-4 and QA-5.
2. QA-11 (defect a user can reach).
3. Process: do not merge while the Windows job is red.
4. Coverage gaps: QA-8, QA-9, QA-10, QA-13.
5. QA-12 on the next run.

### Status of earlier issues

None (first run).

### How to reproduce

```bash
# Pipeline
gh run list --branch main --workflow "Build and test" --limit 80 --json databaseId,conclusion,createdAt,startedAt,updatedAt,headSha,displayTitle
gh run view <id> --json jobs
gh api repos/{owner}/{repo}/actions/jobs/<job id>/logs      # when `gh run view <id> --log-failed` is empty
gh run list --workflow "Release builds" --limit 50 --json conclusion,event
gh api repos/{owner}/{repo}/commits/<sha> --jq '.files[].filename'

# Coverage (one project at a time; Linux)
dotnet test <project>/<project>.csproj -c Release --collect:"XPlat Code Coverage" \
  --settings coverage.runsettings --results-directory <scratch>/cov/<project>
# then read <scratch>/cov/<project>/*/coverage.cobertura.xml, per <package>: lines with hits > 0 over all lines

# Test quality counts
grep -rE '^\s*\[Ignore' --include=*.cs <test project>
grep -rE 'Thread\.Sleep' --include=*.cs <test project>
grep -rE 'Assert\.Inconclusive' --include=*.cs <test project>
```

The untested-type pairing was a script: for each `<source>` and `<source>.Test` pair it lists the `.cs` files of the source whose file name has no `<name>Test.cs` or `<name>.cs` in the test project and whose type name is not mentioned in any test file there. The scratch files of this run are not committed.

## Q2 2026-11-21: warnings

Scope `warnings`. Branch `docs/qa-warnings`, from commit `fd0c0d13` on `main`. The build was `dotnet build iTerminal.slnx -c Release --no-incremental` on Linux 7.3.0-11, with the log in the scratchpad (`build.log` and `warnings-unique.txt` in the same folder). This is the first warnings run, so the SonarAnalyzer total of this run is the baseline for later runs. Not measured: the Windows build (warnings from Windows-only code paths in `iConsole.Inputs.Windows` and the Windows branches of the other projects are not covered), the `#pragma` and `SuppressMessage` count (Phase 3 step 6), and the `.editorconfig` severity changes. The build's only error is the known `MSB4057` in `iTerminal.Installer.wixproj` (no `Rebuild` target), not counted as a warning.

### Summary

- The Release build has 1,838 unique warnings. 1,824 (99.3%) come from SonarAnalyzer (`S####`), 5 from the compiler (`CS`), 7 from the .NET and MSTest analyzers (`CA`, `MSTEST`), and 2 have no rule code.
- The 1,827 warnings in the non-test projects are almost all Sonar. The 9 in the test projects are `iTerminal.Core.Test` (8) and `iTerminal.Application.Media.Audio.Test` (1); none of them is from Sonar.
- Most warnings are style rules: `S3358` (nested ternary), `S108` (empty block), `S8949` (cancellation token not passed on), `S927` (parameter name differs from base) and `S1905` (redundant cast). These five codes make up 904 of the 1,824 Sonar warnings.
- The warnings that read as defects are the swallowed-exception rule `S2486` (68) and the compiler warning `CS8604` (1). The disposal rule `S2930` (34) and `CS0108` (1) have since been fixed. They are listed as issues below.
- No `CS8602` (possible null dereference) warning is in the build. The `S2245` (random number) and `S2068` (`password`) hits were read as false positives: the random numbers are in game code, and the `password` hits are property names.

### Measurements

Build warnings by project, unique warnings per project, with the split by analyzer. "Other" is the two entries with no rule code (one NuGet `NU1503`, one entry for the solution and the specification project).

| Project | Unique warnings | Sonar (`S####`) | Compiler (`CS####`) | .NET and MSTest analyzers (`CA`, `MSTEST`) | Other |
| --- | --- | --- | --- | --- | --- |
| `iTerminal.Core` | 1,050 | 1,048 | 2 | 0 | 0 |
| `iConsole` | 579 | 579 | 0 | 0 | 0 |
| `iTerminal.Application.Formats` | 67 | 66 | 1 | 0 | 0 |
| `iTerminal.Application.Games` | 45 | 45 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Audio` | 38 | 38 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Video` | 16 | 16 | 0 | 0 | 0 |
| `iConsole.Inputs.Windows` | 15 | 15 | 0 | 0 | 0 |
| `iConsole.Inputs.Posix` | 9 | 9 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Speech` | 7 | 7 | 0 | 0 | 0 |
| `iTerminal` | 1 | 1 | 0 | 0 | 0 |
| `iTerminal.Core.Test` | 8 | 0 | 2 | 6 | 0 |
| `iTerminal.Application.Media.Audio.Test` | 1 | 0 | 0 | 1 | 0 |
| Solution and `iTerminal.Specifications.Test` | 2 | 0 | 0 | 0 | 2 |
| Total | 1,838 | 1,824 | 5 | 7 | 2 |

Top warning codes (Sonar unless marked):

| Code | Analyzer | Count | Projects | Class |
| --- | --- | --- | --- | --- |
| `S3358` | SonarAnalyzer.CSharp | 347 | not split by project | Low (nested ternary) |
| `S108` | SonarAnalyzer.CSharp | 163 | not split by project | Low (empty block) |
| `S8949` | SonarAnalyzer.CSharp | 153 | not split by project | Low (cancellation token not passed on) |
| `S927` | SonarAnalyzer.CSharp | 127 | not split by project | Low (parameter name differs from base) |
| `S1905` | SonarAnalyzer.CSharp | 114 | not split by project | Low (redundant cast) |
| `S3267` | SonarAnalyzer.CSharp | 70 | not split by project | Low (loop could be LINQ) |
| `S2486` | SonarAnalyzer.CSharp | 68 | `iConsole` (sampled) | High (exception swallowed) |
| `S1075` | SonarAnalyzer.CSharp | 50 | not split by project | Low (hard-coded URI or path) |
| `S2325` | SonarAnalyzer.CSharp | 49 | not split by project | Low (could be static) |
| `S1144` | SonarAnalyzer.CSharp | 45 | not split by project | Low (unused private member) |
| `S2930` | SonarAnalyzer.CSharp | 34 | `iConsole`, `iTerminal.Core` (sampled) | High (not disposed) |
| `S5332` | SonarAnalyzer.CSharp | 28 | not split by project | Medium (plain `http` or `ftp`) |
| `S1172` | SonarAnalyzer.CSharp | 13 | `iConsole` (sampled) | Medium (unused parameter) |
| `S2068`, `S2245` | SonarAnalyzer.CSharp | 5 and 7 | `iTerminal.Core`, `iTerminal.Application.Games` | Low (read: no real secret, game randomness) |
| `CS0108` | compiler | 1 | `iTerminal.Core` | High (member hides base member) |
| `CS8604` | compiler | 1 | `iTerminal.Application.Formats` | High (possible null argument) |
| `CA1416` | .NET analyzer | 2 | test projects | Medium (Unix-only API in tests) |

The 1,824 Sonar warnings are 99.3% of the total. The five largest codes (S3358, S108, S8949, S927, S1905) make up 904 of them.

### Quality issues

1. **QA-15 Exceptions swallowed in the idle loop and elsewhere (S2486, 68 warnings)**
   - **Severity**: Medium
   - **Category**: error-handling
   - **Area**: `iConsole/Controls/Control.cs:949`, `iConsole/Desktops/Desktop.cs:101`, `iConsole/Controls/StatusBar/Date.cs:43`
   - **Evidence**: `Control.cs:949` is `try { control.OnIdle(); } catch { }` with no comment, so any exception thrown by any control's idle handler is discarded. The same pattern appears in `Desktop.cs:101` and `Date.cs:43`. The analyzer reports each as "Handle the exception or explain in a comment why it can be ignored".
   - **Impact**: a control that throws during idle stops working silently, and nothing is logged, so a developer finds it only when the screen does not update.
   - **Suggested fix**: record the exception through the framework's existing diagnostics and keep the loop running; add a comment where swallowing is intended.
   - **Test that would catch it**: none; a unit test with a control whose `OnIdle` throws, asserting that the failure is recorded.
   - **unverified** as to which of the 68 places hide a real failure; only `Control.cs:949` was read, and `Desktop.cs:101` and `Date.cs:43` were taken from the analyzer output.

2. **QA-17 Possible null argument in the PDF signature reader (CS8604)**
   - **Severity**: Low
   - **Category**: defect
   - **Area**: `iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs:119`
   - **Evidence**: the compiler reports a possible null for argument `range` of `Check(...)`, called at `iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs:119` (`found.Add(Check(pdf, keyStart, range, number, configureChain, cancellationToken));`). The loop above the call has a `continue` path (line 116), so the code before the call was read, but the source of `range` was not traced.
   - **Impact**: if a path reaches the call with `range` null, the reader may throw a `NullReferenceException` on a malformed PDF instead of reporting it as unreadable.
   - **Suggested fix**: check `range` for null before the call, or make `Check` reject a null range explicitly; add a test with a malformed signature range.
   - **Test that would catch it**: none; the reader's test set was not read in this run.
   - **unverified** as to whether the null path is reachable.

### What is in good shape

- No `CS8602` (possible dereference of null) warning in the build.
- The test projects have no Sonar warning: the analyzer is not referenced there, as intended.
- The only build error is the known WiX `MSB4057`.
- Of the security-tagged Sonar rules read in this run, the open question is the plain `http` and `ftp` URLs (`S5332`, 28 warnings, for example `iTerminal.Core/Jobs/WeatherJob.cs:81`); the `S2068` (`password`) and `S2245` (game randomness) hits are false positives.

### Suggested order

1. QA-15 (exceptions swallowed in the idle loop; the rest are the same pattern).
2. QA-17 (compiler warning, one-line fix).
3. The style codes (`S3358`, `S108`, `S8949`) only when a file is touched for another reason; they are not worth a dedicated change.
4. The `S5332` URLs need a decision: each `http` URL is either fixed or documented as intentional.

### Status of earlier issues

Not applicable: Q1 did not measure warnings, so none of its issues is re-checked here.

### How to reproduce

```bash
# Build (about 5 minutes); the WiX project is expected to fail with MSB4057
dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n > <scratch>/build.log 2>&1

# Unique warnings, grouped by code
grep -E ": warning " <scratch>/build.log | sed -E 's/^ *[0-9]+>//' | sed -E 's/^\s+//' | sort -u > <scratch>/warnings-unique.txt
grep -oE "warning [A-Z]+[0-9]+" <scratch>/warnings-unique.txt | sort | uniq -c | sort -rn

# Per project
grep -oE "\[[^]]*\.(csproj|slnx|props)\]" <scratch>/warnings-unique.txt | sort | uniq -c | sort -rn
```


## Q3 2026-11-22: all (pipeline, coverage, warnings, code review)

Scope `all`, chosen because the request named none. Branch `docs/qa-all-q3`, cut from `main` at commit `b9b81269`; Linux 7.3.0-11, `dotnet 11.0.100`, `gh 2.46.0`. Pipeline history is the last 50 runs of "Build and test" on `main` (2026-11-21 09:55 to 2026-11-22 04:01 UTC); "Release builds" has no run on `main`. Coverage is the `XPlat Code Coverage` collector (`coverlet.collector` is referenced by the test projects, with `coverage.runsettings`) on the seven unit test projects that build on Linux. The Release build ran on a clean `git archive HEAD` copy in the scratchpad, because a first build in the working tree failed with `MSB4018` ("iConsole.dll is being used by another process": another process was building in the same tree). Code review covered the changes since Q1: the voice recorder (#809), the AI panel tools (#816), the wipe dialog and panel refresh fix (#815) and the Sonar fixes (#812). Not measured: the Windows build and Windows coverage; `iTerminal.Test` and `iTerminal.Specifications.Test` coverage (the end-to-end suite was not run; CI logs were read instead). The working tree held uncommitted edits to other documents made by another process; they are not part of this run.

### Summary

- Pipeline: of the last 50 "Build and test" runs on `main`, 16 passed, 22 failed and 12 were cancelled (failure rate 57.9% of the 38 completed runs, 44% of all). The longest red streak is 12 runs. The 8 runs since Q1 have 3 failures; the head of `main` (`b9b81269`, run 44983162486) is green. Median duration of successful runs rose from 15.8 min (older 8) to 20.7 min (newest 8).
- Largest coverage gap: `iTerminal.Core` is at 82.4% lines and 68.6% branches, but `EvidenceCommands.cs` is at 11% (276 lines) and `TwainScannerBackend.cs` at 0% (235 lines); `iTerminal.Application.Media.Audio` is at 36.1% lines. The Q1 name-pairing count of untested `iTerminal.Core` files grew from 153 to 173, but coverage shows the pairing overstates the gap (see the status of QA-8).
- Build warnings: 1,805 unique (Q2: 1,838), 1,793 of them Sonar. The 34 `S2930` and the `CS0108` of Q2 are gone.
- Most serious defect found: the new voice recorder shares Ctrl+Shift+X with the password manager (QA-18). A recorder that dies while recording is lost without a message (QA-19) is fixed in #827 and no longer listed.

### Measurements

Pipeline, branch `main`, last 50 runs per workflow:

| Workflow | Runs | Pass | Fail | Cancelled | Failure rate (completed) | Median duration of successful runs |
| --- | --- | --- | --- | --- | --- | --- |
| Build and test | 50 | 16 | 22 | 12 | 57.9% (22 of 38) | 20.7 min (newest 8 of 16) against 15.8 min (older 8): +31% |
| Release builds | 0 on `main` | n/a | n/a | n/a | n/a | not measured; the 10 newest runs (all `pull_request`) passed |

Fewer than 40 successful runs exist, so 8 against 8 was compared. The window is one day, so the trend is noisy; the slowest successes (26.0, 26.4, 28.2 min) are all on days with several merges in a row.

Failure patterns (each failed run counted once, under its first failing test; no build error, infrastructure failure or job timeout was found):

| Pattern | Failed runs | First run | Last run | Class |
| --- | --- | --- | --- | --- |
| `ShowsMemoryAndProcessorUseForEachProcess` (Windows, Core.Test), 12 runs in a row | 12 | 44891874408 (11-21 09:55) | 44907848614 (13:14) | Test failure, fixed |
| `Draw_LoadsThePictureAndShowsItAsAscii` (Windows) | 2 | 44915127385 | 44925547090 | Flaky |
| Windows end-to-end timeouts (`CtrlShiftDShowsTheFocusedFolderInTheOtherPanel`, `ShrinkingTheTerminalLeavesNothingOffScreen`) | 2 | 44924437491 | 44936425002 | Timeout, QA-7 |
| `ASlowListingIsNotCachedAsEmpty_...` (Windows, Core.Test) | 1 | 44939633048 | 44939633048 | Test failure |
| `CtrlShiftF8_AnyOtherKeyAfterTheFirstEnter_WithdrawsIt` (Windows) | 1 | 44942013183 | 44942013183 | Test failure, fixed in #815 |
| `ThePaletteFooterAndSixMoreDialogsInGerman_AreGerman("Passwords", ...)`, both OS | 2 | 44943515522 | 44947969087 | Test failure, fixed in #811 (no red run for it since) |
| `EnterOpensATarGzAndF5CopiesOutOfIt` (Windows, 34 s) | 1 | 44948346711 | 44948346711 | Flaky (timeout) |
| `OneHungDisk_DoesNotBlankTheOthers` (Windows, Core.Test) | 1 | 44981366585 (11-22 03:35) | 44981366585 | Flaky |

Counts add to 22. Run 44942013183 is also counted for the German test in Q1; here it is placed under its first failure. The German test was read in the logs of runs 44943515522 and 44947969087 (jobs 136979370778 and 136979371056: "Timed out waiting for the German text.").

Coverage per project, line and branch rate of the assembly under test (Cobertura package, Linux, Release):

| Test project | Assembly | Line rate | Branch rate | Tests passed / skipped | Q1 line rate |
| --- | --- | --- | --- | --- | --- |
| `iConsole.Test` | `iConsole` | 91.4% | 83.5% | 5073 / 0 | 91.5% |
| `iTerminal.Application.Formats.Test` | `iTerminal.Application.Formats` | 87.2% | 75.3% | 576 / 0 | 87.2% |
| `iTerminal.Core.Test` | `iTerminal.Core` | 82.4% | 68.6% | 6374 / 54, 1 failed under the collector (fixed in #827) | 82.5% |
| `iTerminal.Application.Games.Test` | `iTerminal.Application.Games` | 89.7% | 83.3% | 164 / 0 | 89.7% |
| `iTerminal.Application.Media.Video.Test` | `iTerminal.Application.Media.Video` | 89.5% | 76.7% | 113 / 1 | 89.5% |
| `iTerminal.Application.Media.Speech.Test` | `iTerminal.Application.Media.Speech` | 48.7% | 37.1% | 26 / 1 | 48.7% |
| `iTerminal.Application.Media.Audio.Test` | `iTerminal.Application.Media.Audio` | 36.1% | 32.5% | 40 / 0 | 31.2% |
| `iTerminal.Test` (end-to-end) | all | not measured | not measured | CI run 44983162486 (head of `main`): green | not measured |
| `iTerminal.Specifications.Test` | all | not measured | not measured | not re-read | not measured |

`iTerminal.Core` by folder, lowest line rate first (lines in the measured assembly): `Screens` 47% (77), `Jobs` 65% (852), `AI` 66% (1,538), `Commands` 67% (2,842), `Services` 77% (22,472), `Model` 85%, `Documents` 86%, `Tasks` 87%, `Dialogs` 88% (26,602). Selected files: `Commands/Evidence/EvidenceCommands.cs` 11% (276 lines), `Services/Scanning/Twain/TwainScannerBackend.cs` 0% (235), `AI/AiPanelTools.MorePanelOperations.cs` 58% (277), `Dialogs/Voice/VoiceRecorderDialog.cs` 85% (305), `Services/Voice/VoiceRecorderService.cs` 91% (70), `Services/Recycle/RecycleBinStores.cs` 80% (172), `Tasks/ContentModelFolderTransferTask.cs` 98% (113), `Tasks/FolderCopyPipeline.cs` 89% (28), `Services/RuntimeDependencies/ReleaseArchive.cs` 95% (39).

Untested source types by name pairing (no `<Name>Test.cs` and no mention of the type name in any test file of the paired project; a proxy):

| Source project | Files | With no test | Lines in them | Largest folders (count) |
| --- | --- | --- | --- | --- |
| `iConsole` | 512 | 57 | 3,985 | Services 8, Diagnostics 5, Interfaces 5, Controls 4 |
| `iTerminal.Application.Formats` | 66 | 24 | 4,210 | Executables 6, Services 5, IWork 3, Fonts 3 |
| `iTerminal.Core` | 912 | 173 | 13,764 | Commands 73, Services 52, Dialogs 13, Model 12, Tasks 5 |
| `iTerminal.Application.Games` | 12 | 1 | 683 | `ChessEngine.cs` |
| `iTerminal.Application.Media.Audio` | 13 | 8 | 1,532 | Sinks 4 (`WinMmAudioSink` 497 lines, `PulseAudioSink` 403, `AplayAudioSink` 311) |
| `iTerminal.Application.Media.Speech` | 11 | 2 | 34 | interfaces |
| `iTerminal.Application.Media.Video` | 18 | 2 | 92 | small types |
| `iConsole.Inputs.Posix` | 3 | 2 | 76 | `LinuxStdin.cs` |
| `iConsole.Inputs.Windows` | 12 | 2 | 736 | `VKey.cs` (730 lines of constants) |

Test quality counts (grep): `[Ignore]` 6, all in `iTerminal.Core.Test`, each with a reason (live Swissquote page, Ollama, SSH server, a 360 MB Playwright download); `Thread.Sleep` 30 (12 in `iConsole.Test`, 14 in `iTerminal.Core.Test`, 2 in `iTerminal.Test`, 2 in `iTerminal.Application.Media.Speech.Test`); `Assert.Inconclusive` 119 (101 in `iTerminal.Core.Test`). Skips are by platform: on the Windows runner 19 of 40 `iTerminal.Application.Media.Audio.Test` tests are skipped (job 137083178496).

Build warnings, Release, `dotnet build iTerminal.slnx -c Release --no-incremental`, unique lines (the only errors are the known WiX `MSB4057`):

| Project | Unique warnings | Sonar (`S####`) | Compiler (`CS####`) | .NET and MSTest analyzers | Other |
| --- | --- | --- | --- | --- | --- |
| `iTerminal.Core` | 1,020 | 1,019 | 1 | 0 | 0 |
| `iConsole` | 577 | 577 | 0 | 0 | 0 |
| `iTerminal.Application.Formats` | 67 | 66 | 1 | 0 | 0 |
| `iTerminal.Application.Games` | 45 | 45 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Audio` | 38 | 38 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Video` | 16 | 16 | 0 | 0 | 0 |
| `iConsole.Inputs.Windows` | 15 | 15 | 0 | 0 | 0 |
| `iConsole.Inputs.Posix` | 9 | 9 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Speech` | 7 | 7 | 0 | 0 | 0 |
| `iTerminal` | 1 | 1 | 0 | 0 | 0 |
| `iTerminal.Core.Test` | 8 | 0 | 2 | 6 | 0 |
| `iTerminal.Application.Media.Audio.Test` | 1 | 0 | 0 | 1 | 0 |
| Installer (`NU1503`) | 1 | 0 | 0 | 0 | 1 |
| Total | 1,805 | 1,793 | 4 | 7 | 1 |

Test projects have no `S####` warning, as intended. Against Q2 (1,838 total, 1,824 Sonar): minus 34 `S2930` and the `CS0108` (fixed in #812), plus a few new Sonar hits in the new code; the net is minus 33 (Sonar minus 31).

Top warning codes:

| Code | Analyzer | Count | Projects | Class |
| --- | --- | --- | --- | --- |
| `S3358` | Sonar | 348 | not split | Low (nested ternary) |
| `S108` | Sonar | 163 | not split | Low (empty block) |
| `S8949` | Sonar | 153 | not split | Low (cancellation token not passed on) |
| `S927` | Sonar | 127 | not split | Low (parameter name differs from base) |
| `S1905` | Sonar | 114 | not split | Low (redundant cast) |
| `S3267` | Sonar | 70 | not split | Low |
| `S2486` | Sonar | 68 | 6 | High (exception swallowed; QA-15) |
| `S2325` | Sonar | 51 | not split | Low (could be static) |
| `S1075` | Sonar | 50 | not split | Low (hard-coded URI or path) |
| `S9422`, `S6966` | Sonar | 40 each | 5 and 4 | Low |
| `S5332` | Sonar | 28 | 3 | Medium (plain `http` or `ftp`) |
| `S1172` | Sonar | 13 | 4 | Medium (unused parameter) |
| `CS8604` | compiler | 1 | `iTerminal.Application.Formats` | High (possible null argument; QA-17) |
| `CS9107` | compiler | 1 | `iTerminal.Core` | Low (`EditTextFileDialogCommand.cs:21`, a captured parameter also passed to the base) |
| `CS0067` | compiler | 2 | `iTerminal.Core.Test` | Low (`SystemSamplerFakes.cs:137,139`, unused events in a fake) |
| `MSTEST0044` | MSTest analyzers | 5 | `iTerminal.Core.Test` | Low (`DataTestMethod` is obsolete) |
| `CA1416` | .NET analyzers | 2 | 2 test projects | Medium (Unix-only API in tests) |

Suppressions: 7 `#pragma warning disable` (all in test code; 5 carry a reason, 2 have none: `iTerminal.Core.Test/Dialogs/NetworkBrowserDialogTest.cs:351` for `CS0162` and `iTerminal.Core.Test/Helper/MarkableTestModel.cs:30` for `CS0067`); 0 `[SuppressMessage]`; one `NoWarn` (`NETSDK1206` in `Directory.Build.props:6`); `.editorconfig` sets 4 diagnostic severities (naming rules to suggestion, `IDE1006` to none). The two reasonless pragmas are Low (an unreachable `yield break` that makes the method an iterator, and an interface event a fake never raises); they are counted under QA-27.

### Quality issues

1. **QA-24 Median run time of "Build and test" grew by a third**
   - **Severity**: Low
   - **Category**: pipeline
   - **Area**: `.github/workflows` (Build and test)
   - **Evidence**: median of the successful runs, newest 8 against the 8 before: 20.7 min against 15.8 min; the successes of 26.0, 26.4 and 28.2 min are runs 44979642086, 44950987713 and 44931138996. The Windows end-to-end step is the largest part (9 min 16 s in run 44947969087).
   - **Impact**: slower feedback; only 16 successful runs exist, so the trend may be noise.
   - **Suggested fix**: none until the next run confirms it; then compare the Windows job times step by step (`gh run view <id> --json jobs`).
   - **Test that would catch it**: not applicable.



2. **QA-27 Two suppressions without a reason, and obsolete `DataTestMethod` use**
    - **Severity**: Low
    - **Category**: test-quality
    - **Area**: `iTerminal.Core.Test`
    - **Evidence**: `NetworkBrowserDialogTest.cs:351` (`#pragma warning disable CS0162`) and `MarkableTestModel.cs:30` (`#pragma warning disable CS0067`) carry no reason; five `MSTEST0044` warnings (`DataTestMethod`) in `WatchAlarmTest.cs:30`, `WatchStopwatchTest.cs:49`, `WatchTimerTest.cs:10,24` and `NetworkManagerDialogTest.cs:67`; two `CS0067` in `SystemSamplerFakes.cs:137,139` that have no pragma.
    - **Impact**: noise in the test build; a reader cannot tell whether the suppression is still needed.
    - **Suggested fix**: add one-line reasons, replace `DataTestMethod` with `TestMethod`, and declare the fake's events with `#pragma ... // reason` or an empty accessor.
    - **Test that would catch it**: not applicable.

### Code review notes (no issue raised)

- `VoiceRecorderService` releases the microphone under a lock on every path (`Start` after `Dispose`, a second `Start`, `Discard`), and the dialog reads a snapshot under a lock so no key handler waits for the device; the dialog is removed from the tree by `Close()` (`VoiceRecorderDialog.cs`). Coverage of both is 85% and 91%.
- `SecureWipeDialog` (#815): `UpdateLines` is serialized with `_linesLock` and reads the phase once; `ContentModelFileSystem.Refresh` now cancels only the panel's own tasks (`ContentModelFileSystem.cs:221`), with a test in `ContentModelFileSystemTest`.
- `GoToPath` in the AI tools cannot carry a credential: `Url` parses only `user@host` (`iConsole/Data/Url.cs:30-42`), no password.
- `Control.cs:949` and `Desktop.cs:101` still hold the empty `catch` (QA-15).

### What is in good shape

- `iConsole` 91.4% lines and 83.5% branches over 5,073 tests in about 40 s; `iTerminal.Application.Games` 89.7%, `iTerminal.Application.Media.Video` 89.5%, `iTerminal.Application.Formats` 87.2%.
- Files that Q1 listed as untested are in fact well covered: `ContentModelFolderTransferTask` 98%, `ReleaseArchive` 95%, `FolderCopyPipeline` 89%, `RecycleBinStores` 80%.
- Build warnings fell by 33 since Q2: the disposal rule `S2930` (34) and `CS0108` are at zero. No `CS8602` and no `S####` in a test project.
- Head of `main` is green; no build error, infrastructure failure or job timeout in 50 runs. No `[Ignore]` without a reason.
- The new voice recorder service and dialog have unit tests that cover the start, stop, discard, transcription and missing-model paths.

### Suggested order

1. QA-24 (re-check on the next run).
2. Coverage: QA-9, QA-10, QA-13 from Q1.
3. QA-11, QA-15, QA-17 from Q1/Q2, then QA-27.

### Status of earlier issues

- **QA-4** (`Draw_LoadsThePictureAndShowsItAsAscii`): last failure run 44925547090; no failure in the 30 runs since. The test now uses a `ScreenBuffer` (Q4); the cause is not proven. Open, watch.
- **QA-7**: `CtrlShiftF8_...` and `CtrlShiftDShowsTheFocusedFolderInTheOtherPanel` were real defects, fixed in #815 and #827; the archive-listing timeout is fixed in #827; `ShrinkingTheTerminalLeavesNothingOffScreen` has a render lost-update fix by reasoning (Q4), not reproduced. Open.
- **QA-9** (audio coverage): 36.1% lines (Q1: 31.2%), 40 passed and 0 skipped on Linux; on Windows 19 of 40 are skipped. Open.
- **QA-10** (605 of 627 BDD scenarios skipped): not re-measured.
- **QA-11** (`ReleaseArchive` and a colon in an entry name): code unchanged (`ArchivePaths.cs:18` refuses `:` on every OS; `ReleaseArchive.cs:34` continues on null). The file is 95% covered, but no test with a colon entry was found by name. Open, unverified.
- **QA-12** (fixes that did not stick): the Tab completion and the picture dialog did not fail again in the window. Open, watch.
- **QA-13** (screen saver, no end-to-end scenario): still no match in `iTerminal.Test`; unit tests exist (`ScreenSaverSettingsTest.cs`, `ScreenSaverEffectsTest.cs`, `ScreenSaverOverlayTest.cs`). Open.
- **QA-15** (S2486): 68 warnings, unchanged; `Control.cs:949` and `Desktop.cs:101` unchanged. Open.
- **QA-17** (`CS8604` in `PdfSignatureReader.cs:119`): still reported. Open.
- Q2 items `S2930` (34) and `CS0108`: fixed in #812, zero in this build.

### How to reproduce

```bash
# Pipeline
gh run list --branch main --workflow "Build and test" --limit 50 --json databaseId,conclusion,createdAt,startedAt,updatedAt,headSha,displayTitle,event
gh run list --branch main --workflow "Release builds" --limit 50 --json databaseId,conclusion,createdAt,event
gh run view <id> --json jobs --jq '.jobs[]|{name,conclusion,id:.databaseId,steps:[.steps[]|select(.conclusion=="failure")|.name]}'
gh api repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -E "Failed |Error Message|Timed out"

# Build warnings, on a clean copy so no other build locks the obj folders (about 1 minute with a warm server)
git archive HEAD | tar -x -C <scratch>/src && cd <scratch>/src
dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n > <scratch>/build.log 2>&1
grep -E ": warning " <scratch>/build.log | sed -E 's/^ *[0-9]+>//; s/^\s+//' | sort -u > <scratch>/warnings-unique.txt

# Coverage, one test project at a time (Linux), then read the package with the assembly's name in coverage.cobertura.xml
dotnet test <project>/<project>.csproj -c Release --no-build --collect:"XPlat Code Coverage" \
  --settings coverage.runsettings --results-directory <scratch>/cov/<project>

# Quality counts
grep -rE '^\s*\[Ignore' --include=*.cs <test project>
grep -r 'Thread\.Sleep' --include=*.cs <test project>
grep -rn 'pragma warning disable' --include=*.cs .
```


## Q4 2026-11-29: all (pipeline, coverage, warnings, code review)

Scope `all`, chosen because the request named none. Branch `docs/qa-all-q4`, cut from `main` at commit `6e467c64`; Linux 7.3.0-11, `dotnet 11.0.100`, `gh 2.46.0`. Pipeline history is what `gh run list --branch main --limit 50` returned for "Build and test": 15 runs, from 2026-11-28 08:09 to 2026-11-29 06:52 UTC (older runs were not returned, so the window is one day, not 30). "Release builds" has no run on `main`; its 10 newest runs are `pull_request` events. Coverage is the `XPlat Code Coverage` collector (`coverlet.collector` plus `coverage.runsettings`) on the ten unit test projects that build on Linux, run `--no-build` on a Release build of a clean `git archive HEAD` copy in the scratchpad. The warnings are from the same copy (`--no-incremental`). Code review covered the Development studio changes of the last day (#883 to #897) and the localization keys. Not measured: Windows build and coverage; `iTerminal.Test` and `iTerminal.Specifications.Test` coverage (the end-to-end suite was not run; CI logs were read); the BDD skip count (QA-10). `gh run list` rejects the `attempt` field in this `gh` version, so re-runs were not counted; no run in the window shows more than one job set.

### Summary

- Pipeline: of 15 "Build and test" runs on `main`, 7 passed and 8 failed (53.3%). The longest red streak is 6 runs (run 46177474346 at 18:44 to run 46188486189 at 20:50 on 11-28, about 11.7 h until the green run 46233318674 on 11-29 06:24). Six pull requests were merged while their own "Build and test" run was red (QA-28). The head of `main` (`6e467c64`, run 46235440235) is green.
- Largest coverage gap: the Development studio (54 source files, one 3,639-line dialog) has no end-to-end scenario and 79.7% line coverage; `DevelopmentProcessRunner.cs` (45 lines) and `LanguageServerLauncher.cs` (41) are at 0%, `NuGetPackageService.cs` (80) at 1%. `iTerminal.Core` is at 82.1% lines and 68.2% branches; `iTerminal.Application.Media.Audio` at 36.7%.
- Build warnings: 54 unique (Q3: 1,805), 52 of them Sonar, all in `iTerminal.Core` (8) and `iTerminal.Application.DevelopmentStudio` (44). The drop comes from the fix series #840 to #842; the count of `#pragma warning disable` rose from 7 to 178 in the same period, 176 of them with a reason.
- Most serious defect found: a localization key was renamed in code but not in the six `.resx` files (QA-30), so the message falls back to English in every language. The second is a cancelled background build reported as failed (QA-31, unverified).

### Measurements

Pipeline, branch `main`:

| Workflow | Runs | Pass | Fail | Failure rate | Median duration of successful runs |
| --- | --- | --- | --- | --- | --- |
| Build and test | 15 | 7 | 8 | 53.3% | 16.7 min (7 successes, 14.3 to 22.7 min); fewer than 40 successes, so no trend was computed |
| Release builds | 0 on `main` | n/a | n/a | n/a | not measured; of the 10 newest `pull_request` runs, 9 passed and 1 was still running |

Failure patterns (all failures are in the Windows job "Build and full suite (Windows)", step "Test (including end-to-end suite)"; the Linux job passed in every run; no build error, infrastructure failure or timeout):

| Pattern | Failed runs | First run | Last run | Class |
| --- | --- | --- | --- | --- |
| `DotnetSdkTest.Find_NamesTheSdkByHostAndVersion_OrTheFirstOfTheHostWhenNoVersionIsGiven`: `NullReferenceException` at `DotnetSdkTest.cs:66`, 1 to 2 ms | 6 | 46177474346 (11-28 18:44) | 46188486189 (20:50) | Test failure, fixed in #897 |
| `SystemSamplerTest.SeveralHungProbes_FinishThePassWithinOneBudget`: `Assert.IsTrue(clock.ElapsedMilliseconds < 800)`, took 967 ms and 1 s | 2 | 46142368258 (11:58) | 46146400035 (12:47) | Flaky (wall-clock budget), QA-29 |

Counts add to 8. Failing test names and messages were read from job logs 141113657721, 141106658549, 141099572801, 141095563547, 141088195732, 141080586851 (DotnetSdk) and 140983303510, 140970921792 (sampler).

Coverage per project, line and branch rate of the assembly under test (Cobertura package, Linux, Release):

| Test project | Assembly | Line rate | Branch rate | Tests passed / skipped | Q3 line rate |
| --- | --- | --- | --- | --- | --- |
| `iConsole.Test` | `iConsole` | 91.8% | 84.0% | 5035 / 0 | 91.4% |
| `iTerminal.Application.Formats.Test` | `iTerminal.Application.Formats` | 87.2% | 75.5% | 598 / 0 | 87.2% |
| `iTerminal.Core.Test` | `iTerminal.Core` | 82.1% | 68.2% | 6112 / 51 | 82.4% |
| `iTerminal.Presentation.Widgets.Test` | `iTerminal.Presentation.Widgets` | 81.9% | 69.4% | 513 / 3 | not measured |
| `iTerminal.Application.DevelopmentStudio.Test` | `iTerminal.Application.DevelopmentStudio` | 79.7% | 64.3% | 222 / 0 | not measured |
| `iTerminal.Security.Test` | `iTerminal.Security` | 71.0% | 65.8% | 71 / 0 | not measured |
| `iTerminal.Application.Games.Test` | `iTerminal.Application.Games` | 89.7% | 83.2% | 164 / 0 | 89.7% |
| `iTerminal.Application.Media.Video.Test` | `iTerminal.Application.Media.Video` | 89.0% | 77.1% | 113 / 1 | 89.5% |
| `iTerminal.Application.Media.Speech.Test` | `iTerminal.Application.Media.Speech` | 48.9% | 37.7% | 26 / 1 | 48.7% |
| `iTerminal.Application.Media.Audio.Test` | `iTerminal.Application.Media.Audio` | 36.7% | 32.7% | 40 / 0 | 36.1% |
| `iConsole.Inputs.Posix.Test`, `iConsole.Inputs.Windows.Test` | n/a | not measured | not measured | the projects have no `coverlet.collector` reference | not measured |
| `iTerminal.Test` (end-to-end) | all | not measured | not measured | CI run 46235440235 (head of `main`): green | not measured |

The test counts of `iTerminal.Core.Test` and `iConsole.Test` fell (6,374 to 6,112 passed; 5,073 to 5,035) because the widget and Development studio tests moved to their own projects (for example `SolutionViewerDialogTest.cs` and `MapDialogTest.cs` are removed from `iTerminal.Core.Test`; `[TestMethod]` count in `iTerminal.Core.Test`: 5,637 at `b9b81269`, 5,467 now). Widgets and the studio were not in the Q3 table.

Lowest folders of `iTerminal.Core` (line rate, lines): `Screens` 47% (77), `AI` 66% (1,558), `Commands` 70% (2,825), `Jobs` 71% (658), `Services` 76% (22,624). Largest files by missed lines: `GoogleDriveFileSystemService.cs` 3% (271 lines), `TwainScannerBackend.cs` 3% (235), `OneDriveFileSystemService.cs` 3% (203), `SshFileSystemService.cs` 3% (196), `IPhoneFileSystemService.cs` 6% (199), `AiPanelTools.cs` 68% (509). `iTerminal.Application.DevelopmentStudio` by folder: `Application` 0% (13), `Services` 76% (1,264), `Dialogs` 81% (3,312), `Model` 100% (96); by file: `DevelopmentStudioDialog.cs` 75% (2,050 lines, 514 missed), `NuGetPackageService.cs` 1% (80), `DebugSession.cs` 71% (180), `DevelopmentProcessRunner.cs` 0% (45), `LanguageServerLauncher.cs` 0% (41).

Untested source types by name pairing (no test file named after the type and no mention of the type name in the paired test project or in `iTerminal.Test`; a proxy that overstates the gap, see the coverage above):

| Source project | Files | With no test | Lines in them | Largest folders (count) |
| --- | --- | --- | --- | --- |
| `iConsole` | 507 | 57 | 3,938 | Services 7, Diagnostics 5, Commands 4, Controls 4 |
| `iTerminal.Application.Formats` | 67 | 24 | 4,205 | Executables 6, Services 5, IWork 3, Fonts 3 |
| `iTerminal.Core` | 898 | 173 | 13,614 | Commands 67, Services 52, Model 14, Dialogs 11 |
| `iTerminal.Application.Games` | 11 | 1 | 690 | `ChessEngine.cs` |
| `iTerminal.Application.DevelopmentStudio` | 53 | 17 | 1,026 | Model 5, Services 5, Dialogs 4 (`LspClient.cs` 200, `NuGetPackageService.cs` 163, `StudioPanel.cs` 117) |
| `iTerminal.Presentation.Widgets` | 67 | 13 | 315 | Commands 5, Services 5 (models and menu indicators) |
| `iTerminal.Security` | 6 | 2 | 155 | `Signing/SignatureParser.cs` 106, `SignatureTypes.cs` 49 |
| `iTerminal.Application.Media.Audio` | 12 | 8 | 1,535 | Sinks 4 (`WinMmAudioSink` 499, `PulseAudioSink` 398, `AplayAudioSink` 316) |
| `iTerminal.Application.Media.Video` | 17 | 2 | 104 | `BitmapStillDecoder.cs`, `StillFrame.cs` |
| `iTerminal.Application.Media.Speech` | 10 | 0 | 0 | none |

End-to-end coverage: `iTerminal.Test` holds 363 `[TestMethod]` in about 60 files. Features documented in `Documentation/architecture/*.md` with no match in `iTerminal.Test` (grep by feature name): the **Development studio** (`DevelopmentStudioDialog`, F3 on a `.sln`; the host only registers it in `TerminalApp.cs:206` and stubs the language servers in `SandboxServices.cs:25`), the **screen saver** (QA-13, 0 matches), MTP drives (0) and the TWAIN scanner (0).

Test quality counts: `pragma` and `[Ignore]` counts were not repeated for the test projects beyond the suppressions below; `DevelopmentStudio.Test` uses `WaitUntilOpenAsync` polling helpers rather than fixed sleeps (not counted).

Build warnings, Release, `dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n`, unique lines (the only error is the known WiX `MSB4057`, 1 error):

| Project | Unique warnings | Sonar (`S####`) | Compiler (`CS####`) | .NET and MSTest analyzers | Other |
| --- | --- | --- | --- | --- | --- |
| `iTerminal.Application.DevelopmentStudio` | 44 | 44 | 0 | 0 | 0 |
| `iTerminal.Core` | 8 | 8 | 0 | 0 | 0 |
| `iTerminal.Application.DevelopmentStudio.Test` | 1 | 0 | 1 | 0 | 0 |
| Installer (`NU1503`) | 1 | 0 | 0 | 0 | 1 |
| Every other project | 0 | 0 | 0 | 0 | 0 |
| Total | 54 | 52 | 1 | 0 | 1 |

Against Q3 (1,805 total, 1,793 Sonar) the total fell by 1,751. The 1,000-warning Q3 projects `iTerminal.Core` and `iConsole` are now at 8 and 0. `S2486` (68 in Q3), `CS8604` (QA-17) and the five `MSTEST0044` are at zero. The 44 in `iTerminal.Application.DevelopmentStudio` are in the newest project. Test projects have no `S####` warning, as intended.

Top warning codes:

| Code | Analyzer | Count | Projects | Class |
| --- | --- | --- | --- | --- |
| `S8949` | Sonar | 23 | 2 | Low (cancellation token not passed on; 17 in `DevelopmentStudioDialog*.cs`, 3 in `SdkManagerDialog.cs`, 5 in cloud services) |
| `S3358` | Sonar | 8 | 2 | Low (nested ternary) |
| `S3604` | Sonar | 4 | 1 | Low (redundant member initializer) |
| `S4487`, `S2325`, `S3878` | Sonar | 3 each | 1 | Low to Medium (`S4487` unread private field: `LspClient.cs:27`, `SdkManagerDialog.cs:54`, `DevelopmentStudioDialog.AutoBuild.cs:40`) |
| `S2930` | Sonar | 2 | 1 | Medium (`CancellationTokenSource` not disposed: `NuGetManagerDialog.cs:106`, `SdkManagerDialog.cs:59`; QA-33) |
| `S3267` | Sonar | 2 | 2 | Low |
| `CS8602` | compiler | 1 | `iTerminal.Application.DevelopmentStudio.Test` | Medium (`DevelopmentToolchainsTest.cs:136`, possible null dereference in a test) |
| `S2365`, `S9422`, `S3220`, `S3871` | Sonar | 1 each | 1 | Low |

Suppressions: 178 `#pragma warning disable` (Q3: 7): `iTerminal.Core` 82, `iTerminal.Presentation.Widgets` 32, `iConsole` 23, `iTerminal.Application.Games` 13, `iTerminal.Application.Formats` 7, the test projects 7, the rest 14. By code: `S1075` 35 (hard-coded URI), `S5332` 28 (plain `http` or `ftp`), `S101` 17, `S4036` 10 (tool found by PATH), `S2245` 7 (all in games and `DiskProbes.cs:125`, "seeded for repeatable play"), `S2068` 5 ("not a credential"). 176 carry a reason on the line or the line above; 2 do not (`iTerminal.Core.Test/Dialogs/NetworkBrowserDialogTest.cs:351`, `iTerminal.Core.Test/Helper/MarkableTestModel.cs:30`, the same two as Q3, QA-27). 0 `[SuppressMessage]`; one `NoWarn` (`NETSDK1206`, `Directory.Build.props:6`); `.editorconfig` has 1 `dotnet_diagnostic` line. The reasons for `S2068` and `S5332` were read in the list; the `S5332` ones were not checked one by one against the code.

### Quality issues

1. **QA-28 Six pull requests merged into `main` with a red "Build and test" run**
   - **Severity**: High
   - **Category**: pipeline
   - **Area**: `.github/workflows/build.yml`, repository settings
   - **Evidence**: runs on `main` 46177474346, 46180326065, 46182681756, 46183677436, 46186237572, 46188486189 (11-28 18:44 to 20:50) all failed in the Windows job on the same test, `DotnetSdkTest.Find_NamesTheSdkByHostAndVersion_OrTheFirstOfTheHostWhenNoVersionIsGiven` (`NullReferenceException`, `DotnetSdkTest.cs:66`). The test came in with #890 (`8a274aa9`); the test took the host path as "dotnet" while an SDK's `HostPath` is `dotnet.exe` on Windows (commit message of #897). The pull-request runs of the next five branches also failed before they were merged: 46180143013 (`feature/devstudio-background-indicators`), 46182661266 (`fix/screen-saver-keys`), 46183642012 (`docs/research-surveys-and-design-merge`, a documentation-only change), 46185947412 (`fix/environment-editor-long-values`), 46188465934 (`fix/devstudio-sdk-discovery`); the first, #890, ran as 46177453672 and also failed. `gh api repos/{owner}/{repo}/branches/main/protection` returns 404 "Branch not protected". The fix (#897, `19e27862`) changed the test file and landed 11.7 h after the first red run.
   - **Impact**: `main` was red for 6 merges; every pull request in that period showed a red check that was unrelated to its change, so a real failure could not be told from it, and the Windows end-to-end job was not a gate.
   - **Suggested fix**: a decision for the user: require both jobs of "Build and test" as a branch-protection check on `main` (the setting was read through the API, not changed). Until then, `/fix-main` should be started at the first red `main` run, before the next merge.
   - **Test that would catch it**: `DotnetSdkTest` caught it, on Windows only; the gate is what was missing.

2. **QA-30 A renamed localization key breaks the translation of one settings message**
   - **Severity**: Medium
   - **Category**: localization
   - **Area**: `iTerminal.Core/Dialogs/SystemSettingsDialog.cs`
   - **Evidence**: `SystemSettingsDialog.cs:222` calls `UiText.Get("SysSettings.EnvUnsupported", ...)`. The six `AppStrings*.resx` files define `SysSet.EnvUnsupported` (for example `AppStrings.resx:10924`, `AppStrings.de.resx:10782`) and no `SysSettings.EnvUnsupported`. `git show 08af62ca` (#840) shows the line changed from `"SysSet.EnvUnsupported"` to `"SysSettings.EnvUnsupported"`. A scan of every literal `UiText.Get("key", ...)` in `iConsole`, `iTerminal.Core`, `iTerminal.Presentation.Widgets` and `iTerminal.Application.DevelopmentStudio` against the neutral `.resx` files found this as the only missing key (the other four hits end in a dot and are prefixes built at run time). `grep EnvUnsupported iTerminal.Core.Test iTerminal.Test` finds no test.
   - **Impact**: "Environment variables cannot be changed on this system." is shown in English in German, French, Spanish, Italian and Hungarian. The German, French, Spanish and Hungarian translations exist and are unused.
   - **Suggested fix**: restore the key `SysSet.EnvUnsupported` in `SystemSettingsDialog.cs:222`. Add a test that reads every literal `UiText.Get` key in the source and asserts it is in the neutral resource file.
   - **Test that would catch it**: none; add the key-scan test to `iTerminal.Core.Test/Localization`.

3. **QA-31 A cancelled background build is reported as a failed build**
   - **Severity**: Medium
   - **Category**: defect
   - **Area**: `iTerminal.Application.DevelopmentStudio/Dialogs/DevelopmentStudioDialog.AutoBuild.cs`
   - **Evidence**: `DevelopmentProcessRunner.RunAsync` returns `-1` when its token is cancelled (`DevelopmentProcessRunner.cs`, the `catch (OperationCanceledException)` that returns -1). `BackgroundBuildAndTestAsync` counts `exitCode != 0` as a build failure (`AutoBuild.cs:200`) and, if the cancelled build was the last target, reaches `if (buildFailures > 0)` (line 207) without a `token.ThrowIfCancellationRequested()` in between; it then sets `Build = Failed`, `Discover` and `Tests` to skipped and the status "Background build failed for N item(s)." in red. A pause (`PauseBackground`, line 100) or a newer run (`StartBackgroundBuildAndTest`, line 138) had just set the paused state, or is about to set its own, and the comment at line 253 says a cancelled run leaves the phase to whoever cancelled it. Also `_activities` is a `volatile` field updated by read-modify-write in `SetActivities` (line 420) from the UI thread (`PauseBackground`) and the worker with no lock. **unverified**: not reproduced; the test `AForcedBuildPausesTheBackgroundAndItStartsAgainAfterIt` (`DevelopmentStudioDialogTest.cs:1329`) uses the fake runner, which finishes at once and so never takes this path, and `DevelopmentProcessRunner` itself has 0% coverage.
   - **Impact**: pressing a forced build (B) while the background build runs can leave the menu row showing "Build" as failed and a red "Background build failed" message for a build that was only cancelled, until the next run.
   - **Suggested fix**: after each `RunAsync` call, `token.ThrowIfCancellationRequested()` before counting the exit code; make `SetActivities` take `_stateLock`.
   - **Test that would catch it**: none; add a test with a fake runner that blocks until its token is cancelled, then asserts `Activities.Build` is `Paused` and no error status is set.

4. **QA-32 The Development studio has no end-to-end scenario, and its process and server launchers are untested**
   - **Severity**: Medium
   - **Category**: test-gap
   - **Area**: `iTerminal.Application.DevelopmentStudio`, `iTerminal.Test`
   - **Evidence**: no file in `iTerminal.Test` opens the studio (`grep -rli "Studio" iTerminal.Test --include=*Test.cs` returns none); `CLAUDE.md` says to test a new hot key in the real app, and the studio added F12 and Ctrl+F/B/G/E/T menu keys (`DevelopmentStudioDialog.cs:625-641`, #885) that are tested only through the dialog harness in `DevelopmentStudio.Test`. Coverage (this run): `DevelopmentStudio` 79.7% lines, `DevelopmentProcessRunner.cs` 0% (45 lines; it starts every build, run and test process, kills the tree on cancel and has a 2 s drain), `LanguageServerLauncher.cs` 0% (41), `NuGetPackageService.cs` 1% (80), `DevelopmentStudioDialog.cs` 75% with 514 missed lines.
   - **Impact**: a hot key swallowed by an outer control (the main window's Ctrl+F, Ctrl+B or Ctrl+T) or a process-handling regression (a hung child after cancel) would pass all the unit tests.
   - **Suggested fix**: one `DevelopmentStudioTest` in `iTerminal.Test` that opens a `.sln` in the sandbox with F3, presses F12 and Ctrl+B, and closes with Ctrl+W; one `DevelopmentProcessRunnerTest` that runs a short child, a failing child, a missing file and a cancelled child.
   - **Test that would catch it**: none; the two tests above.

5. **QA-29 `SeveralHungProbes_FinishThePassWithinOneBudget` asserts a wall-clock time and failed twice on Windows**
   - **Severity**: Medium
   - **Category**: flaky-test
   - **Area**: `iTerminal.Core.Test/Services/SystemInfo`
   - **Evidence**: runs 46142368258 (jobs 140970921792, "[1 s]") and 46146400035 (job 140983303510, "[967 ms]") fail with `Assert.IsTrue(clock.ElapsedMilliseconds < 800)` at `SystemSamplerTest.cs:143` (the budget per probe is 300 ms, three probes run together; the margin is 500 ms). The two commits (`4eccc050`, `1d146147`) touched only the Development studio. The next run on the same test passed (46148853701). `CLAUDE.md` asks for assertions on `PhaseDurations`, not wall-clock polling.
   - **Impact**: a red Windows job on a slow runner with no relation to the change.
   - **Suggested fix**: assert that the three probes ran in parallel through the fake clock or a probe-start counter (all three started before any finished) instead of a 800 ms bound, or widen the bound to the sequential time minus a margin (about 900 ms would be the sequential case, so this one cannot be widened much).
   - **Test that would catch it**: the test itself, once it is not time-based.

6. **QA-33 `CancellationTokenSource` fields are cancelled but never disposed in three studio dialogs**
   - **Severity**: Low
   - **Category**: defect
   - **Area**: `iTerminal.Application.DevelopmentStudio/Dialogs`
   - **Evidence**: warnings `S2930` at `NuGetManagerDialog.cs:106` and `SdkManagerDialog.cs:59`: `_lifetime` is created, `Cancel()` is called on close (`SdkManagerDialog.cs:144`, `NuGetManagerDialog.cs:210`) and `Dispose` is not called. In `DevelopmentStudioDialog.AutoBuild.cs:139-140` each background run assigns a new `_backgroundCts` after `Cancel()` on the old one, which is never disposed. The warning `S4487` also lists `_reader` (`LspClient.cs:27`), `_statusIsError` (`SdkManagerDialog.cs:54`) and a field at `DevelopmentStudioDialog.AutoBuild.cs:40` as written but never read.
   - **Impact**: small; a source without a timer or a wait handle is released by the garbage collector, so no leak was shown. It does hide the wiring of the cancellation and fails the Sonar zero-warning state reached elsewhere.
   - **Suggested fix**: dispose the sources in the dialogs' close path after the last task ends, and delete the three unread fields.
   - **Test that would catch it**: none; the Sonar warning is the check, if the build treats `S2930` as an error.

7. **QA-34 Process and suppression hygiene: 172 new pragmas, two without a reason, and a null dereference in a test**
   - **Severity**: Low
   - **Category**: test-quality
   - **Area**: `iTerminal.Core.Test`, `iTerminal.Application.DevelopmentStudio.Test`
   - **Evidence**: `#pragma warning disable` rose from 7 to 178 in one series of changes (#840 to #842); the two without a reason are the Q3 pair in QA-27, unchanged (`NetworkBrowserDialogTest.cs:351`, `MarkableTestModel.cs:30`). `DevelopmentToolchainsTest.cs:136` has a `CS8602` (the only compiler warning in the build).
   - **Impact**: the zero-warning state depends on 176 justified suppressions; the list is long enough that one stale suppression would not be noticed.
   - **Suggested fix**: guard `DevelopmentToolchainsTest.cs:136` (`Assert.IsNotNull` first); add the one-line reasons of QA-27; a test or script that fails when a `#pragma warning disable` has no `//` reason.
   - **Test that would catch it**: none.

### Code review notes (no issue raised)

- `BackgroundBuildAndTestAsync` records diagnostics under `_stateLock`, only sets flags from the worker (`_errorsStale`, `_showErrorsPending`) and leaves the redraw to the idle pass, as the framework rule asks (`AutoBuild.cs:297-309`). The new run waits for the old one (`await previous`), and the old run's `finally` is the only place that ends the progress bar.
- `DevelopmentProcessRunner` catches `Win32Exception` and `InvalidOperationException` on start and returns -1 with a message (`DevelopmentProcessRunner.cs:53-57`), so a missing tool does not fault the background task that the next run awaits.
- Key rules in the studio: plain `M` (not Ctrl+M) at `DevelopmentStudioDialog.cs:692`, no Alt+letter hot key found in `iTerminal.Application.DevelopmentStudio/Dialogs`; the studio's Ctrl+F/B/G/E/T keys come after `IsEditorKey` (line 588), so whether the editor consumes any of them was not checked (it is the reason for QA-32's end-to-end test).
- Localization: the six `AppStrings*.resx` files each hold 4,238 entries; all literal `UiText.Get` keys of the studio resolve, except the one in QA-30.
- Sonar warnings in `iConsole`, `iTerminal.Application.Formats`, `iConsole.Media.*`, `iConsole.Inputs.*` and `iTerminal.Application.Games` are at zero, with the suppressions counted above.

### What is in good shape

- The build is nearly clean: 54 unique warnings in 17 projects (Q3: 1,805), 1 compiler warning, no `S2486`, `S5332` or `S1172` left unsuppressed, no `S####` in a test project.
- `iConsole` is at 91.8% lines and 84.0% branches over 5,035 tests in about 40 s; `iTerminal.Application.Games` 89.7%, `iTerminal.Application.Media.Video` 89.0%, `iTerminal.Application.Formats` 87.2%.
- The failures of the window were found by the suite itself, and both were fixed or are isolated: the DotnetSdk test is fixed in #897 and the head of `main` is green on both jobs (46235440235; Linux 8.6 min, Windows 16.6 min).
- Only 2 distinct failing tests in 8 red runs; no build error, infrastructure failure or timeout in the window. No `[Ignore]` was added in the window.
- Resources: the six `.resx` files are in step (4,238 entries each).

### Suggested order

1. QA-28 (decision for the user: a required check on `main`), then QA-30 (a one-line fix with a test).
2. QA-29 (flaky test), then QA-31 and QA-32.
3. Then QA-33 and QA-34, and the open coverage items QA-9, QA-10 and QA-13.

### Status of earlier issues

- **QA-4** (`Draw_LoadsThePictureAndShowsItAsAscii`): no failure in the 15 runs of this window; Open, watch (the window is one day).
- **QA-7** (Windows end-to-end timeouts): no timeout in the window; Open, watch.
- **QA-9** (audio coverage): 36.7% lines, 32.7% branches (Q3: 36.1%); sinks still untested by name pairing (`WinMmAudioSink`, `PulseAudioSink`, `AplayAudioSink`). Open.
- **QA-10** (605 of 627 BDD scenarios skipped): not checked.
- **QA-11** (`ReleaseArchive` and a colon in an entry name): not checked (`ArchivePaths.cs` now lives in `iTerminal.Core/Helper/`). Open.
- **QA-12** (fixes that did not stick): the Tab completion and the picture dialog did not fail again; the DotnetSdk test failed 6 times in a row but was not fixed earlier, so it is not a repeat. Open, watch.
- **QA-13** (screen saver, no end-to-end scenario): still 0 matches for "ScreenSaver" in `iTerminal.Test`. Open.
- **QA-15** (`S2486`, 68 warnings): 0 in this build and no `S2486` pragma; the empty-catch sites cited in Q1 were not re-read. Probably fixed in #840 to #842; not confirmed.
- **QA-17** (`CS8604` in `PdfSignatureReader.cs`): no longer reported. Fixed.
- **QA-24** (median run time): 16.7 min over 7 successes (Q3: 20.7 min); no rise. Closed unless it returns.
- **QA-27** (two reasonless pragmas, `DataTestMethod`): the two pragmas are unchanged; the `MSTEST0044` warnings are gone. Partly fixed; the pragma part continues as QA-34.

### How to reproduce

```bash
# Pipeline (the `attempt` field is not accepted by gh 2.46.0)
gh run list --branch main --workflow "Build and test" --limit 50 --json databaseId,conclusion,createdAt,startedAt,updatedAt,headSha,event
gh run list --workflow "Release builds" --limit 10 --json databaseId,conclusion,createdAt,event,headBranch
gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion=="failure")|{name,id:.databaseId,steps:[.steps[]|select(.conclusion=="failure")|.name]}'
gh api repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -E "^\S+ +Failed |Error Message|Assert\."
gh run list --workflow "Build and test" --branch <pull request branch> --json databaseId,conclusion,createdAt
gh api repos/{owner}/{repo}/branches/main/protection

# Build warnings, on a clean copy
git archive HEAD | tar -x -C <scratch>/src && cd <scratch>/src
dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n > <scratch>/build.log 2>&1
grep -E ": warning " <scratch>/build.log | sed -E 's/^ *[0-9]+>//; s/^\s+//' | sort -u > <scratch>/warnings-unique.txt

# Coverage, per project, then read the package named after the assembly in coverage.cobertura.xml
dotnet test <project>/<project>.csproj -c Release --no-build --collect:"XPlat Code Coverage" \
  --settings coverage.runsettings --results-directory <scratch>/cov/<project>

# Counts
grep -rn 'pragma warning disable' --include=*.cs . | grep -v /obj/
git grep -hE '^\s*\[TestMethod' <commit> -- iTerminal.Core.Test | wc -l
```

## Q5 2026-11-29: all (pipeline, warnings, code review of the day's changes; coverage not re-measured)

Scope `all`, chosen because the request named none; it is a refresh of Q4 taken a few hours later. Branch `docs/review-agents-refresh`, cut from `main` at commit `eb72e733` (#914); Linux 7.3.0-11, `dotnet 11.0.100`, `gh 2.46.0`. Pipeline history is what `gh run list --branch main --workflow "Build and test" --limit 50` returned: 29 runs, 2026-11-28 11:58 to 2026-11-29 10:30 UTC (about one day; older runs are not returned). The warnings are from `dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n` in the working copy. Code review covered the 16 commits after Q4's commit `6e467c64` (#899 to #914, 135 files) at the level of the failing tests and of the open Q4 issues. Not measured: coverage (the `XPlat Code Coverage` run of the ten projects was not repeated; the Q4 table stands, but #899 to #914 added the language workload projects and the Rust, Python, Java and PowerShell code, so the Development studio numbers are out of date); Windows build; the end-to-end suite (CI logs read). The run for #914 (46252649613) was still in progress and is not counted.

### Summary

- Pipeline: of 29 "Build and test" runs on `main`, 7 passed, 16 failed and 5 were cancelled (1 in progress). The failure rate over finished runs is 69.6% (16 of 23). The head of `main` is red: the last 9 finished runs before the in-progress one (46242227757 at 08:21 to 46251396878 at 10:15 on 11-29) failed, and `main` has had no green run since 46241006212 (08:06).
- Three independent causes keep it red: the Development studio's language-server and debug-adapter tests time out on Windows (QA-36), `UpdateCommandLineTest.WithRedirectedOutputTheDownloadIsReportedALineATenth` fails on Windows in every run since it was added (QA-37), and `TabCompletesAFolderTypedInTheMoveDialog` failed again on Linux (QA-38). At least five pull requests were merged with a red check (QA-35, a repeat of QA-28).
- Build warnings: 64 unique (Q4: 54), 58 of them Sonar, 4 compiler, 1 NuGet, 1 unclassified; 39 of the Sonar warnings are in `iTerminal.Application.DevelopmentStudio`. The new projects add duplicate-using and dispose-pattern warnings (QA-39).
- Largest coverage gap: unchanged from Q4 (the studio has no end-to-end scenario, QA-32); not re-measured.
- Most serious defect: the tests that gate the Development studio are red on Windows and `main` has been red for more than 2 hours.

### Measurements

Pipeline, branch `main`:

| Workflow | Runs | Pass | Fail | Cancelled | Failure rate (finished) | Median duration of successful runs |
| --- | --- | --- | --- | --- | --- | --- |
| Build and test | 29 | 7 | 16 | 5 (1 more in progress) | 69.6% | 16.7 min (7 successes, 14.3 to 22.7 min); fewer than 40 successes, so no trend was computed |
| Release builds | 0 on `main` | n/a | n/a | n/a | n/a | not measured; the 10 newest runs are `pull_request` events: 9 passed, 1 not finished (`devstudio-readonly-editor`) |

Failure patterns since Q4's head (runs 46242227757 to 46251396878; all in the Windows job "Build and full suite (Windows)", step "Test (including end-to-end suite)", except one Linux step):

| Pattern | Failed runs | First run | Last run | Class |
| --- | --- | --- | --- | --- |
| `LspClient` tests of `iTerminal.Application.DevelopmentStudio.Test` (`AnOpenFileGetsTheDiagnosticsTheServerReportsForIt`, `ASavedFileReachesTheServerWithItsNewTextAndItsDiagnosticsFollow`, `TheFileThatStartsTheServerIsSentAfterInitializeAndOnlyOnce`, `ASaveOfAFileTheServerDoesNotHoldOpenIsNotSent`): "Timed out waiting for the diagnostic to arrive" after 21 to 30 s | 3 | 46242227757 (#901, 08:21) | 46244886538 (#904, 08:55) | Timeout in a test, QA-36 |
| `DapClientTest.AStoppedEventReachesTheCallback` and `AReverseRequestIsRefusedSoTheAdapterIsNotLeftWaiting`: `System.TimeoutException` at `DapClientTest.cs:93` and `:111`, 28 to 30 s | 5 | 46245094743 (#905, 08:58) | 46251396878 (#912, 10:15) | Timeout in a test, QA-36 |
| `UpdateCommandLineTest.WithRedirectedOutputTheDownloadIsReportedALineATenth`: "Redirected output has no line to redraw." | 6 | 46244886538 (#904, 08:55) | 46251396878 (#912, 10:15) | Test failure, QA-37 |
| `TabCompletesAFolderTypedInTheMoveDialog`: "Timed out waiting for Tab to replace the text with the folder." (Linux job 141289722318, end-to-end 1 failed of 487) | 1 | 46244886538 (#904) | 46244886538 | Flaky, QA-38 |

A run can hold more than one pattern (46244886538 holds three, 46245094743 and the four after it hold two). Job IDs read: 141281845272, 141285926029, 141289722318, 141289722531, 141293855609, 141298219520, 141302104587, 141306063308, 141310519238. The five cancelled runs (46242840419, 46245081771, 46250679392, 46251018599, 46251814666) have no verdict; the workflow cancels only pull-request runs in the same group (`.github/workflows/build.yml:12-14`), so these were probably queued runs replaced by a newer push to `main` (unverified).

Coverage: not measured in this run. Reason: the Q4 numbers are from 6 hours earlier and the collector run of ten projects was not needed for the question this run was asked; the Q4 table is the latest measurement. New test projects since then (`iTerminal.Application.DevelopmentStudio.Workloads.Test`, `.DotNet.Test`, `.Python.Test`, `.Java.Test`, `.WorkloadTestBase`) have no number. `iTerminal.Core.Test` now reports 6,169 tests with 68 skipped (Q4: 6,112 passed, 51 skipped); `iTerminal.Application.DevelopmentStudio.Test` 187 to 260 per run as tests move between projects.

Build warnings, Release, `--no-incremental`, unique lines (the only error is the known WiX `MSB4057`; `MSB3026` copy retries are excluded, see below):

| Project | Unique warnings | Sonar (`S####`) | Compiler (`CS####`) | Other |
| --- | --- | --- | --- | --- |
| `iTerminal.Application.DevelopmentStudio` | 39 | 39 | 0 | 0 |
| `iTerminal.Core` | 8 | 8 | 0 | 0 |
| `iTerminal.Application.DevelopmentStudio.Workloads` | 3 | 3 | 0 | 0 |
| `iTerminal.Application.DevelopmentStudio.Workloads.DotNet` | 3 | 3 | 0 | 0 |
| `iTerminal.Application.DevelopmentStudio.Workloads.Python` | 3 | 3 | 0 | 0 |
| `iTerminal.Application.DevelopmentStudio.WorkloadTestBase` | 2 | 2 | 0 | 0 |
| `iTerminal.Application.DevelopmentStudio.Test` | 3 | 0 | 3 | 0 |
| `iTerminal.Application.DevelopmentStudio.Workloads.Java.Test` | 1 | 0 | 1 | 0 |
| Installer (`NU1503`) | 1 | 0 | 0 | 1 |
| `iTerminal.Specifications.Test` (a long generated-file property line, not a warning code) | 1 | 0 | 0 | 1 |
| Total | 64 | 58 | 4 | 2 |

The 54 `MSB3026` lines ("Could not copy ... Beginning retry") are file locks from another process building in the same tree during this run; they are not warnings of the code and are not counted. Q4 had 54 unique warnings, 52 Sonar; the new total is 10 higher, mostly the new workload projects. Test projects have no `S####` warning, except `iTerminal.Application.DevelopmentStudio.WorkloadTestBase` (`S3881`, 2 warnings), a test-support project that references the analyzer (the support project is not a `*.Test` project; it is not a defect of the rule that test projects have none).

Top warning codes:

| Code | Analyzer | Count | Notes |
| --- | --- | --- | --- |
| `S8949` | Sonar | 23 | Low (cancellation token not passed on), as in Q4 |
| `S3358` | Sonar | 8 | Low (nested ternary) |
| `S3267` | Sonar | 5 | Low (Q4: 2) |
| `S3604` | Sonar | 4 | Low |
| `S4487`, `S2325`, `S3878` | Sonar | 3 each | `S4487` unread fields: `LspClient.cs:27` (now in `iTerminal.Application.DevelopmentStudio.Workloads/Services/Lsp/`), `SdkManagerDialog.cs:54`, `DevelopmentStudioDialog.AutoBuild.cs:40` |
| `S2930` | Sonar | 2 | Medium (`NuGetManagerDialog.cs:105`, `SdkManagerDialog.cs:59`; QA-33) |
| `CS0105` | compiler | 3 | Low, new (duplicate `using`: `NuGetManagerDialogTest.cs:3`, `FakeNuGetServices.cs:4`, `JavaToolchainTest.cs:3`) |
| `S6966`, `S3881`, `S9422`, `S3871`, `S3220`, `S2365` | Sonar | 1 each (`S2365` 2) | `S6966` at `DevelopmentStudioDialog.cs:563` ("Await CancelAsync") and `S3881` at `WorkloadTestBase.cs:7` are new |
| `CS8602` | compiler | 1 | Medium (`DevelopmentWorkloadsTest.cs:141`; the Q4 one, `DevelopmentToolchainsTest.cs:136`, moved with the tests) |

Suppressions: 178 `#pragma warning disable` (Q4: 178), unchanged; the two without a reason are still at `iTerminal.Core.Test/Dialogs/NetworkBrowserDialogTest.cs:351` and `iTerminal.Core.Test/Helper/MarkableTestModel.cs:30`.

Localization: the six `AppStrings*.resx` files hold 4,251 entries each (Q4: 4,238) and no key is missing from any of them. A scan of literal `UiText.Get("key", ...)` calls in the application projects against the neutral files finds one missing key, `SysSettings.EnvUnsupported`, the same as QA-30.

### Quality issues

1. **QA-35 `main` is red; at least five pull requests were merged with a red check (repeat of QA-28)**
   - **Severity**: Critical
   - **Category**: pipeline
   - **Area**: `.github/workflows/build.yml`, repository settings
   - **Evidence**: the last green run on `main` is 46241006212 (#900, 08:06). Runs 46242227757 to 46251396878 failed (9 finished runs in a row, plus 5 cancelled in between). The pull-request runs of the branches merged in that span all failed before the merge: 46244912025 (`fix/studio-lsp-tests-serial`, #905), 46247520765 (`devstudio-status-colors`, #907), 46248326442 (`devstudio-workloads`, #908), 46249727471 (`workload-projects`, #909), 46251385072 (`feature/devstudio-python-environments`, #912). `gh api repos/{owner}/{repo}/branches/main/protection` still returns 404 "Branch not protected". #905 was itself a fix for the red language-server tests and was merged while its own run was red, and the next run showed a different pair of tests failing (QA-36).
   - **Impact**: every pull request shows red for reasons outside its change; a real regression in the next merge cannot be told apart, and the supervisor's and `/fix-main`'s precondition (a green `main`) does not hold.
   - **Suggested fix**: a decision for the user: require "Build and test" on `main` as a branch-protection check. Start `/fix-main` now for QA-36 and QA-37 together.
   - **Test that would catch it**: the failing tests catch it on Windows; the missing gate is the defect.

2. **QA-36 The Development studio's `LspClient` and `DapClient` tests time out on Windows, and the serial-run change did not fix it**
   - **Severity**: High
   - **Category**: flaky-test
   - **Area**: `iTerminal.Application.DevelopmentStudio.Test/Services/Dap`, `.../Lsp`
   - **Evidence**: see the pattern table: language-server tests fail in runs 46242227757, 46243352771, 46244886538 ("Timed out waiting for the diagnostic to arrive", 21 to 30 s); after #905 ("run the C# language server tests one at a time") the `DapClientTest` pair fails in 46245094743, 46247537930, 46248355171, 46249750726 and 46251396878 with `System.TimeoutException` at `DapClientTest.cs:93` and `:111` (`received.Task.WaitAsync(20 s)` and `Task.Run(adapter.ReadRequest).WaitAsync(20 s)`). The first red run is the one for #901 ("run in parallel"); the Linux job passes the same tests in all of these runs. The tests use anonymous pipes (`DapClientTest.cs:7-10`) and the client reads with `ReadAsync` from them (`DapClient.cs:173`, `:188`). **unverified** as to cause: the link to the parallel run (#901) and to blocking anonymous-pipe reads on Windows thread-pool threads is a reading of the timeline, not reproduced (no Windows host).
   - **Impact**: the Windows job is red on every run; developers cannot see the result of the other tests, and 8 distinct tests are dropped from the signal.
   - **Suggested fix**: revert the parallelism of #901 for the studio test project (`[DoNotParallelize]` on the pipe tests) and see whether the failures stop; if they do, replace the anonymous pipes with in-memory duplex streams.
   - **Test that would catch it**: the tests themselves, on Windows.

3. **QA-37 `WithRedirectedOutputTheDownloadIsReportedALineATenth` fails on Windows in every run since it was added**
   - **Severity**: High
   - **Category**: test-quality
   - **Area**: `iTerminal.Core.Test/Services/Updates`
   - **Evidence**: added in #904 (`9f3d6928`); fails in 46244886538, 46245094743, 46247537930, 46248355171, 46249750726, 46251396878 with "Assertion failed. Expected condition to be false. Redirected output has no line to redraw." (about 10 ms), and passes on Linux. The test asserts `Assert.IsFalse(output.ToString().Contains('\r'))` (`UpdateCommandLineTest.cs:231`) on a `StringWriter`; the production code writes the "looking for a newer release" and result lines with `WriteLineAsync` (`UpdateCommandLine.cs:71`, `:42`), which ends lines with `Environment.NewLine`, `"\r\n"` on Windows. **unverified**: the cause is a reading; the redraw `"\r"` is written only when `barColumns` is set (`UpdateCommandLine.cs:160`) and this test does not set it.
   - **Impact**: the Windows job is red for a test that does not test the redraw on that OS; it also hides any other failure in the same run.
   - **Suggested fix**: assert `DoesNotContain("\r" + "Downloading")` or strip `Environment.NewLine` before testing for `'\r'`.
   - **Test that would catch it**: the test itself, after the change.

4. **QA-38 `TabCompletesAFolderTypedInTheMoveDialog` failed again on Linux (QA-12 regressed)**
   - **Severity**: Medium
   - **Category**: flaky-test
   - **Area**: `iTerminal.Test`
   - **Evidence**: run 46244886538, job 141289722318, "Failed TabCompletesAFolderTypedInTheMoveDialog [30 s] ... Timed out waiting for Tab to replace the text with the folder." (end-to-end `Failed: 1, Passed: 484, Skipped: 2`, 3 min 47 s). The Q4 notes said this test was fixed earlier; it passed in the other Linux jobs of the window. The same commit's Windows job did not fail on it.
   - **Impact**: a red Linux job that clears on re-run, which teaches contributors to ignore red.
   - **Suggested fix**: read the Tab-completion path for a timing dependency on the folder listing landing (the listing is asynchronous; wait for the suggestion list instead of the text).
   - **Test that would catch it**: the test itself.

5. **QA-39 New warnings from the workload split: duplicate usings, an unread field, `CancelAsync`, a dispose pattern**
   - **Severity**: Low
   - **Category**: defect
   - **Area**: `iTerminal.Application.DevelopmentStudio*`
   - **Evidence**: warning table above: `CS0105` x3, `S6966` at `DevelopmentStudioDialog.cs:563`, `S3881` at `WorkloadTestBase.cs:7`, `CS8602` at `DevelopmentWorkloadsTest.cs:141`; total 64 against 54 in Q4.
   - **Impact**: small; the zero-warning state of the other projects is lost for the studio.
   - **Suggested fix**: remove the duplicate usings, `await CancelAsync()` at line 563, implement `Dispose(bool)` in `WorkloadTestBase`, guard the null in the test.
   - **Test that would catch it**: the Sonar and compiler warnings, if the build treats them as errors.

### Status of earlier issues

- **QA-28** (merged with a red run): regressed; 5 more pull requests merged red (QA-35). Branch protection still absent.
- **QA-29** (`SeveralHungProbes_FinishThePassWithinOneBudget`): no failure in the 29 runs after the Q4 window; open, watch.
- **QA-30** (`SysSettings.EnvUnsupported`): open; `SystemSettingsDialog.cs:222` still uses the missing key.
- **QA-31** (cancelled background build reported as failed): open; `AutoBuild.cs:201` and `:209` still count the exit code without `ThrowIfCancellationRequested` between the run and the check; not reproduced.
- **QA-32** (studio has no end-to-end scenario): open; `iTerminal.Test` mentions the studio only in `SandboxServices.cs`, `TerminalApp.cs` and `TestAssemblySetup.cs`.
- **QA-33** (undisposed `CancellationTokenSource`): open; `S2930` at `NuGetManagerDialog.cs:105` and `SdkManagerDialog.cs:59`.
- **QA-34** (178 pragmas, two reasonless): open; count unchanged at 178.
- **QA-12** (fixes that did not stick): the Tab-completion fix did not stick (QA-38).
- **QA-4, QA-7, QA-9, QA-10, QA-11, QA-13, QA-15, QA-27**: not re-checked in this run; the state in Q4 stands (QA-13: still no `ScreenSaver` match in `iTerminal.Test`).

### What is in good shape

- The Linux unit-test jobs are green: in 46244886538 all Linux unit projects passed (`iConsole.Test` 5,035 passed in 42 s), and Linux failed only on one end-to-end test in 9 red runs.
- `iConsole.Test` has 0 failures in all runs read, and the six `.resx` files are in step (4,251 entries each).
- The suppression count is stable at 178 and test projects stay free of `S####` (apart from the support project noted).
- The failures are visible in two or three named tests per run, not spread across the suite.

### Suggested order

1. QA-35 (decision for the user) and a `/fix-main` run for QA-36 and QA-37 together.
2. QA-38 (flaky end-to-end test), then QA-30 and QA-31.
3. QA-32 and the open coverage items QA-9, QA-10, QA-13; re-measure coverage for the new workload projects.
4. QA-33, QA-34, QA-39.

### How to reproduce

```bash
gh run list --branch main --workflow "Build and test" --limit 50 --json databaseId,conclusion,createdAt,startedAt,updatedAt,headSha,event
gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion=="failure")|{name,id:.databaseId,steps:[.steps[]|select(.conclusion=="failure")|.name]}'
gh api repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -E "Failed |Error Message|Failed!"
gh run list --workflow "Build and test" --branch <pull request branch> --limit 3 --json databaseId,conclusion,event
gh api repos/{owner}/{repo}/branches/main/protection
dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n > <scratch>/build.log 2>&1
grep -E ": (error|warning) " <scratch>/build.log | sed -E 's/^ *[0-9]+>//; s/^\s+//' | sort -u | grep -v MSB3026
# Localization key scan: every literal UiText.Get("key" in the application projects against the keys of AppStrings.resx
```

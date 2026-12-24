# QA overview

> Sections Q1 to Q5 are a historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. Those sections keep the names of that time.

This document is the running record of the QA agent (`.claude/agents/qa.md`). Each run appends a section with its measurements. Fixed and obsolete issues are removed; every open issue is in the ranked list of the latest run (Q6). The sections Q1 to Q5 keep their measurements only, so an issue ID that they mention and Q6 does not list is closed. Issue IDs (`QA-n`) are unique across the whole document.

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

### What is in good shape

- `iConsole` is covered at 91.5% lines and 83.5% branches by 5 073 tests that run in about 45 s; `iTerminal.Application.Games` 89.7%, `iTerminal.Application.Media.Video` 89.5%, `iTerminal.Application.Formats` 87.2%.
- Localization: 3 860 `AppStrings` keys and 727 `Strings` keys are identical and sorted in all six languages.
- No `[Ignore]` without a reason (6 of 6 have one), no `__` key written to `Settings` by the code in `iTerminal.Core` and `iConsole` (grep for a `Set`/`Save` call with a `"__` literal found none).
- The 18 one-line empty `catch { }` blocks in `iTerminal.Core` are all best-effort cleanup (`process.Kill`, `Disconnect`, `Dispose`, deleting a pid file); none hides a failure from the user.
- The recent `Program.cs` change (#804) disposes the host, removes the `CancelKeyPress` handler in a `finally`, and has a unit test for the cancelled path (`UpdateCommandLineTest`).
- "Release builds": 50 of 50 pull-request runs passed.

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

### What is in good shape

- No `CS8602` (possible dereference of null) warning in the build.
- The test projects have no Sonar warning: the analyzer is not referenced there, as intended.
- The only build error is the known WiX `MSB4057`.
- Of the security-tagged Sonar rules read in this run, the open question is the plain `http` and `ftp` URLs (`S5332`, 28 warnings, for example `iTerminal.Core/Jobs/WeatherJob.cs:81`); the `S2068` (`password`) and `S2245` (game randomness) hits are false positives.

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

### What is in good shape

- The Linux unit-test jobs are green: in 46244886538 all Linux unit projects passed (`iConsole.Test` 5,035 passed in 42 s), and Linux failed only on one end-to-end test in 9 red runs.
- `iConsole.Test` has 0 failures in all runs read, and the six `.resx` files are in step (4,251 entries each).
- The suppression count is stable at 178 and test projects stay free of `S####` (apart from the support project noted).
- The failures are visible in two or three named tests per run, not spread across the suite.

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

## Q6 2026-12-24: all (pipeline, coverage, warnings, code review)

Scope `all`: a full review. Branch `main`, commit `ecd1c8c3` (#1107), which is also the head on GitHub. Linux, `dotnet 11.0.101`, `gh 2.46.0`. Pipeline history is what `gh run list --branch main` returned for "Build and test": 14 runs, 2026-12-23 14:54 to 2026-12-24 06:54 UTC (older runs are not returned, so the window is 16 hours, not 30 days). The build and the coverage ran on a clean `git archive` copy in the scratchpad: `dotnet build iTerminal.slnx -c Release --no-incremental`, then `XPlat Code Coverage` on every unit test project that references the collector. Of the end-to-end suite only `PageSchemaTest` was run (filtered). Code review covered the Office editor, the SQL studio, the Copilot chat model, localization of the XAML screens and the failing tests. Not measured: the Windows build and coverage; end-to-end coverage; `iConsole.Inputs.Posix.Test`, `iConsole.Inputs.Windows.Test` and `iConsole.Xaml.Generator.Test` coverage (no `coverlet.collector` reference); a duration trend (2 successful runs on `main`). Re-runs were not counted (`gh` 2.46.0 does not return `attempt`).

Since Q5 the application was rewritten in XAML and the old end-to-end suite and the Gherkin specifications were removed (`3e8376ad`). This section carries every issue that is still open; fixed and obsolete entries were removed from the earlier sections.

### Summary

- Pipeline: of 13 "Build and test" runs on `main` with a verdict, 2 passed and 11 failed (84.6%). The head is red on both jobs. 11 of the last 14 merged pull requests were merged before their run had finished, and 8 of those 11 runs then failed.
- Two open pull requests, #1106 and #1109, are green on both jobs and address the head failures. Neither is merged, so the issues they fix are listed as open.
- Largest coverage gap: the unit tests reach 0.8% of the lines of `iTerminal.Presentation.Xaml` (24,275 lines) and 0.7% of `iTerminal.Presentation.Widgets.Xaml`; the screens are tested only end to end, and that run collects no coverage.
- Build warnings: 428 unique (Q5: 64), 390 of them Sonar and 31 compiler; 302 are in `iTerminal.Presentation.Xaml`.
- Most serious product defects (read in the code, not reproduced): the Office editor can delete images, links and footnotes or break shared formulas (QA-41), and large parts of the XAML screens are English in every language (QA-42).

### Measurements

Pipeline, branch `main`:

| Workflow | Runs | Pass | Fail | Cancelled | Failure rate (with verdict) | Median duration of successful runs |
| --- | --- | --- | --- | --- | --- | --- |
| Build and test | 14 | 2 | 11 | 1 | 84.6% (11 of 13) | 14.4 min (2 successes); no trend |
| Release builds | 0 on `main` | n/a | n/a | n/a | n/a | not measured; of the 14 newest `pull_request` runs, 11 passed and 3 failed |

The longest red streak is 7 failed runs (51514662727 to 51530850344, with one cancelled run in between), and it is the current one.

Failure patterns (a run can hold several):

| Pattern | Failed runs | First run | Last run | Class |
| --- | --- | --- | --- | --- |
| Update popup covers an end-to-end test (Windows, 45 s timeouts) | 4 | 51417200214 | 51530850344 | Flaky, QA-44 |
| `SchemasAreCurrent_ForTheControlsOfTheProject` (both OS) | 2 | 51526568399 | 51530850344 | Test failure, open, QA-40 |
| `SqliteDatabaseTest` cleanup, `shop.db` in use (Windows, 7 tests) | 1 | 51530850344 | 51530850344 | Test failure, open, QA-45 |
| `MusicFolder_FallsBack...`, `UpdateMatchingValues_IgnoresCase` (Linux) | 3 | 51514662727 | 51518477862 | Test failure, fixed in #1102 |
| `InstantiatePublicTypesFromLocalAssemblies` | 1 | 51421022381 | 51421022381 | Test failure, fixed in #1098 |
| `MacAttachedDevices_FindsTheDeviceOfAnAttachedImage` (Windows) | 1 | 51361769057 | 51361769057 | Test failure, not seen since |
| `ConsoleBufferRendererJobRunTest`, 2 tests (Windows) | 1 | 51523164181 | 51523164181 | Flaky, QA-50 |
| `CopyAndMove_BetweenTheDiskAndTheMemoryDrive...`, `MoveAsync_OfAFolderOntoASibling...` (Windows) | 1 | 51414951298 | 51414951298 | Flaky, QA-50 |
| `ToolsTheme_MarksTheThemeInUse...` (Windows) | 1 | 51526568399 | 51526568399 | Flaky, QA-50 |

No compiler error, infrastructure failure or job timeout was found in "Build and test".

Coverage, Linux, Release. "Own tests" is the rate from the assembly's own test project; "All unit tests" merges every unit test report. Neither includes the end-to-end suite.

| Assembly | Own tests, line | Own tests, branch | All unit tests, line | All unit tests, branch |
| --- | --- | --- | --- | --- |
| `iConsole` | 91.5% | 84.2% | 92.0% | 84.8% |
| `iConsole.Xaml` | 25.6% | 25.3% | 25.6% | 25.3% |
| `iTerminal.Domain` | no project | no project | 90.3% | 78.6% |
| `iTerminal.Application` | no project | no project | 78.2% | 67.2% |
| `iTerminal.Infrastructure` | no project | no project | 71.8% | 62.4% |
| `iTerminal.Presentation` | no project | no project | 73.2% | 58.6% |
| `iTerminal.Composition` | 92.5% | 17.6% | 96.7% | 44.1% |
| `iTerminal.Presentation.Xaml` | 0.8% | 0.8% | 0.8% | 0.8% |
| `iTerminal.Presentation.Widgets` | 80.0% | 74.6% | 82.4% | 74.7% |
| `iTerminal.Presentation.Widgets.Xaml` | 0.7% | 1.7% | 0.7% | 1.7% |
| `iTerminal.Application.Formats` | 84.9% | 70.7% | 85.1% | 70.8% |
| `iTerminal.Application.Games` | 89.9% | 83.5% | 90.4% | 83.5% |
| `iTerminal.Application.Media.Audio` | 32.1% | 28.9% | 38.8% | 33.3% |
| `iTerminal.Application.Media.Speech` | 52.6% | 41.2% | 52.6% | 41.2% |
| `iTerminal.Application.Media.Video` | 89.0% | 77.1% | 89.3% | 77.1% |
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

Unit test results on this machine: every project passed except `iTerminal.Core.Test` (4,072 passed, 1 failed, 50 skipped; QA-49). `iConsole.Test` 4,903 passed, `iTerminal.Application.Formats.Test` 858, `iTerminal.Presentation.Widgets.Test` 377, `iTerminal.Architecture.Tests` 18.

Source files with no type named in any test project (a proxy that overstates the gap, since the end-to-end suite drives dialogs without naming them):

| Source project | Files | With no test | Lines in them | Largest folders (count) |
| --- | --- | --- | --- | --- |
| `iTerminal.Presentation.Xaml` | 275 | 198 | 28,668 | Dialogs 71, Models 66, Controls 47 |
| `iTerminal.Application.Formats` | 172 | 47 | 5,478 | Executables 7, Services 5 |
| `iTerminal.Presentation.Widgets.Xaml` | 41 | 33 | 4,900 | Models 10, Dialogs 10, Commands 10 |
| `iTerminal.Presentation` | 253 | 70 | 4,723 | Commands 36, Controls 10 |
| `iTerminal.Infrastructure` | 130 | 23 | 2,634 | Services 14, AI 4 |
| `iTerminal.Application` | 320 | 56 | 2,542 | Services 42 |
| `iConsole.Xaml.Generator` | 8 | 7 | 2,495 | `PageEmitter.cs` (1,833 lines) |
| `...DevelopmentStudio.Xaml` | 19 | 8 | 1,764 | Models 4, Dialogs 4 |
| `iConsole` | 468 | 30 | 1,670 | Helper 4, Controls 4 |

Test quality counts (grep): `[Ignore]` 8 (`iTerminal.Core.Test` 3, `iTerminal.Presentation.Widgets.Test` 3, `iConsole.Test` 2); `Thread.Sleep` 36 (`iConsole.Test` 16, `iTerminal.Core.Test` 14); `Assert.Inconclusive` 137 (`iTerminal.Core.Test` 106). `iTerminal.Xaml.Test` holds 272 `[TestMethod]`.

Build warnings, unique lines (the only error is the known WiX `MSB4057`):

| Project | Unique warnings | Sonar (`S####`) | Compiler (`CS####`) | .NET analyzers (`CA`) | Other |
| --- | --- | --- | --- | --- | --- |
| `iTerminal.Presentation.Xaml` | 302 | 298 | 4 | 0 | 0 |
| `...DevelopmentStudio.Xaml` | 30 | 30 | 0 | 0 | 0 |
| `iConsole` | 23 | 22 | 1 | 0 | 0 |
| `iTerminal.Presentation` | 18 | 5 | 13 | 0 | 0 |
| `iTerminal.Application.Formats` | 13 | 13 | 0 | 0 | 0 |
| `iTerminal.Presentation.Widgets.Xaml` | 8 | 1 | 7 | 0 | 0 |
| `iTerminal.Infrastructure` | 5 | 5 | 0 | 0 | 0 |
| `iTerminal.Presentation.Widgets` | 5 | 5 | 0 | 0 | 0 |
| `iTerminal.Application.Media.Audio.Test` | 5 | 0 | 0 | 5 | 0 |
| `iTerminal.Application` | 4 | 4 | 0 | 0 | 0 |
| 10 other projects | 14 | 7 | 6 | 1 | 0 |
| Installer (`NU1503`) | 1 | 0 | 0 | 0 | 1 |
| Total | 428 | 390 | 31 | 6 | 1 |

| Code | Analyzer | Count | Projects | Class |
| --- | --- | --- | --- | --- |
| `S3358` | Sonar | 127 | 7 | Low (nested ternary) |
| `S2325` | Sonar | 101 | 2 | Low (could be static) |
| `S8949` | Sonar | 47 | 2 | Low (cancellation token not passed on) |
| `S2365` | Sonar | 45 | 10 | Low (property copies a collection) |
| `CS8604` | compiler | 16 | 3 | High (possible null argument) |
| `S8969` | Sonar | 9 | 1 | Low |
| `S3267`, `CS0105`, `S3604` | Sonar, compiler | 8, 7, 7 | 2, 1, 1 | Low |
| `S2930` | Sonar | 6 | 1 | Medium (not disposed) |
| `CA1416` | .NET | 6 | 2 | Low (tests) |
| `S6444` | Sonar | 4 | 1 | Medium (regular expression without timeout) |
| `CS8602`, `CS8601`, `CS8619` | compiler | 2, 1, 1 | 2, 1, 1 | Medium (nullability) |
| `CS0114` | compiler | 1 | 1 | Medium (hides an inherited member) |

Suppressions: 174 `#pragma warning disable` (Q5: 178), one without a reason (`iTerminal.Test.Support/Helper/MarkableTestModel.cs:30`); 0 `[SuppressMessage]`; `NoWarn` for `NETSDK1206` (`Directory.Build.props:6`) and `RS2007;RS2008` (`iConsole.Xaml.Generator.csproj:12`). No test project has an `S####` warning, apart from one in the support project `...WorkloadTestBase`.

Localization: the six `AppStrings*.resx` files hold 4,724 keys each and the six `Strings*.resx` 729 each, with no key missing from any language.

### Quality issues

1. **QA-35 `main` is red, and pull requests are merged before their checks finish (also covers QA-28)**
   - **Severity**: Critical
   - **Category**: pipeline
   - **Area**: repository settings, merge process
   - **Evidence**: run 51530850344 (head `ecd1c8c3`) failed on both jobs. #1103, #1105 and #1107 were merged 9, 6 and 6 seconds after their pull-request run started. #1093, #1097, #1099, #1100, #1101, #1104, #1105 and #1107 were merged while their run was unfinished and it then failed (for example #1107 merged 06:54:32, run 51530828686 failed at 07:09:07). Only #1094, #1098 and #1102 of the last 14 were merged after a finished green run. `gh api repos/{owner}/{repo}/branches/main/protection` returns 404 "Branch not protected", and there are no rulesets. `Documentation/architecture/testing.md` says a merge waits for a green run.
   - **Impact**: `main` stays red, each pull request shows failures that are not its own, and a real regression is not noticed.
   - **Suggested fix**: a decision for the user: require both jobs of "Build and test" on `main`. Land #1106 or #1109 first.
   - **Test that would catch it**: the existing suite does; nothing enforces it.

2. **QA-40 The committed XAML schemas are stale, so `PageSchemaTest` fails on `main`**
   - **Severity**: Critical
   - **Category**: pipeline
   - **Area**: `iTerminal.Presentation.Xaml/Schemas`
   - **Evidence**: runs 51526568399 and 51530850344, both jobs: "out of date iterminal-presentation-xaml-dialogs.xsd" (the first run also the studio's schema). Reproduced on `ecd1c8c3` with `dotnet test iTerminal.Xaml.Test -c Release --filter FullyQualifiedName~PageSchemaTest`: 1 failed, 5 passed.
   - **Impact**: every run on `main` is red.
   - **Suggested fix**: merge #1106 or #1109, which regenerate the schema. Both edit the same `.xsd` and `MainScreenTest.cs`, so the second one will need conflict resolution.
   - **Test that would catch it**: `PageSchemaTest` (it did).

3. **QA-41 Saving from the Office editor can delete content or break formulas**
   - **Severity**: High
   - **Category**: defect
   - **Area**: `iTerminal.Application.Formats/Office`
   - **Evidence**: `WordOfficeDocument.cs` `SetText` removes every child of the paragraph except `ParagraphProperties` and adds one text run, so a picture, hyperlink, footnote reference, field, bookmark or comment anchor in an edited paragraph is removed. `PresentationOfficeDocument.cs` `SetText` does the same for line breaks and fields. `SpreadsheetOfficeDocument.cs` `SetText` removes all children of the cell, including the master `<f>` of a shared formula, and never updates the calculation chain, so dependent cells keep a reference to a formula that no longer exists. The dialog gives no warning before F2 overwrites the original file. `OfficeDocumentsTest.cs` has no case with a picture, a link or a shared formula.
   - **Impact**: silent loss of document content, or a workbook that Excel offers to repair.
   - **Suggested fix**: replace only the text of the existing runs or refuse to edit a paragraph that holds non-text content; when a shared-formula master is edited, move the formula to the next cell or expand it, and drop the calculation chain part.
   - **Test that would catch it**: none; add one test per case that edits and reopens.
   - **unverified** (read, not reproduced in Office).

4. **QA-42 Much of the XAML user interface is English in every language**
   - **Severity**: High
   - **Category**: localization
   - **Area**: `iTerminal.Presentation.Xaml`, `iTerminal.Presentation.Widgets.Xaml`, `iTerminal.Application.DevelopmentStudio.Xaml`
   - **Evidence**: 61 of the 139 menu titles in `MainScreen.xaml` have no `Menu.<title>` key (the lookup of `MenuItem.LocalizationKey`), for example "Copy to Clipboard", "Disk usage", "Voice recorder", "Mail". The dialog pages hold 123 literal English `Label`, `Header`, `Text` or `Title` attributes (for example `WorldClockDialog.xaml:10`, `SettingsDialog.xaml:7`), and neither `iConsole.Xaml` nor the generator translates a literal. The C# of those three projects has 149 literal key hints and 231 literal status or message assignments (for example `OfficeEditorDialog.cs` `GetKeyHints`). The counts are from grep and include a few strings that need no translation.
   - **Impact**: a user of one of the five other languages sees a mixed interface.
   - **Suggested fix**: one improvement to make the XAML generator or `XamlDialog` look literals up, then fill the menu keys; after that, one dialog folder at a time.
   - **Test that would catch it**: none; `MainScreenTest` checks only the language dialog's title. Add a test that every literal title has a key.
   - **unverified** (not run with another language).

5. **QA-45 A closed SQLite database stays open in the process**
   - **Severity**: High
   - **Category**: defect
   - **Area**: `iTerminal.Application.DevelopmentStudio.Workloads.Sql`
   - **Evidence**: `SqliteDatabase.cs:22` builds the connection string without `Pooling=False`; `DisposeAsync` only disposes the connection, which returns it to the pool. Run 51530850344 (Windows): 7 tests of `SqliteDatabaseTest` fail in cleanup with "cannot access the file 'shop.db' because it is being used by another process" (the test's own connection at `SqliteDatabaseTest.cs:15` is pooled too).
   - **Impact**: after the SQL studio is closed, the database file cannot be deleted, moved or replaced on Windows until iTerminal exits.
   - **Suggested fix**: `Pooling = false` (open pull request #1109 does this).
   - **Test that would catch it**: the seven tests, on Windows. None on Linux.

6. **QA-44 The fake update service opens the update dialog over unrelated end-to-end tests**
   - **Severity**: High
   - **Category**: flaky-test
   - **Area**: `iTerminal.Xaml.Test/MainScreenTest.cs`
   - **Evidence**: `FakeUpdates.Available` is always release 9.9.9 (`MainScreenTest.cs`, class `FakeUpdates`). `UpdateCheckJob.OfferAsync` reads `Available`, not the result of `CheckAsync`, so `OfferOnCheck = false` has no effect. The job runs 30 s after start-up (`BackgroundStartService.DelayedStart`) or when About opens. The failure screens of runs 51417200214 (`About_ShowsTheProductAndTheVersion`), 51514662727 (`CtrlF5_...`), 51523739723 (`Viewer_Picture_...`) and 51530850344 (`AltF12_...`) all show the "iTerminal 9.9.9 is available" popup. The earlier fix `835896e3` did not remove it.
   - **Impact**: a random red Windows job.
   - **Suggested fix**: leave `Available` null until a test sets it (#1106 and #1109 both do this).
   - **Test that would catch it**: the tests themselves; a test that waits past the delay and asserts no dialog is open would make it deterministic.

7. **QA-46 A second Copilot approval request replaces the first one**
   - **Severity**: Medium
   - **Category**: defect
   - **Area**: `iTerminal.Application.DevelopmentStudio.Xaml/Models/CopilotModel.cs`
   - **Evidence**: `ApproveAsync` assigns the single field `_asked` with no check or queue. If the agent asks twice before an answer (parallel tool calls or subagents), the first `TaskCompletionSource` is never completed except by cancellation. `CopilotModel.cs` has 0% unit coverage.
   - **Impact**: the turn hangs after the user has answered, until `/stop`.
   - **Suggested fix**: queue the requests and show them one at a time.
   - **Test that would catch it**: none; add a model test with two concurrent `ApproveAsync` calls.
   - **unverified** (whether the SDK calls the handler concurrently was not checked).

8. **QA-47 Closing the Office editor during a save blocks the key thread, and a failed save throws**
   - **Severity**: Medium
   - **Category**: framework-rule
   - **Area**: `iTerminal.Presentation.Xaml/Models/OfficeEditorModel.cs`
   - **Evidence**: `Dispose` calls `_save?.Wait(TimeSpan.FromSeconds(5))` (line 284) from `OfficeEditorDialog.Close`, against the 200 ms budget. `Wait` throws `AggregateException` if the save faulted, before `_document` is disposed and before `base.Close()` runs.
   - **Impact**: a frozen screen on a slow disk; on a save error the dialog does not close as asked and the message is lost.
   - **Suggested fix**: refuse to close while saving, and close from `Tick` when the save has ended.
   - **Test that would catch it**: none; `OfficeEditorModelTest` has no faulted or slow save on close.
   - **unverified**.

9. **QA-48 The Linux job runs only part of the unit test projects**
   - **Severity**: Medium
   - **Category**: pipeline
   - **Area**: `.github/workflows/build.yml`
   - **Evidence**: the "Tests" step of the `linux` job names its projects one by one and omits `iConsole.Xaml.Test`, `iConsole.Xaml.Generator.Test`, `iTerminal.Composition.Test`, `iTerminal.Presentation.Xaml.Test`, `iTerminal.Presentation.Widgets.Test`, `iTerminal.Presentation.Widgets.Xaml.Test` and every `iTerminal.Application.DevelopmentStudio*.Test` project (10). The Windows job runs `dotnet test iTerminal.slnx`.
   - **Impact**: Linux behaviour of 16 test projects is never checked, and a new project is left out unless someone edits the list.
   - **Suggested fix**: run the solution (or a solution filter without the Windows-only projects) on Linux.
   - **Test that would catch it**: a check that every `*.Test` project in the `.slnx` appears in the workflow.

10. **QA-49 `MusicFolder_IsNeverAHardCodedDeveloperPath` fails on the developer's machine**
    - **Severity**: Medium
    - **Category**: test-quality
    - **Area**: `iTerminal.Core.Test/Services/Music`
    - **Evidence**: run here: "Assertion failed. Expected condition to be false. /home/tamas/Music". `MusicLibraryServiceTest.cs:97-98` asserts that the resolved folder contains neither "nata" nor "/home/tamas", which is true of the real system music folder of this account.
    - **Impact**: the suite is red locally and green on CI (`/home/runner`).
    - **Suggested fix**: assert that the result equals `Environment.GetFolderPath(SpecialFolder.MyMusic)` or its documented fallback.
    - **Test that would catch it**: the test itself.

11. **QA-50 Tests that wait on a fixed window or on stale screen text**
    - **Severity**: Medium
    - **Category**: flaky-test
    - **Area**: `iConsole.Test`, `iTerminal.Xaml.Test`, `iTerminal.Core.Test`
    - **Evidence**: `ConsoleBufferRendererJobRunTest` resizes after `Task.Delay(250)` inside a 700 or 1,200 ms run and failed in 51523164181 (#1106 replaces the delay with a signal). `CopyAndMove_BetweenTheDiskAndTheMemoryDrive_BothWays` waits for "Copied 1 file." a second time while the first message can still be on screen, then `File.Exists` was false (51414951298). `ToolsTheme_MarksTheThemeInUse...` reads "● Default" from the first frame that shows "Mainframe" (51526568399). `MoveAsync_OfAFolderOntoASiblingWithTheSamePrefix...` failed once with "The parameter is incorrect" (51414951298; cause not determined).
    - **Impact**: single random red runs.
    - **Suggested fix**: wait for the state that the step changes, one test at a time.
    - **Test that would catch it**: the tests themselves, repeated under load.
    - **unverified** for the causes of the last three.

12. **QA-52 Build warnings grew from 64 to 428 with the XAML rewrite**
    - **Severity**: Medium
    - **Category**: defect
    - **Area**: `iTerminal.Presentation.Xaml` first, then the others
    - **Evidence**: the tables above. Notable: 16 `CS8604` (for example `HotKeys.cs:50`, `ContentBrowser.cs:236`, `DiskUsageDialog.cs:185`); `CS0114` at `iConsole/Controls/HoverPanelHost.cs:154`, where a private `Close()` hides the virtual `Control.Close()`; `S2930` at `PanelModel.cs:151`, `PropertiesModel.cs:26`, `ProtectModels.cs:196` and `:425`, `ManifestModel.cs:190`, `TransferProgressModel.cs:13`; `S6444` in `MailHeaderSummary.cs:132,133,328` and `BibTexSummary.cs:76`, which run on the content of any opened file.
    - **Impact**: a new warning that matters is not seen among the others; a crafted file may stall a viewer (unverified).
    - **Suggested fix**: fix the compiler warnings, `S2930` and `S6444` first; then one folder per improvement.
    - **Test that would catch it**: the build, if warnings in clean projects are errors.

13. **QA-53 The XAML screens have no coverage number**
    - **Severity**: Medium
    - **Category**: test-gap
    - **Area**: `.github/workflows/build.yml`, `iTerminal.Presentation.Xaml`, `iTerminal.Presentation.Widgets.Xaml`
    - **Evidence**: 0.8% and 0.7% line coverage from unit tests; 198 of 275 files of `iTerminal.Presentation.Xaml` are named in no test. The workflow runs `iTerminal.Xaml.Test` without `--collect:"XPlat Code Coverage"`, so the coverage report leaves out the only tests that reach the dialogs.
    - **Impact**: nobody can tell which dialogs and commands (`FileCommands.cs`, 1,057 measured lines, 0% from unit tests) have no test at all.
    - **Suggested fix**: collect coverage in the Linux end-to-end step.
    - **Test that would catch it**: not applicable.

14. **QA-11 `ReleaseArchive` silently skips archive entries that contain a colon**
    - **Severity**: Medium
    - **Category**: defect
    - **Area**: `iTerminal.Infrastructure/Services/RuntimeDependencies/ReleaseArchive.cs`, `iTerminal.Application/Helper/ArchivePaths.cs`
    - **Evidence**: `ArchivePaths.cs:19` refuses any name with `:` on every system; `ReleaseArchive.cs` continues without a message when `Inside` returns null (both the zip and the tar path). The only test that calls it is `PowerShellRuntimeDependencyTest.cs:199`, with no such entry.
    - **Impact**: a downloaded runtime dependency can be incomplete while the install reports success.
    - **Suggested fix**: fail with the entry name when `Inside` returns null, or allow `:` outside Windows.
    - **Test that would catch it**: none; add an entry `a:b.txt` and an entry `../x`.
    - **unverified**.

15. **QA-15 An exception in a control's idle handler is still discarded without a trace**
    - **Severity**: Medium
    - **Category**: error-handling
    - **Area**: `iConsole/Controls/Control.cs:1021-1029`
    - **Evidence**: `control.OnIdle()` is wrapped in a `catch` with no log. The `S2486` warnings are gone because a comment was added: "Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort." The same sentence appears 66 times in the source.
    - **Impact**: a dialog whose `OnIdle` throws stops updating, and nothing says why. The XAML dialogs do their background hand-over in `OnIdle`.
    - **Suggested fix**: record the exception through the diagnostics service, once per control.
    - **Test that would catch it**: none; a control whose `OnIdle` throws.

16. **QA-9 The audio sinks are barely tested**
    - **Severity**: Low
    - **Category**: test-gap
    - **Area**: `iTerminal.Application.Media.Audio/Sinks`
    - **Evidence**: line coverage `AplayAudioSink.cs` 33%, `PulseAudioSink.cs` 31%, `CoreAudioSink.cs` 5%, `WinMmAudioSink.cs` 2%; the assembly 32.1% from its own tests (Q4: 36.7%, a different file set).
    - **Impact**: playback regressions are found by users.
    - **Suggested fix**: sink tests against a fake process runner and a fake native layer.
    - **Test that would catch it**: none.

17. **QA-32 The process and language-server launchers are not run by any CI test**
    - **Severity**: Low
    - **Category**: test-gap
    - **Area**: `iTerminal.Application.DevelopmentStudio.Workloads`
    - **Evidence**: `DevelopmentProcessRunner.cs` (45 lines) and `LanguageServerLauncher.cs` (41) are at 0% in the unit tests; the end-to-end tests that use them are `RealTools_*`, which CI logs as skipped. The other half of this issue, no end-to-end scenario for the studio, is fixed.
    - **Impact**: a hung child process after cancel, or a launch failure, is not found.
    - **Suggested fix**: a runner test with a child that succeeds, fails, is missing and is cancelled.
    - **Test that would catch it**: none.

18. **QA-51 "Release builds" fails now and then on pull requests**
    - **Severity**: Low
    - **Category**: pipeline
    - **Area**: `iTerminal.Packaging.Linux`, `.github/workflows/release.yml`
    - **Evidence**: run 51517232300 (Linux packages): `MSB4018`, `System.ArgumentException: Specified preset is not supported` in `XZOutputStream.Write` of `Packaging.Targets` 0.1.232; run 51523740487 (macOS disk images, exit 1; #1106 adds a retry); run 51406278016 (publishing, `HTTP 408` on upload). Later runs passed each step.
    - **Impact**: a release can fail for reasons unrelated to the change.
    - **Suggested fix**: none for the upload; for the XZ failure, record whether it recurs and then pin the `liblzma` the task loads (cause not determined).
    - **Test that would catch it**: not applicable.

19. **QA-54 Three resource entries are out of order, and six keys used in code do not exist**
    - **Severity**: Low
    - **Category**: localization
    - **Area**: `iTerminal.Application/Localization/Resources`
    - **Evidence**: no `<data>` entry exists for `Hints.WeatherSearchXaml` (`WeatherModel.cs:119`), `Hints.YouTubeXaml` (`YouTubeModel.cs:96`), `Weather.ConfirmRemoveXaml` (`WeatherModel.cs:270`), `Weather.FoundXaml` (`WeatherModel.cs:360`), `Network.NoAddress` (`NetworkDialog.cs:378`) or `Progress.CancelFooter` (`TransferProgressModel.cs:46`), so each shows the English fallback. All six files have `DevelopmentStudio.MenuGoToCoverage`, `HotKey.Hints.Terminal` and `HotKey.Hints.Shell` before a key that sorts earlier, against the ordering rule in `CLAUDE.md`.
    - **Impact**: six English strings in translated screens; merge conflicts are more likely.
    - **Suggested fix**: add the six keys at their sorted positions and move the three entries.
    - **Test that would catch it**: none; scan literal `UiText.Get` keys and the order of the `.resx` files.

20. **QA-34 One suppression without a reason**
    - **Severity**: Low
    - **Category**: test-quality
    - **Area**: `iTerminal.Test.Support`
    - **Evidence**: `Helper/MarkableTestModel.cs:30`, `#pragma warning disable CS0067` with no comment. Nothing checks that a new pragma has one (174 in the source).
    - **Impact**: small.
    - **Suggested fix**: add the reason.
    - **Test that would catch it**: none.

### What is in good shape

- `iConsole` is at 92.0% lines and 84.8% branches; `iTerminal.Domain` 90.3%, `iTerminal.Application.Games` 89.9%, `iTerminal.Application.Media.Video` 89.0%.
- 24 unit test projects were run here with one failing test, which depends on the machine (QA-49). `iTerminal.Architecture.Tests` (18 tests) passes.
- All resource files are complete in the six languages.
- The SQL studio saves connection profiles without a password (`SqlModels.cs:23-30`), and the Copilot policy approves only reads without asking.
- The Office editor writes beside the file and renames over it, so a failed write leaves the original.
- Two pull requests with fixes for the head failures are open, and both pass on Windows and Linux.

### Suggested order

1. Land #1109 or #1106, then the other after resolving the overlap (QA-40, QA-44, QA-45, part of QA-50).
2. QA-35 (decision for the user).
3. QA-41, QA-42.
4. The flaky and machine-dependent tests: QA-50, QA-49.
5. QA-46, QA-47, QA-48, QA-11, QA-15, QA-52.
6. Coverage: QA-53, QA-32, QA-9. Then QA-51, QA-54, QA-34.

### Status of earlier issues

| Issue | State | Evidence |
| --- | --- | --- |
| QA-4, QA-7, QA-12, QA-38 | Obsolete, removed | the tests were removed with the old application and suite (`3e8376ad`) |
| QA-9 | Open | above |
| QA-10 | Obsolete, removed | `iTerminal.Specifications.Test` no longer exists |
| QA-11 | Open | above |
| QA-13 | Fixed, removed | `ScreenSaver_StartsAfterItsIdleTime_WithTheChosenKind` in `MainScreenTest.cs` |
| QA-15 | Open (warnings fixed, silent catch remains) | above |
| QA-17 | Fixed, removed | no `CS8604` in `PdfSignatureReader.cs` |
| QA-24 | Closed, removed | successful runs take 14.4 min |
| QA-27 | Merged into QA-34, removed | one pragma left |
| QA-28 | Merged into QA-35, removed | above |
| QA-29 | Fixed, removed | `SystemSamplerTest.cs` holds the budgets on a fake clock instead of timing them |
| QA-30 | Fixed, removed | `SystemSettingsService.cs:285` uses `SysSet.EnvUnsupported` |
| QA-31 | Fixed, removed | `StudioModel.cs` calls `token.ThrowIfCancellationRequested()` after each run |
| QA-32 | Partly fixed | above |
| QA-33 | Fixed, removed | the three dialogs no longer exist and `StudioModel.cs` disposes its source; new `S2930` sites are in QA-52 |
| QA-34 | Partly fixed | above |
| QA-35 | Open | above |
| QA-36 | Fixed, removed | no `DapClientTest` or language-server test failure in the window; all pass here |
| QA-37 | Fixed, removed | `UpdateCommandLineTest.cs:232` strips the line endings before looking for a carriage return |
| QA-39 | Fixed, removed | the listed sites are gone; the new warnings are in QA-52 |

### How to reproduce

```bash
gh run list --branch main --workflow "Build and test" --limit 50 --json databaseId,conclusion,createdAt,updatedAt,headSha,event
gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion=="failure")|{name,id:.databaseId}'
gh api repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -E "Failed |Error Message|Failed!"
gh pr list --state merged --limit 14 --json number,headRefName,mergedAt
gh run list --workflow "Build and test" --branch <pull request branch> --json databaseId,conclusion,createdAt,updatedAt

# Build and coverage, on a clean copy (the WiX project is expected to fail)
git archive HEAD | tar -x -C <scratch>/src && cd <scratch>/src
dotnet build iTerminal.slnx -c Release --no-incremental -nologo -v:n > <scratch>/build.log 2>&1
grep -E ": warning " <scratch>/build.log | sed -E 's/^ *[0-9]+>//; s/^\s+//' | sort -u > <scratch>/warnings-unique.txt
dotnet test <project> -c Release --no-build --collect:"XPlat Code Coverage" --settings coverage.runsettings --results-directory <scratch>/cov/<project>
dotnet test iTerminal.Xaml.Test -c Release --no-build --filter "FullyQualifiedName~PageSchemaTest"
```

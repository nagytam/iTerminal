# Feature proposals

The open proposals for iTerminal, ranked. Current state on 2026-12-31: branch `claude/review-agents-file-managers-3d0dee`, commit `c6678dab`. The 7 commits since `61bf425c` (#1121 to #1134) build none of these proposals. Line references in the cited documents are at `61bf425c` unless a document says otherwise.

## How to use this document

Each proposal is one slice that can be delivered as one `/incremental-improvement` pull request. Statuses are Proposed, Planned, Built and Rejected. Only open proposals are listed: built, rejected and superseded ones are removed, and their ids are not used again. The highest id used is **P95**.

Sources are the documents in `Documentation/research/`, `Documentation/QA/qa-overview.md`, `Documentation/mc-parity.md`, `Documentation/file-manager-comparison.md` and the source tree, which is the authority when they disagree. "Design 184", "architecture 89", "QA-55" and "LC-1" are item ids in those documents. The **Check** column says how far the state was confirmed for this list: `S` means the source (or a search of it) was looked at, `D` means it rests on the cited document. Nothing was built, run or tested. "Not found" lists case-insensitive searches of the non-test `*.cs` and `*.xaml` files that found no implementation.

## Proposal index

In rank order. The groups below are the order of work; within a group, higher rows come first.

| Rank | Id | Title | Kind | Size | Check | Status |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | P62 | Make `main` green: the video viewer test | Revision | S | S | Proposed |
| 2 | P25 | Replacing a folder on move or rename asks first and keeps the old folder | Revision | M | S | Proposed |
| 3 | P63 | Depth limit in the OFX reader | Revision | S | S | Proposed |
| 4 | P36 | Free-space check before a copy | Revision | S | S | Proposed |
| 5 | P70 | Verify after copy also on drive transfers | Revision | S | S | Proposed |
| 6 | P26 | Every failed file operation is reported | Revision | S | S | Proposed |
| 7 | P28 | Back up the database before it is recreated | Revision | S | S | Proposed |
| 8 | P32 | Restore the start-up steps in `Program.cs` | Revision | M | S | Proposed |
| 9 | P64 | Replace the third-party files in `Test/FileTypes` | Revision | S | S | Proposed |
| 10 | P65 | Trim the native files from the publish and complete the notices | Revision | M | D | Proposed |
| 11 | P27 | Esc on the progress window really stops the copy | Revision | M | S | Proposed |
| 12 | P29 | A second Enter cannot start a wipe at once | Revision | S | S | Proposed |
| 13 | P66 | The password store opens on the first read | Revision | S | D | Proposed |
| 14 | P30 | SQL studio keeps the database per query window | Revision | S | S | Proposed |
| 15 | P31 | SQL studio asks before unsaved query text is lost | Revision | S | S | Proposed |
| 16 | P34 | SQL studio leaves "running" after a failed or cancelled run | Revision | S | S | Proposed |
| 17 | P35 | Reader threads cannot end the process | Revision | S | S | Proposed |
| 18 | P33 | Say when a folder listing is cut or unreadable | Revision | M | S | Proposed |
| 19 | P37 | Marks survive a file operation | Revision | S | S | Proposed |
| 20 | P71 | Ask before the quote job downloads Chrome | Revision | S | S | Proposed |
| 21 | P54 | A second Copilot approval request waits its turn | Revision | S | S | Proposed |
| 22 | P56 | A downloaded archive entry is never skipped silently | Revision | S | S | Proposed |
| 23 | P57 | Exceptions from drawing and idle handlers are logged | Revision | S | S | Proposed |
| 24 | P4 | WinGet "already installed" for git and yt-dlp | Revision | S | S | Proposed |
| 25 | P59 | Time-outs on regular expressions that read file content | Revision | S | S | Proposed |
| 26 | P72 | A typed result for text that a reader could not extract | Revision | M | D | Proposed |
| 27 | P67 | Cursor stays on the folder just left | Revision | S | S | Proposed |
| 28 | P40 | List a folder off the key path | Revision | M | S | Proposed |
| 29 | P68 | Type-to-search in the file panel | Revision | M | S | Proposed |
| 30 | P69 | Local panels follow outside changes | Revision | M | S | Proposed |
| 31 | P39 | F3 and F4 read off the key path, with a size limit | Revision | M | S | Proposed |
| 32 | P48 | Code pages and line wrap in the F3 text viewer | Revision | M | S | Proposed |
| 33 | P38 | Bracketed paste | New | M | S | Proposed |
| 34 | P41 | Focus visible in the Dark and Mainframe themes | Revision | M | S | Proposed |
| 35 | P73 | Credit Open-Meteo and Wikipedia on screen | Revision | S | S | Proposed |
| 36 | P74 | No offline tile saving from the default OpenStreetMap server | Revision | S | S | Proposed |
| 37 | P75 | Say that RAR is trial software before installing it | Revision | S | D | Proposed |
| 38 | P76 | Opt-in for the location, weather and quote requests | Revision | S | S | Proposed |
| 39 | P77 | Show a model's licence before it is downloaded | Revision | S | S | Proposed |
| 40 | P78 | Say that an operation is running, and show delete progress | Revision | M | D | Proposed |
| 41 | P79 | Skip or retry a failed item in a batch | Revision | M | D | Proposed |
| 42 | P80 | Undo a multi-rename | Revision | M | D | Proposed |
| 43 | P81 | The overwrite question shows size and date of both files | Revision | S | D | Proposed |
| 44 | P82 | Marked rows carry a mark that is not only colour | Revision | S | D | Proposed |
| 45 | P83 | Show the sort order in the panel frame | Revision | S | D | Proposed |
| 46 | P47 | Translate the file-operation warnings and the menu titles | Revision | M | D | Proposed |
| 47 | P60 | Add the missing resource keys and restore their order | Revision | S | S | Proposed |
| 48 | P84 | A list of past notifications | New | M | D | Proposed |
| 49 | P42 | Scroll SQL results and the debugger variables | Revision | S | S | Proposed |
| 50 | P43 | Break all and remove a watch in the debugger | Revision | S | S | Proposed |
| 51 | P44 | Test results per test in the studio | Revision | M | S | Proposed |
| 52 | P45 | Choose the JDK in the studio | Revision | S | S | Proposed |
| 53 | P46 | A background build keeps the output on screen | Revision | S | S | Proposed |
| 54 | P7 | Commit signature status in the Git client dialog | Revision | S | S | Proposed |
| 55 | P85 | Report a key binding that collides with a default key | Revision | M | D | Proposed |
| 56 | P86 | Evidence command descriptions match what they do | Revision | S | D | Proposed |
| 57 | P87 | The list controls take one snapshot per draw | Revision | S | D | Proposed |
| 58 | P5 | Idle render, key and repaint polling | Revision | M | S | Proposed |
| 59 | P88 | The key bar recomputes only when something changed | Revision | S | D | Proposed |
| 60 | P89 | Read the selected contact once per draw | Revision | S | S | Proposed |
| 61 | P90 | The start-up splash passes the first key on | Revision | S | D | Proposed |
| 62 | P11 | Redaction helper before text goes to a model | New | S | S | Proposed |
| 63 | P49 | Conditional WebDAV overwrite with If-Match | New | M | S | Proposed |
| 64 | P50 | Resumed downloads for the HTTP drives | New | M | S | Proposed |
| 65 | P91 | Resume of FTP downloads with `REST` | New | M | S | Proposed |
| 66 | P51 | WebDAV free space and quota | New | S | S | Proposed |
| 67 | P92 | SSH keyboard-interactive login | New | M | S | Proposed |
| 68 | P52 | Regular expression replace in multi-rename | New | S | S | Proposed |
| 69 | P16 | Run to cursor in the debugger | New | S | S | Proposed |
| 70 | P17 | Python debugging stays in project code by default | Revision | S | S | Proposed |
| 71 | P12 | Token counts in the AI bar | New | S | S | Proposed |
| 72 | P14 | `NO_COLOR` and colour-depth fallback | New | M | S | Proposed |
| 73 | P93 | Terminal restore and notice after a crash | New | M | S | Proposed |
| 74 | P18 | Model metadata and licence from a GGUF header | New | S | S | Proposed |
| 75 | P19 | A choice of Whisper model size | New | M | S | Proposed |
| 76 | P13 | Reranker for the meaning search | New | M | S | Proposed |
| 77 | P15 | Wait dialog primitive | New | S | S | Proposed |
| 78 | P94 | Read-only Home Assistant drive | New | M | S | Proposed |
| 79 | P58 | The Linux job runs every unit test project | Revision | S | S | Proposed |
| 80 | P95 | Parallel generator tests | Revision | S | D | Proposed |
| 81 | P61 | Make the music folder test independent of the account | Revision | S | S | Proposed |
| 82 | P22 | NuGet audit warnings fail the build | Revision | S | S | Proposed |
| 83 | P2 | Remove the 30 s race in `BlockingCompletionModelTest` | Revision | S | S | Proposed |
| 84 | P3 | Injectable `aplay` timeout | Revision | S | S | Proposed |
| 85 | P21 | Analyzer line into `Directory.Build.props` | Revision | S | S | Proposed |
| 86 | P23 | Move the studio-only types out of the shared workload layer | Revision | S | D | Proposed |

## Fix first

A red main, data loss, crashes, lost start-up and transfer safety, and licence breaches.

### P62. Make `main` green: the video viewer test (Revision, S)

- **Why**: Every run on `main`, and on every branch with the change, fails, so no other proposal can show a green check.
- **Evidence**: QA-55. `iTerminal.Xaml.Test/MainScreenTest.cs` still waits for `/ 00:02` (`c6678dab`, where the run on `main` fails on this one test); the progress line no longer draws `/`.
- **Where**: That test only.
- **Slice**: Wait for the length after the progress bar.
- **Risks**: Needs `ffmpeg` to run; without it the test is skipped. QA-35 (merging before checks finish) is a setting for the user.

### P25. Replacing a folder on move or rename asks first and keeps the old folder (Revision, M)

- **Why**: F6 or rename onto an existing folder asks the question used for a file, then deletes the target folder for good before the move.
- **Evidence**: Design 184. `iTerminal.Infrastructure/Services/FileSystemService.cs` (`Directory.Delete(..., recursive: true)`, then `Directory.Move`).
- **Where**: `FileSystemService`, `FileConflictResolver`, `ShellViewModel`, the conflict texts.
- **Slice**: Say that the folder and its content will be replaced; move the old folder aside and delete it only after the move succeeded, else restore it. Merge as a choice and the Recycle Bin are later slices.
- **Risks**: A move across volumes fails in `Directory.Move` (unverified at run time); six `.resx` files.

### P63. Depth limit in the OFX reader (Revision, S)

- **Why**: Viewing a 300 KB crafted OFX or QFX file ends the application with a stack overflow that cannot be caught.
- **Evidence**: QA-56. `iTerminal.Application.Formats/Ofx/OfxElement.cs` (`Build` nests without limit, `Descendants` recurses).
- **Where**: `OfxElement`.
- **Slice**: Stop nesting past a fixed depth and show the file as damaged; a test with a deeply nested input.
- **Risks**: Real OFX files are shallow; keep the limit well above them.

### P36. Free-space check before a copy (Revision, S)

- **Why**: A copy larger than the free space runs until the disk is full. The console screen checked this; the XAML screen does not.
- **Evidence**: Design 187; `mc-parity.md` item 17; `file-manager-comparison.md` item 25. `TransferSpaceGuard` is used only by the task classes in `iTerminal.Presentation/Tasks/`.
- **Where**: `ShellViewModel`, `TransferSpaceGuard`.
- **Slice**: Compare the measured total with `IFreeSpaceFileSystem` for the target and ask before starting.
- **Risks**: A UNC or remote target may report no free space: then do not ask. P70 covers the verify half.

### P70. Verify after copy also on drive transfers (Revision, S)

- **Why**: With *Verify after copy* ticked, a transfer to or from a drive is not verified and nothing says so.
- **Evidence**: `mc-parity.md` item 17; `file-manager-comparison.md` item 25. `ShellViewModel.TransferAsync` calls `TransferWithDrivesAsync` without the `verify` flag.
- **Where**: `ShellViewModel.Drives.cs`.
- **Slice**: Pass the flag and compare by reading the copy back; where a drive cannot be read back, say that the file was not verified.
- **Risks**: A second download costs traffic; say so next to the box. Test with the memory drive.

### P26. Every failed file operation is reported (Revision, S)

- **Why**: A copy or delete that fails with anything but an I/O or access error ends without a message, and the user may delete the source.
- **Evidence**: Architecture 89; design 188. The filter in `RunReportingAsync` (`iTerminal.Presentation.Xaml/Commands/FileCommands.cs`).
- **Where**: `FileCommands`, `MainScreen.Transfers.cs`, `ShellViewModel`.
- **Slice**: Catch all but cancellation, log with Serilog, show the message dialog, and list both panels again in a `finally`. Skip and Retry are P79.
- **Risks**: The dialog is raised from a worker; test with a drive that throws `InvalidOperationException`.

### P28. Back up the database before it is recreated (Revision, S)

- **Why**: A release that touches an entity, or one passing start-up error, deletes labels, recipes, breakpoints and the playing queue without a word.
- **Evidence**: Architecture 33, steps 1 and 2. `catch (Exception) { await RecreateAsync(); }` in `DatabaseInitializationHostedService.cs`; no `.bak`.
- **Where**: `DatabaseInitializationHostedService`, `SettingsService`, the start-up warning service.
- **Slice**: Copy the file to `iTerminal.sqlite.bak` before any delete, log it, add a start-up warning, mark settings dirty after a recreate. Separate user-data database is left out.
- **Risks**: The backup must not overwrite a good one on a second failing start; `-wal` files; tests with user rows.

### P32. Restore the start-up steps in `Program.cs` (Revision, M)

- **Why**: Restart as administrator closes the app and nothing starts it again; `--update` and `--help` start the interface; the warm-ups never run.
- **Evidence**: Architecture 88 and 18; profiling 26. `iTerminal/Program.cs` calls none of `PendingRelaunch`, `LaunchOptions`, `UpdateCommandLine`; `3e8376ad^:iTerminal/Program.cs` is the earlier sequence.
- **Where**: A `StartupSequence` class in `iTerminal.Composition`; `Program.cs`.
- **Slice**: Parse, wait for parent, `--update`, unlock, warm-up and relaunch, with a test for `--help`, `--update` and a pending relaunch. A container build test (architecture 18) follows.
- **Risks**: Start-up order; the database lock of an elevated copy; no password prompt on the key path.

### P64. Replace the third-party files in `Test/FileTypes` (Revision, S)

- **Why**: The public repository publishes a commercial MP3, the Lena image and a GPL program without licence text.
- **Evidence**: LC-2, LC-3. `Test/FileTypes/iTerminal.zip` (`Lena.png`, a commercial song) and `rufus-4.6p.exe` are tracked.
- **Where**: `Test/FileTypes/` and its `README.md`.
- **Slice**: Rebuild the zip from generated files (keep the name and a `Lena.png` entry, or update the paths in `iConsole.Test/Data/UrlTest.cs`) and delete Rufus.
- **Risks**: Git history keeps the old files; rewriting it is a decision for the user.

### P65. Trim the native files from the publish and complete the notices (Revision, M)

- **Why**: The Windows packages ship GPL and OpenSSL 1.1.1 binaries without their licences, source or notices.
- **Evidence**: LC-1, LC-4; architecture 4. `imobiledevice-net` 1.3.17 in `iTerminal.Infrastructure.csproj`.
- **Where**: The publish targets, `iTerminal.ThirdPartyNotices`.
- **Slice**: Remove the tools and libraries the drive does not load; add licence and source links for what stays, plus the whisper.cpp and ggml notices.
- **Risks**: Which libraries are needed must be tested with a device (unverified); a GPL library that must stay is a user decision. `Package.wxs` packs the whole publish.

### P27. Esc on the progress window really stops the copy (Revision, M)

- **Why**: Esc on a large folder or file closes the window, the copy runs to the end and the status says "Copied"; a move still removes the source.
- **Evidence**: Design 185, 189; architecture 36. `ShellViewModel` checks the token once per top-level row.
- **Where**: `FileSystemService`, `ShellViewModel`, `TransferProgressDialog`.
- **Slice**: Token-aware local copy per file that removes a partial file; the window says "Stopping" until the work ends. The stop question and finer progress are left out.
- **Risks**: Keep the attributes and time stamps `File.Copy` keeps; cancellation mid-folder.

### P29. A second Enter cannot start a wipe at once (Revision, S)

- **Why**: A repeated or held Enter arms and runs the wipe before the warning and the total are read.
- **Evidence**: Design 191. `Confirm()` in `iTerminal.Presentation.Xaml/Models/ProtectModels.cs` has no time guard.
- **Where**: The wipe model and dialog.
- **Slice**: Ignore Enter within 400 ms of arming and until the count has ended, with an injected `ITimeProvider`.
- **Risks**: Do not block the key handler.

### P66. The password store opens on the first read (Revision, S)

- **Why**: After a start, saved Azure, Dropbox, OneDrive and Google Drive sign-ins and the AI key look missing.
- **Evidence**: Architecture 97. `PasswordManager.GetSecret` answers null for "locked" and for "missing".
- **Where**: `iTerminal.Infrastructure/Services/PasswordManager.cs` and the five drive copies of the rule.
- **Slice**: `GetSecret`, `SaveSecret` and `List` call `Unlock()` first; do not cache a null key; one closed-store test per missing caller.
- **Risks**: The first read must not be on the key path; a YubiKey-sealed store still needs its own unlock.

### P30. SQL studio keeps the database per query window (Revision, S)

- **Why**: Expanding another database in the object tree changes where the next F5 runs.
- **Evidence**: Dev item 126. `SqlStudioModel` calls `ChangeDatabaseAsync` on the shared session.
- **Where**: `SqlStudioModel`, `SqlQueryWindow`.
- **Slice**: Each window stores its database and switches to it, inside the same gate, before it runs.
- **Risks**: SQL Server only; a fake `ISqlDatabase` test.

### P31. SQL studio asks before unsaved query text is lost (Revision, S)

- **Why**: Esc closes the SQL studio and discards every query window without a question.
- **Evidence**: Dev item 127. `SqlStudioDialog.Close` disposes the model (`iTerminal.Application.DevelopmentStudio.Xaml/Dialogs/SqlStudioDialogs.cs`).
- **Where**: That dialog and model.
- **Slice**: A y/n question when any window holds text. Saving query files (dev item 116) is left out.
- **Risks**: Esc layering; six `.resx` files.

### P34. SQL studio leaves "running" after a failed or cancelled run (Revision, S)

- **Why**: After a failed or cancelled run every later F5 answers "A batch is already running".
- **Evidence**: Architecture 93. `_run` is cleared only after a successful pass in `SqlStudioModel.Execute`.
- **Where**: `SqlStudioModel`.
- **Slice**: Clear `_run` and `IsRunning` in a posted `finally`; a fake database that throws `OperationCanceledException`.
- **Risks**: Order of status messages.

### P35. Reader threads cannot end the process (Revision, S)

- **Why**: One malformed terminal sequence or debugger header ends iTerminal with unsaved text and running copies.
- **Evidence**: Architecture 79, step 1. `iConsole/Pty/WindowsPseudoTerminal.cs`; the filter in `.../Services/Dap/DapClient.cs` omits `FormatException` and `OverflowException`.
- **Where**: Those two files.
- **Slice**: Catch, log and end the session, as `LinuxPseudoTerminal` does.
- **Risks**: The Windows path cannot be run on Linux.

### P33. Say when a folder listing is cut or unreadable (Revision, M)

- **Why**: A folder with more than 10 000 entries shows only part, and an unreadable folder looks empty; Mark all and delete act on the cut set.
- **Evidence**: Design 202. `MaxEntries = 10_000` in `ShellViewModel.cs`; `DirectoryLister` swallows read errors.
- **Where**: `IDirectoryLister`, `ShellViewModel`, the panel frame.
- **Slice**: The lister reports "cut" and the error; the panel shows both. Removing the cap waits for P83.
- **Risks**: Six `.resx` files; completion uses the same lister.

### P37. Marks survive a file operation (Revision, S)

- **Why**: Rows skipped at a conflict or left by a cancel lose their mark, as do the marks in the other panel.
- **Evidence**: Design 53. `PanelModel.Relist` keeps only the cursor.
- **Where**: `PanelModel`, `ShellViewModel`.
- **Slice**: Carry marks over by name and clear only the rows the operation finished.
- **Risks**: Name comparison on case-sensitive file systems.

## Other defects

Functions that fail, hang or act without consent.

### P71. Ask before the quote job downloads Chrome (Revision, S)

- **Why**: On a machine without Chrome, starting iTerminal downloads about 150 MB unasked, also for a user who declined it.
- **Evidence**: Architecture 98; QA-57; LC-10. `OnlineQuoteJob.cs` calls `RequestChromeInstall`.
- **Where**: `RuntimeDependencyService`, `OnlineQuoteJob`, the quote indicator.
- **Slice**: The service refuses a skipped dependency and otherwise raises the offer; the indicator says a browser is needed.
- **Risks**: Quotes stay empty until accepted.

### P54. A second Copilot approval request waits its turn (Revision, S)

- **Why**: When the agent asks twice before an answer, the first request is never answered and the turn hangs.
- **Evidence**: QA-46. A single `_asked` field in `iTerminal.Application.DevelopmentStudio.Xaml/Models/CopilotModel.cs` (concurrent calls by the SDK unverified).
- **Where**: `CopilotModel`.
- **Slice**: Queue the requests and show one at a time; a test with two concurrent calls.
- **Risks**: Cancel must complete every queued request.

### P56. A downloaded archive entry is never skipped silently (Revision, S)

- **Why**: A runtime download can be incomplete while the install reports success.
- **Evidence**: QA-11. `ArchivePaths.cs` refuses a name with `:`; `ReleaseArchive.cs` skips a refused entry.
- **Where**: `ReleaseArchive`.
- **Slice**: Fail with the entry name; tests for `a:b.txt` and `../x`.
- **Risks**: Decide whether a colon is allowed outside Windows.

### P57. Exceptions from drawing and idle handlers are logged (Revision, S)

- **Why**: A dialog whose `OnIdle` or `Draw` throws stops updating and nothing says why.
- **Evidence**: QA-15; architecture 57. Empty `catch` around `control.OnIdle()` in `iConsole/Controls/Control.cs`.
- **Where**: `Control`, the diagnostics service.
- **Slice**: Record the exception once per control type.
- **Risks**: The loops run often: no log flood.

### P4. WinGet "already installed" for git and yt-dlp (Revision, S)

- **Why**: On Windows an install is reported failed when WinGet says the package is already there.
- **Evidence**: Architecture 42, step 1. `GitRuntimeDependency` keeps its own `GitInstallPlan`; `YtDlpRuntimeDependency` likewise (architecture statement).
- **Where**: Both dependencies, `SystemPackageInstallPlan`.
- **Slice**: Share the exit-code rule with the ffmpeg dependency; unit tests on the codes.
- **Risks**: The failure is unverified at run time.

### P59. Time-outs on regular expressions that read file content (Revision, S)

- **Why**: A crafted mail header or bibliography file may stall a viewer.
- **Evidence**: QA-52 (`S6444`). `Mail/MailHeaderSummary.cs`, `Bibliography/BibTexSummary.cs` in `iTerminal.Application.Formats/` (a stall was not shown).
- **Where**: Those two files.
- **Slice**: Add a match time-out and show what could not be read.
- **Risks**: A time-out must not end the viewer.

### P72. A typed result for text that a reader could not extract (Revision, M)

- **Why**: The document index recognises a failed read by an English sentence, so rewording it makes the index store the error as content.
- **Evidence**: Architecture 99. `ReaderTextExtractor.cs` in `iTerminal.Infrastructure/Documents/Extractors/`.
- **Where**: `iTerminal.Application.Formats` readers, the extractors.
- **Slice**: A `ReaderText` result type, used by the base extractor and one reader; the other readers follow.
- **Risks**: What F3 shows for a damaged file; `DamagedFileRegressionTest`.

## Panel behaviour and responsiveness

What the XAML move lost, and work on the key path. These are what a file manager user meets every minute.

### P67. Cursor stays on the folder just left (Revision, S)

- **Why**: Going up puts the cursor on the first row, so walking sibling folders costs a search each time.
- **Evidence**: Design 222; `mc-parity.md` item 24; `file-manager-comparison.md` item 36. `ShellViewModel.GoUp` passes no name.
- **Where**: `ShellViewModel`, `PanelModel`.
- **Slice**: Select the child's name after `GoUp`, also on drives. Remembering a cursor per folder is left out.
- **Risks**: End-to-end test.

### P40. List a folder off the key path (Revision, M)

- **Why**: Entering a folder on a slow share stops the whole screen until the listing returns.
- **Evidence**: Design 203; profiling 24. `ShellViewModel.Navigate` reads directly.
- **Where**: `ShellViewModel`, the file panel.
- **Slice**: List on a background task, keep the old rows with a busy mark, apply only when the panel still shows that folder.
- **Risks**: Stale results; many tests assume a synchronous listing. P33 first.

### P68. Type-to-search in the file panel (Revision, M)

- **Why**: The only ways to a name in a long folder are the arrows, paging and F7.
- **Evidence**: Design 221; `mc-parity.md` item 24; `file-manager-comparison.md` item 35. `EntryList` does not set `EnableTypeAhead`.
- **Where**: `FilePanel`, a shared matcher taken from `ListBox`.
- **Slice**: Alt+printable moves to the next matching name, prefix shown in the frame, Esc clears it; Alt+P and Alt+N stay.
- **Risks**: Key routing: test with a real panel.

### P69. Local panels follow outside changes (Revision, M)

- **Why**: A file saved by another program does not appear until Ctrl+R, and marks act on an old list.
- **Evidence**: Design 223; `mc-parity.md` item 25; `file-manager-comparison.md` item 37. The only `FileSystemWatcher` is in the retired `ContentModelFileSystem`.
- **Where**: A watcher service, `ShellViewModel`, `PanelModel.Relist`.
- **Slice**: Watch local panel folders, coalesce events, re-list in the background. After P40 and P37.
- **Risks**: Event floods; network shares; sandbox.

### P39. F3 and F4 read off the key path, with a size limit (Revision, M)

- **Why**: F3 or F4 on a large log or disk image freezes the screen and can fail without a message.
- **Evidence**: Design 204. `FileSystemService.ReadFileAsync` is `File.ReadAllBytes`.
- **Where**: `ViewerModel`, `EditorModel`, `MainScreen`.
- **Slice**: Read on a background task with a "Reading" state; above a limit open hex over a stream, or refuse. Paging is left out.
- **Risks**: Stale results; the F4 encoding checks must be kept.

### P48. Code pages and line wrap in the F3 text viewer (Revision, M)

- **Why**: A file that is not UTF-8 cannot be read correctly in F3, though F4 now keeps its encoding.
- **Evidence**: Design 206. `ViewerModel` decodes with `Encoding.UTF8`.
- **Where**: `ViewerModel`, `ViewerDialog`.
- **Slice**: Code page choice and wrap with `TextEncodings`. Follow, log history and the query line are later slices.
- **Risks**: Key choice. After P39.

### P38. Bracketed paste (New, M)

- **Why**: A terminal paste arrives as keys, so a newline presses the default button of a dialog.
- **Evidence**: Design 5; security item 81; console overview, older-comparison item 2.
- **Where**: The input plug-ins, the key router, `TextBox.InsertText`, `IInputInjector`.
- **Slice**: Enable mode 2004 in the POSIX input and deliver a paste as one event. Windows console input is left out.
- **Risks**: `ConsoleOwnership` must switch the mode off for a child shell.
- **Not found**: `BracketedPaste`, `2004h`.

### P41. Focus visible in the Dark and Mainframe themes (Revision, M)

- **Why**: The focused check box, the menu letters and in Mainframe the focused button are black on black.
- **Evidence**: Design 205 (also 37). `SelectedFocusedForeground = Color.Black` in `iConsole/Display/ColorScheme.cs`.
- **Where**: `ColorScheme`, `ThemeService` and the users of the role.
- **Slice**: An accent colour role and a contrast test per theme.
- **Risks**: Every control that uses the role.

## Legal and consent, small changes

Each keeps the use of a free service or download within its terms. Not legal advice; see the legal overview.

### P73. Credit Open-Meteo and Wikipedia on screen (Revision, S)

- **Why**: Data under CC BY and CC BY-SA is shown without the credit the licences ask for.
- **Evidence**: LC-9, LC-16. No `Open-Meteo` string in the weather pages or `AppStrings.resx`.
- **Where**: The weather and encyclopedia XAML pages.
- **Slice**: One source and licence line in each.
- **Risks**: Six `.resx` files; width at 80 columns.
- **Not found**: `CC BY`, `creativecommons`.

### P74. No offline tile saving from the default OpenStreetMap server (Revision, S)

- **Why**: The tile policy forbids offline download, and a breach can block the application for everyone.
- **Evidence**: LC-8. `MapModel.StartSavingForOffline`; `MapStore.DefaultTileUrl` is `tile.openstreetmap.org`.
- **Where**: `MapModel`, `MapPageModel`.
- **Slice**: Refuse with the reason unless the tile URL is another server; `.mbtiles` files stay.
- **Risks**: Six `.resx` files.

### P75. Say that RAR is trial software before installing it (Revision, S)

- **Why**: One Enter at start-up installs a 40-day trial and accepts its licence agreements.
- **Evidence**: LC-11. `SystemPackageInstallPlan.cs` passes `--accept-package-agreements`.
- **Where**: `RarRuntimeDependency`, `UnrarRuntimeDependency`, the dependency dialog.
- **Slice**: State the trial and price in the purpose text, start the tick off, show the licence link.
- **Risks**: Six `.resx` files.

### P76. Opt-in for the location, weather and quote requests (Revision, S)

- **Why**: Requests start at start-up with no switch, one over plain HTTP, to services limited to non-commercial use.
- **Evidence**: LC-12, LC-6, LC-7. `WeatherJob.cs` calls `http://ip-api.com`.
- **Where**: `WeatherJob`, `OnlineQuoteJob`, settings, `PRIVACY.md`.
- **Slice**: One setting each, asked at first use. Choosing other providers is left out.
- **Risks**: Default on or off is a decision for the user (LC-6, LC-7).

### P77. Show a model's licence before it is downloaded (Revision, S)

- **Why**: Each model has its own licence and none is shown in the model dialog.
- **Evidence**: LC-20; AI item 24. No licence text in `AiModelsDialog`.
- **Where**: `AiModelsDialog`, `LlamaCppModelCatalog`.
- **Slice**: Licence name and model page link for catalogue models; Ollama models get the library link.
- **Risks**: Six `.resx` files.

## Feedback, safety and usability

### P78. Say that an operation is running, and show delete progress (Revision, M)

- **Why**: A delete shows nothing while it runs, and a second F8 is dropped without a word.
- **Evidence**: Design 186, 214. `FileCommands.Begin` returns false silently.
- **Where**: `FileCommands`, `ShellViewModel`, `TransferProgressDialog`.
- **Slice**: A status message when `Begin` refuses, and the progress window for delete. Task manager integration is left out.
- **Risks**: Cancel must leave a partly deleted tree explained.

### P79. Skip or retry a failed item in a batch (Revision, M)

- **Why**: One locked file in two hundred stops the rest, and the message does not say how many were done.
- **Evidence**: Design 188. After P26.
- **Where**: `ShellViewModel`, `IErrorPromptService`.
- **Slice**: Catch per row, ask Skip, Skip all, Retry or Cancel, end with the count done.
- **Risks**: Cancel and move semantics.

### P80. Undo a multi-rename (Revision, M)

- **Why**: After a multi-rename or an F6 move, Ctrl+Z says there is nothing to undo or undoes an older rename.
- **Evidence**: Design 190; `mc-parity.md` item 3; `file-manager-comparison.md` item 5.
- **Where**: `ShellViewModel`.
- **Slice**: Record the pairs of the last rename or multi-rename and undo them in reverse; forget the record when another operation runs. A move journal is a later slice.
- **Risks**: A target that changed meanwhile must not be overwritten.

### P81. The overwrite question shows size and date of both files (Revision, S)

- **Why**: Keep newer and Keep larger are offered without either value.
- **Evidence**: Design 47; design survey item 193.
- **Where**: `FileConflictResolver`, `ConflictPromptDialog`.
- **Slice**: Two lines for source and target and focus on Skip.
- **Risks**: A remote target may have no date; #1132 changed this dialog on `origin/main`.

### P82. Marked rows carry a mark that is not only colour (Revision, S)

- **Why**: On a monochrome or light palette the user cannot see which rows F8 will delete.
- **Evidence**: Design 34. `EntryList` draws marked rows by colour and bold.
- **Where**: `EntryList`.
- **Slice**: A glyph in the row's first cell and a `ScreenBuffer` assertion.
- **Risks**: Name column alignment.

### P83. Show the sort order in the panel frame (Revision, S)

- **Why**: A panel left sorted by date or size looks like a wrongly sorted name list.
- **Evidence**: Design 225.
- **Where**: `PanelModel`.
- **Slice**: Add the order to the footer when it is not Name ascending.
- **Risks**: Width of the footer.

### P47. Translate the file-operation warnings and the menu titles (Revision, M)

- **Why**: A German or Hungarian user reads English titles, errors and the warning that a wipe cannot be undone.
- **Evidence**: Design 192, 207; QA-42 (54 of 156 menu titles have no key).
- **Where**: `FileOperationModels`, `ProtectModels`, `FileOperationDialogs`, `MainScreen.xaml` keys.
- **Slice**: File-operation texts and menu keys first, with a test that every literal menu title has a key. Literal page attributes are the next slice.
- **Risks**: Six `.resx` files; German width.

### P60. Add the missing resource keys and restore their order (Revision, S)

- **Why**: Seven strings show English in translated screens and three entries break the sorted order.
- **Evidence**: QA-54. `Progress.CancelFooter`, `Network.NoAddress` and others have no entry.
- **Where**: The six `AppStrings*.resx` files.
- **Slice**: Add the keys, move the entries, add a test for both.
- **Risks**: Merge conflicts with other string work.

### P84. A list of past notifications (New, M)

- **Why**: A failure toast is cut at three lines, lasts ten seconds and cannot be read again.
- **Evidence**: Design 30. `INotificationService.History` has no screen.
- **Where**: A XAML dialog, a palette command.
- **Slice**: The history with full text and "Dismiss all".
- **Risks**: Six `.resx` files.
- **Not found**: `NotificationHistory` dialog.

### P42. Scroll SQL results and the debugger variables (Revision, S)

- **Why**: Result rows and locals below the pane cannot be seen.
- **Evidence**: Dev items 125, 130. `iTerminal.Presentation.Xaml/Controls/LinesControl.cs` has no scrolling.
- **Where**: `LinesControl` or a subclass; two dialogs.
- **Slice**: Vertical scroll, and horizontal scroll for SQL results. A grid is left out.
- **Risks**: The control is shared with other screens.

### P43. Break all and remove a watch in the debugger (Revision, S)

- **Why**: A running program cannot be stopped to look at it, and an added watch cannot be removed.
- **Evidence**: Dev items 77, 79. `DebugSession.PauseAsync` has no caller.
- **Where**: `DebugModel`, `DebugDialog`.
- **Slice**: One key to break and one to remove the selected watch.
- **Risks**: Function keys or plain letters.

### P44. Test results per test in the studio (Revision, M)

- **Why**: After a test run the studio shows a count and raw text, not which test failed.
- **Evidence**: Dev items 15, 16, 102. `TestOutputParser.ParseOutcomes` has no caller.
- **Where**: `StudioModel`, `StudioDialog`.
- **Slice**: A flat list of tests with outcomes; Enter opens the failure. The tree is left out.
- **Risks**: Output parsing per language; stale runs.

### P45. Choose the JDK in the studio (Revision, S)

- **Why**: An installed JDK cannot be chosen.
- **Evidence**: Dev item 113. `ISdkManager.UseJavaHome` has no caller in the studio.
- **Where**: `StudioModel`, `SdkDialog`.
- **Slice**: Pass the chosen home in `WorkloadSettings` and set it from the SDK dialog.
- **Risks**: A stored path that no longer exists.

### P46. A background build keeps the output on screen (Revision, S)

- **Why**: Saving a file can replace a test log while it is being read.
- **Evidence**: Dev item 114. `StudioModel` starts "Background build" through the path that clears the output.
- **Where**: `StudioModel`.
- **Slice**: A background run writes to its own buffer until the user starts a command.
- **Risks**: Say which errors the list shows.

### P7. Commit signature status in the Git client dialog (Revision, S)

- **Why**: The Git client shows commits but not whether they are signed and verified.
- **Evidence**: Security item 10. `GitService` reads `%G?`; `GitModel` does not show it.
- **Where**: `GitModel`, the Git client dialog.
- **Slice**: One status column; no key trust management, no network.
- **Risks**: A bad signature must render, not throw; six `.resx` files.

### P85. Report a key binding that collides with a default key (Revision, M)

- **Why**: `keymap.json` accepts a chord another command already uses, and one of the two becomes unreachable without a word.
- **Evidence**: Design 13; architecture 81; `file-manager-comparison.md` item 6.
- **Where**: The key map start-up service, `CommandCatalog`.
- **Slice**: Walk the built tree and report shared keys in the existing toast. An end-to-end uniqueness test of the default chords comes with it.
- **Risks**: The first run may find real collisions.

### P86. Evidence command descriptions match what they do (Revision, S)

- **Why**: F1 and the palette describe evidence features that do not exist.
- **Evidence**: Design 211. `EvidenceCommands.cs`.
- **Where**: That file and `CmdDesc.` keys.
- **Slice**: Correct the two descriptions.
- **Risks**: Six `.resx` files.

## Performance

Measured in the profiling overview unless stated.

### P87. The list controls take one snapshot per draw (Revision, S)

- **Why**: A 10 000-file panel allocates about 38 MB a second at idle.
- **Evidence**: Profiling 25; design 2.
- **Where**: `ListBox`, `ListBoxModel`, `EntryList`.
- **Slice**: One snapshot per draw and event, rows painted once; a test that counts `ListItems` reads.
- **Risks**: The list changes on another thread during a draw.

### P5. Idle render, key and repaint polling (Revision, M)

- **Why**: An idle application writes a full frame each second and uses a measurable share of a core.
- **Evidence**: Profiling 1; architecture 56. `Thread.Sleep(1)` in `ControlRendererJob`, `ConsoleBufferRendererJob`, `KeyboardEventPublisherJob`.
- **Where**: `iConsole/Jobs/*`, the POSIX input job.
- **Slice**: Wait on a signal with a timeout and lengthen the fallback repaint, one loop per pull request.
- **Risks**: Missed repaints leave stale text; check render dumps.

### P88. The key bar recomputes only when something changed (Revision, S)

- **Why**: The key bar copies the command list on every idle pass.
- **Evidence**: Profiling 27; design 209.
- **Where**: `KeyBar`.
- **Slice**: Recompute on focus, tree, folder, modifier or language change.
- **Risks**: A button that does not update.

### P89. Read the selected contact once per draw (Revision, S)

- **Why**: With a few thousand contacts each key sorts the store once per row.
- **Evidence**: Design 86 (cost not measured). `Selected?.Id` inside a predicate in `ContactsDialog.cs`.
- **Where**: `ContactsDialog`.
- **Slice**: Read it into a local; a test with 3 000 contacts.
- **Risks**: None.

### P90. The start-up splash passes the first key on (Revision, S)

- **Why**: For 4.5 s every key is swallowed.
- **Evidence**: Profiling 21.
- **Where**: `SplashDialog`, `MainScreen`.
- **Slice**: Close on any key and hand the key to the panel.
- **Risks**: Keys typed ahead must not trigger a destructive action.

## New features

### P11. Redaction helper before text goes to a model (New, S)

- **Why**: Terminal output and file content sent to a provider can carry tokens and keys.
- **Evidence**: AI items 30, 79.
- **Where**: The AI services in `iTerminal.Presentation/AI/`.
- **Slice**: A pattern function wired into one caller, with a count shown. Other callers follow.
- **Risks**: False negatives: say it is best effort.
- **Not found**: `Redact`.

### P49. Conditional WebDAV overwrite with If-Match (New, M)

- **Why**: A save over a file that someone else changed overwrites their change silently.
- **Evidence**: Network item 25.
- **Where**: `WebDavFileSystemService` and the save path.
- **Slice**: Read `getetag`, send `If-Match` on overwrite, report 412. Locking (network 24) is left out.
- **Risks**: Servers without entity tags.
- **Not found**: `getetag`.

### P50. Resumed downloads for the HTTP drives (New, M)

- **Why**: An interrupted download from a cloud or WebDAV drive starts from byte zero.
- **Evidence**: Network item 11; `mc-parity.md` item 13.
- **Where**: `HttpFileSystemServiceBase`, `WebDavFileSystemService`.
- **Slice**: `Range` with `If-Range` into a partial file. Uploads are left out.
- **Risks**: A server that ignores `Range` must not append a whole file.
- **Not found**: `RangeHeaderValue` on a request, `If-Range`.

### P91. Resume of FTP downloads with `REST` (New, M)

- **Why**: A broken FTP download starts again from zero.
- **Evidence**: Network item 17.
- **Where**: `FtpFileSystemService`.
- **Slice**: Resume a download from a partial file; uploads are left out.
- **Risks**: Whether FluentFTP takes an offset is unverified. After P50 (same partial-file rule).
- **Not found**: `ResumePosition`, `ContentOffset`.

### P51. WebDAV free space and quota (New, S)

- **Why**: The WebDAV drive shows no free space, so no guard can check it.
- **Evidence**: Network item 23.
- **Where**: `WebDavFileSystemService`.
- **Slice**: Read the quota properties and implement `IFreeSpaceFileSystem`. After P36.
- **Risks**: Servers that omit the property.
- **Not found**: `quota-available`, `quota-used`.

### P92. SSH keyboard-interactive login (New, M)

- **Why**: A server that asks for a one-time code cannot be reached.
- **Evidence**: Network item 27.
- **Where**: `SshAuthMethod`, `SshFileSystemService`, a prompt dialog.
- **Slice**: One new method; the code is typed each time and never stored.
- **Risks**: The prompt arrives on a worker thread.
- **Not found**: `KeyboardInteractive`, `AuthenticationPrompt`.

### P52. Regular expression replace in multi-rename (New, S)

- **Why**: Multi-rename has plain Find and Replace only.
- **Evidence**: `mc-parity.md` item 1; `file-manager-comparison.md` item 11.
- **Where**: `MultiRenameModel` and its page.
- **Slice**: A check box with a match time-out. Case and date tokens are left out.
- **Risks**: Catastrophic patterns on the key path.
- **Not found**: `Regex` in `MultiRenameModel.cs`.

### P16. Run to cursor in the debugger (New, S)

- **Why**: Reaching one line needs a breakpoint set and removed by hand.
- **Evidence**: Dev items 70, 71.
- **Where**: `DebugSession`, `BreakpointStore`, the debug keys.
- **Slice**: One extra breakpoint removed when hit or at session end.
- **Risks**: No Alt+letter key.
- **Not found**: `RunToCursor`, `TemporaryBreakpoint`.

### P17. Python debugging stays in project code by default (Revision, S)

- **Why**: F11 on a library call enters library code.
- **Evidence**: Dev item 76. `PythonWorkload.cs` sets `justMyCode` to false.
- **Where**: `PythonWorkload`, a studio setting.
- **Slice**: Default true with a setting to turn it off.
- **Risks**: The present value may be deliberate (unverified).

### P12. Token counts in the AI bar (New, S)

- **Why**: Bulk approvals and long histories give no size to judge before sending.
- **Evidence**: AI item 13.
- **Where**: The AI bar and chat service.
- **Slice**: An approximate count, labelled as such.
- **Risks**: Six `.resx` files.
- **Not found**: `TokenCount`, `CountTokens`, `EstimateTokens`.

### P14. `NO_COLOR` and colour-depth fallback (New, M)

- **Why**: 16-colour and monochrome terminals and users who set `NO_COLOR` get no adaptation.
- **Evidence**: Console overview, older-comparison items 3 and 34.
- **Where**: The drivers, `AnsiRenderer`, the colour mapping.
- **Slice**: Honour `NO_COLOR` and `COLORTERM`; no true-colour theme.
- **Risks**: Every control's rendering; after P82, so marks stay visible.
- **Not found**: `NO_COLOR`, `COLORTERM`.

### P93. Terminal restore and notice after a crash (New, M)

- **Why**: A crash can leave the terminal broken and the next start says nothing.
- **Evidence**: Console item 142.
- **Where**: `iConsoleApplication`, `Desktop`, `ConsoleOwnership`.
- **Slice**: Restore the terminal on an unhandled exception and offer the log at the next start.
- **Risks**: A real crash has not been tried.
- **Not found**: `CrashBanner`, `UnhandledException`.

### P18. Model metadata and licence from a GGUF header (New, S)

- **Why**: A user cannot see the architecture or licence of a local model file.
- **Evidence**: AI item 55.
- **Where**: A header reader in `iTerminal.Application.Formats/`; the viewer or model dialog.
- **Slice**: Magic, version and metadata only.
- **Risks**: Untrusted input: bound every length and count.
- **Not found**: `gguf` reader.

### P19. A choice of Whisper model size (New, M)

- **Why**: Voice input is fixed on one model.
- **Evidence**: AI item 57. `WhisperRuntimeDependency` pins one file.
- **Where**: `WhisperRuntimeDependency`, `IWhisperModelLocator`, a setting.
- **Slice**: One more size with its own pack, size and SHA-256.
- **Risks**: Download size; the hash must be checked at the source.
- **Not found**: `ggml-small`, `ggml-tiny`.

### P13. Reranker for the meaning search (New, M)

- **Why**: Meaning search returns first-pass hits only.
- **Evidence**: AI item 32.
- **Where**: The document services; a runtime dependency.
- **Slice**: A local reranker over the top results, off by default.
- **Risks**: Download and licence; background task.
- **Not found**: `Rerank`.

### P15. Wait dialog primitive (New, S)

- **Why**: Wait popups are rebuilt per dialog.
- **Evidence**: Console overview, older-comparison item 94.
- **Where**: A XAML dialog beside `MessageDialog`.
- **Slice**: A wait dialog where Esc cancels, with one caller converted.
- **Risks**: Modal removal and Esc layering.
- **Not found**: `WaitDialog`, `BusyDialog`.

### P94. Read-only Home Assistant drive (New, M)

- **Why**: A user cannot list or inspect a hub from the panels.
- **Evidence**: Home automation item 1.
- **Where**: A `hass://` scheme, content model, service and connection profile (token in the vault).
- **Slice**: List entities and show attributes with F3. Actions and live updates are later slices.
- **Risks**: All six steps of a new scheme; a sandbox replacement; a niche feature, hence its rank.
- **Not found**: `home assistant`, `hass`.

## Build and test upkeep

### P58. The Linux job runs every unit test project (Revision, S)

- **Why**: 16 test projects never run on Linux, and a new one is left out unless the list is edited.
- **Evidence**: QA-48. `.github/workflows/build.yml` names the projects one by one.
- **Where**: The workflow.
- **Slice**: Run a solution filter without the Windows-only projects.
- **Risks**: The first run may show Linux failures.

### P95. Parallel generator tests (Revision, S)

- **Why**: `iConsole.Xaml.Generator.Test` takes 25 s serially.
- **Evidence**: Profiling 28.
- **Where**: That test project.
- **Slice**: Add `Parallelize` and keep the references in a static field.
- **Risks**: Shared state in the tests.

### P61. Make the music folder test independent of the account (Revision, S)

- **Why**: One unit test fails on the developer's Linux account.
- **Evidence**: QA-49. `MusicLibraryServiceTest.cs` asserts the path does not contain `/home/tamas`.
- **Where**: That test.
- **Slice**: Compare with the system music folder or its fallback.
- **Risks**: None.

### P22. NuGet audit warnings fail the build (Revision, S)

- **Why**: A new advisory only warns, so a vulnerable package can merge.
- **Evidence**: Architecture 6. No `NuGetAudit` setting.
- **Where**: `Directory.Build.props` or the workflow.
- **Slice**: Audit mode `all`, `NU1903` and `NU1904` as errors in CI, and a Dependabot file. Lock files are left out.
- **Risks**: An advisory with no fix blocks a merge until suppressed with a reason.

### P2. Remove the 30 s race in `BlockingCompletionModelTest` (Revision, S)

- **Why**: One test waits a 30 s gate and dominates the `iConsole.Test` run.
- **Evidence**: Profiling 14. `OpeningGate.Wait(TimeSpan.FromSeconds(30))`.
- **Where**: That test.
- **Slice**: Block by identity, keep 30 s as a safety timeout.
- **Risks**: The cause is inferred (unverified).

### P3. Injectable `aplay` timeout (Revision, S)

- **Why**: One audio test waits out a real 5 s timeout.
- **Evidence**: Profiling 16. `WaitForExit(5000)` in `AplayAudioSink.cs`.
- **Where**: The backend constructor and its test.
- **Slice**: An optional timeout, 200 ms in the test.
- **Risks**: None in production.

### P21. Analyzer line into `Directory.Build.props` (Revision, S)

- **Why**: `SonarAnalyzer.CSharp` is written in 31 project files.
- **Evidence**: Architecture 5, step 1.
- **Where**: `Directory.Build.props` and the project files.
- **Slice**: One conditioned item group; central versions are left out.
- **Risks**: Restore output must not change.

### P23. Move the studio-only types out of the shared workload layer (Revision, S)

- **Why**: Every language project compiles against the studio's layout types.
- **Evidence**: Architecture 76.
- **Where**: `StudioPanelLayout`, `StudioSettings`, the DotNet workload project file.
- **Slice**: Move the types to the studio and remove the unused reference.
- **Risks**: The layout tests and `dialogs.md` name the type.

## Order and dependencies

- P62 first: nothing can be checked on a red `main`.
- Then what loses data or breaks a shipped function (P25 to P37). P64 and P65 sit among them because the repository and the packages are public.
- P26 before P27 and P79 (same loop). P36 before P51. P70 and P36 together restore the transfer safety of the console screen.
- P33 before P40; P40 and P37 before P69; P39 before P48; P87 before lifting the 10 000-entry cap.
- P50 before P91. P71 and P76 touch the same job (`OnlineQuoteJob`).
- P5 and P88 both concern the idle loop: measure again after each.

## Not proposed

Decisions for the user or the maintainer:

- QA-35: require the "Build and test" checks on `main`. QA-59: a macOS CI job.
- LC-5 and architecture 96 (SqlClient native library terms), LC-13 (YouTube through yt-dlp), LC-14 (game names), LC-15 (sponsorship), LC-21 (product name).
- LC-18: one sentence in `PRIVACY.md` about the apt repository host; a text change, not a slice of the application.

Larger than one slice, or in need of a design first:

- Architecture 90, 91 and 62 (delete the retired screen): wanted, three or more pull requests; plan after the defects.
- Panel tabs, horizontal split and ratio, tree, column and thumbnail views, a transfer queue and a move and delete journal (`mc-parity.md` items 2 to 4, 7 and 18).
- macOS Trash browsing with Put Back and Finder tags (`mc-parity.md` items 19 and 20): where a trashed item's origin is recorded must be settled first.
- Scripting and plug-ins, architecture 37 (drive registry), the studio solution tree and project creation (dev items 109 and 110).

Left for later rounds: design findings on dialog tables, menus, settings pages and the monitoring dialogs; the other items of the AI, security, console, network and home automation overviews; low-severity QA, architecture and legal items (LC-17, LC-19).

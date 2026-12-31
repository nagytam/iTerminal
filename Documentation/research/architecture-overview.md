# Architecture overview

The structure of iTerminal as it is in the source: the open findings by scope, and what works well. Closed findings are deleted.

This is the full review of 2026-12-31 at commit `61bf425c` (`main`). Every finding was checked again against the source. The highest finding number used so far is 100. Numbers are never reused, so a gap is a closed finding; findings 97 to 100 are new.

Severity: **High** blocks change, loses data or breaks a shipped function; **Medium** raises the cost of a common change or hides a risk; **Low** is tidiness.

## Whole repository

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: how the parts fit together after the split of `iTerminal.Core` into layers (#996) and the retirement of the original application (`3e8376ad`). Findings that belong to one scope are in that scope's section; this one holds what crosses them.

**Summary**

- The layer split is real and enforced: the architecture tests check project references and type dependencies for every project.
- The largest risk is what the switch to the XAML application left behind. `Program.cs` lacks start-up steps that shipped functions need (finding 88), and the old screen is still compiled, registered and tested (finding 90).
- User data still sits in a database that is deleted on a model change (finding 33), and a failed file operation can end without a message (finding 89).
- The code added since the last review follows the layers. Its new risks are contracts that are only implied: who opens the password store (97), who may download a browser (98), and how a format reader reports a failure (99).

**Findings**

90. **The retired original screen is still in Presentation, registered in the container and covered by tests** — **Medium**, kind: layering, duplication, evolution cost.
    - **Where:** [Content.cs](../../iTerminal.Presentation/Controls/Contents/Content.cs) (509 lines), [ContentBrowser.cs](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs) (1259), [HotKeys.cs](../../iTerminal.Presentation/Controls/StatusBar/HotKeys.cs) (871), [TerminalMenuBar.cs](../../iTerminal.Presentation/Controls/MenuBar/TerminalMenuBar.cs) (305), [FilePanelFactory.cs](../../iTerminal.Presentation/Factories/FilePanelFactory.cs) and the menu items; registered at [iTerminalApplicationBuilderExtension.cs:154](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs), [iTerminalApplicationBuilderExtension.cs:186](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs) to `:191`. `MainScreen` builds none of them.
    - **Problem:** a developer finds two panels, two key bars and two menus and cannot tell which one runs. Fixes and tests go into code no user reaches, and the container carries constructors with up to 39 parameters for it. Principle: single responsibility, evolution cost. A script that follows type names from the other projects found 50 of about 250 files (on 2026-12-24, not counted again) in `iTerminal.Presentation` (about 4,400 lines) reachable from nowhere except a plain registration; `Content`, `ContentBrowser` and `HotKeys` come on top, because a few of their static members are still used.
    - **Improvement:** three pull requests. (1) Move what XAML still uses to small types: the panel names `Content.Left` and `Content.Right` ([XamlUiService.cs:67](../../iTerminal.Presentation.Xaml/Application/XamlUiService.cs); finding 64) and `HotKeys.FitTitlesToBudget` ([KeyBar.cs:151](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs)). (2) Delete the screen, its registrations, [WorkspaceLayoutService.cs](../../iTerminal.Presentation/Services/Workspaces/WorkspaceLayoutService.cs) (replaced by [XamlWorkspaceLayoutService.cs](../../iTerminal.Presentation.Xaml/Application/XamlWorkspaceLayoutService.cs)) and their tests. (3) Delete the transfer tasks and validation models that then have no caller, one folder at a time.
    - **Copies:** two application screens; about 7,000 lines would go, by adding the unreachable files to the three classes above. They were never identical copies, and they have drifted since the XAML screen replaced the old one.
    - **Effort:** M.
    - **Risk of the change:** a type reached by reflection or by name only. The build, `InstantiateAllTypesTest`, `ArchitectureTests` and the end-to-end suite show it. Check each deleted test for behaviour the XAML suite does not cover yet.
    - **Unverified:** the count comes from type names, not from a compiler. Treat it as an upper estimate until the build confirms each step.

41. **Several documents describe a state the code has left** — **Low**, kind: documentation.
    - **Where:** [CLAUDE.md](../../CLAUDE.md), [build-and-packaging.md:2](../../Documentation/architecture/build-and-packaging.md) and `:5`, [runtime-dependencies.md:18](../../Documentation/architecture/runtime-dependencies.md) and `:28`, [testing.md:10](../../Documentation/architecture/testing.md), [panels-and-drives.md](../../Documentation/architecture/panels-and-drives.md), [ArchitectureDefinition.cs:84](../../iTerminal.Architecture.Tests/ArchitectureDefinition.cs), [iTerminal.csproj:27](../../iTerminal/iTerminal.csproj).
    - **Problem:** a developer who trusts these lines looks in the wrong place. Principle: explicit contracts.
        - `CLAUDE.md` lists the vault among the database contents. The password manager has its own store; the `VaultEntries` table is only read to move old rows out.
        - `build-and-packaging.md` says `Program.cs` reads its switches through `LaunchOptions` (it does not, finding 88), and calls the installer a WiX 5 project (it uses 7.0.1).
        - `runtime-dependencies.md` says `OnlineQuoteJob` waits while no browser is set up (it starts the download, finding 98), and names Copilot SDK 2.0.10 (the project uses 2.0.16), so the CLI version beside it is in doubt.
        - `testing.md` describes `FilePanelIntegrationTest` as the full stack, and `panels-and-drives.md` describes `ContentBrowser` as the entry list. Both are the retired screen (finding 90).
        - The comment in `ArchitectureDefinition.cs` says Workloads may reach Infrastructure; the table below it does not allow that.
        - `iTerminal.csproj` says the notice generator is compiled by `RoslynCodeTaskFactory`; it runs with `dotnet run`.
        - 28 Markdown files still name `iTerminal.Core`; some are dated plans, where that is right.
    - **Improvement:** correct each line in one documentation pull request, after findings 88, 90 and 98 decide what is true.
    - **Effort:** S.
    - **Risk of the change:** none (text only).

**What works well**

- Clear layers with a test that fails on a wrong reference.
- One composition project; feature projects register themselves (`AddWidgets`, `AddDevelopmentStudio`, `AddFileFormats`).
- Every XAML screen has a model without controls, so most behaviour can be tested without a terminal.
- New features arrive with their tests and in the right layer: saved searches, the finance formats, the document extractors and the video sound each sit where the layer table puts them.

**Research cross-reference**

Profiling items on start-up time assume the warm-up that finding 88 shows is gone; measure again after it is restored.

**Suggested order**

88 and 97 first (broken shipped functions), then 89 and 33, then 98, then 90, which makes 62, 91 and part of 92 smaller, then 41.

## Threading and state

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: background work, hand-off to the UI thread, locks, cancellation.

**Summary**

- A file operation that fails with anything but an I/O or access error ends without a message (finding 89).
- The SQL studio can stay "running" after a cancelled or failed run (finding 93).
- Two reader threads can still end the process (finding 79).

**Findings**

89. **A failed file operation is silent unless the exception is an I/O or access error** — **High**, kind: concurrency, consistency.
    - **Where:** [FileCommands.cs:90](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (`RunReportingAsync`), started from a discarded `Task.Run` in `Begin` at `:66`; the paste in [MainScreen.Transfers.cs:71](../../iTerminal.Presentation.Xaml/Screens/MainScreen.Transfers.cs) has the same filter; [ShellViewModel.Drives.cs:391](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.Drives.cs) catches only a cancellation. No `UnobservedTaskException` or `UnhandledException` handler exists.
    - **Problem:** the method's comment says a failed copy or delete is never silent, but the filter lets every other type escape into a task nobody observes. Several drives throw such types: [SshFileSystemService.cs:349](../../iTerminal.Infrastructure/Services/SshFileSystemService.cs) calls the SCP client, whose errors derive from `SshException`; [DockerDriveService.cs:462](../../iTerminal.Infrastructure/Services/Docker/DockerDriveService.cs) throws `InvalidOperationException`; HTTP drives can throw `HttpRequestException`. The progress window closes, and the user can believe the copy is complete and delete the source. Principle: explicit contracts (error behaviour).
    - **Improvement:** catch every exception except `OperationCanceledException` in `RunReportingAsync` and in the paste, log it through `Serilog.ILogger`, and show it with `ShowErrorAsync`. In `TransferWithDrivesAsync`, report how many files were done before the failure and refresh both panels in a `finally`.
    - **Effort:** S.
    - **Risk of the change:** a failure that was hidden now shows a dialog. Extend `MainScreenTest.FailedCopy_ShowsTheReason_InAMessageDialog` with a drive that throws `InvalidOperationException`.
    - **Unverified:** by reading; no failing server was tried.

93. **The SQL studio can stay "running" for good after a cancelled or failed run** — **Medium**, kind: concurrency, lifetime.
    - **Where:** [SqlStudioModel.cs:457](../../iTerminal.Application.DevelopmentStudio.Xaml/Models/SqlStudioModel.cs) (`Execute`), `:461` (the busy check), `:499` to `:506` (the only place that clears `_run` and `IsRunning`), `:612` (`Start`).
    - **Problem:** `_run` is cleared by the last step of a successful pass. When the work throws, `Start` posts only a status text, so `_run` stays set and every later run answers "A batch is already running" until the dialog is closed. The database classes catch only `SqlException` and `SqliteException`, so a cancellation raised as `OperationCanceledException` takes this path. Principle: ownership and lifetime.
    - **Improvement:** move the clean-up into a `finally` that posts it, so success, cancel and failure end the same way. Pass the run's token to `Start` as a parameter instead of reading `_run` there.
    - **Effort:** S.
    - **Risk of the change:** none beyond the order of status messages. Add to `SqlStudioModelTest` a fake database that throws `OperationCanceledException`, then assert that a second run starts.
    - **Unverified:** the missing clean-up is certain; which exception each provider raises on cancel was not run.

79. **Two reader threads let an exception end the whole process** — **Medium**, kind: concurrency, duplication.
    - **Where:** [WindowsPseudoTerminal.cs:165](../../iConsole/Pty/WindowsPseudoTerminal.cs) (`try`/`finally` without a `catch` around `_onOutput`) and [DapClient.cs:106](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs) (the filter lacks `FormatException` and `OverflowException`, which `int.Parse` at `:184` throws).
    - **Problem:** an unhandled exception on a `Thread` ends .NET. One escape sequence the emulator mishandles, or one malformed debugger header, closes iTerminal with the user's edits and running copies. Principle: explicit contracts (error behaviour).
    - **Improvement:** step 1: catch and log in both loops and end the session, as [LinuxPseudoTerminal.cs:96](../../iConsole/Pty/LinuxPseudoTerminal.cs) does. Step 2: move the read and write loops of the two pseudo-terminals into one shared base.
    - **Copies:** 2 (`LinuxPseudoTerminal`, `WindowsPseudoTerminal`), about 40 lines each, about 40 would go. Drifted: yes, the Linux copy has the catch and is the correct one.
    - **Effort:** S for step 1, M for step 2.
    - **Risk of the change:** a session ends with "the shell has ended" instead of closing the app; the log entry keeps the defect visible. `LinuxPseudoTerminalTest` and `DapClientTest` cover the loops.

19. **The worker-to-UI hand-off is written again in each dialog and model, in several styles** — **Low**, kind: concurrency, consistency, duplication.
    - **Where:** [EnvironmentDialog.cs:114](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [PermissionsDialog.cs:100](../../iTerminal.Presentation.Xaml/Dialogs/PermissionsDialog.cs), [ScannerDialog.cs:75](../../iTerminal.Presentation.Xaml/Dialogs/ScannerDialog.cs), [WorkspacesDialog.cs:86](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (a `PendingOperation` task), [SqlStudioModel.cs:60](../../iTerminal.Application.DevelopmentStudio.Xaml/Models/SqlStudioModel.cs) and [MainScreen.Ui.cs:13](../../iTerminal.Presentation.Xaml/Screens/MainScreen.Ui.cs) (a queue of actions drained on idle), and `StudioModel` (a queue of lines).
    - **Problem:** each copy decides again how a late result is dropped, how a failure is shown and when the state is cleared; finding 93 is a slip in one of them. Principle: one way to solve one problem.
    - **Improvement:** one small `iConsole` type, for example `public sealed class UiQueue { public void Post(Action action); public bool Drain(); }`, used first by `SqlStudioModel` and `MainScreen`, whose queues already have this shape.
    - **Copies:** 6 places in 6 files plus `StudioModel`; about 10 lines each would go. Drifted: yes (error handling).
    - **Effort:** S for the type, S per caller.
    - **Risk of the change:** order of updates in one dialog; its own test class covers it.

**What works well**

- `Command.RunAsync` and `Begin` drop a second start, so two operations of one command never interleave.
- `StudioModel` has one path for every run and applies output once per tick.
- `DriveStreamCopy` joins reader and writer with a pipe and removes a partial file after a failure.
- `VideoSoundtrack` keeps the decoder and the sink on one thread, catches everything there, and never makes the UI thread wait.
- Each file search has its own `FileSearchRun`, so a walk that is cancelled late cannot add to another search.

**Research cross-reference**

The rendering threads are in **Rendering pipeline**. The WebDAV locks (finding 72) are in **Drives and content models**.

**Suggested order**

89, 93 and step 1 of 79 are small and independent. Then 19, starting with the SQL studio.

## Drives and content models

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: URL schemes, `ContentModelService`, the remote and tool-backed drives.

**Summary**

- Several drives and services read the password store without opening it, so saved credentials look missing after every start (finding 97).
- Adding a drive still means edits in the framework and in several lists (finding 37).
- Cancelling a remote copy, move or folder creation does not reach the server call (finding 36).

**Findings**

97. **Opening the password store before reading it is a rule that five drives copy and at least seven callers miss** — **Medium**, kind: interface, duplication, consistency.
    - **Where:** with the rule: [ContentModelFtpDrive.cs:38](../../iTerminal.Presentation/Model/ContentModels/ContentModelFtpDrive.cs), [ContentModelSmbDrive.cs:37](../../iTerminal.Presentation/Model/ContentModels/ContentModelSmbDrive.cs), [ContentModelSshDrive.cs:47](../../iTerminal.Presentation/Model/ContentModels/ContentModelSshDrive.cs), [ContentModelWebDavDrive.cs:40](../../iTerminal.Presentation/Model/ContentModels/ContentModelWebDavDrive.cs) and the S3 drive in [ContentModelCloudDrives.cs:57](../../iTerminal.Presentation/Model/ContentModels/ContentModelCloudDrives.cs). Without it: [AzureBlobCredentialResolver.cs:29](../../iTerminal.Application/Services/Cloud/AzureBlobCredentialResolver.cs), [DropboxTokenProvider.cs:97](../../iTerminal.Infrastructure/Services/Cloud/DropboxTokenProvider.cs), [OAuthTokenProvider.cs:100](../../iTerminal.Infrastructure/Services/Cloud/OAuthTokenProvider.cs) and `:113` (OneDrive and Google Drive), [HashReputation.cs:51](../../iTerminal.Application/Services/Reputation/HashReputation.cs), the AI key at [iTerminalApplicationBuilderExtension.cs:726](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs), the translator key at [WidgetsApplicationBuilderExtension.cs:67](../../iTerminal.Presentation.Widgets/Application/WidgetsApplicationBuilderExtension.cs) and [SdkCopilotRuntime.cs:129](../../iTerminal.Application.DevelopmentStudio.Copilot/Runtime/SdkCopilotRuntime.cs).
    - **Problem:** `IPasswordManager.GetSecret` answers null both for "no such entry" and for "not opened yet" ([PasswordManager.cs:423](../../iTerminal.Infrastructure/Services/PasswordManager.cs)), so a caller that forgets the rule treats a saved credential as missing. After a start, `azblob://` lists no accounts, Dropbox asks the user to unlock the store, and a new OneDrive or Google sign-in is not saved. The AI key is read once when the chat client is built (`:118`) and again for the embedder, which keeps the null (`:103`), so opening the store later does not help. The original start-up opened the store for everyone (finding 88). Principle: explicit contracts.
    - **Improvement:** let the store open itself. `Unlock()` already returns true at once when it is open, and false when it needs a password or a YubiKey, so `GetSecret`, `SaveSecret` and `List` in `PasswordManager` can call it first. Then delete the five copies and the `IsUnlocked` guards in the resolvers. Do not keep a null key in the embedder's cache. If a caller must know why there is no secret, add `SecretLookup FindSecret(string id)` with `Found`, `Missing` and `Locked`.
    - **Copies:** 5 blocks in 5 files, about 4 lines each, about 20 lines would go. Drifted: yes (SMB opens the store for any user name, S3 for a named key only).
    - **Effort:** S.
    - **Risk of the change:** the first read pays for opening the store on its own thread; check that no key handler is the first. `PasswordManagerTest` and `SavedSiteLoginTest` cover the store and the drives; add one test per missing caller with a closed store.
    - **Unverified:** by reading; no drive or endpoint was tried.

36. **The token overloads of `IFileSystem` are implemented by no file system** — **Medium**, kind: interface, concurrency.
    - **Where:** [IFileSystem.cs:12](../../iConsole/Interfaces/IFileSystem.cs), `:19`, `:29`, `:36`, `:71` (default members that ignore the token); [ContentModelAsyncDrive.cs:244](../../iTerminal.Presentation/Model/ContentModels/ContentModelAsyncDrive.cs), `:246`, `:254` and `:287` pass `CancellationToken.None`.
    - **Problem:** the signature says the call can be cancelled and it cannot: a cancelled transfer on a slow server waits for the request in flight. `WriteFileAsync` also takes a `MemoryStream`, so that path holds the whole file in memory. Principle: explicit contracts.
    - **Improvement:** step 1: override the five members in the HTTP-based drives (WebDAV, cloud), which already have a token to pass on, and forward the caller's token in `ContentModelAsyncDrive`. Step 2: `Task WriteFileAsync(Url url, Stream content, CancellationToken cancellationToken)` beside the old member, then move the callers.
    - **Effort:** S for step 1, M for step 2.
    - **Risk of the change:** a cancelled call now throws `OperationCanceledException`. The drive service tests with fake servers cover it.

37. **The URL schemes of the app's drives are defined in the framework, and each drive edits several lists** — **Medium**, kind: layering, evolution cost.
    - **Where:** [Container.cs](../../iConsole/Data/Container.cs) (28 constants), [Url.cs](../../iConsole/Data/Url.cs) (1159 lines), `IsAsyncDrive` at [ContentModelAsyncDrive.cs:82](../../iTerminal.Presentation/Model/ContentModels/ContentModelAsyncDrive.cs), and the six steps of the scheme checklist in [CLAUDE.md](../../CLAUDE.md).
    - **Problem:** app behaviour sits in the framework, against the split in `CLAUDE.md`, and a missed step shows only at run time. Principle: dependency direction, evolution cost.
    - **Improvement:** a registry in `iTerminal.Application`, one entry per drive: `public sealed record DriveDescriptor(string Scheme, ContainerType Type, bool IsAsync, bool CanBeTyped)`. Let `IsAsyncDrive` and the scheme validation read it first; move the parsing out of `Url` last. Add a test that every scheme constant has an entry.
    - **Effort:** M per step.
    - **Risk of the change:** `Url` treats nested archive addresses specially; `UrlTest` and the drive tests cover it.

72. **WebDAV runs the same requests under two locking rules** — **Medium**, kind: concurrency, consistency, duplication.
    - **Where:** [WebDavFileSystemService.cs:43](../../iTerminal.Infrastructure/Services/WebDavFileSystemService.cs) (`_gate`), held across blocking network calls at `:124`, `:170` and `:400`; the asynchronous members take no lock.
    - **Problem:** one slow upload blocks every synchronous call on that drive, a listing included, while the asynchronous delete and existence checks run beside it. Principle: explicit contracts (thread safety).
    - **Improvement:** use the lock only to read `_client` and `_baseAddress`, then send without it. Let the synchronous `Exists` and `Delete` wrap the asynchronous ones, as the cloud base class does.
    - **Copies:** 2 pairs (exists, delete), about 30 lines would go. Drifted: yes (locking and exception filter).
    - **Effort:** M.
    - **Risk of the change:** requests can overlap on servers that dislike it. `WebDavFileSystemServiceTest` has a fake server.

4. **`imobiledevice-net` is deprecated and carries no Linux files that .NET uses; the warning is silenced for the whole solution** — **Medium**, kind: dependency.
   - **Where:** [iTerminal.Infrastructure.csproj](../../iTerminal.Infrastructure/iTerminal.Infrastructure.csproj), [Directory.Build.props:6](../../Directory.Build.props) (`NoWarn` for `NETSDK1206`), [IPhoneFileSystemService.cs](../../iTerminal.Infrastructure/Services/IPhoneFileSystemService.cs).
   - **Problem:** `dotnet list package --deprecated` reports it as Legacy. Its Ubuntu identifier is ignored by current .NET, so on Linux the drive depends on a library the package does not provide, and a later package with the same defect would give no warning either.
   - **Improvement:** decide and document the platforms of the iPhone drive, hide it elsewhere, and move the `NoWarn` to `iTerminal.Infrastructure.csproj`. A maintained replacement is a decision for the maintainer.
   - **Effort:** M.
   - **Risk of the change:** the drive list changes on Linux; the drive tests show it.
   - **Unverified:** whether a system `libimobiledevice` is found on Linux was not tried.

53. **The folder-URL idiom is written in many places, three of them as the join `UrlPath.Child` replaces** — **Low**, kind: duplication, consistency.
    - **Where:** joins at [SmbFileSystemService.cs:193](../../iTerminal.Infrastructure/Services/SmbFileSystemService.cs), `:353` and [IPhoneFileSystemService.cs:211](../../iTerminal.Infrastructure/Services/IPhoneFileSystemService.cs); trailing-slash copies in [FtpFileSystemService.cs:261](../../iTerminal.Infrastructure/Services/FtpFileSystemService.cs), [WebDavFileSystemService.cs:272](../../iTerminal.Infrastructure/Services/WebDavFileSystemService.cs), [MemoryFolder.cs:189](../../iTerminal.Domain/Model/ContentModels/MemoryFolder.cs), [MemoryDriveService.cs:103](../../iTerminal.Presentation/Services/MemoryDriveService.cs) and [HttpFileSystemServiceBase.cs:156](../../iTerminal.Infrastructure/Services/Cloud/HttpFileSystemServiceBase.cs).
    - **Problem:** the joins are right only while there is always a segment after the scheme, the defect that once broke `memdrive://`. Principle: consistency.
    - **Improvement:** call [UrlPath.cs](../../iTerminal.Application/Helper/UrlPath.cs) for the joins and add `public static Url AsFolder(Url url)` there for the slash.
    - **Copies:** 3 joins and 8 slash copies in 8 files; one line each. Drifted: yes (the backslash case).
    - **Effort:** S.
    - **Risk of the change:** a Windows path ending in a backslash; `UrlPathTest` covers it.

**What works well**

- One `ContentModelAsyncDrive` base for the remote drives, with the listing answered from memory.
- `HttpFileSystemServiceBase` gives the cloud drives one request, retry and stream path.
- A folder is copied across drives through `IFolderListingFileSystem`, with one conflict resolver per run.

**Research cross-reference**

Finding 89 describes the errors these drives raise, and finding 88 the start-up step that hid finding 97. The security overview covers the credentials.

**Suggested order**

97 first, because users see it. 36 step 1 and 53 are small. 72 next, then the registry of 37 before another drive is added. 4 waits for the maintainer.

## Persistence

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: the SQLite model, the schema stamp, `SettingsService`, the JSON stores.

**Summary**

- User data and cache share one file that is deleted when the model changes, or when start-up of the database fails for any reason (finding 33).
- The stamp itself is stored correctly, outside `Settings`.

**Findings**

33. **User data shares the cache database and is deleted with it on a model change or a start-up error** — **High**, kind: persistence (data loss).
    - **Where:** [iTerminalDbContext.cs:23](../../iTerminal.Infrastructure/Data/iTerminalDbContext.cs) (file labels), `:26` (playing queue), `:31` (recipes), `:33` (breakpoints); [DatabaseInitializationHostedService.cs:49](../../iTerminal.Infrastructure/Hosting/DatabaseInitializationHostedService.cs) (any exception leads to `RecreateAsync`) and `:229` (`ComputeModelHash`).
    - **Problem:** a release that touches any entity deletes labels, recipes, breakpoints and the queue without a word. The hash contains the full CLR name of each entity, so a rename alone does it: #996 moved the entities to `iTerminal.Domain.Data`, which changes the hash without changing a column. A passing error, such as a locked or briefly unreadable file, takes the same path. Keys and indexes are not in the hash, so a change there goes unnoticed. Settings, to-dos and contacts survive only because `SettingsService` read them first, and that cache is written back only when something calls `Set` ([SettingsSynchronizationJob.cs:32](../../iTerminal.Presentation/Jobs/SettingsSynchronizationJob.cs)). Principle: ownership of user data.
    - **Improvement:** in this order. (1) Before any delete, copy the file to `iTerminal.sqlite.bak`, log it and add a start-up warning; recreate only on `SqliteException` for a damaged file. (2) Mark `SettingsService` dirty after a recreate. (3) Hash table and column names, keys and indexes instead of CLR names. (4) Move the four user tables to a second context and file with its own stamp and additive upgrades; copy the rows before the first recreate.
    - **Effort:** S for steps 1 and 2, M for 3, L for 4.
    - **Risk of the change:** step 3 changes the hash once, so it must ship after step 1. `DatabaseInitializationHostedServiceTest` and `DatabaseInitializationRecoveryTest` need a case with user rows.
    - **Unverified:** by reading; no upgrade was run. Whether something always calls `Set` at start-up, which would save the settings, was not established.

34. **The test constructor of `SettingsService` leaves a database file in the temp folder on every call** — **Medium**, kind: testability, lifetime.
    - **Where:** [SettingsService.cs:33](../../iTerminal.Infrastructure/Services/SettingsService.cs) and `:153`; 84 lines in the tests call `new SettingsService()`.
    - **Problem:** a production class has a test-only constructor whose file nobody deletes, and it is a known set-up cost of the tests (profiling overview, item 5). Principle: ownership and lifetime.
    - **Improvement:** move the factory to `iTerminal.Test.Support` as `TestSettings.Create()`, on an in-memory SQLite connection that lives as long as the service. Use the fake of finding 73 where no database is needed.
    - **Effort:** M (mechanical).
    - **Risk of the change:** `InstantiateAllTypesTest` may rely on the parameterless constructor.

52. **Stores read and write a JSON value in `Settings` with the same lines** — **Low**, kind: duplication, persistence.
    - **Where:** 41 `catch (JsonException` blocks in product code; 20 of the files that have one also read or write a setting. The newest is [SavedSearchService.cs](../../iTerminal.Application/Services/Search/SavedSearchService.cs); another is `SqlConnectionProfiles` in [SqlConnectionProfiles.cs:21](../../iTerminal.Application.DevelopmentStudio.Workloads.Sql/Services/SqlConnectionProfiles.cs).
    - **Problem:** each store decides again whether a damaged value is logged, kept or cleared. Principle: one place per decision.
    - **Improvement:** a helper beside `ISettingsService`: `public static T ReadJson<T>(this ISettingsService settings, string key, T fallback, ILogger? logger = null)` and `WriteJson`. Move one store per pull request.
    - **Copies:** at least 16 stores, about 120 lines would go. Drifted: slightly (logging, clearing).
    - **Effort:** S per store.
    - **Risk of the change:** a store that threw now starts empty; each store has its own test.
    - **Unverified:** the stores were not compared one by one; some of the 20 files use the setting and the JSON for different things.

**What works well**

- The schema stamp is in `DatabaseMetadata`, and `SettingsService` refuses `__` keys.
- `DatabaseLocation` gives a second instance an in-memory database, so two copies never write one file.
- Clean-up of old cache rows waits until the application is up.

**Research cross-reference**

Profiling item 5 (cost of `SettingsService` in tests) supports finding 34.

**Suggested order**

33 steps 1 and 2 before the next release that changes an entity, then 33 step 3. Finding 61 and finding 69 step 2 change the model, so do them together with 33 step 4.

## Composition and DI

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: `Program.cs`, the registration extensions, lifetimes, service location, the construction tests.

**Summary**

- `Program.cs` registers services and runs the app, and nothing else. The steps the original one did around that are missing, although the services, the packages and the documents still depend on them (finding 88).
- No test builds the container the application builds (finding 18), which is why 88 was not caught.

**Findings**

88. **`Program.cs` lacks the start-up steps of the original application: restart as root, `--update`, and opening the password store** — **High**, kind: lifetime, consistency.
    - **Where:** [Program.cs](../../iTerminal/Program.cs) (55 lines, no use of `args` beyond `CreateBuilder`); without a caller in product code: [LaunchOptions.cs:46](../../iTerminal.Infrastructure/Hosting/LaunchOptions.cs), [UpdateCommandLine.cs:13](../../iTerminal.Infrastructure/Services/Updates/UpdateCommandLine.cs), [ElevationService.cs:70](../../iTerminal.Application/Services/Elevation/ElevationService.cs) (`PendingRelaunch.TryExecute`), [StartupWarmUp.cs:15](../../iTerminal.Presentation/Hosting/StartupWarmUp.cs), [DatabaseWarmUp.cs:12](../../iTerminal.Infrastructure/Data/DatabaseWarmUp.cs). The earlier file is in `3e8376ad^`.
    - **Problem:** four shipped functions no longer work. (1) On Linux and macOS, Ctrl+Shift+A asks for the sudo password and closes the app ([SystemCommands.cs:47](../../iTerminal.Presentation.Xaml/Commands/SystemCommands.cs)), and nothing starts it again. (2) On Windows the elevated copy ignores `--wait-for-parent`, so it opens the data folder while the old copy still holds it; `DatabaseLocation` can then give it an empty in-memory database. (3) `iTerminal --update` and `--help`, documented in [portable.md:40](../../Documentation/Distributions/portable.md), start the interface instead. (4) Nothing calls `IPasswordManager.Unlock()` at start-up. The FTP, SMB, SSH, WebDAV and S3 drives now open the store themselves; Azure, Dropbox, OneDrive, Google Drive and the AI key do not (finding 97). The warm-ups that shortened start-up are gone too. Principle: explicit contracts between the host and its services.
    - **Improvement:** bring the steps back in the old order from `git show 3e8376ad^:iTerminal/Program.cs`: parse the options, wait for the parent, warm the database, build, handle `--update`, unlock (not needed once finding 97 is done), warm up, run, dispose, `PendingRelaunch.TryExecute()`. Put them in one `StartupSequence` class in `iTerminal.Composition` so a test can call it. Replace `FilePanelFactory` in the warm-up list with a type `MainScreen` uses.
    - **Effort:** S to M.
    - **Risk of the change:** start-up order. `UpdateCommandLineTest` and `StartupWarmUpTest` cover the parts but not the calls. Add a test that runs the sequence with `--help`, `--update` and a pending relaunch.
    - **Unverified:** confirmed by searching for every caller; the application was not run.

18. **No test builds the real container, and `InstantiateAllTypesTest` does not check what `CLAUDE.md` says** — **Medium**, kind: testability, documentation.
    - **Where:** [CompositionTest.cs](../../iTerminal.Composition.Test/CompositionTest.cs) (builds only `AddiTerminal()` and resolves four services), [InstantiateAllTypesTest.cs:143](../../iTerminal.Application.DevelopmentStudio.Test/Generated/InstantiateAllTypesTest.cs), `:245`, `:281`, `:299` and [InstantiateIConsoleTypesTest.cs:41](../../iConsole.Test/Generated/InstantiateIConsoleTypesTest.cs) (`GetUninitializedObject`). `ValidateOnBuild` and `ValidateScopes` are used nowhere.
    - **Problem:** a public type whose dependency is not registered passes, because the test falls back to an uninitialised object. A missing registration shows when a user opens the dialog. Principle: testability seams.
    - **Improvement:** add a test to `iTerminal.Composition.Test`, or beside the end-to-end host, that does the whole job: register what `Program.cs` registers with the sandbox replacements, build with `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }`, and resolve each service once.
    - **Effort:** M.
    - **Risk of the change:** the first run may find real gaps; finding 61 is one (a scoped service used by singletons).

73. **The shared in-memory settings fake ignores stored booleans, and eleven private copies sit beside it** — **Low**, kind: duplication, testability.
    - **Where:** [MemorySettings.cs:11](../../iTerminal.Test.Support/Helper/MemorySettings.cs) (`GetAsBool` returns `defaultValue`).
    - **Problem:** a test that stores a boolean and reads it back passes or fails for the wrong reason.
    - **Improvement:** parse the stored value, then replace the private copies when their files are touched.
    - **Copies:** 12, about 10 lines each; about 110 lines would go. Drifted: yes (`GetAsBool`).
    - **Effort:** S.
    - **Risk of the change:** a test that passed by accident starts to fail, which is the point.

39. **The media projects have no registration extension** — **Low**, kind: consistency.
    - **Where:** [iTerminalApplicationBuilderExtension.cs:249](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs) to `:252` (four audio back ends in order), `:273` and `:673`.
    - **Problem:** another host must copy decisions that belong to the media projects, such as the order of the sinks.
    - **Improvement:** `AddAudioOutput()`, `AddVideoDecoders()` and `AddSpeech(...)` in the three projects, called from `AddiTerminal`.
    - **Effort:** S.
    - **Risk of the change:** the registration order decides which sink is tried first; `iTerminalApplicationBuilderExtensionTest` checks it.

**What works well**

- Registration is grouped by project and called once from the host and from the end-to-end tests.
- The host is disposed asynchronously after the run.
- `InstantiateAllTypesTest` still catches a public type without a usable constructor.

**Research cross-reference**

Profiling items on start-up time assume the warm-up of finding 88. Finding 97 can land before it and is the smaller fix for the credentials.

**Suggested order**

88, then 18 so that it cannot happen again, then 73 and 39.

## Layering and dependencies

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: project references, namespaces, what sits in which layer.

**Summary**

- Project references follow the table and are tested.
- What remains is content in the wrong layer: display code in Domain (83), widget and studio data in the shared layers (61, 69).

**Findings**

61. **The widgets' cache sits in Infrastructure with the app's only scoped registration** — **Medium**, kind: layering, lifetime.
    - **Where:** [CacheService.cs:7](../../iTerminal.Infrastructure/Services/CacheService.cs) (interface and class), [iTerminalApplicationBuilderExtension.cs:181](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs), and the weather and instrument tables in [iTerminalDbContext.cs:18](../../iTerminal.Infrastructure/Data/iTerminalDbContext.cs).
    - **Problem:** a change to how weather or quotes are cached edits the shared database model, which triggers the reset of finding 33. The scoped lifetime says something the singleton jobs that use it do not honour. Principle: dependency direction, lifetime.
    - **Improvement:** step 1: register it as a singleton (it takes a context factory). Step 2: move interface and class to `iTerminal.Presentation.Widgets`. Step 3, with finding 33 step 4: give the widgets their own cache file.
    - **Effort:** S for steps 1 and 2.
    - **Risk of the change:** `WeatherJobTest` and `OnlineQuoteJobTest` cover the users.

69. **The studio's SDK manager, solution service, .NET models and breakpoint table are spread over the shared layers** — **Medium**, kind: layering, persistence.
    - **Where:** [Sdk](../../iTerminal.Infrastructure/Services/Sdk), [Dotnet](../../iTerminal.Infrastructure/Services/Dotnet), [Dotnet](../../iTerminal.Domain/Model/Dotnet), [iTerminalDbContext.cs:33](../../iTerminal.Infrastructure/Data/iTerminalDbContext.cs).
    - **Problem:** a studio change rebuilds the shared layers and their tests, and changes the shared database model. Breakpoints now go through `IBreakpointRepository`, which is the right seam for the move.
    - **Improvement:** step 1: move the SDK and solution services to `Workloads.DotNet`. Step 2, with finding 33 step 4: store the breakpoints in the studio's own file.
    - **Effort:** M.
    - **Risk of the change:** registrations move to `AddDevelopmentStudio()`; the build and the architecture tests show the rest.

83. **Domain entries choose colours and use framework display types** — **Medium**, kind: layering, testability.
    - **Where:** [EntryBase.cs:131](../../iTerminal.Domain/Model/ContentModels/EntryBase.cs) and `:167`; `UiText` in [DocumentIndexingProgress.cs](../../iTerminal.Domain/Data/Documents/DocumentIndexingProgress.cs) and [MusicIndexingProgress.cs](../../iTerminal.Domain/Data/Music/MusicIndexingProgress.cs).
    - **Problem:** a theme change edits the domain. `CLAUDE.md` gives Domain "the rules that need no I/O". Principle: dependency direction.
    - **Improvement:** move the two colour methods to an `EntryStyle` mapper in Presentation, then add a rule to the architecture tests: no Domain type uses `iConsole.Controls` or `iConsole.Display`.
    - **Effort:** M.
    - **Risk of the change:** panel colours; a listing test that compares colours covers it.

20. **`IFileToTextConverterService` mixes extension lookup with conversion, so `iConsole.Test` needs the format project** — **Low**, kind: interface, testability.
    - **Where:** [IFileToTextConverterService.cs:32](../../iConsole/Services/IFileToTextConverterService.cs) to `:41`; 14 files in `iConsole.Test` use iTerminal namespaces.
    - **Problem:** a fake can answer the lookups only by calling the real converter, and the framework tests depend on a layer above. Principle: interface segregation.
    - **Improvement:** move the extension tables to a static `ViewerFileKinds` in `iConsole` and take the predicates off the interface.
    - **Effort:** S.
    - **Risk of the change:** a table that differs shows a wrong viewer; the viewer tests cover it.

38. **Test projects reference each other, and the shared framework helper pulls in the video project** — **Low**, kind: layering, testability.
    - **Where:** [iConsole.Test.Core.csproj:16](../../iConsole.Test.Core/iConsole.Test.Core.csproj), [iTerminal.Core.Test.csproj:35](../../iTerminal.Core.Test/iTerminal.Core.Test.csproj) and `:40`, [iTerminal.Presentation.Widgets.Test.csproj:30](../../iTerminal.Presentation.Widgets.Test/iTerminal.Presentation.Widgets.Test.csproj), [iTerminal.Application.DevelopmentStudio.Test.csproj:30](../../iTerminal.Application.DevelopmentStudio.Test/iTerminal.Application.DevelopmentStudio.Test.csproj).
    - **Problem:** a change to the video project rebuilds every test project.
    - **Improvement:** move the video fakes to the video tests, and what the widget and studio tests need from `iTerminal.Core.Test` to `iTerminal.Test.Support`.
    - **Effort:** S.
    - **Risk of the change:** none at run time; the build shows a missing type.

76. **The shared language layer holds two studio-only types, and one workload has an unused reference** — **Low**, kind: layering, consistency.
    - **Where:** [StudioPanelLayout.cs](../../iTerminal.Application.DevelopmentStudio.Workloads/Model/StudioPanelLayout.cs), [StudioSettings.cs](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/StudioSettings.cs), [iTerminal.Application.DevelopmentStudio.Workloads.DotNet.csproj:14](../../iTerminal.Application.DevelopmentStudio.Workloads.DotNet/iTerminal.Application.DevelopmentStudio.Workloads.DotNet.csproj).
    - **Problem:** every language compiles against the studio's layout. The .NET workload references `iTerminal.Presentation`, but no `using` of it was found.
    - **Improvement:** move the two types to the studio, remove the reference, and drop Presentation from the Workloads row of the architecture table if nothing else needs it.
    - **Effort:** S.
    - **Risk of the change:** the build shows a missing type.

85. **Application contracts expose media types** — **Low**, kind: layering.
    - **Where:** [IAudioDeviceService.cs:45](../../iTerminal.Application/Services/Music/IAudioDeviceService.cs) (`IAudioSink? CreateSink()`), [FilePreviewService.cs:7](../../iTerminal.Application/Services/Preview/FilePreviewService.cs), [IVoiceRecorderService.cs](../../iTerminal.Application/Services/Voice/IVoiceRecorderService.cs).
    - **Problem:** every user of the contract also builds the media project.
    - **Improvement:** keep `IAudioSink` out of the Application contract: move `CreateSink` to an interface in the audio project that the player takes.
    - **Effort:** S to M.
    - **Risk of the change:** none if types only move.

86. **The test namespaces still say `iTerminal.Core`** — **Low**, kind: consistency, documentation.
    - **Where:** 460 files in [iTerminal.Core.Test](../../iTerminal.Core.Test) and 19 in [iTerminal.Test.Support](../../iTerminal.Test.Support).
    - **Problem:** a test's namespace names a project that is gone, so a reader cannot tell which layer it covers.
    - **Improvement:** rename by script in one pull request without other changes, together with finding 38.
    - **Effort:** M (mechanical).
    - **Risk of the change:** test filters in scripts and workflows that name the old namespace.

**What works well**

- `iConsole` and `iConsole.Xaml` have no `using` of an iTerminal namespace.
- The Python, Java, Rust, PowerShell, SQL and Copilot projects use neither Presentation nor Infrastructure in code.
- `ProjectStructureTests` fails on a project that is missing from the table.

**Research cross-reference**

None of the research documents ranks these.

**Suggested order**

61 step 1 and 76 are quick. 83 next, because the architecture test can then hold it. 61 and 69 finish with finding 33.

## Dependencies and packages

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run; the packages were restored into a temporary folder. Scope: framework, NuGet packages, licences, runtime downloads, build files. Read-only `dotnet list package` queries ran with `--vulnerable --include-transitive`, `--outdated` and `--deprecated`. The WiX project can only be restored on Windows, so its packages and `Packaging.Targets` are **unverified**. Prerelease versions were not queried.

**Summary**

- No known vulnerability in any direct or transitive package, and the audit is not silenced.
- Two packages have a newer stable version (`Microsoft.CodeAnalysis.CSharp`, `TNagy.Webwright`). One package is deprecated.
- All projects target `net11.0`, except the source generator (`netstandard2.0`, as the compiler requires); `global.json` pins SDK 11.0.100 with `latestFeature`.
- The licences of the 110 shipped packages were read from their nuspecs: no GPL or AGPL. One native library has its own Microsoft terms (finding 96). Two (`imobiledevice-net`, `K4os.Compression.LZ4`) give only a URL and are covered by the overrides file.

**Findings**

5. **No Central Package Management: each version is written in up to 31 project files** — **Medium**, kind: dependency, consistency, duplication.
   - **Where:** the `*.csproj` files; there is no `Directory.Packages.props`. [Directory.Build.props](../../Directory.Build.props) is the only shared file.
   - **Problem:** an update edits every copy, and a missed one is silent.
   - **Improvement:** step 1: the analyzer reference in `Directory.Build.props` for non-test projects. Step 2: `Directory.Packages.props` with the versions copied as they are. Step 3: one test props block for the four test packages.
   - **Copies:** 31 analyzer lines, 30 + 28 + 28 + 25 + 13 test-package lines. About 31 lines go with step 1. Not drifted today.
   - **Effort:** M.
   - **Risk of the change:** compare `dotnet list package --include-transitive` before and after; it must not change. The WiX and Linux packaging projects need a build.

6. **Restore has no guard rails: no audit gate, lock files, update automation or source mapping** — **Medium**, kind: dependency.
   - **Where:** no `NuGetAudit*` setting, no `packages.lock.json`, no `nuget.config` mapping and no Dependabot file in [.github](../../.github).
   - **Problem:** today's clean result is a snapshot. A new advisory only warns, and a release can resolve another transitive set than the one tested.
   - **Improvement:** first `NuGetAuditMode=all` with `NU1903` and `NU1904` as errors in the build workflow, and a Dependabot file with one group per package family. Lock files after finding 5.
   - **Effort:** S for the audit and Dependabot.
   - **Risk of the change:** an advisory with no fix blocks a merge until it is suppressed with a reason.

7. **Runtime downloads follow different version policies: PowerShell and Chrome float** — **Medium**, kind: dependency, consistency.
   - **Where:** [PowerShellRuntimeDependency.cs:25](../../iTerminal.Infrastructure/Services/RuntimeDependencies/PowerShellRuntimeDependency.cs) (any 7.x is accepted) and [ChromiumRuntimeDependency.cs:53](../../iTerminal.Infrastructure/Services/RuntimeDependencies/ChromiumRuntimeDependency.cs) ("nothing is pinned"), against [LlamaCppRuntimeDependency.cs:25](../../iTerminal.Infrastructure/Services/RuntimeDependencies/LlamaCppRuntimeDependency.cs) (one build, no hash in the source) and [WhisperRuntimeDependency.cs:33](../../iTerminal.Infrastructure/Services/RuntimeDependencies/WhisperRuntimeDependency.cs) (a pinned hash).
   - **Problem:** what a user installs depends on the day. PowerShell is checked only against the digest published beside the file. Chrome for Testing is downloaded by `TNagy.Webwright`; this repository checks only that it starts, and a download is never updated afterwards, so a browser that opens web pages keeps its old security holes.
   - **Improvement:** pin a default PowerShell version, and keep the SHA-256 per platform for PowerShell and llama.cpp in one internal `RuntimeDependencyPins` class. For Chrome, a floating version is right, so offer a newer one: let `ChromiumRuntimeDependency` report a downloaded browser as updatable instead of as an existing install.
   - **Effort:** M.
   - **Risk of the change:** a wrong hash refuses the install; the `*RuntimeDependencyTest` classes fake the feeds.
   - **Unverified:** whether `TNagy.Webwright` checks a hash of its own; its source was not read.

98. **The quote job downloads Chrome even for a user who declined it** — **Medium**, kind: consistency, dependency.
    - **Where:** [OnlineQuoteJob.cs:34](../../iTerminal.Presentation.Widgets/Jobs/OnlineQuoteJob.cs) and `:66`; `StartInstall` at [RuntimeDependencyService.cs:162](../../iTerminal.Application/Services/RuntimeDependencies/RuntimeDependencyService.cs) and `IsPermanentlySkipped` at `:231`.
    - **Problem:** the job asks for the download every ten minutes while no browser is set up, and `StartInstall` does not look at the user's choice. A user who skipped the offer, even for good, gets a browser in the data folder without a question, also on a metered connection. The set-up dialog and the job each decide about the same install. Principle: single responsibility (one owner of consent).
    - **Improvement:** put the decision in the service: `bool RequestInstall(string id)`, which refuses when the dependency is skipped, and starts the install or raises the offer otherwise. Call it from the job. Show "browser needed" in the quote indicator, so the user can start the install from there.
    - **Effort:** S.
    - **Risk of the change:** quotes stay empty for users who declined. `OnlineQuoteJobChromeTest` covers the request; add a case with a skipped dependency.

29. **The WinGet workflow runs an unpinned, unverified `wingetcreate` with the publishing token** — **Medium**, kind: dependency.
    - **Where:** [winget.yml:52](../../.github/workflows/winget.yml) (download from a redirect) and `:82` (run with the token). Actions are pinned by major tag only.
    - **Problem:** what runs with a token that can push and open pull requests depends on the day, and nothing checks the file.
    - **Improvement:** download a fixed release, compare its SHA-256 with a value in the workflow, and fail on a mismatch.
    - **Effort:** S.
    - **Risk of the change:** a version bump needs the hash in the same edit.

96. **The SQL studio ships a native library under Microsoft terms, not an open-source licence** — **Medium**, kind: dependency.
    - **Where:** `Microsoft.Data.SqlClient.SNI.runtime` 8.0.0, brought in by `Microsoft.Data.SqlClient` in [iTerminal.Application.DevelopmentStudio.Workloads.Sql.csproj](../../iTerminal.Application.DevelopmentStudio.Workloads.Sql/iTerminal.Application.DevelopmentStudio.Workloads.Sql.csproj); it is among the packages the app ships for Windows.
    - **Problem:** its licence file allows distribution inside an application on conditions, among them that distributors and end users agree to terms that protect it as much as its own. The app is MIT and its installer has no licence page, so nobody has checked that the conditions are met. The nuspec names a licence file rather than an expression, so an automatic licence check would not stop on it.
    - **Improvement:** the maintainer reads the terms and decides: record the decision in `build-and-packaging.md` and confirm that the text is in the Windows notice, or ship without the native library if SqlClient's managed network layer is enough on Windows.
    - **Effort:** S.
    - **Risk of the change:** without the native library, some Windows sign-in or protocol options may not work; test against a real SQL Server.
    - **Unverified:** a reading of the licence text, not legal advice; the content of the published notice was not checked.

9. **`Microsoft.FeatureManagement` is referenced and no use was found** — **Low**, kind: dependency.
   - **Where:** [iConsole.csproj:17](../../iConsole/iConsole.csproj).
   - **Problem:** every consumer of the framework restores and ships it for nothing.
   - **Improvement:** remove the reference.
   - **Effort:** S.
   - **Risk of the change:** a transitive type; the build shows it.

75. **The WiX 7 maintenance-fee decision is recorded only in a project file** — **Low**, kind: dependency, documentation.
    - **Where:** [iTerminal.Installer.wixproj:23](../../iTerminal.Installer/iTerminal.Installer.wixproj).
    - **Problem:** accepting a licence condition is the maintainer's decision, and the packaging page does not mention it.
    - **Improvement:** one line in `build-and-packaging.md`: who decided, and whether the fee applies.
    - **Effort:** S.
    - **Risk of the change:** none (text only).

40. **The notice generator is outside the solution, and a package without a licence is only a warning** — **Low**, kind: dependency.
    - **Where:** [Program.cs:244](../../iTerminal.ThirdPartyNotices/Program.cs), [Overrides.txt](../../iTerminal.ThirdPartyNotices/Licenses/Overrides.txt) (keyed by version); not in [iTerminal.slnx](../../iTerminal.slnx).
    - **Problem:** a break shows only in a release build, and a package update can ship a notice that says "not stated".
    - **Improvement:** add the project to the solution, and a `--strict` switch for the release workflow.
    - **Effort:** S.
    - **Risk of the change:** a release stops on a new package until its line is added, which is the intent.

14. **Runtime async is switched on for every project without a note in the architecture pages** — **Low**, kind: documentation.
    - **Where:** [Directory.Build.props:8](../../Directory.Build.props).
    - **Problem:** it changes stack traces and profiler output, and no page says so. `build-and-packaging.md` does not mention `global.json` either.
    - **Improvement:** one paragraph in `ui-framework.md` and one line in `build-and-packaging.md`.
    - **Effort:** S.
    - **Risk of the change:** none (text only).

15. **The packaging files disagree on the default version, the licence page and arm64** — **Low**, kind: documentation.
    - **Where:** [Directory.Build.props:4](../../Directory.Build.props) (`0.0.0.0`), [iTerminal.Installer.wixproj:22](../../iTerminal.Installer/iTerminal.Installer.wixproj) and [iTerminal.Packaging.Linux.proj:27](../../iTerminal.Packaging.Linux/iTerminal.Packaging.Linux.proj) (`1.0.0`), [Package.wxs:38](../../iTerminal.Installer/Package.wxs) ("no licence text", although a `LICENSE` exists), [build-and-packaging.md:58](../../Documentation/architecture/build-and-packaging.md) (arm64 "has not been built").
    - **Problem:** local builds get different versions, and two sentences are not true.
    - **Improvement:** one default version, and correct the comment and the sentence.
    - **Effort:** S.
    - **Risk of the change:** a local `.deb` gets version `0.0.0.0`.

**Package table**

Packages that need an action, plus the shared and the notable ones. Every other direct package is on the latest stable version with no advisory.

| Package | Project | Current | Latest | Major change | Licence | Advisories | Used by (count) | Action |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Microsoft.CodeAnalysis.CSharp | 2 projects (source generator, analysis) | 5.12.0 | 5.13.0 | No | — | none | 2 | Update both together; check the generator tests |
| TNagy.Webwright | iTerminal.Infrastructure | 0.0.0.12 | 0.0.0.14 | Pre-1.0 | MIT | none | 2 | Update; build, then check the quote indicator by hand |
| OpenMcdf | iTerminal.Application.Formats | 3.4.0 | 3.4.0 | — | MPL-2.0 | none | 1 | None; the notice carries the licence |
| TNagy.AIRuntime | iTerminal.Infrastructure | [0.0.0.56] | 0.0.0.56 | — | MIT | none | 1 | None; the exact range blocks an accidental update of a pre-1.0 API |
| imobiledevice-net | iTerminal.Infrastructure | 1.3.17 | 1.3.17 | — | LGPL-2.1 (URL only) | deprecated | 1 | Decide the platforms (4) |
| Microsoft.FeatureManagement | iConsole | 4.8.0 | 4.8.0 | — | MIT | none | 1 | Remove (9) |
| Microsoft.Data.SqlClient | Workloads.Sql | 8.0.0 | 8.0.0 | — | MIT; its SNI library has Microsoft terms | none | 1 | Check the SNI terms (96) |
| Microsoft.Bcl.Cryptography | Workloads.Sql | 11.0.1 | 11.0.1 | — | MIT | none | 1 | Keep: the pin replaces a vulnerable transitive version and says so |
| Microsoft.Copilot.SDK | DevelopmentStudio.Copilot | 2.0.16 | 2.0.16 | — | MIT | none | 1 | None |
| Microsoft.EntityFrameworkCore, .Sqlite | iTerminal.Infrastructure | 11.0.1 | 11.0.1 | — | MIT | none | 1 | None |
| Microsoft.Data.Sqlite | 3 projects | 11.0.1 | 11.0.1 | — | MIT | none | 3 | Central version (5) |
| Microsoft.Extensions.AI, .OpenAI, .Abstractions | Infrastructure and one more | 11.1.0 | 11.1.0 | — | MIT | none | 1 | None |
| Serilog | 3 projects | 4.4.2 | 4.4.2 | — | Apache-2.0 | none | 3 | Central version (5) |
| Serilog.Sinks.File | iTerminal.Infrastructure | 8.0.0 | 8.0.0 | — | Apache-2.0 | none | 1 | None |
| SkiaSharp and Linux natives | iTerminal.Application.Formats | 4.159.0 | 4.159.0 | — | MIT | none | 1 | None |
| SMBLibrary | iTerminal.Infrastructure | 1.5.8.1 | 1.5.8.1 | — | LGPL-3.0-or-later | none | 1 | None; the notice carries the licence |
| SSH.NET | iTerminal.Infrastructure | 2026.0.1 | 2026.0.1 | — | MIT | none | 1 | None |
| MonoTorrent | iTerminal.Infrastructure | 3.0.2 | 3.0.2 | — | MIT (file) | none | 1 | None |
| Whisper.net, .Runtime | iTerminal.Application.Media.Speech | 1.9.6 | 1.9.6 | — | MIT (file) | none | 1 | None |
| SonarAnalyzer.CSharp | 31 projects | 10.38.0.16364 | 10.38.0.16364 | — | — | none | 31 | Central version (5) |
| MSTest.TestFramework | 30 projects | 4.5.3 | 4.5.3 | — | — | none | 30 | Central version (5) |
| MSTest.TestAdapter, Microsoft.NET.Test.Sdk | 28 projects | 4.5.3, 18.13.0 | 4.5.3, 18.13.0 | — | — | none | 28 | Central version (5) |
| coverlet.collector | 25 projects | 10.1.1 | 10.1.1 | — | — | none | 25 | Central version (5) |
| Moq | 13 projects | 4.21.0 | 4.21.0 | — | — | none | 13 | Central version (5) |
| WixToolset.Sdk, .UI, .Util | iTerminal.Installer | 7.0.1 | unverified | — | — | unverified | 1 | Restored on Windows only |
| Packaging.Targets | iTerminal | 0.1.232 | unverified | — | — | unverified | 1 | Check by hand |

**What works well**

- The advisory pin for `Microsoft.Bcl.Cryptography` names its advisory in a comment.
- Releases carry a third-party notice built from the resolved packages.
- Whisper and llama.cpp are pinned to one version.
- The quote indicator needs no Node.js driver any more, and uses an installed Chrome when there is one.

**Research cross-reference**

Security overview item 27 (verified downloads) supports finding 7. Its number was not checked again, because that document was being revised at the same time.

**Suggested order**

96 and 98 before the next release, 6 (audit gate) and 29 next, then 9 and the documentation items, then 5, then lock files.

## Duplication and refactoring

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: repeated code across the product and test projects. Copies were counted with `git grep` and compared by reading samples; where a count is older, the finding says so.

**Summary**

- The largest removable copy is the second set of screen savers (finding 91), which goes with the retired screen.
- The password-store rule (finding 97, under **Drives and content models**) is a copied rule whose missing copies are defects.
- The copies that have drifted into different behaviour are 42, 43 and 46.

**Findings**

42. **git and yt-dlp are hand copies of the system-tool installer and lack its WinGet rule** — **Medium**, kind: duplication, consistency.
    - **Where:** [GitRuntimeDependency.cs:280](../../iTerminal.Application/Services/RuntimeDependencies/GitRuntimeDependency.cs) (`GitInstallPlan`), [YtDlpRuntimeDependency.cs](../../iTerminal.Presentation.Widgets/Services/RuntimeDependencies/YtDlpRuntimeDependency.cs); the rule "already installed is success" is only in [FfmpegRuntimeDependency.cs:133](../../iTerminal.Infrastructure/Services/RuntimeDependencies/FfmpegRuntimeDependency.cs) and [SystemToolRuntimeDependency.cs:120](../../iTerminal.Infrastructure/Services/RuntimeDependencies/SystemToolRuntimeDependency.cs).
    - **Problem:** on Windows the dependency dialog reports a failed install of git or yt-dlp when WinGet says the package is already there.
    - **Improvement:** step 1: add the exit-code rule to the two copies. Step 2: derive git, ffmpeg and yt-dlp from `SystemToolRuntimeDependency`, with a small descriptor for names and packages.
    - **Copies:** 3 copies of the base; about 300 lines would go. Drifted: yes (exit codes, localisation). The base class is correct.
    - **Effort:** S for step 1, M for step 2.
    - **Risk of the change:** the install plans; the `*RuntimeDependencyTest` classes assert on them.

43. **Hand-written process runs beside `IExternalProcessRunner` differ on encoding, input and cancellation** — **Medium**, kind: duplication, consistency, testability.
    - **Where:** [GitService.cs:468](../../iTerminal.Infrastructure/Services/Git/GitService.cs), [PackageManagerProcess.cs:28](../../iTerminal.Application/Services/PackageManager/PackageManagerProcess.cs) and `:84`, [DefenderScanService.cs:55](../../iTerminal.Application/Services/Defender/DefenderScanService.cs), and version probes in [GitRuntimeDependency.cs:229](../../iTerminal.Application/Services/RuntimeDependencies/GitRuntimeDependency.cs), [FfmpegRuntimeDependency.cs:260](../../iTerminal.Infrastructure/Services/RuntimeDependencies/FfmpegRuntimeDependency.cs), [SystemToolRuntimeDependency.cs:211](../../iTerminal.Infrastructure/Services/RuntimeDependencies/SystemToolRuntimeDependency.cs) and [PowerShellRuntimeDependency.cs:334](../../iTerminal.Infrastructure/Services/RuntimeDependencies/PowerShellRuntimeDependency.cs).
    - **Problem:** each copy decides again how output is decoded, whether input is closed and what a cancel does. The runner is also the test seam.
    - **Improvement:** move the probes first, through one `ProbeVersionAsync` helper on the runner, then Defender and the package manager, then git.
    - **Copies:** 8 runs in 7 files. Drifted: yes (encoding, cancellation, standard input).
    - **Effort:** M.
    - **Risk of the change:** git output is read as UTF-8 instead of the console code page. The git and dependency tests cover it.
    - **Unverified:** the lines that would go were not measured again.

44. **Nine views carry the same private `Put`, beside about 25 private clip helpers** — **Medium**, kind: duplication, consistency.
    - **Where:** [ConnectionsView.cs:122](../../iTerminal.Presentation.Xaml/Controls/ConnectionsView.cs), [CalendarDialog.cs:691](../../iTerminal.Presentation.Xaml/Dialogs/CalendarDialog.cs), [ContactsDialog.cs:645](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs), [EnvironmentDialog.cs:1086](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [MailDialog.cs:1149](../../iTerminal.Presentation.Xaml/Dialogs/MailDialog.cs), [PermissionsDialog.cs:917](../../iTerminal.Presentation.Xaml/Dialogs/PermissionsDialog.cs), [ScannerDialog.cs:768](../../iTerminal.Presentation.Xaml/Dialogs/ScannerDialog.cs), [ToDoDialog.cs:646](../../iTerminal.Presentation.Xaml/Dialogs/ToDoDialog.cs), [WorkspacesDialog.cs:750](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs).
    - **Problem:** each view decides again how a row is cut and padded. A helper that counts characters lets text with wide characters overflow its column (design review, finding 4).
    - **Improvement:** one drawing extension in `iConsole` that uses [TextWidth.cs](../../iConsole/Display/TextWidth.cs), for example `public static void PutText(this IBuffer buffer, int x, int y, int width, string text, ...)`; move one dialog per commit.
    - **Copies:** 9 `Put` copies, about 14 lines each, and about 25 clip helpers. Drifted: yes (bounds check, ellipsis).
    - **Effort:** M.
    - **Risk of the change:** cells at the border. The `ScreenBuffer` test of each dialog covers it.

46. **Decoders and binary checks for text of unknown encoding give different answers** — **Medium**, kind: duplication, consistency.
    - **Where:** decoders in [PlainTextExtractor.cs:92](../../iTerminal.Infrastructure/Documents/Extractors/PlainTextExtractor.cs) (Latin-1) and [TextEncodings.cs:167](../../iConsole/Helper/TextEncodings.cs) (a code page first, Latin-1 last); binary checks in [FilePreviewService.cs:332](../../iTerminal.Application/Services/Preview/FilePreviewService.cs), [FileSearch.cs:403](../../iTerminal.Application/Services/Search/FileSearch.cs) and [StreamsModel.cs:175](../../iTerminal.Presentation.Xaml/Models/StreamsModel.cs).
    - **Problem:** a file in code page 1250 is readable in F3, but the document index stores other letters, so a search for the word finds nothing. Preview can call a file binary that search still reads.
    - **Improvement:** use `TextEncodings` in the extractor, and add one `public static bool LooksBinary(ReadOnlySpan<byte> head)` beside it.
    - **Copies:** 2 decoders and 3 checks in 5 files; about 50 lines would go. Drifted: yes.
    - **Effort:** S.
    - **Risk of the change:** indexed text keeps its old decoding until a rescan. `PlainAndMarkupExtractorTest` covers the extractor.

91. **The screen savers exist twice, and only the XAML copy runs** — **Low**, kind: duplication.
    - **Where:** [ScreenSavers](../../iTerminal.Presentation/ScreenSavers) and [ScreenSavers](../../iTerminal.Presentation.Xaml/ScreenSavers); `MainScreen` builds the XAML overlay at [MainScreen.cs:238](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs), and [iTerminalApplicationBuilderExtension.cs:149](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs) still registers the other.
    - **Problem:** a fix to an effect can land in the copy no user sees. Five files differ by their namespace only.
    - **Improvement:** delete the overlay, canvas, interface and three effects from `iTerminal.Presentation`, and the registration. Keep `ScreenSaverKind` and `ScreenSaverSettings`, which exist once. Do it with finding 90.
    - **Copies:** 6 files; about 655 lines would go. Drifted: only the overlay.
    - **Effort:** S.
    - **Risk of the change:** tests of the deleted copy move to the XAML one.

45. **Contacts and environment variables share one hand-written edit form** — **Low**, kind: duplication.
    - **Where:** [ContactsDialog.cs:230](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) and `:305`; [EnvironmentDialog.cs:417](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) and `:508`.
    - **Problem:** a change to how a field edits is made twice.
    - **Improvement:** use the framework's `FormPanel` with `TextBox` fields, one dialog per pull request, starting with the environment editor.
    - **Copies:** 2 dialogs. Drifted: yes (paste limits).
    - **Effort:** M.
    - **Risk of the change:** focus and Esc handling; each dialog's test covers it.
    - **Unverified:** the lines that would go were not measured again.

47. **The status-bar weather has its own Open-Meteo client** — **Low**, kind: duplication, testability.
    - **Where:** [WeatherJob.cs:96](../../iTerminal.Presentation.Widgets/Jobs/WeatherJob.cs) beside [OpenMeteoForecastProvider.cs:23](../../iTerminal.Presentation.Widgets/Services/Weather/OpenMeteoForecastProvider.cs).
    - **Problem:** two clients for one API, and the job has no seam, so the end-to-end suite leaves it out.
    - **Improvement:** let the job take `IForecastProvider`.
    - **Copies:** 2 clients and 2 parsers; about 40 lines would go. Drifted: yes (timeout, user agent).
    - **Effort:** S.
    - **Risk of the change:** the timeout changes; `WeatherJobTest` covers it.

48. **Ten searches of `PATH`, and a shared one lives in the git dependency** — **Low**, kind: duplication, consistency.
    - **Where:** [GitRuntimeDependency.cs:203](../../iTerminal.Application/Services/RuntimeDependencies/GitRuntimeDependency.cs), [ElevationService.cs:284](../../iTerminal.Application/Services/Elevation/ElevationService.cs), [DriveActionsService.cs:460](../../iTerminal.Application/Services/Drives/DriveActionsService.cs), [RarArchiveWriter.cs:166](../../iTerminal.Infrastructure/Services/Archives/RarArchiveWriter.cs), [SevenZipArchiveWriter.cs:38](../../iTerminal.Infrastructure/Services/Archives/SevenZipArchiveWriter.cs), [MicrophoneDevices.cs:101](../../iTerminal.Application.Media.Speech/MicrophoneDevices.cs), [DotnetInstallations.cs:23](../../iTerminal.Domain/Model/Dotnet/DotnetInstallations.cs), [TerminalCompletion.cs:159](../../iTerminal.Presentation/Model/TerminalCompletion.cs), [LanguageServerLauncher.cs:39](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Lsp/LanguageServerLauncher.cs) and `ShellLaunch`.
    - **Problem:** whether a program "is installed" depends on which feature asks, for example with a quoted entry on Windows.
    - **Improvement:** `public static class ExecutableSearch { public static string? Find(string program); }` in `iConsole/Helper`, which every one of these projects can reach, with the git copy's rules. `TerminalCompletion` lists programs rather than finding one, so it stays.
    - **Copies:** 9 of the 10; about 115 lines would go. Drifted: yes (quotes, `PATHEXT`).
    - **Effort:** S.
    - **Risk of the change:** `ElevationServiceTest` and the archive-writer tests.

49. **Stream-copy loops with progress beside `StreamCopyHelper`** — **Low**, kind: duplication.
    - **Where:** [EvidenceNotebookService.cs:269](../../iTerminal.Application/Services/Evidence/EvidenceNotebookService.cs), [BlueZObexBackend.cs:76](../../iTerminal.Application/Services/Obex/BlueZObexBackend.cs) and `:100`, [RecycleBinService.cs:201](../../iTerminal.Application/Services/Recycle/RecycleBinService.cs), [HttpFileSystemServiceBase.cs:212](../../iTerminal.Infrastructure/Services/Cloud/HttpFileSystemServiceBase.cs), [IPhoneFileSystemService.cs:283](../../iTerminal.Infrastructure/Services/IPhoneFileSystemService.cs) and `:335`, [ShellMtpBackend.cs:197](../../iTerminal.Infrastructure/Services/Mtp/ShellMtpBackend.cs) and `:222`, [WebDavFileSystemService.cs:525](../../iTerminal.Infrastructure/Services/WebDavFileSystemService.cs).
    - **Problem:** a change to buffer size or progress has ten places to go.
    - **Improvement:** call [StreamCopyHelper.cs](../../iTerminal.Application/Helper/StreamCopyHelper.cs). Leave a loop that needs a device's chunk size, such as SMB, and check the iPhone ones for the same reason.
    - **Copies:** 10 loops in 7 files, about 8 lines each. Drifted: slightly.
    - **Effort:** S.
    - **Risk of the change:** one more progress report at 0.

50. **Sizes and durations are formatted in private copies beside the shared helpers** — **Low**, kind: duplication, consistency.
    - **Where:** [DiskImageReader.cs:216](../../iTerminal.Application.Formats/MacOs/DiskImageReader.cs), [FlatPackageReader.cs:181](../../iTerminal.Application.Formats/MacOs/FlatPackageReader.cs), [AiModelsModel.cs:53](../../iTerminal.Presentation.Xaml/Models/AiModelsModel.cs), [DiskManagerModel.cs:125](../../iTerminal.Presentation.Xaml/Models/DiskManagerModel.cs), [DocumentsModel.cs:374](../../iTerminal.Presentation.Xaml/Models/DocumentsModel.cs), [TorrentsModel.cs:28](../../iTerminal.Presentation.Xaml/Models/TorrentsModel.cs), [WebBrowserModel.cs:1021](../../iTerminal.Presentation/Model/Web/WebBrowserModel.cs), [FilePreviewService.cs:488](../../iTerminal.Application/Services/Preview/FilePreviewService.cs), [ContentModelMusicBase.cs:200](../../iTerminal.Presentation/Model/ContentModels/ContentModelMusicBase.cs).
    - **Problem:** the same file has a different size in two places.
    - **Improvement:** add `ToFileSize(this long value, int decimals)` to [FileSizeHelper.cs](../../iConsole/Helper/FileSizeHelper.cs) and a `DurationText` helper, then point the copies at them.
    - **Copies:** about 14 in 14 files; about 90 lines would go. Drifted: yes (units, decimals).
    - **Effort:** S.
    - **Risk of the change:** one decimal changes in some dialogs.

51. **Two copies of one test assertion that MSTest already has** — **Low**, kind: duplication (tests).
    - **Where:** [Helper](../../iTerminal.Test.Support/Helper).
    - **Problem:** two helpers and the framework method do one job.
    - **Improvement:** use `Assert.ThrowsAsync<T>` and delete both.
    - **Copies:** 2 helpers, about 45 lines. Not drifted.
    - **Effort:** S.
    - **Risk of the change:** none at run time.
    - **Unverified:** that `Assert.ThrowsAsync` accepts derived types as the helpers do.

70. **The NuGet service has its own process runner, which reports a failed add as a failed listing** — **Low**, kind: duplication, consistency.
    - **Where:** [NuGetPackageService.cs:79](../../iTerminal.Application.DevelopmentStudio.Workloads.DotNet/NuGet/NuGetPackageService.cs) beside [DevelopmentProcessRunner.cs:16](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/DevelopmentProcessRunner.cs).
    - **Problem:** the message names the wrong action, and the class has no seam for its process.
    - **Improvement:** take `IDevelopmentProcessRunner` in the constructor, and give it a way to receive standard output alone.
    - **Copies:** 2 in 2 files; about 60 lines would go. Drifted: yes.
    - **Effort:** S.
    - **Risk of the change:** standard error must stay out of the JSON; the NuGet parser tests cover it.

71. **The debugger and language-server clients are two copies of one transport** — **Low**, kind: duplication.
    - **Where:** [DapClient.cs:184](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Dap/DapClient.cs) and [LspClient.cs:123](../../iTerminal.Application.DevelopmentStudio.Workloads/Services/Lsp/LspClient.cs).
    - **Problem:** a fix to the framing or to shutdown in one does not reach the other; finding 79 is an example.
    - **Improvement:** one internal `ContentLengthTransport` in `Services/JsonRpc`, used by both.
    - **Copies:** 2; about 80 lines would go. Drifted: yes (parsing culture, exception filter).
    - **Effort:** M.
    - **Risk of the change:** debugger events must stay on the reader thread; `DapClientTest` covers it.

**What works well**

- The XAML dialogs share `FormButtons`, the key bar and one page loader instead of drawing their own frames.
- The HTTP drives share one base class.
- The studio has one run path.
- The new extractors share `ReaderTextExtractor`, the office editors share `TextSplicer`, and the music player and the video sound share `PcmVolume`.
- The F4 editor decodes through `TextEncodings` instead of a copy of its own.

**Research cross-reference**

Design review finding 4 (wide characters) is fixed for good only by finding 44.

**Suggested order**

42 step 1 and 46 (wrong behaviour today), 91 with 90, then 43 and 44 one caller at a time, then the Low items when their files are touched.

## Rendering pipeline

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: `ControlRendererJob`, `ConsoleBufferRendererJob`, `Desktop`, the buffers.

**Summary**

- The pipeline is sound in normal use. The open risks are at the edges: a resize, a clock change, and a control that throws.

**Findings**

54. **On a resize the writer thread lays out and draws the control tree beside the control renderer** — **Medium**, kind: concurrency.
    - **Where:** [ConsoleBufferRendererJob.cs:241](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) raises `WindowSizeChanged`; [Desktop.cs:270](../../iConsole/Desktops/Desktop.cs) to `:278` lays the screen out on that thread; [ControlRendererJob.cs:130](../../iConsole/Jobs/ControlRendererJob.cs) and `:180` take `Buffer.SyncLock` for the merge.
    - **Problem:** two threads draw into the same layers, and the framework breaks its own rule "don't mutate the control tree from a worker thread".
    - **Improvement:** let the writer record the new size only, and let `ControlRendererJob` apply it at the start of its next pass.
    - **Effort:** M.
    - **Risk of the change:** the layout comes one pass later. `ConsoleBufferRendererJobRunTest` and `DesktopTest` cover the resize.
    - **Unverified:** by reading; no torn frame was reproduced.

55. **The writer loop uses the wall clock** — **Medium**, kind: consistency.
    - **Where:** [ConsoleBufferRendererJob.cs:43](../../iConsole/Jobs/ConsoleBufferRendererJob.cs), `:116`, `:128`, `:197` (`DateTime.Now`).
    - **Problem:** when daylight saving ends or the clock is set back, the elapsed time is negative for up to an hour. In that time a resized window keeps its old layout, and the fallback repaint stops.
    - **Improvement:** use `Environment.TickCount64`, as the control renderer does.
    - **Effort:** S.
    - **Risk of the change:** timing tests in `RendererJobRedrawTimingTest`.

56. **Loops poll every few milliseconds, and a fallback repaints every second** — **Medium**, kind: performance, consistency.
    - **Where:** [ConsoleBufferRendererJob.cs:122](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) and `:151`, [ControlRendererJob.cs:36](../../iConsole/Jobs/ControlRendererJob.cs), [Desktop.cs:207](../../iConsole/Desktops/Desktop.cs).
    - **Problem:** an idle app wakes several threads all the time, and a full frame goes out each second, which costs traffic over SSH.
    - **Improvement:** a small `RenderSignal` (an auto-reset event with a timeout) set by `HasStateChanged` and `TreeVersion`; move one loop at a time.
    - **Effort:** M.
    - **Risk of the change:** a change that does not set the signal shows late; the end-to-end suite would see it.
    - **Unverified:** the cost was not measured in this pass.

57. **A failing `Draw` is swallowed and never logged** — **Medium**, kind: consistency, testability.
    - **Where:** [Control.cs:381](../../iConsole/Controls/Control.cs) and `:440`, [ControlRendererJob.cs:40](../../iConsole/Jobs/ControlRendererJob.cs) and [Job.cs:23](../../iConsole/Jobs/Job.cs) (empty catches).
    - **Problem:** a control that throws is drawn again on every pass and fails each time, while a user's report leaves no trace in the log.
    - **Improvement:** one `IRenderFailureSink` in `iConsole`, logged by the app once per control type.
    - **Effort:** M.
    - **Risk of the change:** a log flood if the once-per-type rule is wrong; test it with a control that throws twice.

58. **`IBuffer` is both the drawing surface and the compositor** — **Low**, kind: interface.
    - **Where:** [IBuffer.cs](../../iConsole/Buffers/IBuffer.cs).
    - **Problem:** an offscreen buffer must stub members that have no meaning for it. Principle: interface segregation.
    - **Improvement:** `public interface IBufferCompositor : IBuffer` with `Layers` and `Merge`; `Draw(IBuffer)` keeps its signature.
    - **Effort:** M.
    - **Risk of the change:** breaking for an outside implementer of `IDesktop`; none is in this repository.

59. **Two `RenderingDumpHelper` instances, and constants that exist twice** — **Low**, kind: lifetime, cohesion, duplication.
    - **Where:** [ConsoleBufferRendererJob.cs:22](../../iConsole/Jobs/ConsoleBufferRendererJob.cs) and `:597`; [RenderingDumpHelper.cs:16](../../iConsole/Helper/RenderingDumpHelper.cs). `IRenderingDumpHelper` is an optional argument and is registered nowhere.
    - **Problem:** the second instance can remove the start-up dumps of the first, which are the ones needed for a blank screen.
    - **Improvement:** register the helper as a singleton in `AddiConsoleCore`, and move the dump formatting out of the job.
    - **Copies:** 2 instances and 2 pairs of constants; about 150 lines move. Not drifted.
    - **Effort:** S.
    - **Risk of the change:** `RenderingJobsTest` covers the format.

60. **The desktop keeps a list of screens, but only the first is used** — **Low**, kind: interface.
    - **Where:** [IDesktop.cs:16](../../iConsole/Desktops/IDesktop.cs), [Desktop.cs:272](../../iConsole/Desktops/Desktop.cs).
    - **Problem:** the type promises several screens; the pipeline supports one.
    - **Improvement:** add `IScreen Screen { get; }`, move the callers, and document `Screens` as holding one entry.
    - **Effort:** S.
    - **Risk of the change:** none in behaviour.

**What works well**

- Frames are compared and only the differences are written.
- `TreeVersion` forces a clean frame when the tree changes.
- `ConsoleOwnership` brackets each pass, so a child shell never shares the terminal with the renderer.

**Research cross-reference**

The profiling overview has the measured frame costs.

**Suggested order**

55 (small and certain), then 57, 54 and 56. 58 to 60 when the files are open.

## Interfaces and seams

Reviewed on 2026-12-31 at commit `61bf425c` (branch `claude/review-agents-file-managers-3d0dee`, equal to `main`), by reading and searching the source. Nothing was built, tested or run. Scope: public contracts, how a command reaches its services, testability.

**Summary**

- The XAML layer reaches its services through the main screen (finding 92), so a command cannot be built or tested alone.
- Most extension contracts feed only the retired screen (finding 62).
- The document index learns that a file could not be read from the English text the F3 viewer shows (finding 99).

**Findings**

92. **Commands take the concrete main screen and look their services up at run time** — **Medium**, kind: coupling, testability.
    - **Where:** [MainScreen.cs:286](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs) (`public IServiceProvider Services`); [FileCommands.cs](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (2095 lines, the largest product file, with 118 lines that call `GetService` or `GetRequiredService`).
    - **Problem:** a missing registration shows when the user presses the key, or turns into a silent "not available" where `GetService` returns null. A command test needs the whole screen. Principle: explicit contracts, testability. Some lookup is by design, because dialogs are built on demand.
    - **Improvement:** step 1: split `FileCommands.cs` by feature (transfer, archive, encryption, properties) without other changes. Step 2: an `IPanelHost` with what commands use of the screen, for example `PanelSide ActiveSide { get; }`, `ShellViewModel ViewModel { get; }`, `Task ShowDialogAsync(Dialog dialog)` and `Task ShowErrorAsync(string title, string message)`. Step 3: constructor parameters for services in the commands that are touched.
    - **Effort:** S for step 1, M for the rest.
    - **Risk of the change:** `PresentationCommandAssembly` and the key map find commands by type, so keep names and constructors resolvable. `MainScreenTest` covers the behaviour.

62. **Most extension contracts are read only by the retired screen, and one by nothing** — **Medium**, kind: interface, evolution cost.
    - **Where:** [IToolsMenuContribution.cs](../../iTerminal.Application/Extensions/IToolsMenuContribution.cs), [IStatusBarHotKey.cs](../../iTerminal.Application/Extensions/IStatusBarHotKey.cs), [IMenuBarIndicator.cs](../../iTerminal.Application/Extensions/IMenuBarIndicator.cs), [IBottomBarContribution.cs](../../iTerminal.Application/Extensions/IBottomBarContribution.cs) and [IStartupWarmUpContribution.cs](../../iTerminal.Application/Extensions/IStartupWarmUpContribution.cs) are used by `TerminalMenuBar`, `ToolsMenuItem`, `HotKeys`, `Content` and `StartupWarmUp`. [IOpenableDialogContribution.cs](../../iTerminal.Application/Extensions/IOpenableDialogContribution.cs) has implementations and no reader. The XAML screen uses [IXamlTool.cs](../../iTerminal.Presentation.Xaml/Services/IXamlTool.cs).
    - **Problem:** a feature that implements the documented contract gets no menu entry, no key and no indicator in the running app. `CLAUDE.md` names these contracts as the way to plug in.
    - **Improvement:** with finding 90: delete the contracts without a reader, keep `ICommandAssemblyContribution` and the warm-up contract (needed by finding 88), and document `IXamlTool` as the way to add a tool.
    - **Effort:** S after finding 90.
    - **Risk of the change:** the widgets' contribution classes go too; check that each has an `IXamlTool`.

99. **The document index recognises a failed read by the English sentence the viewer shows** — **Medium**, kind: interface, duplication.
    - **Where:** [ReaderTextExtractor.cs:17](../../iTerminal.Infrastructure/Documents/Extractors/ReaderTextExtractor.cs) and `:23` to `:28`, [BinaryOfficeTextExtractor.cs:19](../../iTerminal.Infrastructure/Documents/Extractors/BinaryOfficeTextExtractor.cs), [IWorkTextExtractor.cs:34](../../iTerminal.Infrastructure/Documents/Extractors/IWorkTextExtractor.cs). The sentences are written in 16 reader files of `iTerminal.Application.Formats`, for example [MboxTextReader.cs:18](../../iTerminal.Application.Formats/Services/MboxTextReader.cs) and [MobiTextReader.cs:93](../../iTerminal.Application.Formats/Services/MobiTextReader.cs).
    - **Problem:** a reader returns only lines, so "[Could not read", "[No messages were found in this file]" and three more sentences act as status codes. A developer who rewords or translates one makes the index store the error text as the content of the document, with the status "extracted", and nothing fails to compile. The two base classes already differ: one looks at the first line, the other at the last. Principle: explicit contracts (error behaviour).
    - **Improvement:** a result type in `iTerminal.Application.Formats`: `public sealed record ReaderText(IReadOnlyList<string> Lines, ReaderOutcome Outcome, string? Error = null);` with `Read`, `Empty`, `Unsupported` and `Failed`. `XpsDocument` already carries an `Error` this way. Change the readers the extractors use, one per commit, and let the viewer turn an error into its sentence.
    - **Copies:** 2 prefix checks and 2 copies of the 256 MB package limit (also in [OfficeTextExtractor.cs:27](../../iTerminal.Infrastructure/Documents/Extractors/OfficeTextExtractor.cs)). Drifted: yes (first or last line).
    - **Effort:** M.
    - **Risk of the change:** what F3 shows for a damaged file. `DamagedFileRegressionTest` and `ReaderFormatExtractorTest` cover both sides; until the change lands they are also what catches a reworded sentence, for the formats they include.

80. **The Windows terminal's output and input have no running test, while its page says CI verifies it** — **Medium**, kind: testability, documentation.
    - **Where:** [WindowsPseudoTerminalTest.cs:43](../../iConsole.Test/Pty/WindowsPseudoTerminalTest.cs) and `:60` (`[Ignore]`), [embedded-terminal.md:42](../../Documentation/architecture/ui-framework/embedded-terminal.md).
    - **Problem:** the central path of the shell pane on Windows is checked nowhere, and finding 79 is on that path.
    - **Improvement:** skip only on the CI runner, add a test that feeds recorded ConPTY output through a fake terminal, and correct the page.
    - **Effort:** S.
    - **Risk of the change:** the tests may fail on a developer's Windows machine, which is what they are for.

81. **Nothing checks that the app's key chords are unique** — **Medium**, kind: testability, consistency.
    - **Where:** the command list built in the constructor of [MainScreen.cs](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs); no test compares the whole set. A text search of the key declarations in the three XAML projects found no clash on the main screen; it cannot see chords set in other ways.
    - **Problem:** a chord taken twice leaves one feature unreachable with no error.
    - **Improvement:** an end-to-end test that lists every command with its `Key` and fails on a duplicate, with an allow-list that gives a reason per line.
    - **Effort:** S.
    - **Risk of the change:** the first run may find collisions in chords the text search missed; each is a fix or an allow-list line.

28. **The WinGet case is decided separately by each user of `IUpdateService`** — **Low**, kind: interface, consistency.
    - **Where:** [UpdateCommandLine.cs:87](../../iTerminal.Infrastructure/Services/Updates/UpdateCommandLine.cs), [UpdateModel.cs:112](../../iTerminal.Presentation.Xaml/Models/UpdateModel.cs), [UpdateCheckJob.cs:117](../../iTerminal.Presentation/Jobs/UpdateCheckJob.cs).
    - **Problem:** the reason why a copy cannot install belongs to the service; a new variant touches three files.
    - **Improvement:** `string? InstallAdvice { get; }` on `IUpdateService`, used in the three places.
    - **Effort:** S.
    - **Risk of the change:** message text; `UpdateServiceTest` covers it.

64. **A panel is named by a string that is defined twice** — **Low**, kind: interface, consistency.
    - **Where:** [Content.cs:19](../../iTerminal.Presentation/Controls/Contents/Content.cs), [ContentModelService.cs:507](../../iTerminal.Presentation/Services/ContentModelService.cs), and a literal in [WorkspacesDialog.cs:684](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs).
    - **Problem:** a mistyped name compiles and finds no panel.
    - **Improvement:** one `PanelNames` class beside the interface; needed by finding 90.
    - **Effort:** S.
    - **Risk of the change:** none; the values stay the same.

94. **The assistant's service blocks its caller for up to five seconds** — **Low**, kind: concurrency, interface.
    - **Where:** [XamlUiService.cs:87](../../iTerminal.Presentation.Xaml/Application/XamlUiService.cs) and `:97` (`GetAwaiter().GetResult()` on work queued for the UI thread).
    - **Problem:** called from the UI thread, the wait would hold the thread that has to answer and end in the time-out reply. The synchronous interface forces the wait. Principle: explicit contracts (thread rules).
    - **Improvement:** make both members asynchronous on `IUiService`: `Task<string> OpenShellAsync(...)` and `Task<IReadOnlyList<PaletteEntry>> CommandsOfferedAsync(...)`.
    - **Effort:** S.
    - **Risk of the change:** the AI tools that call them.
    - **Unverified:** the calling thread was not traced; the assistant's tools probably run on a background task.

100. **Starting a file search and keeping its results takes three calls that must follow each other** — **Low**, kind: interface, concurrency.
     - **Where:** [FileSearchService.cs:69](../../iTerminal.Application/Services/Search/FileSearchService.cs) (`StartAsync` returns only a task), used at [MainScreen.Searches.cs:81](../../iTerminal.Presentation.Xaml/Screens/MainScreen.Searches.cs) to `:83` (`StartAsync`, then `Latest!.Id`, then `Keep`) and [FindFilesModel.cs:161](../../iTerminal.Presentation.Xaml/Models/FindFilesModel.cs) and `:223`.
     - **Problem:** the caller has to guess that `Latest` is the run it started. A search started in between gives it another run, and `Keep` ignores an id that is not the latest without saying so. Seven older members of the interface repeat what `FileSearchRun` holds. Principle: explicit contracts, interface segregation.
     - **Improvement:** `FileSearchRun Start(FileSearchQuery query, bool keep = false);` with the task on the run. Move the two callers, then remove `Query`, `Hits`, `Progress`, `IsRunning`, `StatusMessage` and `Version` from the interface once their readers take a run.
     - **Effort:** S.
     - **Risk of the change:** the Find Files dialog and the `search://` panel; `FileSearchServiceTest`, `FindFilesModelTest` and `ContentModelSearchResultsTest` cover them.
     - **Unverified:** both callers run on the UI thread today, so the wrong run was not seen in practice.

**What works well**

- Presentation opens dialogs through `IDialogCommandFactory` and a kind, so the XAML project stays out of its build.
- `OpenDialogAsync` answers whether the dialog opened, so the assistant no longer claims success.
- The end-to-end suite replaces the services that reach the real machine.

**Research cross-reference**

The AI overview covers the assistant's tools.

**Suggested order**

81 and 80 are cheap safety. 99 before the reader messages are localized or more formats are indexed. 92 step 1, then 62 and 64 with finding 90. 100 when the search is next changed.

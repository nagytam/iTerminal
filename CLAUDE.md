# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Build entire solution
dotnet build iTerminal.slnx

# Run the online information widgets' unit tests (iTerminal.Presentation.Widgets.Test)
dotnet test iTerminal.Presentation.Widgets.Test/iTerminal.Presentation.Widgets.Test.csproj

# Run the XAML presentation's unit tests (iTerminal.Presentation.Xaml.Test)
dotnet test iTerminal.Presentation.Xaml.Test/iTerminal.Presentation.Xaml.Test.csproj

# Run the format readers' unit tests (iTerminal.Application.Formats.Test)
dotnet test iTerminal.Application.Formats.Test/iTerminal.Application.Formats.Test.csproj

# Run the architecture tests: the layer dependencies between the projects (ArchUnitNET)
dotnet test iTerminal.Architecture.Tests/iTerminal.Architecture.Tests.csproj

# Run all tests (all test projects)
dotnet test iTerminal.slnx

# Run a specific test project
dotnet test iTerminal.Core.Test/iTerminal.Core.Test.csproj
dotnet test iConsole.Test/iConsole.Test.csproj

# Run the end-to-end suite: the whole XAML app on a virtual terminal (sequential)
dotnet test iTerminal.Xaml.Test/iTerminal.Xaml.Test.csproj

# Run a single test by name filter
dotnet test iTerminal.Core.Test/iTerminal.Core.Test.csproj --filter "FullyQualifiedName~FilePanelRefreshTask"

# Run the app
dotnet run --project iTerminal/iTerminal.csproj

# Build the Windows installer (Windows only; publishes the app first, ~5 minutes)
dotnet build iTerminal.Installer/iTerminal.Installer.wixproj -c Release -p:Version=1.2.3

# Build the Linux packages: tar.gz, deb and rpm (on Windows or Linux; ~5 minutes per runtime)
dotnet build iTerminal.Packaging.Linux/iTerminal.Packaging.Linux.proj -p:Version=1.2.3
dotnet build iTerminal.Packaging.Linux/iTerminal.Packaging.Linux.proj -p:Version=1.2.3 -p:Runtimes="linux-x64;linux-arm64"
```

Targets `net11.0`, nullable enabled. The `.slnx` is the source of truth for the project set; `iConsole.Inputs.Posix.Test` is marked non-building there (it only compiles on Linux). `Tools/clean.cmd` wipes all `bin`/`obj`/`TestResults` folders.

Runtime state lives outside the repo: the SQLite database (settings, folder cache, music library index, document index, vault) is at `%APPDATA%/iTerminal/iTerminal.sqlite`, created on first run by `DatabaseInitializationHostedService`. The `DataDirectory` configuration key (`iTerminalApplicationBuilderExtension.DataDirectoryKey`) moves that folder — database, vault keys and playlists together; the end-to-end tests point it at a temporary folder so a run never touches the user's own.

`DatabaseInitializationHostedService` compares a hash of the EF model against the stamp in the `DatabaseMetadata` table and recreates the whole database when they differ — the app carries no migrations, so a model change means the cached tables are dropped. **That stamp must stay out of the `Settings` table.** `SettingsService` owns that table: it reads it whole at start-up and writes its cache back whole, so a stamp kept there is read into the cache before the initializer can replace it and written back over the new value afterwards. The check then fails on *every* run, and everything cached in the database — the music library index, the playing queue, the folder cache — is thrown away at every start-up, while the settings themselves survive in the cache and hide it. `SettingsService` treats any `__`-prefixed key as reserved for exactly this reason: it neither caches nor republishes one.

## Architecture

Layers, from the inside out: `iTerminal.Domain` (entities, rows and the rules that need no I/O) ← `iTerminal.Application` (use-case contracts and pure services) ← `iTerminal.Infrastructure` (EF Core and SQLite, protocol and OS adapters, third-party packages) and `iTerminal.Presentation` (models, controls, the dialog command contracts `DialogCommandKind` and `IDialogCommandFactory`, jobs; it never references Infrastructure) ← `iTerminal.Composition` (the DI registration, the only project that sees both Infrastructure and Presentation) ← `iTerminal` (the host). `iConsole` is the reusable framework under all of them. `iTerminal.Application.Formats` sits beside `iTerminal.Application`, referencing only `iConsole`, but the iConsole test projects also reference it, which inverts the rule that `iConsole` never depends on iTerminal. `iTerminal.Application.DevelopmentStudio.Copilot` (the Copilot chat component of the Development studio: the Copilot SDK adapter, chat sessions, approvals and the git worktrees per session; a pure component, the studio dialog shows it) ← `iTerminal.Presentation` and `iTerminal.Application.DevelopmentStudio.Workloads`, `iTerminal.Application.Games` (the board and card game engines) ← `iTerminal.Presentation`, `iTerminal.Security` (file-disguise detection, name analysis, the OpenPGP signature reader, and the signature verdict types with the gpg, Authenticode and certificate parsers; pure functions, referencing only `iConsole` for localized messages) ← `iTerminal.Domain` and `iTerminal.Application`, and `iTerminal.Presentation.Widgets` (the online information widgets: weather, stocks, currency, encyclopedia, translator, YouTube, online radio, map, the market terminal) ← `iTerminal.Infrastructure` and `iTerminal.Presentation`, `iTerminal` referencing it. `iTerminal.Presentation.Widgets.Xaml` holds their XAML pages and references `iTerminal.Presentation.Widgets` and `iTerminal.Presentation.Xaml`. `iTerminal.Presentation.Xaml` (the application's own XAML screens, dialogs, panels and their models, controls and commands, including the F3 format viewers in `Dialogs/FormatViewerDialog.cs`; each dialog is a class in `Dialogs/` with its `.xaml` page beside it) ← `iTerminal.Presentation`, which it references for the base classes and contracts; `iTerminal.Presentation` never references it. Presentation opens a dialog only through `IDialogCommandFactory` and a `DialogCommandKind`, so the XAML dialogs stay out of its build, and a command that Presentation must recognise carries a `[CommandKind]` attribute. `iTerminal.Application.DevelopmentStudio` (the Development studio: the Solution Explorer and Test Explorer for .NET, Python, PowerShell, Java and Rust, the SQL studio (SQL Server and SQLite, `iTerminal.Application.DevelopmentStudio.Workloads.Sql`), build, run, clean and test, and the Debug Adapter Protocol debugger) ← `iTerminal.Presentation`, `iTerminal` referencing it, registered by `AddDevelopmentStudio()` the way `AddWidgets()` registers the widgets. Its windows are in `iTerminal.Application.DevelopmentStudio.Xaml` (← `iTerminal.Application.DevelopmentStudio` and `iTerminal.Presentation.Xaml`). Its language code is in `iTerminal.Application.DevelopmentStudio.Workloads` (the shared model, the toolchain and workload contracts, the process runner, the DAP and LSP clients and the parsers) ← `iTerminal.Infrastructure` and `iTerminal.Presentation`, with one project per language (`iTerminal.Application.DevelopmentStudio.Workloads.DotNet`, `.Python`, `.Java`, `.PowerShell`, `.Rust`, `.Sql`) ← the shared project; the studio references all of them, and its tests share `iTerminal.Application.DevelopmentStudio.WorkloadTestBase` (the temporary-folder base class and the fakes) with the language test projects. `iTerminal.Presentation` never references `iTerminal.Presentation.Widgets`: Application exposes the contracts in `iTerminal.Application.Extensions` (`IToolsMenuContribution`, `IStatusBarHotKey`, `IMenuBarIndicator`, `IOpenableDialogContribution`, `ICommandAssemblyContribution`, `IBottomBarContribution` with `IBottomBar`, and `IStartupWarmUpContribution`), and `AddWidgets()` registers the widgets' implementations, called from `Program.cs` and the end-to-end host right after `AddiTerminal`. The widget strings stay in the `AppStrings` resources of `iTerminal.Application`. `iTerminal.Application.Media.Audio` (the audio decoders and output sinks) ← `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`, and `iTerminal.Application.Media.Speech` (the microphone recorders and Whisper, behind the AI bar's voice input) ← `iTerminal.Application` and `iTerminal.Infrastructure`, and `iTerminal.Application.Media.Video` (the video and picture decoders behind the F3 viewers, on `iTerminal.Application.Formats` for SkiaSharp and on `iTerminal.Application.Media.Audio` for the ffmpeg probe) ← `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`. `iTerminal.Application.Formats` holds the file-format models, contracts, readers, renderers and their third-party packages (SkiaSharp, Svg.Skia, PdfPig, OpenXml and the rest); `iConsole` keeps only the generic seams (`IFileToTextConverterService`, `IStructuredDocumentParser`), and a format's records, file types and interfaces live in `iTerminal.Application.Formats.<Folder>`; `AddFileFormats()` registers the implementations from `AddiTerminal`. The platform input plug-ins `iConsole.Inputs.Posix` and `iConsole.Inputs.Windows` also depend on `iConsole` and are selected at startup. Reusable primitives belong in `iConsole`; app behaviour belongs in the `iTerminal` layers: rules in `iTerminal.Domain`, use-case contracts and pure services in `iTerminal.Application`, adapters in `iTerminal.Infrastructure`, and UI in `iTerminal.Presentation`. `iTerminal.Composition` is the composition root, and `Program.cs` only starts the host: register new services and controls in `iConsoleApplicationBuilderExtension` / `iTerminalApplicationBuilderExtension`, or, for an online information widget, in `WidgetsApplicationBuilderExtension`, or, for the Development studio, in `DevelopmentStudioApplicationBuilderExtension`; not in `Program.cs`.

The detailed write-ups are in `Documentation/architecture/`. Read the relevant one before changing a subsystem:

| Area | Summary | Detail |
| --- | --- | --- |
| Software architecture: layers, projects, namespaces, composition and persistence | The four layers and the composition root, the project and namespace conventions, the rules that keep the layers apart. | [software-architecture.md](Documentation/architecture/software-architecture.md) |
| `iConsole` UI framework: controls, `Command`, `Job`, `TaskManager`, services, diagnostics | `Window` is the base for panels; commands are dispatched by the key router; jobs are `IJob` singletons on the `Desktop` lifecycle; one-shot async work goes to `TaskManager` (priorities `Rendering > Input > Background`). | [ui-framework.md](Documentation/architecture/ui-framework.md) |
| Notifications and toasts | `INotificationService.Notify` from any thread; `NotificationJob` advances the clock; `ToastHost` draws. | [ui-framework.md](Documentation/architecture/ui-framework.md) |
| Rendering pipeline | `ControlRendererJob` → `BufferLayer`s → `Buffer.Merge()` → `ConsoleBufferRendererJob` diffs and writes. `ITERMINAL_RENDER_DUMPS=1` dumps frames for visual bugs. | [ui-framework.md](Documentation/architecture/ui-framework.md) |
| Lending the terminal (Ctrl+O) | `ConsoleOwnership` hands the whole terminal to a child shell; Ctrl+C, Ctrl+\ and Ctrl+Z go to the child. | [ui-framework.md](Documentation/architecture/ui-framework.md) |
| Key handling and hot keys | Global hot keys are almost always function keys; see the key rules below. | [key-patterns.md](Documentation/architecture/key-patterns.md) |
| Panels, content models, drives and URL schemes | `ContentModelService` owns the two panels; the URL scheme picks the content model. Tool-backed drives (docker, git, search, preview), archives, WebDAV, MTP, FTP, cloud, recycle bin, AI bar and the Application services. | [panels-and-drives.md](Documentation/architecture/panels-and-drives.md) |
| File operations | Marking, command line, file associations, links, checksums and properties, wipe and signing, file encryption (Ctrl+Shift+E: AES-256-GCM, PBKDF2, `.enc`), file clipboard, drive actions, sorting, folder/file comparison, compress, extract, command palette, user menu. | [file-operations.md](Documentation/architecture/file-operations.md) |
| Media and documents | Audio decoders, sinks and `MusicPlayerService`; the music drives and F3 music viewer; code pages; document index and extractors. | [media-and-documents.md](Documentation/architecture/media-and-documents.md) |
| Dialogs | Git client, folder selector, remote connection manager (Alt+F2), translator (Ctrl+Shift+F4), currency converter (Ctrl+Shift+F5), BitTorrent manager (Ctrl+Shift+F1), contact manager (Ctrl+Shift+K), environment variables editor (Ctrl+Shift+H), encyclopedia (Ctrl+Shift+W), print dialog (Ctrl+P), performance benchmark (Ctrl+Shift+B), workspace manager (Ctrl+Shift+F2), one dialog per game (Tools menu), and the F3 format viewers, which live in `iTerminal.Presentation.Xaml/Dialogs/` (`FormatViewerDialog`). | [dialogs.md](Documentation/architecture/dialogs.md) |
| Localization and the language selector | `ILocalizer` (iConsole) resolves keys from `.resx` files (neutral English + de, fr, es, it, hu), falls back to English, and the choice is the `Language` setting. `LanguageDialog` (Ctrl+Shift+F3) changes it at run time; menus and the footer re-read on `LanguageChanged`. A new string needs a key in all six files, inserted at its sorted position (every `<data>` entry is sorted by key, ordinal) and never appended, so PRs do not conflict on the end of the file. | [ui-framework.md](Documentation/architecture/ui-framework.md), [dialogs.md](Documentation/architecture/dialogs.md) |
| YubiKey | Challenge-response in slot 2 through `ykman` (never the USB device): the file encryption's second factor, sealing the password store under a key, OATH codes. | [yubikey.md](Documentation/architecture/yubikey.md) |
| Runtime dependencies | Chrome or Chromium (quote indicator), Ollama, git and the Whisper speech model (voice input in the AI bar, Alt+F1) are downloaded or installed on demand, not shipped. | [runtime-dependencies.md](Documentation/architecture/runtime-dependencies.md) |
| Packaging | Windows MSI (WiX) and Linux tar.gz / deb / rpm. | [build-and-packaging.md](Documentation/architecture/build-and-packaging.md) |

## Rules that are easy to break

**Threading and the 200 ms budget**
- Key handlers and `Draw` must return within ~200 ms. Never run processes, HTTP or other blocking I/O there or on a render thread; use the async `I*Service` on a background task and write the result back when it lands.
- Guard every background write into a content model with the stale-result check (`IsCurrentUrl()`). Listings land through `ReplaceEntriesAndRestoreFocus`, and bulk entry swaps use `Entries.ReplaceAll`.
- Dispatch commands through `Command.RunAsync`, not `ExecuteAsync`.
- A job must not block its own thread on a call that cannot be cancelled: shutdown gives jobs five seconds.
- Don't mutate the control tree from a worker thread. Post a notification or poll state from `OnIdle` instead.

**Rendering**
- A control paints its whole rectangle every time it draws, because layers are never cleared between frames. Pad lines to `ViewSize.Width` and use `EmptyText` for empty lists.
- Attach and remove children with `AddControl` / `RemoveControl` and set `IsVisible` through the property, so `TreeVersion` moves and the screen repaints from scratch. Don't touch `Controls` directly.
- Overlays attach to the root, last. A modal popup must be removed from the tree, not hidden, or it keeps grabbing the keyboard.
- `ShowAsync` makes every child visible. A control that is hidden on creation must re-hide its children there and track its own "is it up" flag instead of reading `IsVisible`.
- Take `Buffer.SyncLock` around any resize or merge.

**Terminal ownership**
- A new loop that reads from or writes to the real terminal must bracket each pass with `ConsoleOwnership.TryBeginUse` / `EndUse` and skip the pass when refused. Every console driver is an `IConsoleHandoverParticipant`, so it can restore its state when the shell returns.

**Keys and input**
- `new Key(consoleKey, shift, alt, control)`. The `alt` argument comes before `control`.
- No Alt+letter global hot keys: the focused file panel uses Alt+printable for type-to-search. Ctrl+M is ASCII CR, the same as Enter on a TTY, and terminal hosts often reserve it.
- An input control acts only when it has focus and is enabled. Keys the focused control declines are offered to every control.
- `Dialog` claims Esc before its children. A floating sub-state (a suggestion list) implements `ITransientOverlayHost` so Esc closes one layer at a time.
- Ctrl+Alt together means AltGr, so it is typing, not a chord (`ConsoleKeyHelper.IsTypingKey`).
- Test a new hot key in the real app (the end-to-end suite, or `ConsoleAppDriver`), not against a stand-in control. `ITERMINAL_KEY_TRACE=1` logs every key received.

**Panels and file operations**
- A command that only applies to one drive gates on `GetFocusedModel()` being reference-equal to its own model, not on the model's type.
- Inside a dialog `GetFocusedModel()` is null. Use `GetLastContentModel()`, or `GetFocusedModel() ?? GetLastContentModel()` for a command that can also run from a menu.
- File operations act on `FocusedEntry.ActionableUrl(s)`. They never act on the `..` row, and never on a container row.
- Build child paths with `UrlPath.Child`. String concatenation turns `memdrive://` into `memdrive:`.
- A new URL scheme needs all of: the constant in `Container`, a branch in `Url`, a `ContainerType` case in `ContentModelService.AddContentModel`, a DI registration, `FolderUrlValidationModel.SupportedSchemes`, and (if users should pick it) the Places page. Add to `FileSystemResolver` if it is served by a shared file-system service.
- Destructive actions ask first with a y/n in the footer. Delete dialogs default to *Move to Recycle Bin* only where one exists.

**Persistence and secrets**
- Keys starting with `__` are reserved for internal use. The schema stamp must never be stored in `Settings`, or every start-up recreates the database (there are no migrations; a model change drops the cached tables).
- `ISettingsService` has no change notification. Jobs that react to a setting poll it.
- Credentials come from the vault or the password manager, never from a URL.

**Tests must not touch the real machine**
- The end-to-end suite (`iTerminal.Xaml.Test`) replaces anything that would reach outside the sandbox with `SandboxServices` (launcher, recycle bin, Trash, drive actions, clipboard, network, docker, MTP, dependencies). A new service that acts on the real machine needs a sandbox replacement before any test can go through the app.

## Testing

Detailed conventions, including the end-to-end suite and `ConsoleAppDriver` automation, are in [Documentation/architecture/testing.md](Documentation/architecture/testing.md). The essentials:
- MSTest with Moq. Test folders mirror source folders.
- Assert on what a control drew with `ScreenBuffer`, not `MockBuffer`, and draw twice to catch stale text.
- `iTerminal.Xaml.Test` is sequential (`[DoNotParallelize]`) and boots the real app on a virtual terminal.
- `Generated/InstantiateAllTypesTest` (in `iTerminal.Application.DevelopmentStudio.Test`) requires every public type to have a constructor the container can resolve.
- Performance budgets: key handler < 200 ms, content load < 3 000 ms. Assert on `PhaseDurations`, not wall-clock polling.

## Workflow for incremental improvements

Each improvement goes through `/incremental-improvement` (`.claude/skills/incremental-improvement/SKILL.md`): one branch cut from `main`, one PR, four phases (plan, implement, test, integrate into main). Each phase ends in a review gate that must pass before the next phase starts. Merging into `main` waits for the user's approval.

One more project skill: `/fix-main` (`.claude/skills/fix-main/SKILL.md`) repairs a failing "Build and test" or "Release builds" pipeline on `main` through a branch and PR. Seven research agents in `.claude/agents/` each maintain a document in `Documentation/research/`: `researcher-console-features` (other console UI libraries, `console-features-overview.md`), `researcher-security-features` (security features and tools, `security-features-overview.md`), `researcher-ai-features` (AI features and protocols, `ai-features-overview.md`), `researcher-dev-features` (Visual Studio, VS Code and Eclipse compared with the Development studio, `dev-features-overview.md`), `researcher-network-features` (network protocols and tools, `network-features-overview.md`), `researcher-legal` (licences, third-party terms, privacy and regulation, `legal-compliance-overview.md`) and `researcher-home-automation` (smart home hubs, protocols and devices, `home-automation-overview.md`). The `planner` agent reads those documents and the source, and ranks new and revised features in `Documentation/plans/feature-proposals.md`. The `researcher-design` agent surveys how terminal file managers and design guidelines handle layout and usability, and reviews iConsole controls and iTerminal dialogs and panels for usability and performance, reading those research documents as input; it writes `Documentation/research/design-features-overview.md`. The `profiler` agent measures the unit tests (and, on request, the end-to-end suite) and the running application, and writes the hot spots and ranked improvement opportunities to `Documentation/research/profiling-overview.md`. `architect` writes `Documentation/research/architecture-overview.md` (including duplicated code and refactoring opportunities), `qa` writes `Documentation/QA/qa-overview.md`, and `promoter` writes `Documentation/Promotion/` and `Documentation/research/promotion-overview.md`. `fixer` fixes red "Build and test" runs on `main` on a branch with a pull request (`/fix-main` is the gated version). `integrator` lands green pull requests when the user starts it for that. `janitor` deletes local and remote branches and worktrees already merged into `main`. The `supervisor` agent audits all the agent definitions against the commit history, the GitHub Actions results and the model changes (data model and agent models), and writes suggested agent revisions and new agents to `Documentation/agents/supervisor-review.md`; it never edits the agents itself.

`.claude/skills` also vendors the C#-relevant subset of the .NET team's [skills](https://github.com/dotnet/skills): C# language, MSBuild, NuGet, testing, diagnostics and .NET 11. `csharp-expert` is the routing entry point, and `.claude/skills/NOTICE.md` records the source commit, license and local changes.

## Further reference

- [Documentation/architecture/key-patterns.md](Documentation/architecture/key-patterns.md): the full list of UI, navigation and state patterns (why a rule exists, with the bug it fixed).
- [Documentation/mc-parity.md](Documentation/mc-parity.md): feature comparison with mc, Total Commander, Far, Double Commander, Directory Opus and Explorer, with a prioritized gap list.

## Code style

Follows the root `.editorconfig` and `.github/copilot-instructions.md`:

- 4 spaces, CRLF, braces on new lines, accessibility modifiers on non-interface members.
- Prefer explicit types over `var` unless the type is obvious from the right-hand side.
- File-scoped namespaces; primary constructors for small command/service classes; top-level statements in `Program.cs`.
- Constructor injection over ad-hoc construction; keep reusable primitives in `iConsole` and app behavior in the `iTerminal` layers (see the dependency chain above).
- Logging in the `iTerminal` layers goes through `Serilog.ILogger`.
- Async-first: don't convert an existing async flow to a blocking call.

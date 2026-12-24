# Software architecture

This is the overview of how iTerminal is organised: its layers, its projects, the namespaces inside them, how the app is composed at start-up, and the rules that keep the layers apart. The subsystem write-ups linked from the end of this page go into the detail.

## Layers

iTerminal is split into four layers and a composition root. Dependencies point inwards only.

```
iTerminal                    host: Program.cs, starts the app
  └─ iTerminal.Composition   DI registration; the only project that sees Infrastructure and Presentation
       ├─ iTerminal.Presentation     UI: controls, dialog command contracts, commands, jobs, models, tasks
       └─ iTerminal.Infrastructure   adapters: EF Core/SQLite, protocols, OS and third-party code
            │
       iTerminal.Application         use-case contracts and pure services
            │
       iTerminal.Domain              entities, rows and rules that need no I/O
```

The framework libraries sit beneath all of them and know nothing about iTerminal:

- `iConsole`: the terminal UI framework (controls, commands, jobs, rendering, key routing, services).
- `iTerminal.Application.Formats`: file-format models, readers and renderers, with their third-party packages (SkiaSharp, PdfPig, OpenXml, …). It is named for the application layer but references only `iConsole`.
- `iTerminal.Application.Media.Audio`, `iTerminal.Application.Media.Speech`: decoders, recorders and output sinks.
- `iTerminal.Application.Media.Video`: the video and picture decoders behind the F3 viewers. It sits in the application layer beside `iTerminal.Application.Formats`, which it references for the format packages (SkiaSharp, Svg.Skia) only.
- `iConsole.Inputs.Posix`, `iConsole.Inputs.Windows`: the platform keyboard and mouse input, selected at start-up.

## Projects

| Project | Role | Namespace root | Depends on |
| --- | --- | --- | --- |
| `iTerminal.Domain` | Entities, row types, rules that need no I/O | `iTerminal.Domain.*` | iConsole, iTerminal.Security |
| `iTerminal.Application` | Use-case contracts (`I*Service`), pure services, extension contracts | `iTerminal.Application.*` | Domain, iConsole, Media.*, Security |
| `iTerminal.Infrastructure` | EF Core and SQLite, protocol and OS adapters, third-party packages | `iTerminal.Infrastructure.*` | Application, Domain, iConsole, Formats, Media.* |
| `iTerminal.Presentation` | Controls, dialog command contracts, commands, jobs, models, tasks | `iTerminal.Presentation.*` | Application, Domain, iConsole, Formats, Media.Audio, Media.Video, Security, Application.Games |
| `iTerminal.Composition` | DI registration (`iTerminalApplicationBuilderExtension`) | `iTerminal.Composition` | Application, Domain, Infrastructure, Presentation, iConsole.* |
| `iTerminal` | Host (`Program.cs`) | `iTerminal` | Composition, Presentation.Xaml, Presentation.Widgets.Xaml, DevelopmentStudio.Xaml, iConsole.Inputs.* |

Feature modules sit beside the layers and register themselves through their own extension methods:

| Project | Role | Depends on |
| --- | --- | --- |
| `iTerminal.Presentation.Xaml` | The application's own XAML screens, dialogs and panels (each dialog a class in `Dialogs/` with its `.xaml` page beside it), their models, controls and commands, and the F3 format viewers (`Dialogs/FormatViewerDialog.cs`). Presentation never references it; it references Presentation for the base classes and contracts | iConsole, iConsole.Xaml, iTerminal.Application, iTerminal.Presentation |
| `iTerminal.Presentation.Widgets.Xaml` | The XAML pages of the online information widgets | iTerminal.Presentation.Widgets, iTerminal.Presentation.Xaml |
| `iTerminal.Application.DevelopmentStudio.Xaml` | The XAML windows of the Development studio (studio, debug, errors, NuGet, SDK, Copilot and worktree pages) | iTerminal.Application.DevelopmentStudio, iTerminal.Presentation.Xaml |
| `iTerminal.Presentation.Widgets` | Online information widgets: weather, stocks, currency, encyclopedia, translator, YouTube, radio, map, market terminal | Infrastructure, Presentation |
| `iTerminal.Application.DevelopmentStudio` | Development studio: Solution and Test Explorer, build, run, test, debugger | Presentation, the Workloads and Copilot projects |
| `iTerminal.Application.DevelopmentStudio.Workloads` (+ `.DotNet`, `.Python`, `.Java`, `.PowerShell`, `.Rust`, `.Sql`) | Shared model, toolchain contracts, process runner, DAP and LSP clients; one project per language | Presentation (and Application through it) |
| `iTerminal.Application.DevelopmentStudio.Copilot` | Copilot chat: SDK adapter, sessions, approvals, git worktrees per session | Presentation, Workloads |
| `iTerminal.Application.Games` | Board and card game engines | iConsole |
| `iTerminal.Security` | File-disguise detection, name analysis, OpenPGP and signature verdicts | iConsole |

Test projects mirror the source projects, and the end-to-end suite `iTerminal.Xaml.Test` boots the whole app on a virtual terminal (see [testing.md](testing.md)).

## Namespaces

- The namespace root is the project name, and folders below it become namespace segments: `iTerminal.Application.Services.Music` lives in `iTerminal.Application/Services/Music/`.
- Folder names are kept as the namespace segments, so a type can be found from its name alone.
- `Services` holds the service contracts and their pure implementations in Application, and the adapters in Infrastructure under the same segment.
- `Extensions` (Application) holds the contracts that feature projects implement to plug into the UI: `IToolsMenuContribution`, `IStatusBarHotKey`, `IMenuBarIndicator`, `IOpenableDialogContribution`, `ICommandAssemblyContribution`, `IBottomBarContribution`, `IStartupWarmUpContribution`.
- `Hosting` holds start-up values (`ApplicationInfo` in Application, `DatabaseLocation` in Infrastructure, `DataDirectory` in Presentation).
- Localized strings are in `iTerminal.Application/Localization/Resources/AppStrings*.resx`, and the lookups use the Application assembly.
- Entity namespaces (`iTerminal.Domain.Data`) are part of the database model. Renaming one changes the EF model hash and recreates the database at the next start (see *Persistence* below).

## Composition and start-up

`iTerminal/Program.cs` is the host. It parses the launch options, creates the builder, and registers the layers in order:

1. `AddDefaultConsoleDriver()` and `AddiConsoleCore()` register the terminal and the `iConsole` framework.
2. `AddPosixTerminalInput()` (Linux and macOS) or `AddInputWindowsAsync()` (Windows) register the platform input.
3. `AddiTerminal()` (in `iTerminal.Composition`) registers Application, Infrastructure and Presentation services, the jobs and the database.
4. `AddWidgets()` and `AddDevelopmentStudio()` register the feature modules, and `AddXamlWidgets()`, `AddXamlDevelopmentStudio()`, `AddXamlTools()` and `AddXamlDialogs()` register the XAML pages, the XAML tools and the dialog commands.

Registration happens only in the extension methods, not in `Program.cs`. Presentation reaches Infrastructure only through the Application interfaces that Composition wires up. The `AddWidgets()` call also appears in the end-to-end host, so both start the app the same way.

## Runtime structure

- **UI.** Everything on screen is an `iConsole` control. The main window is a `Desktop` lifecycle with `IJob` singletons running in the background (rendering, input, notifications, folder index, runtime dependencies).
- **Work off the UI thread.** One-shot async work goes to `TaskManager` with the priorities `Rendering > Input > Background`. Key handlers and `Draw` must return within about 200 ms.
- **Panels.** `ContentModelService` (Presentation) owns the two file panels. A URL scheme picks the content model (`file://`, `docker://`, `archive://`, `music://`, …), and each content model is backed by an Application service, with the adapter in Infrastructure.
- **Commands.** Key bindings dispatch `Command` objects through the key router. The key map (`keymap.json`) binds them by name, from the assemblies it scans: iConsole, Application, the Presentation assembly and any `ICommandAssemblyContribution`.

## Persistence

- One SQLite database (`iTerminal.sqlite`) holds the settings, the folder and document indexes, the music library, the playing queue, the folder caches and the vault metadata. `iTerminalDbContext` is in Infrastructure.
- Presentation never uses the DbContext. It uses `IFolderIndexCache`, `IFolderContentsCache`, and the other Application interfaces.
- The app has no migrations. `DatabaseInitializationHostedService` compares a hash of the EF model with a stamp in `DatabaseMetadata`, and recreates the cached tables when they differ. The stamp is kept out of the `Settings` table, and `__`-prefixed keys are reserved for that reason.
- The data folder is `%APPDATA%/iTerminal` (or `~/.config/iTerminal`). The configuration key `DataDirectory` moves it; the tests point it at a temporary folder.

## Rules that keep the layers apart

- Domain references only iConsole and the Security rules. It never references Application or above.
- Application never references Infrastructure or Presentation. Its contracts are the seams that the other layers implement or consume.
- Infrastructure references Application and Domain, and never Presentation.
- Presentation references Application and Domain, and never Infrastructure. This was enforced in the layer split; the project file and the source both show no reference.
- Only Composition references both Infrastructure and Presentation.
- Reusable primitives belong in `iConsole*`. App behaviour belongs in the `iTerminal` layers.
- Logging in the `iTerminal` layers uses `Serilog.ILogger`.
- Tests may reach any project, but production code may not depend on test code.
- The layer rules above are enforced by `iTerminal.Architecture.Tests` (ArchUnitNET). `ArchitectureDefinition.cs` classifies each project into a layer and lists the layers it may depend on. `LayerDependencyTests` checks the code (type dependencies) against that table, one case per layer. `ProjectStructureTests` checks the declared structure: every production project in `iTerminal.slnx` must be classified (or listed in `Unlayered` with a reason), every table entry must be a solution project, and each project file's `ProjectReference`s must follow the table. A project reference that the code does not use still couples the build, so the type rules alone are not enough. A new project must be added to the table.
- Widgets may reach Infrastructure, and Widgets may not reach the Dialogs project. The shared dialog base `SplitPaneDialog` lives in `iTerminal.Presentation/Controls`, which is why no Widgets dialog needs Dialogs.
- Workloads does not reach Infrastructure. The breakpoints are stored through `IBreakpointRepository` (Application), implemented by `DevelopmentBreakpointRepository` (Infrastructure) and registered in Composition.

## Testing seams

- Each layer has a unit test project: `iConsole.Test`, `iTerminal.Presentation.Xaml.Test` (the XAML presentation), `iTerminal.Core.Test` (Presentation and Application tests live there for now), `iTerminal.Test.Support` (the helpers and fakes that both test projects share, such as `UiTestHelper`, `LenientDialogCommands` and the folder selector harness; it is not a test project), `iTerminal.Presentation.Widgets.Test`, `iTerminal.Application.DevelopmentStudio.Test`, `iTerminal.Application.Games.Test`, `iTerminal.Security.Test`.
- The end-to-end suite replaces anything that would reach outside the sandbox with `SandboxServices` (launchers, recycle bin, network, Docker, MTP, dependencies), so a run never touches the user's machine.

## Known debt

- `iTerminal.Presentation.Widgets` references `iTerminal.Infrastructure` directly (for its HTTP and OS adapters). It used it through Presentation before the split. The table in `ArchitectureDefinition.cs` allows it, and that is the only such exception.
- `iTerminal.Core.Test` keeps its name from before the split.
- `ContentModelService` throws when a music, Docker or archive service is not supplied. Production always supplies them through the container.

## Where to read next

| Part | Covers |
| --- | --- |
| [ui-framework.md](ui-framework.md) | `iConsole` controls, commands, jobs, rendering, notifications |
| [key-patterns.md](key-patterns.md) | Key handling and hot keys |
| [panels-and-drives.md](panels-and-drives.md) | Content models, URL schemes, drives |
| [file-operations.md](file-operations.md) | Marking, copy and move, compare, encryption |
| [media-and-documents.md](media-and-documents.md) | Audio, music library, document index |
| [dialogs.md](dialogs.md) | Dialogs and their hot keys |
| [runtime-dependencies.md](runtime-dependencies.md) | Playwright, Ollama, git, Whisper, installed on demand |
| [build-and-packaging.md](build-and-packaging.md) | Windows MSI, Linux tar.gz, deb and rpm |
| [testing.md](testing.md) | Unit tests, the end-to-end suite and `ConsoleAppDriver` |

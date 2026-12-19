# Dialog parity inventory

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

Every dialog that the original and the XAML app open from the same key, both at 140 by 40, compared by its frame on screen. Frame match is the share of matching frame lines after timestamps are removed: 1.00 is identical. "no frame" means the dump did not show the dialog (it needs a selected file or folder, or it did not open). Regenerate with a temporary harness; the harness is not kept in the repo.

| Key | Original dialog | XAML dialog | Frame match | Status |
|---|---|---|---|---|
| Shift+F11 | SortDialogCommand | SortDialog | 1.00 | matches (re-verified: box and footer) |
| F8 | DeleteDialogCommand | DeleteDialog | — | matches the box and footer; the recycle bin label is localised, and the test host has no recycle bin |
| Ctrl+Shift+F10 | SystemSettingsDialogCommand | SystemSettingsDialog | 0.72 | matches: text and cell colours of the box (30 of 30 rows); the pointed row is the original's yellow pointer |
| Alt+F8 | PackageManagerDialogCommand | PackagesDialog | — | matches the box text and cell colours; the footer key bar differs |
| Alt+F9 | DiskManagerDialogCommand | DiskManagerDialog | — | box labels, columns and key bar match; the drive rows differ because the test host has 2 drives, not 9 (data) |
| Ctrl+Shift+F6 | DuplicateFinderDialogCommand | DuplicatesDialog | — | matches the box apart from the seeded folder path (data) |
| Ctrl+Shift+B | PerformanceBenchmarkDialogCommand | BenchmarkDialog | — | matches (re-verified: box and footer) |
| Ctrl+L | CreateLinkDialogCommand | CreateLinkDialog | — | matches the box; the paths and suggested name differ (data) |
| Ctrl+Shift+K | ContactManagerDialogCommand | ContactsDialog | 1.00 | matches (re-verified: box and footer) |
| Ctrl+Shift+L | EditLinkDialogCommand | EditLinkDialog | — | matches the kind line, check boxes and key bar; the error text wraps over three rows at the dialog width (the original wraps narrower, so this is at least as readable) |
| Alt+F12 | ProcessManagerDialogCommand | ProcessesDialog | — | matches the structure; the live process list differs (data) |
| Shift+F2 | CompareFoldersDialogCommand | CompareDialog | — | matches the box apart from the folder paths (data) |
| Shift+F7 | CreateFolderDialogCommand | NewFolderDialog | 1.00 | matches (re-verified: box and footer) |
| F6 | RenameDialogCommand | RenameDialog | — | matches the box and footer; the name differs (data) |
| Ctrl+Alt+Shift+F1 | AboutDialogCommand | AboutDialog | 1.00 | matches (re-verified: box and footer) |
| Ctrl+F2 | AiModelDialogCommand | AiModelsDialog | — | layout matches; the model and server data and the status text differ (data) |
| F2 | TerminalDialogCommand | TerminalDialog | — | output, error and environment pages match in the box rows; the 4-Command page keeps its run list above a text viewer of the details (the original has only the details) |
| Tools > Office > Watch (no key in the original) | WatchDialogCommand | WatchDialog | — | matches on all four tabs at 140×40 (World clock, Alarm, Stopwatch, Timers) |
| Ctrl+Shift+F8 | SecureWipeDialogCommand | WipeDialog | — | the method is picked with 1/3/7 and the arrows; the armed warning has the original's three lines; the byte count is measured on a worker |
| Ctrl+S | WebBrowserDialogCommand | BrowserDialog | — | matches (re-verified: whole screen) |
| Alt+Shift+F3 | HashManifestDialogCommand | ManifestDialog | — | matches the rows, their colours, the counts sentence and the status colour; the cursor row keeps its status colour |
| Ctrl+F4 | OpenWithDialogCommand | OpenWithDialog | — | matches the box; the file name differs (data); the footer shows the dialog keys while the list has focus |
| Ctrl+Shift+F12 | DiskUsageDialogCommand | DiskUsageDialog | — | matches the box apart from the file names and their sort order (data) |
| Ctrl+Shift+E | FileEncryptionDialogCommand | EncryptionDialog | — | matches the box and mode line; the file name differs (data) |
| Alt+F2 | RemoteConnectionManagerDialogCommand | ConnectionsDialog | 1.00 | matches (re-verified: box and footer) |
| Ctrl+G | GitClientDialogCommand | GitDialog | — | lists, stash rows, column split, commit and file detail headings match; the Diff pane footer and ? help match; the branch detail matches (its 'Branch' heading, upstream line and keys; covered by the upstream-none test) |
| Shift+F1 | CommandPaletteDialogCommand | CommandPaletteDialog | — | differs: 10 of 26 box rows; XAML has the 155-command superset (original shows 145 here) |
| Ctrl+W | MailDialogCommand | MailDialog | 1.00 | matches (re-verified: box and footer) |
| Ctrl+Shift+F1 | TorrentManagerDialogCommand | TorrentsDialog | 0.70 | matches 24 of 24 box rows; the totals line is hidden as in the original |
| Ctrl+F12 | PropertiesDialogCommand | PropertiesDialog | — | matches the box apart from the seeded name, location and permissions (data) |
| Ctrl+Shift+F7 | SignatureDialogCommand | SignatureDialog | — | matches 17 of 18 box rows (only the seeded file name differs); the status row is drawn as the original's; the status text is plain, not coloured |
| Ctrl+Shift+H | EnvironmentVariablesDialogCommand | EnvironmentDialog | 1.00 | matches (re-verified: box and footer) |
| Shift+F10 | UserMenuDialogCommand | UserMenuDialog | — | matches (re-verified: box and footer) |
| Shift+F8 | SettingsDialogCommand | SettingsDialog | 1.00 | matches (re-verified: box and bottom line) |
| Shift+F4 | CreateFileDialogCommand | NewFileDialog | 1.00 | matches (re-verified: box and footer) |
| Ctrl+Y | ToDoListDialogCommand | ToDoDialog | 1.00 | matches (re-verified; one original artefact not reproduced) |
| Ctrl+F10 | DiffFilesDialogCommand | FileDiffDialog | — | heading divider and address columns match; the blank rows below the content differ (the original draws the column divider on every row) |
| Alt+F3 | DocumentManagerDialogCommand | DocumentsDialog | — | layout matches; the seeded documents and preview differ (data) |
| Ctrl+Shift+X | PasswordManagerDialogCommand | PasswordsDialog | 0.75 | matches row for row in the empty and the two-entry state; the data differs |
| Ctrl+Shift+I | ScannerDialogCommand | ScannerDialog | 0.97 | matches; the save path width differs (data) |
| Ctrl+Shift+G | GitSyncCommand | GitSyncDialog | — | matches the ported rows, texts and keys; the repository path width differs (data) |
| Shift+F12 | ChecksumDialogCommand | ChecksumDialog | — | matches the rows; file name and byte count differ (data) |
| Ctrl+F5 | NetworkManagerDialogCommand | NetworkDialog | — | matches the box apart from the interface data; the byte units use the same formatter in both apps |
| F7 | FindFilesDialogCommand | SearchDialog | 0.97 | matches the box; the panel names and path are data |
| Ctrl+D | CalendarDialogCommand | CalendarDialog | 1.00 | matches (re-verified: box and footer) |
| Ctrl+Shift+F11 | MountDiskImageDialogCommand | DiskImageDialog | — | matches 11 of 11 box rows and their cell colours |
| Alt+F5 | CompressDialogCommand | CompressDialog | — | matches (the archive path is data) |
| Ctrl+F11 | SystemInfoDialogCommand | SystemInfoDialog | — | matches the layout; the sampled values differ (the sampler is a fake here) |
| Ctrl+Shift+F2 | WorkspaceManagerDialogCommand | WorkspacesDialog | 1.00 | matches (re-verified: box and footer) |
| F9 | TaskManagerDialogCommand | TaskManagerDialog | 1.00 | matches the box; the footer title shows the count, the original does not |
| Shift+F5 | ExtractDialogCommand | ExtractDialog | — | matches (the folder paths are shown as file:// URLs, as in the original) |
| Ctrl+P | PrintDialogCommand | PrintDialog | — | matches the layout and the queue table; the original's own Draw hides its table rows, so the XAML shows more; data differs |
| Ctrl+Shift+J | BluetoothDeviceManagerDialogCommand | BluetoothDialog | 1.00 | matches (re-verified: box and footer) |
| Alt+F6 | ThemeManagerDialogCommand | ThemeDialog | 1.00 | matches (re-verified: box and footer) |
| Alt+Shift+F9 | VirtualMachineManagerDialogCommand | VirtualMachinesDialog | — | matches (re-verified: box and footer) |
| Ctrl+Shift+F3 | LanguageDialogCommand | LanguageDialog | 1.00 | matches (re-verified: box and footer) |
| Alt+Shift+F8 | NetworkBrowserDialogCommand | NetworkBrowserDialog | — | matches the box; the footer hints match |
| Subtract | MarkByPatternDialogCommand | MarkPatternDialog | 1.00 | matches (re-verified: box and footer) |
| F4 | EditTextFileDialogCommand | EditorDialog | — | key hints and the status row match; only seeded data differs |

## Original dialogs with no XAML command on the same key

- Shift+F6: MoveDialogCommand
- F5: CopyDialogCommand
- Ctrl+A: CalculatorDialogCommand
- Alt+Shift+F5: UnitConverterDialogCommand

## Original dialogs reached only from menus (no key)

Found so far: 15 original dialog commands in `iTerminal.Presentation.Dialogs/Commands` define no key: AI manager, Copy, Labels, File transfer, Find large files, Find old files, Label filter, Move, Multi-rename, Network tools, Plugin manager, Software updates, Streams, Strip metadata, User groups. The earlier count of 27 is not yet matched to a list; the rest may be in other folders. Copy and Move act on files as well as opening a dialog.

Compared so far, reached from Tools > Network > Network tools (the original's submenu row is found by its screen position, since its label is padded): **Network tools matches**; the text of the dialog is the same in both apps (similarity 0.89 over the dialog rows, the difference is the panel behind it and the clock). Compared, from the Tools menu (System and Network submenus, opened in a fresh app for each):

- **File transfer** (Tools > Network): the same title and "Selected: 0"; the difference is the panel behind the dialog.
- **Plugin manager…** (Tools > System): the same message; the dialog is 76 columns wide in both apps; the wrap differs only because the temporary data path has a different length in each test run.
- **Software updates** (Tools > System): the layout matches; the text is fixture data (the XAML fake update service reports two updates, the original reports APT as up to date).
- **User and group manager** (Tools > System): the same title and header; the difference is the panel behind it.

- **Streams and Attributes** (File menu, with a file selected; the cursor on `..` does nothing in either app): both open a dialog titled "Streams and attributes" with the file's streams below. The original's title carries a "— Streams" tab label, and the XAML dialog says "Streams of notes.txt" in its body. The panels behind differ because the seeds differ, so no similarity figure is given.

- **Find Large Files and Find Old Files** (File menu, with a file selected): both apps open the same "Find Files" dialog with a preset (Larger MB 100, or Older days 365). The title, the fields and the results area match. The XAML dialog adds a "Regular expression" checkbox on the Containing row, which the original does not show; that is an extra option, kept.

- **Multi-rename** (Edit menu, with a file selected): both apps show the same fields (Pattern, Find, Replace), the same preview line ("0 to rename, 1 not renamed") and the same row. The panels behind differ because the seeds differ. Matches.

- **Colour Labels and Tags** (Edit menu, file selected): **fixed.** The dialog now has Apply and Cancel buttons and the line "Blank tags remove them. Tags are separated by commas." Its height is 10 rows. Checked on screen.
- **Filter by Label** (Edit menu): **fixed.** The dialog has Apply and Cancel buttons and the original's wording, "Folders stay listed, so the panel can still be walked." Checked on screen.
- **Strip Metadata** (Edit menu, file selected): **fixed.** The dialog shows the overwrite warning "The files are overwritten; the removed text cannot be recovered." and the empty-selection message "Nothing to strip: mark JPEG or PNG files first." The XAML keeps its own description of what is removed and kept, and says nothing changes until Enter is pressed twice. Checked on screen with pictures selected; the empty-selection message is covered by the unit tests only, not on screen.

- **AI manager** (Ctrl+F2 in both apps): **header rows fixed.** The XAML now shows the original's rows: Active (model, source and address), Available (whether the chat answers, and its model information), Details (parameter size, family, quantization, format and size, read from the source's `/api/tags` details, or "not available"), and Session (message count, user and assistant, and Thinking). The sources are a table, as in the original: one row per source with its address, state (running, version, or not running) and a `*` on the source the chat uses. The models are those of the highlighted source, then the models it offers to download, tagged `active`, `loaded` or `not downloaded`. A detail line shows the highlighted model's state, and a note says why the list is empty. The XAML rows have no leading marker, and the original's section labels are matched. Values differ by machine, so compare the labels, not the figures. Covered by `AiModels_UsesAModel_DownloadsOne_AndAsksBeforeDeleting` and `ListModels_ReportsTheDetailsTheServerGives`. Not yet checked on screen against the original.

- **Copy** (F5) and **Move** (Shift+F6), with a file selected: both apps show the same "Copy file" and "Move file" dialogs, with Source, To, Target, the Overwrite and Verify checkboxes, and the Copy or Move and Cancel buttons. The paths differ only by the temporary seed. Matches. (These are the dialogs behind the commands; the Copy and Move commands run their action.)

Not yet compared: none of the 15 menu-only dialogs remains; AI manager's header is now ported (above) but not yet checked on screen.

## Known differences, decided by default

These differences stay, pending a different choice from the user:

- **Folder selector, SMB page:** decided by the user: keep the Network Browser route. "Browse the network…" opens the Network Browser rather than listing hosts inline. The original's SMB page scans and lists hosts itself (about 870 lines), and that port is not planned.
- **Folder selector, FTP/SFTP page:** fixed in part. The page lists only FTP and SSH connections, the SSH ones as SFTP, sorted by host, as the original does. Its rows are `FTP  <name>  <url>` and `SFTP <name>  <url>`; the original's rows show user, host and folder in one column, and its empty text is not copied.
- **Drive folder copies:** added. A folder on a drive is copied file by file through the drive's `IFolderListingFileSystem.ListChildren`, and folders are created on the target drive or on disk; a drive that cannot list its folders still skips them. Decided by the user.
- **Command palette:** the XAML list has 155 commands against the original's 116 (145 in one later run). The XAML superset is kept. Decided by the user.
- **Editor info row:** the encoding is always UTF-8 (the XAML editor reads and writes UTF-8 only; the original detects the encoding). The column is shown as `Col n/len`, with len the line length plus one; that rule is not yet checked against the original on a matching file.
- **Mount image (Ctrl+Shift+F11):** fixed. On a file that is not an image, the XAML command now does nothing, as the original's does (the original's command is refused by `CanExecute` for both the key and the menu). Covered by `CommandMountImage_FillsInTheImageUnderTheCursor_RefusesOtherFiles_MountsAndUnmounts`.

## Git client (Ctrl+G), compared in a git repository with one commit

Original: all sections on screen at once: the branch line, Unstaged, Staged, Branches, Commits and Stashes lists down the left, and a details pane on the right for the highlighted row. XAML now shows the same: the branch line, the five headed lists with their counts, and the details pane, whose heading names the highlighted row ("Working tree: <path>", "Staged: <path>", "Branch: <name>", "Commit: <hash>", "Stash: stash@{n}"). Tab moves the focus from list to list, as the original's Tab moves between panels; the keys act on the focused list. Both have the same features (stage, checkout, commit, amend, branch, merge, push, delete branch). The key line differs: the XAML footer lists the keys for all sections, the original changes its footer with the section. Checked on screen at 140×40 and covered by `Git_StagesCommitsAndBranches_AndDiscardsOnlyAfterAYes`, which now also checks Tab moves to Branches.

## Editor (F4) info row

Now shows `UTF-8     Ln n/count Col c/len     Writable  Unchanged`, in the original's order and spacing. The encoding is fixed at UTF-8 (see known differences). Checked on screen on a one-line file.

## Ported in the last pass (XAML only; the original is unchanged)

| Original | XAML | Status |
|---|---|---|
| F1 help (`HelpDialog`) | `HelpDialog`, `HelpModel` | Same box, footer and scrolling at 140×40. The command rows differ: the two apps have different commands, so the key column is 18 wide here and 24 in the original. F1 inside the help is consumed silently; the original beeps. |
| Splash screen (`SplashDialog`) | `SplashDialog` | The 50×18 box matches cell for cell. It closes from the screen's idle pass after 4.5 s, not from a timer thread. |
| Editor replace (`ReplaceTextDialog`) | `ReplaceTextDialog`, `ReplaceTextModel` | Box rows and buttons match at 140×40 and at 50 columns. Replace all is Space or a click, not Enter. |
| Overwrite question (`ConflictPromptDialog`) | `ConflictPromptDialog`, `ConflictPromptModel`, `XamlConflictPromptService` | The 74×12 box matches character for character; the file name differs (seed data). Overwrite all is Overwrite with the apply-to-all tick. The original's copy progress window behind the prompt is not shown in XAML. |
| Viewer go to offset (`GoToOffsetDialog`, F5) | `GoToOffsetDialog`, `GoToOffsetModel` | The 64×5 box matches. In the viewer's hex dump the offset goes to its exact byte; in the text, to its line. |
| File context menu and bottom-bar switch menu | `ContextMenuPopUp`, `ContextMenuModel` | The 22-row file menu matches row for row (rows, shortcuts, position, highlight). Submenus and `&` hot keys are not ported. |
| Folder selector (Ctrl+F1) | `FolderSelectorDialog`, `FolderSelectorModel` | Frame, boxed strip, border footer and favourites buttons match at 140×40. The Path suggestion list, the Drives, Recent, Places and SMB rows, and the FTP "New server…" button still differ. |
| Date pop-up (Shift+Alt+F1, `[Calendar]`) | `DateTimePopUp` | A non-modal pop-up with `[X]`, Esc and Enter close it. Not yet movable or resizable (Ctrl+F7, Ctrl+F8). |

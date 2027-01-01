# Design features and review

Design and usability work for iTerminal: a review of its controls, dialogs and panels, and a survey of other file managers (macOS Finder included), terminal applications and design guidelines. The document shows open work only.

- **Review**: one section per scope, findings numbered.
- **[Surveys](#surveys)**: sources, the Finder comparison and the open items.

Findings and survey items share one number space. The highest number used is 257; gaps are numbers that are no longer open, and no number is reused.

Method: by reading source only (no build, no tests, no run, no render dump, no key trace, no timing). The two newest scopes (AI dialogs, information widgets) and Survey 8 were read on 2027-01-01 on branch `feature/sun-quake-swiss-air-widgets` at commit `56c1c4fc`. The other scopes were last checked on 2026-12-31 at `61bf425c`; on 2027-01-01 only findings 78, 90, 91, 188, 204, 207 and 221, whose files had changed, were re-checked and reworded, so other line numbers there may be off. Anything that needs a run to settle is marked **unverified**.

## Scopes

| Scope | Open findings |
| --- | --- |
| [iConsole list and text-input controls](#iconsole-list-and-text-input-controls) | 1, 2, 4, 5, 8, 9, 10, 205 |
| [Key map, evidence notebook, tab progress and folder selector](#key-map-evidence-notebook-tab-progress-and-folder-selector) | 12, 13, 14, 17, 19, 28, 210, 211, 212, 213 |
| [Feedback controls, dialog shell, and the Git, remote, palette and file panel screens](#feedback-controls-dialog-shell-and-the-git-remote-palette-and-file-panel-screens) | 30, 34, 37, 38, 39, 40, 41, 42, 43, 209 |
| [File panels: listing, navigation and preview](#file-panels-listing-navigation-and-preview) | 202, 203, 221, 222, 223, 224, 225 |
| [File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe](#file-operation-dialogs-copy-and-move-delete-rename-multi-rename-conflict-prompt-secure-wipe) | 46, 47, 49, 50, 53, 54, 184, 185, 186, 187, 188, 189, 190, 191, 192, 214 |
| [Music player: F3 music viewer, playlist and catalog panels, audio output](#music-player-f3-music-viewer-playlist-and-catalog-panels-audio-output) | 62, 63, 64 |
| [Dialog set: tables, live data and labels across the dialogs](#dialog-set-tables-live-data-and-labels-across-the-dialogs) | 68, 69, 207 |
| [Menus: menu bar, drop-downs, context menu and the file panel's right-click menu](#menus-menu-bar-drop-downs-context-menu-and-the-file-panels-right-click-menu) | 74, 77, 78, 79, 80, 81, 82, 83 |
| [F3 viewer and F4 editors](#f3-viewer-and-f4-editors) | 204, 206 |
| [List-and-form dialogs: contact manager, environment variables editor, workspace manager](#list-and-form-dialogs-contact-manager-environment-variables-editor-workspace-manager) | 86, 87, 88, 90, 91, 92, 93, 95, 96, 97, 98 |
| [Monitoring dialogs: Task Manager, Disk usage and Process manager](#monitoring-dialogs-task-manager-disk-usage-and-process-manager) | 110, 111, 112, 113, 115, 117, 119, 120 |
| [Settings dialog: the eight pages, their text fields and their small-terminal layout](#settings-dialog-the-eight-pages-their-text-fields-and-their-small-terminal-layout) | 140, 141, 142, 143, 145 |
| [Settings theme and language pickers: the theme manager and the language dialog](#settings-theme-and-language-pickers-the-theme-manager-and-the-language-dialog) | 155, 156 |
| [System dialogs: Disk manager, Network manager and System information](#system-dialogs-disk-manager-network-manager-and-system-information) | 166, 169, 172 |
| [AI dialogs: approval, AI manager, tools, MCP server and agent forms](#ai-dialogs-approval-ai-manager-tools-mcp-server-and-agent-forms) | 243, 244, 245, 246, 247, 248, 249, 250, 251 |
| [Information widgets: report window and alarms](#information-widgets-report-window-and-alarms) | 252, 253, 254, 255, 256, 257 |

Totals: 111 open findings (11 High, 53 Medium, 47 Low).

## iConsole list and text-input controls

Scope: the controls that show rows or take a line of text (`ListBox`, its file-panel subclass `EntryList`, `PopupListView`, `AutoCompletion`, `TextBox`, `SearchBox`) and the theme colours they and the form controls share. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- The biggest problem is colour: in two of the three themes the focused check box cannot be seen (205).
- The file panel runs through `ListBox`, so its per-row list copy is on the busiest screen (2).
- Controls still count characters instead of cells (4), and a terminal paste presses Enter (5).

### Findings

205. **The focused check box and the menu letter are drawn black on black in the Dark and Mainframe themes, and so is the focused button in Mainframe** - Severity: **High**. Kind: accessibility.
   - Where: [ColorScheme.cs:32](../../iConsole/Display/ColorScheme.cs) (`SelectedFocusedForeground` is black), [ThemeService.cs:40](../../iConsole/Services/ThemeService.cs) to `:64` (Dark sets the background to black and keeps that foreground; Mainframe sets both to black), [CheckBox.cs:124](../../iConsole/Controls/CheckBox.cs) (focused box: that colour on `Background`), [Button.cs:291](../../iConsole/Controls/Buttons/Button.cs) (focused button: on `ButtonBackground`), [MenuItem.cs:841](../../iConsole/Controls/MenuBar/MenuItem.cs) (the menu bar letter). The same role is used on a plain or button background by `Tab`, `ComboBox`, `TextBox`, `NumericUpDown`, `RadioButton`, `SearchBox`, `LinkLabel` and several dialogs.
   - Problem: the colour was chosen for the cursor row (black on cyan) and many controls use it as an accent on the ordinary background. In Dark and Mainframe a keyboard user cannot see which check box has the focus, and the menu letters vanish; the focused button is invisible in Mainframe and black on dark blue in Dark and Default. The existing test covers only the pair with `SelectedFocusedBackground`. Heuristic: Accessibility, Visibility of status (WCAG 1.4.3, 1.4.11).
   - Improvement: add an accent role to `ColorScheme` (foreground on `Background` and on `ButtonBackground`), give each theme its value, use it in every place that pairs `SelectedFocusedForeground` with a background other than `SelectedFocusedBackground`, and extend `ColorSchemeTest` to check each theme against both backgrounds with the `XtermContrast` helper.
   - Effort: M

1. **Text fields use a fixed yellow well, not the theme** - Severity: **Low**. Kind: accessibility.
   - Where: [TextBox.cs:797](../../iConsole/Controls/TextBox.cs) to `:799` (black on yellow or dark yellow), `:823` (ghost text).
   - Problem: every text field keeps a yellow well whatever the theme is, so a user cannot repair it through a theme. Heuristic: Accessibility, Consistency.
   - Improvement: take the well colours from `ColorScheme` (add `InputForeground`, `InputBackground`, `InputReadOnlyBackground` and use `PlaceholderForeground` or `DisabledForeground` for the ghost text), as `ListBox.GetColor` does. Keep `colorScheme.Error` for invalid. Add a `ScreenBuffer` assertion per theme that the value and placeholder colours differ from the well.
   - Effort: M. **Unverified**: the actual contrast needs a render dump (`ITERMINAL_RENDER_DUMPS=1`) on a 16-colour terminal.

2. **`ListBox.Draw` copies the whole list once per visible row** - Severity: **Medium**. Kind: performance.
   - Where: [ListBox.cs:330](../../iConsole/Controls/ListBox.cs) (`ListItems.ToList()`), `:424` (`ListItems[index]` for each row), [ListBoxModel.cs:46](../../iConsole/Model/ListBoxModel.cs) (`ListItems` is a full snapshot), [EntryList.cs:46](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) and `:48` (the file panel paints through `base.Draw`, then copies the list again and repaints each row; `:109`, `:144`, `:146` copy per key or mouse event).
   - Problem: the XAML file panel is a `ListBox`, so this is now on the main screen: each frame makes about one full copy of the listing per visible row, plus more in `EntryList`. With the 10 000-row cap (finding 202) and 30 rows that is dozens of 80 KB arrays for each cursor move. Heuristic: Performance.
   - Improvement: take one snapshot per `Draw` and per event and pass it down; add `Count` to `IListBoxModel<T>`; let `EntryList` paint each row once through a `ListBox` row hook instead of over the base paint. Test with a model that counts `ListItems` reads.
   - Effort: S to M. **Unverified**: no timing was taken; confirm with a `RecordingStopwatchFactory` test over 20 000 items.

4. **Wide characters are column-aware in the renderer but not in the controls** - Severity: **Medium**. Kind: usability (resilience to content).
   - Where: [TextBox.cs:817](../../iConsole/Controls/TextBox.cs) to `:820` (cuts by `char`), [EntryList.cs:93](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) and `:172` (names cut by `value[..length]`), [LinesControl.cs:33](../../iTerminal.Presentation.Xaml/Controls/LinesControl.cs) (pads and cuts by `char`; used by the music viewer, the Office editor and the folder selector strip).
   - Problem: a CJK or emoji name draws wider than its column in the panel, the text box cursor sits left of its real place, and columns to the right move. Heuristic: Resilience to content.
   - Improvement: use `TextWidth.Fit` and `TextWidth.Of` in `EntryList`, `LinesControl` and `TextBox`; add a `ScreenBuffer` test with a CJK file name.
   - Effort: M (S for the popup list alone). **Unverified**: not run; the `TextBox.Draw` path was read, not drawn. Whether `ConxelString.Append` pads or clips the overflow was not traced.

5. **Pasting several lines from the terminal presses Enter for each line** - Severity: **Medium**. Kind: usability.
   - Where: no bracketed paste in `iConsole` or the input plug-ins (`2004` finds only a terminal emulator test); [TextBox.cs:413](../../iConsole/Controls/TextBox.cs) (`InsertText` already turns line breaks into blanks).
   - Problem: Ctrl+V works (clipboard service), but a terminal paste (Ctrl+Shift+V, right-click, middle-click) arrives as keys. Newlines in the pasted text are Enter, which in a dialog is the default button. Pasting two lines of paths can confirm a dialog after the first one. Heuristic: Error prevention, Efficiency. This adds a usability case to the research item, which only lists correctness.
   - Improvement: enable `ESC[?2004h` in the input source, deliver the paste as one event, and route it to the focused control's `InsertText` (or ignore it if the control takes no text). `IInputInjector` should have a paste method so a `ConsoleAppDriver` test can cover it. The existing `TextBox.InsertText` is the sink; no new text logic is needed.
   - Effort: M. **Unverified**: confirm with `ITERMINAL_KEY_TRACE=1` while pasting two lines into a dialog box.

8. **`ListBox` type-ahead is on in one dialog out of about thirty-four users** - Severity: **Low**. Kind: usability (efficiency).
   - Where: [ListBox.cs:137](../../iConsole/Controls/ListBox.cs) (`EnableTypeAhead`, off by default); only [ThemeDialog.xaml:7](../../iTerminal.Presentation.Xaml/Dialogs/ThemeDialog.xaml) and `ToolsDialog.xaml` turn it on; `FolderSelectorDialog.xaml` does not.
   - Problem: long lists (folders, drives, branches, packages) cannot be jumped through by letter, while the file panel can. Heuristic: Efficiency, Consistency.
   - Improvement: review the long lists (git branches and stashes, package manager, encoding choice, favourites) and set `EnableTypeAhead = true` on those where the dialog has no letter hot keys; the hint row already lists "Letters". One `/incremental-improvement` per dialog family.
   - Effort: S per dialog. **Unverified**: which dialogs have letter hot keys was not checked.

9. **`ListBox` acts on a single click and on a right-click; `Table` needs a second click** - Severity: **Low**. Kind: consistency.
   - Where: [ListBox.cs:291](../../iConsole/Controls/ListBox.cs) to `:305` (a left or a right click runs the select command), [Table.cs](../../iConsole/Controls/Table.cs) (a second click activates).
   - Problem: a click on a list row selects it (as Enter does) at once, and a right-click does too, where `Control.ContextMenu` opens a menu on right-click. A stray click on a row that has a default action runs it. Heuristic: Consistency, Error prevention.
   - Improvement: make a first click move the cursor only and a second click on the cursor row raise the command, as `Table` and `VirtualRowsControl` do; leave right-click to `ContextMenu`. Keep a switch (`ActivateOnClick`) for the lists that rely on the old behaviour.
   - Effort: S. **Unverified**: dialogs that depend on single-click selection were not searched.

10. **`PopupListView` builds a new `ConxelString` for every row on every draw** - Severity: **Low**. Kind: performance.
   - Where: [PopupListView.cs:156](../../iConsole/Controls/PopupListView.cs).
   - Problem: a combo-box drop-down allocates a list of cells per row per repaint while open. It is small (six rows by default) and below the 200 ms budget by a wide margin, so this is polish only. Heuristic: Performance.
   - Improvement: keep one scratch `ConxelString` and `Reset` it, as `ListBox.Draw` does; do it together with finding 4.
   - Effort: S.

### What works well

- Rows and blanks are repainted every frame and `EmptyText` wraps.
- The cursor row shows the focused highlight only while the list has the focus.
- `AutoCompletion` and `SearchBox` implement `ITransientOverlayHost`, so Esc closes one layer.
- `TextWidth` has an allocation-free ASCII path and `PopupListView` uses it.

### Research cross-reference

- Console survey item 1 (wide characters) and item 2 (bracketed paste) are confirmed by findings 4 and 5.

### Suggested order

1. Findings 205 (one new colour role and a theme test).
2. Findings 2, then 4.
3. Findings 5, then 8, 9, 10 and 1.

## Key map, evidence notebook, tab progress and folder selector

Scope: the user key map, the evidence commands, the OSC 9;4 tab progress and the XAML folder selector. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- The evidence commands promise more than they do (211) and copy without progress (17).
- A remapped key leaves the key bar naming and pressing the old one (12).
- The folder selector hides most of its keys and is English only (210).

### Findings

17. **"Add evidence" copies and hashes whole files with no progress and no way to stop** - Severity: **Medium**. Kind: usability (feedback), performance.
   - Where: [EvidenceCommands.cs:73](../../iTerminal.Presentation.Xaml/Commands/EvidenceCommands.cs) (the command), [FileCommands.cs:61](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (`Begin` runs it on a bare `Task.Run`).
   - Problem: copying and hashing a large file takes minutes with no progress, no tab indicator and no way to stop it. Heuristic: Visibility of status, user control.
   - Improvement: run the copy as a `BackgroundTask` through `TaskManager` (as `CopyDialogCommand` does), report bytes read as progress and honour a cancellation token in `AddFileAsync`. The tab progress indicator then works for free.
   - Effort: M.

211. **The evidence commands describe features they do not have** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [EvidenceCommands.cs:61](../../iTerminal.Presentation.Xaml/Commands/EvidenceCommands.cs) (Open says it shows the notebook in the focused panel and that a second press goes back), `:73` (Add says it takes files of the other panel, a note, a voice recording, clipboard text or a web address).
   - Problem: Open only asks for a folder and writes its path to the status line, and Add copies only the file under the cursor. The command palette and F1 show both descriptions, so the user looks for features that are not there; the prompts are also English only. Heuristic: Match between the system and the real world, Error prevention.
   - Improvement: change the two descriptions to what the commands do (with their `CmdDesc.` entries in all six `.resx` files), or build the missing sources; the panel drive for the notebook already exists for the description of Open.
   - Effort: S for the text

19. **The evidence notebook is reachable only by two chords and the palette; Ctrl+Shift+Q may be a terminal host's close key** - Severity: **Medium**. Kind: usability (discoverability).
   - Where: `MainScreen.xaml` has no evidence entry; [EvidenceCommands.cs:63](../../iTerminal.Presentation.Xaml/Commands/EvidenceCommands.cs) (Ctrl+Shift+Q).
   - Problem: the feature has no menu entry or Places row, so a new user does not find it. The panel itself shows only the cursor row's origin in the footer. Ctrl+Shift+Q is, in some Linux terminal emulators, the default "close window" key (**unverified**: external; confirm in GNOME Terminal and Konsole), and `key-patterns.md` already asks for chords the host leaves alone.
   - Improvement: add Tools menu entries for Open, Add and Verify (`MenuShortcutTest` then checks the labels against the keys), and a Places row for `evidence://`. Check the chord with a host that reserves it; pick another if it does.
   - Effort: S for menu entries.

12. **After a remap, the footer buttons and the F1 start list still show the old key** - Severity: **Medium**. Kind: consistency.
   - Where: [KeyBar.cs:22](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs) (the button titles are literals such as "F5-Copy", and `KeyOf` derives the pressed key from them), [HelpModel.cs:116](../../iTerminal.Presentation.Xaml/Models/HelpModel.cs), [HelpDialog.cs:139](../../iConsole/Dialogs/HelpDialog.cs).
   - Problem: after a remap the bar still names the old key and its button presses the old key. Heuristic: Consistency, Error prevention. **Unverified** at run time.
   - Improvement: give each button its command and take title and key from `ActiveKey`; build the start-help key names from `KeyDisplayText`.
   - Effort: M. **Unverified**: no render was taken; the title literal and the layer test were read.

13. **A binding onto another command's default key is accepted without a word** - Severity: **Medium**. Kind: usability (error prevention).
   - Where: [KeyMapFile.cs:105](../../iTerminal.Application/Services/KeyBindings/KeyMapFile.cs) to `:113` (only the file's own keys are compared).
   - Problem: `"CopyCommand": "F8"` is accepted, and Delete then competes with Copy for F8; the router picks one and the other becomes unreachable, with no message at start-up or later. It is the same failure as two built-in commands sharing a chord, created by the user. Heuristic: Error prevention and recovery.
   - Improvement: after the first layout, walk the tree with the logic of `CommandCatalog.Walk` (it already tracks `keysTaken` per control) and report each `ActiveKey` shared by two commands that can run in the same control chain, through the same notification the start-up service uses. No registry of defaults is needed if the check runs on the built tree.
   - Effort: M.

14. **Writing `keymap.json` needs C# type names the app never shows, and the reasons for a refusal are only in the log** - Severity: **Medium**. Kind: usability (discoverability, error recovery).
   - Where: [KeyMapStartupHostedService.cs:66](../../iTerminal.Infrastructure/Services/KeyBindings/KeyMapStartupHostedService.cs) to `:72` (reasons go to the log; the toast says "The log says why").
   - Problem: a user who wants F5 on another key must find `CopyCommand` in the source tree, guess the file's folder, restart to try it, and read the log (whose location is not stated in the toast) to learn why Ctrl+M was refused. Heuristic: Discoverability, Error recovery ("errors say what to do next").
   - Improvement: add a palette command "Write key map template" that writes `keymap.json` with every current binding (use `CommandCatalog.Collect` for command, `FullName`, `ActiveKey`), and put the first refusal's reason in the toast text (the strings already exist in `KeyBindingRules`; localise them with `UiText.Get`). Name the log folder in the toast.
   - Effort: M.

210. **The folder selector lists five of its keys and speaks English** - Severity: **Medium**. Kind: usability, localization.
   - Where: [FolderSelectorModel.cs:25](../../iTerminal.Presentation.Xaml/Models/FolderSelectorModel.cs) (`KeyHints`, English literals), [FolderSelectorDialog.cs:103](../../iTerminal.Presentation.Xaml/Dialogs/FolderSelectorDialog.cs) (the border footer), `:150` to `:185` (the keys that exist), [FolderSelectorModel.cs:31](../../iTerminal.Presentation.Xaml/Models/FolderSelectorModel.cs) (`PageNames`).
   - Problem: Left and Right change the page, Ctrl or Alt with a digit jumps to one, Ctrl+A and Ctrl+D add and remove a favourite, N or Ins adds a server and Space expands the tree, and neither the footer nor the key bar says so. Page names, button titles, empty texts and the remove question are English in every language. Heuristic: Discoverability, Consistency.
   - Improvement: build `GetKeyHints` from the current page, draw the border footer from it with `FitHints`, and move the strings to `UiText.Get` with keys in all six `.resx` files.
   - Effort: M

212. **Ctrl+C on the SSH page connects instead of copying** - Severity: **Low**. Kind: consistency.
   - Where: [FolderSelectorDialog.cs:167](../../iTerminal.Presentation.Xaml/Dialogs/FolderSelectorDialog.cs).
   - Problem: the dialog takes Ctrl+C before the text box, so copying the typed `user@host` starts a connection. Heuristic: Consistency with every other text box.
   - Improvement: drop the Ctrl+C case (Enter and Ctrl+G already go).
   - Effort: S

213. **The folder tree has no way back up, and a failed listing looks like an empty folder** - Severity: **Low**. Kind: usability.
   - Where: [FolderSelectorModel.cs:323](../../iTerminal.Presentation.Xaml/Models/FolderSelectorModel.cs) (Space moves the tree root down), `:369` (a failed task shows an empty list) and `:372` ("There are no folders here.").
   - Problem: after Space the user can only leave the page to go up, and a folder that could not be read is reported as having no folders. Heuristic: User control, Error recovery.
   - Improvement: add Backspace or a `..` row to go up, and show the task's exception message when it failed.
   - Effort: S

28. **Tab progress is invisible to anyone who does not know the environment variable** - Severity: **Low**. Kind: usability (discoverability).
   - Where: [TerminalProgress.cs:49](../../iConsole/Services/TerminalProgress.cs) to `:65` (`WT_SESSION` or `ITERMINAL_PROGRESS`).
   - Problem: users of WezTerm, Ghostty or ConEmu that take OSC 9;4 get nothing unless they know the variable, and the only place the state is shown is the splash. Heuristic: Discoverability.
   - Improvement: add a `Progress.Mode` setting (auto, on, off) read by `TerminalProgressSequences.SupportsProgress` through `ISettingsService`, and show the line in System Information. Keep the environment variable as the override.
   - Effort: S. **Unverified**: which terminals take the sequence is from the survey, not tested.

### What works well

- The key map refuses the chords `CLAUDE.md` forbids and reports problems in a toast.
- Tab progress is off where a terminal does not take it.
- The folder selector asks before removing a favourite and keeps the drives read off the UI thread.

### Research cross-reference

- Survey item 220 covers finding 28 as a settings page; survey item 217 is the next step after finding 14.

### Suggested order

1. Findings 211, 212 and 19 (small).
2. Findings 210, 12, 13, 14 and 17.
3. Findings 213 and 28.

## Feedback controls, dialog shell, and the Git, remote, palette and file panel screens

Scope: the reporting and confirming controls (`Toast`, `Button`, `CheckBox`, `Table`), the key bar, and the Git, palette, completion and file-mark behaviour. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- A failed operation's toast cannot be read again or dismissed from the keyboard (30).
- Marks and focus are told by colour alone (34, 37).
- The key bar recomputes its state on every idle pass (209).

### Findings

209. **The key bar rebuilds its state on every idle pass, about once a millisecond** - Severity: **Medium**. Kind: performance.
   - Where: [KeyBar.cs:181](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs) (`OnIdle`), `:112` (`Offered` builds a string from all buttons), `:39` to `:56` (`DialogText` calls `GetKeyHints`, `Distinct`, `Select` and `Join`), [MainScreen.cs:221](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs) (`CanPress` copies the command list), [ControlRendererJob.cs:16](../../iConsole/Jobs/ControlRendererJob.cs) (the idle pass rate).
   - Problem: an idle application keeps allocating: three command-list copies, a string over about forty buttons and, under a dialog, its whole hint list, up to a thousand times a second. It costs battery and garbage collections, not a visible stall. **unverified**: no measurement. Heuristic: Performance.
   - Improvement: recompute only when something it depends on moved (focus, `TreeVersion`, modifier layer, language) or at most every 100 ms; the profiler agent can confirm the rate first.
   - Effort: S

30. **A failure toast is cut at three lines, lasts ten seconds, cannot be dismissed from the keyboard, and the history that keeps it has no screen** - Severity: **Medium**. Kind: usability (feedback, error recovery).
   - Where: [Toast.cs:20](../../iConsole/Controls/Toast.cs) and `:71` (`MaxMessageLines` 3), [NotificationService.cs:37](../../iConsole/Services/NotificationService.cs) (`History`, no reader outside the service), `:137` (`DismissAll`, no caller).
   - Problem: the finished-operation toast is "the only place" a failed copy that the user closed the window on is reported (`TaskNotificationHelper`). A long error such as a path plus an exception text is cut mid-sentence, disappears in ten seconds, and the user who was looking at the other panel cannot call it back. A keyboard-only user cannot clear a stack of four toasts that covers the top-right of the panel. Heuristic: Feedback and visibility, Error recovery, Keyboard.
   - Improvement: add a "Notifications" list (palette command and Tools menu entry) that shows `INotificationService.History` in a `ListBox` with the full text, severity mark and time, plus a "Dismiss all toasts" command calling `DismissAll`. Reuse the severity marks from `Toast.SeverityMark`. Keep the toast itself non-modal.
   - Effort: M.

34. **A marked row differs from an unmarked one only by colour** - Severity: **Medium**. Kind: accessibility.
   - Where: [EntryList.cs:158](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) to `:162` (a marked row is yellow or dark red and bold, no glyph; the colours are fixed and not from the theme).
   - Problem: the marks are what F5, F6 and F8 act on. On a terminal where bold yellow is close to the normal text colour (a monochrome or high-contrast palette, a light terminal background), the user cannot see which rows will be deleted. mc and Far give marked rows an extra glyph or a different background. Heuristic: Accessibility (no colour-only meaning), Error prevention.
   - Improvement: prefix marked rows with a glyph in the row's first cell (`*`, as mc does; `FormatItemName` already owns the prefix) or add an underline; keep the colour. Add a `ScreenBuffer` assertion that a marked and an unmarked row differ in text, not only colour.
   - Effort: S to M (column alignment of the name).

37. **Focus on a `Button` or `CheckBox` is shown by a foreground colour change only, and the default scheme makes it low contrast** - Severity: **Medium**. Kind: accessibility.
   - Where: [Button.cs:291](../../iConsole/Controls/Buttons/Button.cs), [CheckBox.cs:124](../../iConsole/Controls/CheckBox.cs).
   - Problem: focus is a colour change only; in two themes it cannot be seen at all (finding 205), and in Default the disabled foreground equals the normal one. Heuristic: Accessibility.
   - Improvement: add a non-colour focus cue: draw the focused button as `>Title<` or reverse video, and a leading `>` before the check mark; set `DisabledForeground` to `DarkGray` in the Default scheme. Add a third `HighContrast` scheme later (the theme manager lists schemes from `ColorSchemes`).
   - Effort: S for the cue, M for a scheme. **Unverified**: contrast depends on the terminal palette; confirm with a render dump on Windows Terminal's Campbell and a Linux xterm palette.

38. **Closing the Git client while a push or pull runs loses its result** - Severity: **Low**. Kind: usability (feedback).
   - Where: [GitDialog.cs:71](../../iTerminal.Presentation.Xaml/Dialogs/GitDialog.cs) to `:74` (Esc is left to the dialog while an action runs; no notification follows a closed dialog).
   - Problem: a slow push over a bad link, Esc to get on, and the user never learns whether it worked or why it failed. Heuristic: Feedback, consistency with the sync dialog.
   - Improvement: inject `INotificationService` (optional, as `GitSyncDialog` does) and notify from `RunAction` when the dialog is no longer open; or refuse to close while `_busy` and say so.
   - Effort: S.

39. **The palette omits commands that cannot run now without saying so, and Enter ignores a command that then refuses** - Severity: **Low**. Kind: usability (feedback).
   - Where: [CommandCatalog.cs:62](../../iTerminal.Application/Services/CommandPalette/CommandCatalog.cs) to `:73`, [CommandPaletteDialog.cs:110](../../iTerminal.Presentation.Xaml/Dialogs/CommandPaletteDialog.cs) (the result of `RunCurrentAsync` is dropped).
   - Problem: typing "extract" with a file panel on a folder shows "No command matches.", which reads as "this app cannot do it". The command exists; it needs a different cursor row. Heuristic: Discoverability, Feedback. The palette also shows no matched letters for a fuzzy hit (research item 22 says `FuzzyMatcher` returns positions), so "cfld" finding "Compare folders" looks arbitrary.
   - Improvement: collect unavailable commands too, flagged `IsAvailable = false`, drawn in `DisabledForeground` with the reason in the description line (`Description` already has a row); Enter on one keeps the palette open and says why. Highlight the matched positions in `PaletteList.Draw`.
   - Effort: M. **Unverified**: how many commands expose a reason for `CanExecute` false is not known; most would show only "not available here".

40. **Folder completion goes quiet when the listing is slow, and offers case-insensitive matches on case-sensitive file systems** - Severity: **Low**. Kind: usability.
   - Where: [DirectoryCompletionModel.cs:85](../../iTerminal.Presentation/Model/DirectoryCompletionModel.cs), used by the command line through `TerminalCompletion`.
   - Problem: on a dead share the list stays empty with nothing to say it timed out, which looks like "no subfolders". On Linux, typing `docs/` offers `Docs/` and Tab rewrites the typed case into a name that may not be the one wanted. A typed `~` is not expanded. Heuristic: Feedback, Resilience.
   - Improvement: let a timed-out update publish one placeholder row ("Still reading…", not selectable) through `MatchingValues`, or set the owner's status; compare with `Ordinal` where the file system is case-sensitive (`OperatingSystem.IsLinux()`); expand a leading `~` and environment variables before `TryParse`.
   - Effort: S to M. **Unverified**: the dialogs' target boxes may expand `~` elsewhere; not checked.

41. **`Table<T>`: the header looks like the unfocused cursor row, sorting needs the mouse, and cells are cut by characters** - Severity: **Low**. Kind: consistency, accessibility, localization.
   - Where: [Table.cs:246](../../iConsole/Controls/Table.cs) (header colours), `:144` (`GetKeyHints`, no sort key), `:297` (cells cut by characters).
   - Problem: an unfocused table cannot be told from its header, the control itself offers no key to sort (some dialogs add Ctrl+Left and Ctrl+Right of their own), and a wide character misaligns a row. Heuristic: Consistency, Keyboard.
   - Improvement: draw the header in a distinct style, put a sort key in `Table` itself with a hint, and cut with `TextWidth.Fit`.
   - Effort: S to M.

42. **Two check-mark styles, and the checked glyph is a near twin of the unchecked one** - Severity: **Low**. Kind: consistency, accessibility.
   - Where: [CheckBox.cs:42](../../iConsole/Controls/CheckBox.cs) ("▣ " and "□ "), [CheckList.cs:252](../../iConsole/Controls/CheckList.cs) ("[x] " and "[ ] ").
   - Problem: `▣` and `□` differ by a small inner square, which many fonts draw nearly alike; the same dialog can show `▣ Move to Recycle Bin` and `[x] item` for the same idea. Heuristic: Consistency, Accessibility (glyphs a basic terminal lacks).
   - Improvement: draw `[x]`/`[ ]` in `CheckBox` too (or `☑`/`☐` with an ASCII fallback chosen once in `TextWidth`/a glyph table); keep the strings in one constants class shared with `CheckList` and `RadioButton`.
   - Effort: S.

43. **Toasts keep fixed colours and count characters** - Severity: **Low**. Kind: consistency, accessibility.
   - Where: [Toast.cs:54](../../iConsole/Controls/Toast.cs) to `:57` (fixed colours), `:81` (ellipsis by `Length`).
   - Problem: the colours ignore the theme and a wide-character message is cut at the wrong place. Heuristic: Consistency, Resilience.
   - Improvement: add success, warning and information colours to `ColorScheme` and use `TextWidth.Fit`.
   - Effort: S to M.

### What works well

- Git asks before Push, Abort merge and every destructive action, and says when it is still working.
- Toasts pair colour with a severity mark.
- The palette finds commands by translated or English name and shows their keys.

### Research cross-reference

- Console survey item 108 and finding 30: a history list comes before toast actions.

### Suggested order

1. Findings 209, 42 and 38 (small).
2. Findings 30 and 34.
3. Findings 37, 39, 40, 41, 43.

## File panels: listing, navigation and preview

Scope: how the XAML file panels read, show and walk a local folder, and the Ctrl+F3 quick view (`ShellViewModel`, `DirectoryLister`, `PanelModel`, `FilePanel`, `EntryList`, `SideView`, `OpenCommand`, the panel keys of `MainScreen`), compared with macOS Finder. Drive listings were not reviewed. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Listing runs on the key path and is silently cut at 10 000 entries (202, 203).
- Compared with Finder and twin-panel managers, the panel cannot jump to a typed name (221), loses its place on the way up (222) and does not follow outside changes (223).
- Quick view previews plain text only (224).
- Win: the frame shows the folder, the entry count and the marked size, and the line below names the row and warns about a disguised file.

### Findings

202. **A folder with more than 10 000 entries is shown cut off with no word, and an unreadable folder looks empty** - Severity: **High**. Kind: usability.
   - Where: [ShellViewModel.cs:16](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`MaxEntries = 10_000`), `:622`, [DirectoryLister.cs:43](../../iTerminal.Application/Services/DirectoryLister.cs) (stops at the cap), `:49` (every read error is swallowed).
   - Problem: only the first 10 000 entries the file system returns are sorted and shown, so a file that exists is missing from the panel; Mark all, delete, copy and compare act on the cut set without saying so. A folder that cannot be read shows only `..`. Heuristic: Visibility of status, Error prevention.
   - Improvement: have `IDirectoryLister.List` report "truncated" and the read error; show "first 10 000 of more" in the panel frame and the error text through `EmptyText`, or remove the cap for panels and keep it for completion.
   - Effort: M

203. **Entering a folder lists it on the key handler, with no busy state** - Severity: **High**. Kind: performance.
   - Where: [ShellViewModel.cs:377](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`Navigate` calls `Read` directly), `:40` (both panels at start), [OpenCommand.cs:34](../../iTerminal.Presentation.Xaml/Commands/OpenCommand.cs), `:546` to `:556` (`Reload` lists again and writes the rows from the operation's worker thread, [FileCommands.cs:67](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs)).
   - Problem: on a slow or sleeping network share the whole screen stops answering until the listing returns, with nothing to say why. After an operation the rows are replaced from a worker with no stale check, so a panel the user has moved meanwhile can be overwritten. **unverified** at run time. Heuristic: Visibility of status, Performance (200 ms).
   - Improvement: list on a background task, keep the old rows with a busy mark in the frame, apply the result on the idle pass after checking the panel still shows that folder, as `CLAUDE.md` asks (`IsCurrentUrl`).
   - Effort: M

221. **Typing cannot jump to a file: the XAML panel has no type-to-search** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [MainScreen.cs:1119](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs) onwards (`HandlePanelKeyAsync` handles no Alt+letter but P and N), `:1217` (plain letters go to the command line), [EntryList.cs](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) (no filter; `EnableTypeAhead` is off and `ListBox` ignores Alt). The console `ContentBrowser`, which held the Alt+printable search, was deleted with the retired screen, so the search no longer exists anywhere.
   - Problem: in a folder of hundreds of files the only ways to one of them are the arrows, paging or the F7 search. `key-patterns.md`, `media-and-documents.md` and `mc-parity.md` ("Quick filter while typing") describe a type-to-search, and no global chord may use Alt+letter because of it. Heuristic: Efficiency, Consistency.
   - Improvement: give `FilePanel` an Alt+printable prefix that moves the cursor to the next matching name (the matching code of `ListBox.EnableTypeAhead`, moved to a shared helper), show the prefix in the frame, clear it with Esc before anything else, and keep Alt+P and Alt+N for command history. Add an end-to-end test that presses Alt+letter on a real panel.
   - Effort: M
   - **Unverified** at run time: confirm with `ConsoleAppDriver` (Alt+D in a folder with `docs`).

222. **Going up puts the cursor on the first row, not on the folder that was left** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [ShellViewModel.cs:90](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`GoUp` lists the parent and names no row), [FilePanel.cs](../../iTerminal.Presentation.Xaml/Controls/FilePanel.cs) (`Entries`: rows of another folder put the cursor on the first one), [panels-and-drives.md](../architecture/panels-and-drives.md) (`ContentModelService` "remembers per-URL cursor positions", which the local XAML panels do not use).
   - Problem: after Backspace or Enter on `..`, the user has to find the folder again; walking through sibling folders costs a scroll each time. Twin-panel managers return to the folder left, and Disk usage in this app does too. Heuristic: Consistency, User control.
   - Improvement: let `GoUp` pass the name of the folder left to the panel (`PanelModel` already selects by name in `Relist`); keep the cursor per folder for the way down as well. Test: enter `docs`, go up, the cursor row is `docs`.
   - Effort: S
   - **Unverified** at run time (read from source).

223. **A local panel does not show what other programs change** - Severity: **Medium**. Kind: usability.
   - Where: [ShellViewModel.cs](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (lists on navigation, after the app's own operations and after its shell), [NavigationCommands.cs:38](../../iTerminal.Presentation.Xaml/Commands/NavigationCommands.cs) (Ctrl+R). No `FileSystemWatcher` in `iTerminal.Presentation.Xaml` or `DirectoryLister`.
   - Problem: a file saved by an editor or a download does not appear, and a deleted one stays, until Ctrl+R; marks and operations then act on an old list. `key-patterns.md` says the local drive notices its own changes. Heuristic: Visibility of status.
   - Improvement: watch the folder of each local panel, coalesce events, list on a background task and apply through `PanelModel.Relist` after checking the panel still shows that folder; do it with finding 203. Test with a file created from outside.
   - Effort: M
   - **Unverified** at run time.

224. **Quick view shows plain text only, cannot be scrolled and is English** - Severity: **Medium**. Kind: usability, localization.
   - Where: [SideView.cs:36](../../iTerminal.Presentation.Xaml/Models/SideView.cs) (UTF-8 text, the first 64 KiB and 200 lines, else "Binary file"; literal "Quick view:", "Info:", "Kind:"), [LinesControl.cs](../../iTerminal.Presentation.Xaml/Controls/LinesControl.cs) (no scrolling), [MainScreen.cs:442](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs).
   - Problem: on a picture, PDF or Office file Ctrl+F3 says "Binary file" although F3 has viewers for them, and text past the first screen cannot be read without leaving the panel. Finder's Quick Look previews such files on one key (see Surveys). Heuristic: Efficiency, Consistency with F3.
   - Improvement: take the text from `FormatDocument.For` (and picture cells from `PictureModel`) on the background task, add page keys that scroll the side view, and move the labels to `UiText.Get`.
   - Effort: M

225. **The panel does not show how it is sorted** - Severity: **Low**. Kind: usability.
   - Where: [ShellViewModel.cs:107](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`SetOrder` says it once on the status line), [PanelModel.cs](../../iTerminal.Presentation.Xaml/Models/PanelModel.cs) (`Footer`: counts only), [EntryList.cs](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) (no column header).
   - Problem: a panel left sorted by date or size looks like a mis-sorted name list after the next message; the two panels keep separate orders. Finder's list view marks the sort column in its header. Heuristic: Visibility of status, Recognition.
   - Improvement: add the order and its direction to the frame footer when it is not Name ascending (for example "Date ▼").
   - Effort: S

### What works well

- Folders first, natural number order and hidden files are settings that apply at once, and each panel's sort order is kept for the next start.
- The frame shows the folder, the entry count and the marked count and size; a marked folder gets its size on request.
- The line below the frame names the cursor row, counts a folder's files in the background and warns when a file is not what its name claims.
- A list relisted after an operation keeps the cursor by name.
- Drive listings are read off the key handler, and opening a plain file starts its program on a background task.

### Research cross-reference

- Finding 203 needs the busy mark first; findings 222 and 223 can follow the same background listing.
- Survey items 226 to 232 are the Finder comparison's navigation and panel points.
- `mc-parity.md` and `file-manager-comparison.md` list the type-to-search as partly present (Alt+printable); finding 221 disagrees. Neither was edited here.

### Suggested order

1. Findings 222 and 225 (small).
2. Findings 202, then 203 with 223.
3. Findings 221, then 224.

## File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe

Scope: `TransferDialog`, `DeleteDialog`, `RenameDialog`, `MultiRenameDialog`, `ConflictPromptDialog`, `TransferProgressDialog`, `WipeDialog` and the operations behind them. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Two High findings: replacing a folder on a move or rename deletes the folder that was there (184), and Esc on the progress window does not stop the item in hand (185).
- The free-space check, undo of multi-rename and moves, delete progress and a guard against a second Enter on the wipe are missing (186, 187, 190, 191).
- An operation clears the marks in both panels (53), and the first error ends a batch (188).
- Wins: operations run off the key handler and the overwrite question has no default answer.

### Findings

184. **Replacing a folder on a move or rename deletes the folder that was there, and the question speaks of a file** - Severity: **High**. Kind: usability (error prevention, data loss).
   - Where: [FileSystemService.cs:188](../../iTerminal.Infrastructure/Services/FileSystemService.cs) (`Directory.Delete(target, recursive: true)`, then `Directory.Move`), [ShellViewModel.cs:190](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (the same question for a folder as for a file), [FileConflictResolver.cs:53](../../iTerminal.Application/Services/FileConflictResolver.cs), [FileOperationModels.cs:38](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs) ("Overwrite files that are already there"), `:360` (the same in Rename). Survey items 196 and 198.
   - Problem: with `photos` on both sides, F6 asks "photos is already in the target folder."; Overwrite, or the ticked box, removes the whole target folder, past the Recycle Bin, before the source takes its place. A copy of the same folder merges into it, so the same answer means two things. Heuristic: Error prevention, Consistency.
   - Improvement: for a folder target, say what will happen ("The folder photos exists. Replace it and delete what is in it, or merge?") with Merge as a choice; send the replaced folder to the Recycle Bin where there is one; change the box label to name folders. Move the old folder aside and delete it only after `Directory.Move` has succeeded: .NET cannot move a directory across volumes, so there the delete would be followed by a failure (**unverified**). Test with a folder that holds a file the source does not have.
   - Effort: M.

185. **Esc on the progress window does not stop the item being copied, and the result says it was copied** - Severity: **High**. Kind: usability (error recovery, feedback).
   - Where: [TransferProgressDialog.cs:36](../../iTerminal.Presentation.Xaml/Dialogs/TransferProgressDialog.cs) (`Close` cancels and closes), [ShellViewModel.cs:176](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (the token is checked once per top-level row), `:203` and `:219`, [IFileSystem.cs:36](../../iConsole/Interfaces/IFileSystem.cs) (the default overload ignores the token, and `FileSystemService` does not override it).
   - Problem: for one large folder or file, the usual case, Esc takes the window away, the copy runs to its end, and the status line says "Copied". A move still removes the source. With several rows, Esc does stop before the next one, and it does so at one press with no question and no way to leave the copy running. Heuristic: Visibility of status, User control.
   - Improvement: walk folders file by file in the app and pass the token down to a stream copy for large files; keep the window up with "Stopping…" until the work ends; on Esc ask "Stop the copy? y/n", and offer a key that hides the window and leaves the copy running, as the console progress window does. Test with a fake file system that blocks in a folder copy, then presses Esc.
   - Effort: M to L. **Unverified** at run time; the token path was read.

186. **A delete shows nothing while it runs, and no file operation reaches the task manager** - Severity: **Medium**. Kind: usability (feedback).
   - Where: [FileCommands.cs:61](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (`Begin` is a bare `Task.Run`), `:54` (a second F8 while one runs does nothing), [ShellViewModel.cs:323](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) to `:343` (no progress, `CancellationToken.None`).
   - Problem: after Enter on a large folder the panel looks unchanged until the delete ends. Nothing says it is running, nothing can stop it, and F8 pressed again is ignored without a word. F9 does not list it, the tab shows no progress, and quitting asks only about task-manager tasks, so it can cut a delete or a hidden transfer off (**unverified** for quit). Heuristic: Visibility of status, User control.
   - Improvement: run copy, move and delete as `BackgroundTask`s through `TaskManager`, or give delete the progress window that transfers have; say "Another file operation is running" when `Begin` refuses.
   - Effort: M.

187. **A copy starts without checking that it fits** - Severity: **Medium**. Kind: usability (error prevention).
   - Where: [ShellViewModel.cs:151](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`TransferAsync` measures bytes for the bar and compares them with nothing), [TransferSpaceGuard.cs:15](../../iTerminal.Presentation/Tasks/TransferSpaceGuard.cs) (used only by the task classes the XAML commands no longer run). `mc-parity.md` still lists "free-space guard before a copy".
   - Problem: a copy larger than the free space runs until the disk is full and ends in the system's error, possibly with a partial file left (**unverified**). Heuristic: Error prevention.
   - Improvement: after `Measure`, compare the total with `IFreeSpaceFileSystem` for the target and ask before starting, reusing the guard's texts.
   - Effort: S to M.

188. **The first error ends the whole batch, and the panels are not listed again** - Severity: **Medium**. Kind: usability (error recovery).
   - Where: [ShellViewModel.cs:225](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (only cancellation is caught; `Reload` is after the loop, not in a `finally`), `:336` to `:343` (the same for delete), [MainScreen.cs:740](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs) (`RunReportingAsync` logs and shows any exception that is not a cancellation). Midnight Commander offers ignore, ignore all, retry or abort; survey item 180.
   - Problem: one locked file in two hundred stops the rest. The message does not say how many were done, there is no Retry or Skip, and the rows already moved or deleted stay listed. `MultiRenameAsync` already relists in a `finally`. Heuristic: Error recovery.
   - Improvement: catch per row, ask through `IErrorPromptService` (Skip, Skip all, Retry, Cancel), relist in a `finally`, and end with "Copied 199 of 200; not report.docx: in use".
   - Effort: M.

53. **Every operation clears the marks in both panels, the skipped and the other panel's included** - Severity: **Medium**. Kind: usability (error recovery).
   - Where: [PanelModel.cs:39](../../iTerminal.Presentation.Xaml/Models/PanelModel.cs) (`Relist` keeps the cursor by name and not the marks), [FilePanel.cs:92](../../iTerminal.Presentation.Xaml/Controls/FilePanel.cs), [ShellViewModel.cs:545](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`Reload` reads both panels). Midnight Commander keeps failed and skipped files tagged (see Surveys).
   - Problem: rows skipped at a conflict or left by a cancel lose their mark, so the batch cannot be repeated on the rest. Marks made in the other panel vanish after an F7 or a rename on this side. Heuristic: Error recovery, User control.
   - Improvement: in `Relist`, carry `IsMarked` over by name, then clear only the rows the operation finished.
   - Effort: S. **Unverified** at run time.

189. **The progress bar moves once per top-level item** - Severity: **Medium**. Kind: usability (feedback).
   - Where: [TransferProgressModel.cs:85](../../iTerminal.Presentation.Xaml/Models/TransferProgressModel.cs) (`RowDone`), [ShellViewModel.cs:219](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs); its class comment says so.
   - Problem: copying one folder of thousands of files, or one large file, between local folders shows 0% and "Files: 0/N" until it is over, which looks like a hang. Copies off a drive do report bytes. Heuristic: Visibility of status.
   - Improvement: the per-file walk of finding 185 gives a count and the current file name; report bytes through the `StreamToAsync` progress that the drive path already uses.
   - Effort: S once 185 is done.

190. **The menu says "Undo rename or move", and only one single rename can be undone** - Severity: **Medium**. Kind: usability (error recovery), consistency.
   - Where: [MainScreen.xaml:51](../../iTerminal.Presentation.Xaml/Screens/MainScreen.xaml), [ShellViewModel.Panels.cs:128](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.Panels.cs), [ShellViewModel.cs:355](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`_renamed` is set only here), `:430` (`MultiRenameAsync` records nothing). `mc-parity.md` lists undo of rename, multi-rename and dialog moves. Survey item 198.
   - Problem: after a multi-rename or an F6 move, Ctrl+Z says "Nothing to undo." or, worse, undoes an older rename. Heuristic: Error recovery, Consistency.
   - Improvement: record the list of done (from, to) pairs of the last rename, multi-rename or move and undo them in reverse, or forget the older record when another operation runs and rename the menu entry.
   - Effort: M.

191. **A second Enter wipes at once, before the total is shown** - Severity: **Medium**. Kind: usability (error prevention).
   - Where: [ProtectModels.cs:410](../../iTerminal.Presentation.Xaml/Models/ProtectModels.cs) (`Confirm` runs on the second call with no time or count check), [ProtectDialogs.cs:164](../../iTerminal.Presentation.Xaml/Dialogs/ProtectDialogs.cs). Nothing ignores a repeated Enter.
   - Problem: Enter pressed twice, or held long enough to repeat, destroys the files before the user has read the warning or the "written in total" line, which is counted in the background. Heuristic: Error prevention.
   - Improvement: ignore an Enter within 400 ms of arming and until `Measure` has ended, with an injected `ITimeProvider`; better, arm with Enter and run with Y. Test both.
   - Effort: S. **Unverified**: key repeat was not traced.

47. **The overwrite question names the file but not what differs, and it opens on the tick box** - Severity: **Medium**. Kind: usability.
   - Where: [FileConflictResolver.cs:53](../../iTerminal.Application/Services/FileConflictResolver.cs), [ConflictPromptDialog.cs:39](../../iTerminal.Presentation.Xaml/Dialogs/ConflictPromptDialog.cs) (`InitialFocus => ApplyToAllBox`), [ConflictPromptDialog.xaml:9](../../iTerminal.Presentation.Xaml/Dialogs/ConflictPromptDialog.xaml) (fixed white on dark red). Survey item 193.
   - Problem: Keep newer and Keep larger are offered without either side's date or size, which mc and Microsoft's guidance both put in this question. Enter does nothing on the tick box, which takes Space only (**unverified** in the dialog). Heuristic: Recognition rather than recall, Consistency.
   - Improvement: two lines, "Source: 12.3 MB, 2026-11-14 10:02" and "Target: ...", from the two URLs; focus Skip first; take the error colours from the theme.
   - Effort: S to M.

46. **The multi-rename preview cannot be scrolled from the keyboard** - Severity: **Medium**. Kind: usability, accessibility.
   - Where: [FileOperationDialogs.cs:353](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (`PreviewList.CanFocus = false`), [MultiRenameModel.cs:110](../../iTerminal.Presentation.Xaml/Models/MultiRenameModel.cs) (the reason is trailing text in one colour).
   - Problem: Rows below the first screenful cannot be read with the keyboard, so a blocked or duplicate name there is counted and not found; with long names the reason falls past the right edge (a preview cut at 500 rows says how many more there are). Heuristic: Keyboard, Error prevention.
   - Improvement: forward Up, Down, PageUp and PageDown from the three boxes to the list; start a row that will not be renamed with `!` and colour it with `ColorScheme.Error`.
   - Effort: S to M.

192. **Much of what these dialogs and their results say is English only** - Severity: **Medium**. Kind: localization.
   - Where: [FileOperationModels.cs:246](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs) ("Delete N items", "Delete folder"), `:412` and the other validation messages, [FileOperationDialogs.cs:124](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (dialog titles), [ProtectModels.cs:354](../../iTerminal.Presentation.Xaml/Models/ProtectModels.cs) (the whole wipe screen), [TransferProgressModel.cs:125](../../iTerminal.Presentation.Xaml/Models/TransferProgressModel.cs) ("Files:", "Size:"), `:46` (`Progress.CancelFooter` has no key in any `.resx` file), [ShellViewModel.cs:233](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (result lines), [GitModel.cs:272](../../iTerminal.Presentation.Xaml/Models/GitModel.cs).
   - Problem: a German or Hungarian user reads a translated form with an English title, error, warning and result; the text that says a wipe cannot be undone is among them. Heuristic: Consistency, Error recovery.
   - Improvement: `UiText.Get` with keys in all six files, the file operations first and the warnings before the status lines; add a test that opens each dialog in `de`.
   - Effort: M.

49. **A folder is deleted with no word of how much is in it** - Severity: **Low**. Kind: usability (error prevention).
   - Where: [FileOperationModels.cs:237](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs) (Recursive starts ticked), `:233` (several items are one line, "N items: a, b, c"), [FileOperationDialogs.cs:104](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (the box is scrolled to its end). Survey item 198.
   - Problem: One Enter removes a tree whose size is unknown, and for a long selection only the last names are in view (the permanent delete itself is named on the button and a warning line). Heuristic: Error prevention.
   - Improvement: count files and bytes on a worker (`ShellViewModel.Measure`) and show "N files, X" when it lands.
   - Effort: S to M.

50. **The German "not available here" line is cut where it says the delete is for good** - Severity: **Low**. Kind: localization, resilience to size. **Unverified**: arithmetic, not drawn.
   - Where: [DeleteDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/DeleteDialog.xaml), key `Field.MoveToRecycleBinNotHere` (77 characters in German; the form is 74 cells on an 80-column dialog, two of them the check mark).
   - Problem: the end of the sentence is lost. The new warning line under the boxes says it again, which lowers the harm. Heuristic: Localization.
   - Improvement: shorten the German text; add a test that each translation fits 72 cells.
   - Effort: S.

54. **The rename dialog's key hints leave out Shift+Tab** - Severity: **Low**. Kind: consistency.
   - Where: [FileOperationDialogs.cs:134](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (it replaces the form's hints).
   - Problem: F1 lists fewer keys here than in the sibling dialogs. Heuristic: Consistency.
   - Improvement: yield `base.GetKeyHints()` between Enter and Esc.
   - Effort: S.

214. **A second operation of the same kind is dropped without a word while the first runs** - Severity: **Low**. Kind: usability (feedback).
   - Where: [FileCommands.cs:61](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) to `:66` (`Begin` returns false), for example `:337` (delete ignores the result).
   - Problem: a delete shows no progress (finding 186), so the user presses F8 again, confirms, and nothing happens. Heuristic: Visibility of status.
   - Improvement: when `Begin` returns false, say "Still working on the previous operation" on the status line.
   - Effort: S

### What works well

- Copy, move, delete and rename run on a worker ([FileCommands.cs:67](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs)), and a failure of any type reaches a message box and the log.
- The delete dialog starts on the Recycle Bin or Trash where there is one; without it the button reads "Delete for good" in the error colour with a warning line, and the title and colour follow the tick at once.
- The overwrite question has no default button, offers Skip, Rename, Keep newer and Keep larger with a letter each, and Esc cancels the run.
- A folder cannot replace itself or a folder it is inside ([FileSystemService.cs](../../iTerminal.Infrastructure/Services/FileSystemService.cs)).
- The rename box selects the name without its extension; multi-rename plans from names alone, so typing never waits for the disk.
- The transfer box holds the full target path for one item, shows it under the box and accepts a new name; the typed error clears when the user types.
- The wipe dialog keeps its footer to the keys of the phase and says what an overwrite cannot reach.

### Research cross-reference

- Survey items 193 and 196 to 198 are the design side of findings 47, 184, 185, 188 and 190.
- Survey item 182 (a read-only run) would gate these commands.
- Layout decisions needed first: the folder question of finding 184 and a hide key for the progress window (finding 185).

### Suggested order

1. Findings 53, 191, 187, 214, 50 and 54 (small).
2. Findings 184, then 185 with 189.
3. Findings 188, 186, 190, 47, 46, 192, then 49.

## Music player: F3 music viewer, playlist and catalog panels, audio output

Scope: the XAML F3 music viewer and the playlist and catalog panels. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Polish only: English text (62), idle-pass work (63), wide characters (64).

### Findings

62. **The music viewer speaks English only, and the catalog names untagged folders in English** - Severity: **Low**. Kind: localization, accessibility.
   - Where: [MusicViewerModel.cs:12](../../iTerminal.Presentation.Xaml/Models/MusicViewerModel.cs) (`Footer`), `:142` to `:151` (tag text and playback line), [MediaDialogs.cs](../../iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs) (`GetKeyHints`), [MusicLibraryEntry.cs:19](../../iTerminal.Domain/Data/Music/MusicLibraryEntry.cs).
   - Problem: in the five other languages the viewer's text, hints and the "Unknown artist" and "Unknown album" folders stay English. Heuristic: Localization.
   - Improvement: take the strings from `UiText.Get` with keys in all six `.resx` files and translate the two folder names at display time.
   - Effort: S.

63. **The music viewer formats its playback and progress lines on every idle pass** - Severity: **Low**. Kind: performance.
   - Where: [MusicViewerModel.cs:135](../../iTerminal.Presentation.Xaml/Models/MusicViewerModel.cs) (`Tick` builds both lines, the progress one through `ProgressText.Line`), [MediaDialogs.cs](../../iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs) (`OnIdle`).
   - Problem: Two strings are built on every idle pass while the viewer is open, although they change once a second. **Unverified** (no measurement). Heuristic: Performance.
   - Improvement: Build them only when the state, the second, the volume or the width moved.
   - Effort: S. **Unverified**: no frame timing.

64. **Wide characters, a short terminal and a half-width footer are not handled** - Severity: **Low**. Kind: accessibility, resilience to content.
   - Where: [LinesControl.cs:33](../../iTerminal.Presentation.Xaml/Controls/LinesControl.cs) (tag rows cut by characters), [ContentModelMusicPlaylist.cs:551](../../iTerminal.Presentation/Model/ContentModels/ContentModelMusicPlaylist.cs) (`header.Length`), `:577` (the long footer).
   - Problem: wide titles break the columns, and in a narrow panel the middle of the footer (volume, repeat, shuffle) is what is cut. Heuristic: Resilience.
   - Improvement: use `TextWidth` in `LinesControl` and the header, and drop the footer hint before the state.
   - Effort: S to M. **Unverified**: all three by reading only; a `ScreenBuffer` test with a CJK title and an 80x12 buffer would show them.

### What works well

- One shared player: viewer, panels and queue agree, and seek applies only to the cued file.
- Tags are read on a background task.
- A refused action says why in the status line.

### Research cross-reference

- Library comparison item 110 (scrolling text) still fits the narrow playlist header.

### Suggested order

1. Findings 62 and 63, then 64.

## Dialog set: tables, live data and labels across the dialogs

Scope: tables, live data and labels across the XAML dialogs (a text search over dialog, model and page files, and a close read of the mail, benchmark, torrent and system information dialogs; not every dialog was read). Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- The largest gap is localization (207).
- The Torrent list does not fit 80 columns (69).

### Findings

207. **Many XAML screens are English only** - Severity: **Medium**. Kind: localization.
   - Where: [GitDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/GitDialog.cs) with `GitModel.cs` (no localizer call), [ViewerDialog.cs:151](../../iTerminal.Presentation.Xaml/Dialogs/ViewerDialog.cs), [TorrentsDialog.cs:50](../../iTerminal.Presentation.Xaml/Dialogs/TorrentsDialog.cs), [MediaDialogs.cs](../../iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs), [FormatViewerModel.cs:11](../../iTerminal.Presentation.Xaml/Models/FormatViewerModel.cs). A text search of each dialog file with its page and same-named model found no localizer call for 28 files in `Dialogs/` at `61bf425c`; a few of those, such as `MessageDialog` and `PromptDialog`, only show the caller's text. The newer AI screens are half translated: [AiModelsDialog.cs:16](../../iTerminal.Presentation.Xaml/Dialogs/AiModelsDialog.cs) (title and buttons), [AiModelsModel.cs:409](../../iTerminal.Presentation.Xaml/Models/AiModelsModel.cs) (header rows and status lines), [ApprovalModel.cs:13](../../iTerminal.Presentation.Xaml/Models/ApprovalModel.cs) (the approval title and hint) and the field labels of [AiMcpServerDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/AiMcpServerDialog.xaml) and [AiAgentDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/AiAgentDialog.xaml).
   - Problem: a user of German, French, Spanish, Italian or Hungarian gets translated menus and then English titles, labels, questions and key hints. `CLAUDE.md` asks for a key in all six files for every new string. Heuristic: Consistency, Localization.
   - Improvement: one increment per dialog family, moving literals to `UiText.Get`; add a test that switches the language and draws each dialog, comparing with the English frame.
   - Effort: L

69. **The Torrent manager has fixed columns that are cut on an 80-column screen, and no sort** - Severity: **Medium**. Kind: usability
   - Where: [TorrentsModel.cs:10](../../iTerminal.Presentation.Xaml/Models/TorrentsModel.cs) (the row format, about 98 cells), `:54` (`NameWidth = 45`), [TorrentsDialog.cs:68](../../iTerminal.Presentation.Xaml/Dialogs/TorrentsDialog.cs) (width at most 100).
   - Problem: at 80 columns the upload rate and the peers are off the right edge; the name column does not follow the width; the list cannot be sorted. Heuristic: Resilience to size. **unverified**: arithmetic from the format string.
   - Improvement: compute the name width from the list width, or bind a `Table<T>` with a sort.
   - Effort: S. **Unverified**: whether `Draw` and the base footer both paint the key line today; a render dump of the Torrent dialog would settle it.

68. **Two dialogs still paint their tables by hand: the mail inbox and message headers, and the benchmark results** - Severity: **Low**. Kind: consistency, maintainability.
   - Where: [MailDialog.cs:1033](../../iTerminal.Presentation.Xaml/Dialogs/MailDialog.cs) (header string with its spaces baked in), `:1056` (rows), `:1067` to `:1070` (`PadRight(9)`), `:1156` (`Put` cuts by characters), [BenchmarkDialog.cs:244](../../iTerminal.Presentation.Xaml/Dialogs/BenchmarkDialog.cs).
   - Problem: each dialog measures its own columns and pads text to them. A column cannot be sorted by a header click, a value that is longer than its column is cut by hand, and a wide character misaligns the row. Heuristic: Consistency, Data binding. The same job is done by `Table<T>`, which binds to a `ConcurrentObservableCollection`, redraws on `CollectionChanged`, and already has `SortColumn`/`SortRequested`, which `ProcessManagerDialog` uses.
   - Improvement: convert the mail inbox to `Table<MailListing>` with the listings applied on the UI thread in `OnIdle` (the inbox is written from a worker thread and needs that hand-off first), and the message headers to a `KeyValueList` (recommended); keep the benchmark's prompt, overall score and notes as text and make only the probe rows a table, which changes the 22-row test (recommended), or record the report as not a table. Each conversion needs its localized column headers in all six `.resx` files, inserted in sorted order, and its own tests.
   - Effort: M per dialog. **Unverified**: neither conversion has a test that reads a row back from the table yet.

### What works well

- Lists are bound `ItemsListBox` or `Table` controls in most dialogs.
- Workers park results for `OnIdle`.

### Research cross-reference

- No research item covers dialog tables.

### Suggested order

1. Findings 69.
2. Findings 207, one dialog family at a time.
3. Findings 68.

## Menus: menu bar, drop-downs, context menu and the file panel's right-click menu

Scope: the menu bar and drop-downs (`iConsole`) and the XAML panel menu (`ContextMenuPopUp`). Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- A command that cannot run closes the menu in silence (79), and the menu letters are colour only (78).

### Findings

79. **A menu entry cannot be disabled, and a command that cannot run closes the menu and says nothing** - Severity: **Medium**. Kind: usability, feedback.
   - Where: [MenuItem.cs:596](../../iConsole/Controls/MenuBar/MenuItem.cs) (the result of `RunAsync` is ignored and the menu closes).
   - Problem: Edit and File entries that need a file (Copy, Delete, Compress) or a drive that is not there are drawn as if they could run. The file keys say "Nothing selected" (`NothingToActOnTest`), but an entry that runs the same command from the menu may close the menu with no message, and a command that throws leaves no sign on screen. Heuristic: Feedback and visibility of status, Error prevention and recovery (Nielsen heuristics 1 and 9).
   - Improvement: when the drop-down opens, mark entries whose `CanExecute()` is false as disabled (drawn faint, skipped by Up and Down, as `ContextMenu` does); and when `RunAsync` returns false or throws, raise a toast through `INotificationService`. Measure the cost of 60 `CanExecute` calls on open first.
   - Effort: M. **Unverified**: which menu commands refuse without their own message; a `ConsoleAppDriver` test that chooses Copy from the Edit menu on the `..` row would show it.

78. **The menu bar shows its Ctrl+letter only by colour, and a translated title often has no such letter** - Severity: **Medium**. Kind: accessibility, localization.
   - Where: [MenuItem.cs:841](../../iConsole/Controls/MenuBar/MenuItem.cs), [ConxelString.cs:196](../../iConsole/Display/ConxelString.cs) (colour only, and nothing when the title lacks the letter), [MainScreen.xaml:10](../../iTerminal.Presentation.Xaml/Screens/MainScreen.xaml) (the letters).
   - Problem: the Ctrl+letter is shown by colour only, a translated title often lacks the letter, and in the Dark and Mainframe themes the letter is black on black (finding 205). Heuristic: Discoverability, Accessibility.
   - Improvement: let `HighlightHotKey` also set `IsUnderline` (as `ContextMenu` does), and when the title lacks the letter draw a suffix such as `Werkzeuge(T)` in the bar. The width code in [IndicatorMenuBar.cs:104](../../iTerminal.Presentation.Xaml/Controls/IndicatorMenuBar.cs) and the click code in `MenuBar` read `Text.Length`, so keep the suffix inside the title text, not in the draw only.
   - Effort: S to M. Related: the `&` marker for menu titles (console survey item 147) would give each language its own visible letter, but the keys would then differ by language, which `key-patterns.md` argues against; keep the key fixed and show it.

74. **The panel menu is one long unsorted run of text rows, with no groups or letter keys** - Severity: **Medium**. Kind: usability.
   - Where: [MainScreen.ContextMenu.cs:30](../../iTerminal.Presentation.Xaml/Screens/MainScreen.ContextMenu.cs) to `:104` (no separator and no hot key among the entries).
   - Problem: on a local file with three open-with and three edit-with programs the list can reach about 27 rows (Open, six programs, and up to 20 commands from View to Properties). There is no gap between "look at it", "change it", "pack it" and "dangerous" (Delete, Secure wipe sit between Move and Properties with no break), and no letter picks an entry although `ContextMenu` supports both. Heuristic: Error prevention (a destructive entry beside harmless ones), Efficiency.
   - Improvement: add `ContextMenuItem.Separator()` between look, change, pack and remove entries, and `&` hot keys.
   - Effort: M.

77. **The drop-down menus have no letter jump, page keys or mouse wheel** - Severity: **Low**. Kind: usability, efficiency.
   - Where: [MenuItem.cs:780](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:802` (Up, Down, Enter, Home, End, Left, Right, Esc; no page keys, letter jump or wheel).
   - Problem: on 80x24 the top level of Tools still shows about 20 rows with the six submenus at the bottom, and a mouse user cannot scroll a drop-down at all. Reaching "Tetris" is Tools, Down to Games, Right, then Down presses. The key hint line of an open menu (`MenuItem.cs`) does not name the command palette (Shift+F1), which is the real fast path; the Help menu lists it. Heuristic: Efficiency, Discoverability, Consistency (the context menu jumps by letter, the menu does not).
   - Improvement: in `MenuItem.HandleKeyEventAsync` add PageUp, PageDown and a first-letter jump (the code of `ContextMenu.JumpToLetter`, moved to a shared helper in `iConsole`), handle `WheelDelta` and hover next to `HandleDropDownClickAsync`, and add "Shift+F1 Command palette" to the open-menu hints. Test: Tools menu at 80x24, press "G" on the top level, the cursor is on Games.
   - Effort: M.

83. **Esc in a drop-down submenu closes the whole menu** - Severity: **Low**. Kind: consistency.
   - Where: [MenuItem.cs:802](../../iConsole/Controls/MenuBar/MenuItem.cs) (Esc closes the whole menu).
   - Problem: Left goes back one level, Esc closes every level. Heuristic: Consistency, user control (`CLAUDE.md`: one layer at a time). **unverified** at run time.
   - Improvement: make Esc close the open submenu first.
   - Effort: S.

82. **Menu widths and click positions count characters, not cells** - Severity: **Low**. Kind: resilience to content.
   - Where: [MenuBar.cs:114](../../iConsole/Controls/MenuBar/MenuBar.cs) and `:126`, [MenuItem.cs:88](../../iConsole/Controls/MenuBar/MenuItem.cs), [ContextMenuModel.cs:90](../../iTerminal.Presentation.Xaml/Models/ContextMenuModel.cs) to `:115`.
   - Problem: a title or an entry with a wide character (a CJK or emoji name from a plugin or a program name in "Open with") is counted as one cell, so the drop-down is too narrow and a click lands on the wrong title. The six shipped languages are all narrow, so nothing is wrong today. Heuristic: Resilience to content.
   - Improvement: replace `.Length` with `TextWidth.Of` in the width and hit-test code, and pad with the same helper. Test: a title with two wide characters, the drop-down has the right width and a click on its last cell opens it.
   - Effort: S.

81. **Draw of an open drop-down allocates on every frame** - Severity: **Low**. Kind: performance.
   - Where: [MenuItem.cs:83](../../iConsole/Controls/MenuBar/MenuItem.cs) (`GetEntryColumns` builds a list and formats each chord on every draw).
   - Problem: with the Tools menu open the pass does about 120 small allocations per frame for text that does not change while the menu is open. The cost is small against the 200 ms budget, but the menu is redrawn on every frame the layer is repainted. Heuristic: Performance.
   - Improvement: compute the column widths and the formatted entries once in `OpenMenu` (and again in `Localize`), and cache the parsed title in `ContextMenuItem`. Measure before and after with the profiler agent before spending time on it.
   - Effort: S. **Unverified**: no timing was taken.

80. **Ctrl+H opens the Help menu, and some terminals send that byte for Backspace** - Severity: **Low**. Kind: usability, consistency with the key rules.
   - Where: [TerminalInputUtf8Decoder.cs:812](../../iConsole/Inputs/TerminalInputUtf8Decoder.cs) (a byte below 0x20 becomes Ctrl+letter, so 0x08 is Ctrl+H), `MainScreen.xaml` (Help is Ctrl+H).
   - Problem: the project already avoids Ctrl+M because a TTY sends the same byte as Enter. Ctrl+H is the same case for Backspace on terminals whose Backspace sends 0x08 (some serial and older SSH set-ups). There Backspace in a place that does not consume it would open the Help menu. Heuristic: Keyboard and focus.
   - Improvement: record it in `key-patterns.md` and check on such a terminal with a key trace. If confirmed, decode 0x08 as Backspace when no Ctrl was reported another way, and leave the Help menu on F1 and Ctrl+Shift letters.
   - Effort: S. **Unverified**: no terminal with a 0x08 Backspace was available; a key trace would confirm what arrives.

### What works well

- The panel menu offers only what can run, takes its titles from resource keys, shows keys from the commands, is modal and restores the focus.
- Its highlight skips separators and follows the pointer.

### Research cross-reference

- None beyond the findings.

### Suggested order

1. Findings 83, 82, 80 (small).
2. Findings 79 and 78.
3. Findings 74 and 77, then 81.

## F3 viewer and F4 editors

Scope: the XAML F3 text viewer, F4 text and hex editor, the format viewer footer and the F4 Office editor. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Large files are read on the key path (204).
- The XAML viewer lacks code pages, wrap, follow, log history and the query line (206).
- Win: the F4 editor keeps a file's encoding and line ending, and the Office editor brackets the current cell.

### Findings

204. **F3 and F4 read the whole file on the key path with no size limit** - Severity: **High**. Kind: performance.
   - Where: [MainScreen.cs:987](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs), [ViewerModel.cs:78](../../iTerminal.Presentation.Xaml/Models/ViewerModel.cs) and `:101`, [EditorModel.cs:35](../../iTerminal.Presentation.Xaml/Models/EditorModel.cs), [FileSystemService.cs:149](../../iTerminal.Infrastructure/Services/FileSystemService.cs) (`File.ReadAllBytes`, returned as a finished task).
   - Problem: F3 on a large log or a disk image freezes the screen while the bytes are read, decoded and split, holds several copies in memory, and above the array limit fails with no message (**unverified**: no large file was opened). Heuristic: Performance (200 ms), Error recovery.
   - Improvement: read on a background task with a "Reading..." state, page large files (`PagedDataSource`) or refuse text mode above a size and open the hex view over a stream.
   - Effort: M to L

206. **The XAML viewer has no code pages, line wrap, follow, log history or query line** - Severity: **Medium**. Kind: usability.
   - Where: [ViewerDialog.cs:149](../../iTerminal.Presentation.Xaml/Dialogs/ViewerDialog.cs) (only F4 and F5), [ViewerModel.cs:101](../../iTerminal.Presentation.Xaml/Models/ViewerModel.cs) (UTF-8 only), [FormatViewerModel.cs:11](../../iTerminal.Presentation.Xaml/Models/FormatViewerModel.cs) (the format viewer footer has no query).
   - Problem: F8, F2, following a growing log, Ctrl+PageUp through earlier logs and the CSV or SQLite query line are described in `media-and-documents.md` and not reachable in the application. A non-UTF-8 file cannot be read correctly in F3 (F4 now keeps the file's encoding). Heuristic: Consistency, Efficiency.
   - Improvement: bring back code pages and wrap first (`TextEncodings`, `TextViewerControl.WrapLines` and the existing commands), then follow and log history, then the query line; correct the architecture page for what is not coming back.
   - Effort: L

### What works well

- The F4 editor keeps a file's encoding, byte order mark and line ending, and refuses a save that would change bytes nobody edited.
- The Office editor writes atomically, asks before a delete, a discard or overwriting a file changed on disk, brackets the current cell and reads and saves off the UI thread.
- The text editor keeps backups on a worker, and the hex view refuses to turn bytes into text that would not round-trip.
- Format viewers read on background tasks.

### Research cross-reference

- Console survey items on viewers are unaffected.

### Suggested order

1. Findings 204.
2. Findings 206.

## List-and-form dialogs: contact manager, environment variables editor, workspace manager

Scope: the XAML contact manager, environment editor and workspace manager, which keep hand-painted lists and one-line forms. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- The contact list re-sorts the store once per row (86, cost not measured).
- The forms have no cursor (88) and environment secrets show in clear (98).

### Findings

86. **The contact list sorts the whole store once per row on every draw and every cursor key** - Severity: **High**. Kind: performance. **Unverified** (cost not measured).
   - Where: [ContactsDialog.cs:110](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) (`Visible` calls `_store.Find` on each read), `:390` and `:485` (the `FindIndex` lambdas that read `Selected`), [Contact.cs:85](../../iTerminal.Presentation/Model/Contacts/Contact.cs).
   - Problem: `Selected?.Id` sits inside the predicate, so it is evaluated for every contact the search walks past, and each evaluation runs `Find`, a filter plus a two-key sort. For a highlight at row k of n contacts the cost is about k sorts of n items, per frame and per key. A few hundred contacts are fine; a few thousand (an imported address book) put the key handler and `Draw` past the 200 ms budget, and holding Down repeats it. Heuristic: Performance.
   - Improvement: read `Selected?.Id` once into a local before the lambda (an S change that removes the factor k). Then keep the sorted, filtered list the way `EnvironmentVariablesDialog.VisibleList` does (`:249`: rebuilt only when the rows or the filter changed), keyed on a change counter in `ContactStore` that `Add`, `Update` and `Remove` move. Test: a store of 3 000 contacts, highlight on the last, one `HandleKeyEventAsync(Down)` and one `Draw` each under 200 ms (assert on `PhaseDurations`), plus a test that the list refreshes after an add.
   - Effort: S for the local, M with the cache.

87. **A path-list variable such as `Path` is edited as one long string** - Severity: **Medium**. Kind: usability.
   - Where: [EnvironmentDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (one-line value form; no list editor).
   - Problem: `Path`, `LD_LIBRARY_PATH`, `PSModulePath` and the like are lists of folders joined by `;` or `:`: changing one entry in the middle means deleting everything after it and typing it again (finding 88), and nothing shows the entries one by one. Heuristic: Efficiency, Error prevention.
   - Improvement: for a path-list variable (a name ending in `PATH`), a second step lists its entries with the separator of the system, so one entry can be added, moved or removed; it needs a layout decision first (inline rows or a second dialog; console survey item 144). Check the sentence in `dialogs.md` ("the highlighted one shown in full under the list") against the wrapped detail, which still cuts a very long value with "…".
   - Effort: L.

88. **The three forms have no cursor, and Esc throws the typed text away** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [ContactsDialog.cs:232](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) to `:266` (paste and delete word exist now; Esc discards), `:285` to `:293` (append only), [EnvironmentDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs).
   - Problem: a typo in the middle means deleting to it and retyping, nothing can be copied, and Esc drops a long edit with no question. Heuristic: Consistency, Error prevention.
   - Improvement: build each form from a `FormPanel` with `TextBox` fields, attached with `AddControl` only while the form is open, as the remote dialog does: five fields for a contact, name and value for a variable (name disabled while changing), one field for a workspace name (`SelectAll()` on open replaces the hand-made "selected" flag). Keep the field-by-field Enter flow through the form's own key handling. Ask "Discard the changes? (y/n)" on Esc when a field differs from its start value, reusing the snapshot comparison from the remote dialog. Test: a character typed in the middle of a field; copy and paste between fields; Esc on an unchanged form goes straight back, on a changed one asks.
   - Effort: M per dialog.

90. **Restoring a workspace checks the folders with blocking calls on the key path and shows no busy state** - Severity: **Medium**. Kind: performance, feedback. **Unverified**.
   - Where: [XamlWorkspaceLayoutService.cs:73](../../iTerminal.Presentation.Xaml/Application/XamlWorkspaceLayoutService.cs) (`Directory.Exists` inside `ApplyAsync`, which has no `await` at all).
   - Problem: a workspace that holds a mapped network drive, a UNC path or an NFS mount that is gone makes `Directory.Exists` wait for the system timeout (many seconds on Windows) inside the key handler's synchronous part. The dialog has already closed, so the screen shows the old panels and nothing says a restore is running. A slow drive panel may do the same through `OpenUrl`. Heuristic: Performance (key handler 200 ms), Feedback and visibility of status.
   - Improvement: run the existence check as `await Task.Run(...)` with a short timeout (a timeout adds the "no longer exists" problem to the list that the toast already reports), and notify "Restoring 'X'…" when the restore starts through the existing `INotificationService`. Confirm with a `ConsoleAppDriver` test whose layout service blocks, asserting that the key handler returns within 200 ms.
   - Effort: S to M.

91. **Messages built in the services and a few labels are English literals, and the form picks its field by matching English words** - Severity: **Medium**. Kind: localization.
   - Where: [Contact.cs:35](../../iTerminal.Presentation/Model/Contacts/Contact.cs), [ContactsDialog.cs:430](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) (`Contains("email")`, `Contains("phone")`), `:137`, [EnvironmentDialog.cs:306](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs:142](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs), `:712`, [XamlWorkspaceLayoutService.cs:15](../../iTerminal.Presentation.Xaml/Application/XamlWorkspaceLayoutService.cs) and `:75`, [SessionEnvironment.cs:24](../../iTerminal.Application/Services/SystemSettings/SessionEnvironment.cs).
   - Problem: a German user sees the English validation text, the English words in the workspace detail line and in the "back, except:" toast, and the English success message after changing a session variable. Once the contact messages are translated, the `Contains("email")` test stops working, and the cursor no longer jumps to the field at fault. Heuristic: Consistency (text), Localization.
   - Improvement: give `Contact.Validate` a result that names the field (an `out` field index or a small enum next to the message), so the dialog never reads the text; take every message from `UiText.Get` with a key in all six `.resx` files in sorted position (the `SysVal.*` messages are the model). Use `DescribeBar` keys, translate the panel names and the two layout-service problems, and use one localized "Any other key" label shared by the three dialogs. Test: switch the language to `de` and assert the contact error and the bar name differ from English.
   - Effort: S to M.

92. **Names, emails and values are cut and padded by UTF-16 length, so CJK, emoji and accented text misalign** - Severity: **Medium**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [ContactsDialog.cs:642](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs), [EnvironmentDialog.cs:1083](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs:743](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (all cut by `.Length`).
   - Problem: a contact named in Chinese or Japanese takes two columns a character, so its row is wider than its column, the email column moves right, and the right edge of the row is cut by the renderer. A workspace or variable name with an emoji does the same. Contacts are the most likely place in the app for non-Latin text. Heuristic: Resilience to content.
   - Improvement: replace each local `Fit`, `Clip` and the clipping half of `Put` with `TextWidth.Fit` (and `TextWidth.Of` for the width of the count in the contact list), the change `CsvGrid` already had. A table conversion (finding 93) gives the same result through `Table<T>`. Test: a row with `日本語` in the name column keeps the email at the same column as an ASCII row.
   - Effort: S per dialog.

93. **The three lists are hand-painted tables, and the workspace header is already out of line with its rows** - Severity: **Medium**. Kind: consistency, maintainability. Same family as finding 68. The header offset is **unverified** (counted by hand, not rendered).
   - Where: [ContactsDialog.cs:537](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs), [EnvironmentDialog.cs:852](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs:631](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (header string) against `:665` (computed widths).
   - Problem: the workspace header places its arrow at column 45 of the row and the rows place theirs at column 53, and a translated header (one resource string) breaks the alignment again. None of the three lists has a scroll bar, a sort by header, or a mouse path beyond a click and the wheel; each dialog re-implements scrolling, mouse hit-testing (`ContactAt`, `VariableAt`, the click maths at `:380`) and highlight-by-id. Heuristic: Consistency, Maintainability.
   - Improvement: convert in this order, each with its own tests and localized column headers in six `.resx` files: the environment variables (`Table<SystemEnvironmentVariable>`, a `SortRequested` on Name; `_loaded` becomes `EmptyText`), the contacts (`Table<Contact>`, the highlight by id stays through `ReplaceAll`), the workspaces (`Table<Workspace>` with the mark, number, name and two location columns). The filter, forms and status lines stay. The `1-9` keys of the workspace list stay as they are.
   - Effort: M per dialog.

95. **The workspace list reads and parses the saved JSON on every draw** - Severity: **Low**. Kind: performance.
   - Where: [WorkspacesDialog.cs:625](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (`ActiveName` inside the draw), [WorkspaceService.cs:30](../../iTerminal.Infrastructure/Services/Workspaces/WorkspaceService.cs).
   - Problem: each frame deserializes every saved layout to learn a name the dialog already has, under the dialog's lock. With nine workspaces the cost is small, so this does not reach the budget, but it repeats on every key and every repaint, and it holds the lock that the key handler needs. Heuristic: Performance.
   - Improvement: use `_activeName` in `DrawList` (the condition at `:626` already checks it), and cache the `SameScreenAs(_now)` result per `Reload` for the rows instead of per row per frame.
   - Effort: S.

96. **Fixed colours, and the active scope is told apart by colour alone** - Severity: **Low**. Kind: accessibility. Related to finding 1.
   - Where: [EnvironmentDialog.cs:850](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (`Color.Cyan` header and the scope strip), [WorkspacesDialog.cs:692](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) and `:699`.
   - Problem: cyan, dark green and dark yellow on a light theme background have low contrast and ignore the theme. On a 16-colour or monochrome terminal the scope strip shows " Session  User  Machine " with no sign of which one is active. The workspace state does carry its meaning in text and in `●` and `○`, which is the right pattern. Heuristic: Accessibility, Consistency.
   - Improvement: use `colorScheme.Foreground` bold or `SelectedForeground` for the header, and the existing `Error` and `DisabledForeground` for the two workspace notes (the text and glyph already say which is which). Show the active scope as `[User]` and the others as ` Machine `, or use `SegmentedControl` (as the remote form does). If a success colour is wanted it is a `ColorScheme` change, one place for every dialog.
   - Effort: S.

97. **Each dialog keeps two key lists, and they differ** - Severity: **Low**. Kind: consistency. **Unverified** (whether the shared footer and the dialog's own last row both appear is not confirmed).
   - Where: [EnvironmentDialog.cs:803](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (`FooterHint`) against `:291` (`GetKeyHints`), and the same pair in the other two.
   - Problem: `GetKeyHints` and the hand-drawn last row are written separately and already differ: the contact form footer leaves out Up/Down, the workspace question hint says "Any other key: Cancel" while its footer says "Esc keep", and the environment footer drops keys by hand with `Split("  ")` (`:830`) instead of `FitHints`. Heuristic: Consistency, Discoverability.
   - Improvement: draw the last row from `GetKeyHints()` through `StringHelper.FitHints` (it keeps the last hint, so put Esc last), as `key-patterns.md` describes for dialogs, and delete the three footer strings. A render dump of each dialog (`ITERMINAL_RENDER_DUMPS=1`) settles whether the shared footer shows as well.
   - Effort: S per dialog.

98. **Environment values are shown in clear, including tokens and keys** - Severity: **Low**. Kind: usability, privacy.
   - Where: [EnvironmentDialog.cs:852](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (rows print every value; no masking), against the masking already in `SystemInfoDialog`.
   - Problem: the Session and User scopes list `GITHUB_TOKEN`, `AWS_SECRET_ACCESS_KEY`, `OPENAI_API_KEY` and the like beside `Path`, in full, on a screen that may be shared or recorded, and the values also reach a render dump. Heuristic: Error prevention, Accessibility (screen sharing).
   - Improvement: reuse the System information rule for secret names (`********`, `V` to show).
   - Effort: S

### What works well

- Esc answers a pending question first and stays in the list.
- Destructive actions ask.
- The environment editor reads and writes off the UI thread.
- Restore failures are reported per panel.

### Research cross-reference

- Console survey items 141 and 144 apply.

### Suggested order

1. Findings 86 (read `Selected` once), 95, 98.
2. Findings 92, 96, 97.
3. Findings 88, 90, 91, 93, then 87.

## Monitoring dialogs: Task Manager, Disk usage and Process manager

Scope: the XAML Task Manager, Disk usage and Process manager. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Disk usage is read-only and can give wrong totals on a system drive (111, 112).
- Task rows say little (110).

### Findings

110. **The Task Manager lists type names and English counts, with no progress and no queued or running mark** - Severity: **Medium**. Kind: usability, localization. **Unverified** at run time (read from source; the tests use a task that overrides `Name`).
   - Where: [TaskManagerModel.cs:10](../../iTerminal.Presentation.Xaml/Models/TaskManagerModel.cs) (a row is the paused mark and `DisplayName`), [BackgroundTask.cs:20](../../iConsole/Tasks/BackgroundTask.cs) (`Subject`, unused), `:77` (progress, unused).
   - Problem: a row is a task or type name with no progress and no queued or running mark, and the XAML application adds few real operations to the list at all (finding 186). Heuristic: Visibility of status.
   - Improvement: draw each row as a state mark (queued, running, paused; words or glyphs with a text fallback), a localized name from `Subject` or the first line of `Description`, and the percentage and remaining time when `ProgressPercentage` is above zero. `BackgroundTask` already has a `Subject` ([BackgroundTask.cs:20](../../iConsole/Tasks/BackgroundTask.cs), "what the task is being done to, in a few words") that the dialog does not read; the dialog can read it and the percentage from `BackgroundTask` (the one family that implements `IBackgroundTask`) or the interface can gain both. Give `CompressTask`, `ExtractTask`, `FolderSyncTask` and the discovery tasks a localized `Name`, turn the plural in `BatchOperationTask` into a `UiText` key with its count, and fold the panel's `Priority.Background` refresh tasks into one "n background refreshes" row, or hide them. Replace the `"[paused] "` literal with a key. Add a `ScreenBuffer` test with a real `BatchOperationTask` and a `CompressTask`, not the test's `NamedTask`.
   - Effort: M.

111. **Disk usage cannot be acted on: `r` rescans the root and drops the user's place, `g` closes the dialog, and nothing deletes** - Severity: **Medium**. Kind: usability (efficiency, feedback).
   - Where: [DiskUsageDialog.cs:75](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) (`Rescan` rescans the whole tree and only remembers the folder); no delete.
   - Problem: a person who reads the picture wants to free the space it shows. They go three levels down to a cache folder, see that it is the problem, and then have to close the view (`g`), delete in the panel, open Ctrl+Shift+F12 again and wait for a full scan of the whole tree, landing on the top level. `r` after a deletion does the same walk and the same jump back to the top, so the dialog's own "measure again" loses the place it was meant to refresh. The footer has no word for deleting. Heuristic: Efficiency, Visibility of status, Consistency with the duplicate finder.
   - Improvement: Two steps, each one `/incremental-improvement`, plus a small one. (1) After a rescan lands, put the cursor back on the row the user was on, not the folder's first row (S). (2) Let `r` re-measure only `_current` with `_service.Start(_current.Path)`, replace that subtree and correct the sizes and counts of its ancestors (M). (3) Add Delete on the row under the cursor with a y/n in the footer, moving to the recycle bin where there is one (`IFileSystemService.DeleteFolder(moveToRecycleBin: true)`, as the duplicate finder does), then re-measure the parent (M to L). The end-to-end suite needs the `SandboxServices` recycle bin.
   - Effort: S for (1), M each for (2) and (3).

112. **The size model counts file lengths, and a scan of a whole system drive has no guard for pseudo-filesystems or other mounts** - Severity: **Medium**. Kind: usability (accuracy), performance. **Unverified** (no scan was run).
   - Where: [DiskUsageService.cs:147](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs), `:179` (only reparse points are skipped), `:199` (`file.Length`).
   - Problem: on Linux, `/proc`, `/sys` and `/dev` are plain directories, not links, so a scan started on `/` walks them. `/proc/kcore` reports a length of about 128 TiB (from memory of Linux behaviour, not measured here), which would put one row above the real contents and turn every percentage into a lie; a network mount under the tree is walked at network speed with a progress line that only counts files. A sparse disk image or database file shows its logical length, not the space it takes. The user is told neither that a mount was crossed nor that a size is logical. ncdu marks such entries (survey item 129) and has a switch for the allocated size. Heuristic: Visibility of status, Error prevention.
   - Improvement: on Unix skip a folder whose mount is a pseudo type (`DriveInfo.DriveFormat` of the mounts `DriveInfo.GetDrives()` returns, the list `DriveInfoJob` already reads) and count it as an unreadable row with the PARTIAL badge; add a "stay on one drive" switch (a key in the footer) that skips any other mount; and say in the totals line that sizes are file lengths, with a key (`a`) that switches to allocated size where the platform gives it. Test with a fake `IDiskUsageService` tree for the badge and a unit test of the mount filter.
   - Effort: M.

113. **The disk usage bar uses fixed colours, one of which is the Default theme's background, and has no legend** - Severity: **Medium**. Kind: accessibility.
   - Where: [DiskUsageDialog.cs:50](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) (`SliceColors` includes blue, the Default background), `:157`.
   - Problem: in the Default theme the fifth biggest entry is blue on a blue background and cannot be seen. The one-row bar has no legend, so no colour is tied to a name, and the rows below do not carry the slice colour, so the bar says "five parts" and nothing more. In the Mainframe theme the bar and the cyan folder rows break the one-hue design. Meaning is carried by colour alone. Heuristic: Accessibility (no colour-only meaning), Consistency (every sibling control takes its colours from `ColorScheme`).
   - Improvement: pick the slice colours from a list that leaves out the scheme's `Background` and `Foreground`, and tie them to the rows by writing a coloured `■` swatch in front of each of the first six rows (the same glyph the legend uses), so the bar maps to the list. Take the cursor row colours from `ColorScheme.SelectedFocusedForeground` and `SelectedFocusedBackground`, the folder rows from `Foreground` (the trailing `/` already marks a folder without colour) and the "other" row from `DisabledForeground`; the `▶` already carries the cursor without colour. Add a `ScreenBuffer` test per theme that no slice colour equals the background.
   - Effort: S to M.

115. **Finished and failed tasks leave the Task Manager at once** - Severity: **Low**. Kind: usability (error recovery). **Unverified** (what the progress window and the error prompt keep was not traced).
   - Where: [TaskManager.cs:191](../../iConsole/Tasks/TaskManager.cs).
   - Problem: a copy that failed while the user was in another dialog is gone from the only screen that lists tasks, and with it the reason. Heuristic: Error recovery, Visibility of status.
   - Improvement: keep the last ten ended tasks in a second group under the running ones, with "done", "cancelled" or the `Error` text, cleared by a key; the dialog already has the Delete question pattern for the running ones.
   - Effort: M.

117. **Disk usage text is not localized, and it keeps two key lists** - Severity: **Low**. Kind: localization, consistency.
   - Where: [DiskUsageDialog.cs:260](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) to `:262` (totals), `:285` ("(empty)"), `:464` (footer) against `:307` (`GetKeyHints`).
   - Problem: the totals line under a folder's name, the most read line of the dialog, stays English in the five other languages, and the footer and the F1 list name different keys (the footer leaves out paging and Home/End). Heuristic: Consistency (text), Localization.
   - Improvement: one `DiskUsage.Totals` key with the size, file and folder counts as arguments (and `DiskUsage.PartialNote`, `DiskUsage.Percent`), in all six `.resx` files in sorted position; use `EmptyText` semantics for the empty folder; draw the footer from `GetKeyHints()` through `FitHints`, as `key-patterns.md` describes.
   - Effort: S.

119. **Disk usage cuts and pads names by UTF-16 length** - Severity: **Low**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [DiskUsageDialog.cs:293](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs).
   - Problem: file and folder names are user data and are the most likely place for CJK and emoji; a wide name pushes the bar, size and percentage columns right and the renderer cuts the row. Heuristic: Resilience to content.
   - Improvement: use `TextWidth.Fit` for the name cell, as `CsvGrid` does; the `FitPath` helper shortens a path by chars too (`Shrink`).
   - Effort: S.

120. **Disk usage rebuilds every line on each idle pass while it scans, and sorts the children several times per key** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
   - Where: [DiskUsageDialog.cs:170](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) to `:190` (`UpdateLines` on every idle pass while scanning), `:195` (`Rows` sorts on each call).
   - Problem: while a scan of a big tree runs, the dialog builds a line list and repaints at the idle rate although the counters change a few times a second; and a folder with thousands of sub-folders is sorted two or three times for each arrow key. Neither reaches the 200 ms budget with normal trees, but both are repeated work. Heuristic: Performance.
   - Improvement: during the scan call `UpdateLines` only when `FilesScanned` or `CurrentFolder` changed; cache `Rows()` per (folder, sort mode) and clear it in `StartScan`, `Enter`, `GoUp` and `S`. Confirm with a `PhaseDurations` test on a fake tree with 20 000 children.
   - Effort: S.

### What works well

- The scan and the process sample run off the UI thread.
- Ending a process asks first and reports a refusal.
- Cancel in the Task Manager asks and names the task.

### Research cross-reference

- Survey items 123, 127, 129 and 132 extend findings 111 and 112.

### Suggested order

1. Findings 117, 119, 120.
2. Findings 110, 113, 112, 111.
3. Findings 115.

## Settings dialog: the eight pages, their text fields and their small-terminal layout

Scope: the XAML Settings dialog (the Audio page was not reviewed). Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Folder boxes save and probe the disk on every keystroke (140).
- Hints are cut on small screens (142).

### Findings

140. **The folder boxes save on every keystroke and call `Directory.Exists` on the key handler** - Severity: **Medium**. Kind: performance, usability (error prevention).
   - Where: [SettingsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) (the Music and Documents boxes bind two-way), [SettingsPages.cs:120](../../iTerminal.Presentation.Xaml/Models/SettingsPages.cs) to `:138` (each keystroke stores the value; the hint calls `Directory.Exists`).
   - Problem: each character typed or pasted runs a disk probe inside the key handler, which on a mapped drive or a UNC path that is asleep can stall past the 200 ms budget, once per keystroke. The same keystroke writes the half-typed path into the setting, and the page's own comment says the indexing job polls that setting: `/` or `C:\` is a real folder, so a path typed from the root can point the indexer at a whole drive for a moment. Heuristic: Performance (blocking I/O in a handler), Error prevention. The GNOME guidance the survey read says to validate a text field when focus leaves it, not while it is typed in.
   - Improvement: write the setting on Enter (`Submitted`) and when the box loses focus, not on each change; keep the typed text as it is until then. Run the `Directory.Exists` check on a background task and park the result for `OnIdle`, with an "Checking…" text meanwhile (the pattern of `EnvironmentVariablesDialog`'s `Outcome`). Esc should still leave the saved value alone.
   - Effort: M. **Unverified**: how often and how soon the indexer reads the setting was not traced; a `ConsoleAppDriver` test that types a path and counts reads would show it.

142. **Hint text is cut at the page edge outside the General page** - Severity: **Medium**. Kind: usability (resilience to size), localization.
   - Where: [TextBlock.cs:34](../../iConsole/Controls/TextBlock.cs) (cuts each line, no wrap), [SettingsDialog.xaml:117](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml), `:131` (`TextBlock`), `:44`, `:57`, `:83`, `:142` (one-line `Label` hints).
   - Problem: Outside the General page the sentence that says when a change takes effect ("Applies the next time iTerminal starts…") ends in the middle of a word on a 42-cell page, and the Music hint with a long default path loses the path. Heuristic: Resilience to size, Feedback.
   - Improvement: make `TextBlock` wrap to its width and use it for the hint lines; test each page at 80x24.
   - Effort: M. **Unverified**: not drawn; widths worked out as in finding 141.

141. **The Background page cuts its labels on an 80-column screen** - Severity: **Low**. Kind: usability (resilience to size). **Unverified**: arithmetic from the layout, not drawn.
   - Where: [SettingsDialog.xaml:89](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) to `:113` (label `Fill 3`, drop-down `Fill 2`).
   - Problem: the drop-downs have room now, but the label gets three fifths of the page, about 25 cells on 80 columns, and the longest labels are over 40 characters, so the reader sees which mode is chosen and not always for what. Heuristic: Resilience to size.
   - Improvement: shorten the labels (drop the repeated name in brackets), or put the drop-down under its label below a width threshold; assert on a drawn page at 80x24.
   - Effort: S.

143. **The folder boxes have no completion and no browse key** - Severity: **Low**. Kind: usability (efficiency).
   - Where: [SettingsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) (bare `TextBox` for both folders).
   - Problem: a path of forty characters has to be typed in full; the hint tells only whether it exists afterwards. Heuristic: Efficiency, Consistency with the folder selector.
   - Improvement: attach the same completion with `WithAutoCompletion`, and let Ctrl+F1 or a "Browse" key choose a folder through the folder selector. Do it after finding 140, since both change the same handler.
   - Effort: S to M.

145. **Two of eight pages only point elsewhere, and the pointers cannot be used** - Severity: **Low**. Kind: usability (discoverability, efficiency).
   - Where: [SettingsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) (the General and Network pages hold pointers as plain text).
   - Problem: The first page the dialog opens on is a list of places where settings are, with one check box; the user must close the dialog and press the key shown, and the pointers cannot be activated. Heuristic: Discoverability, Efficiency, Consistency (the other pages edit what they name).
   - Improvement: Make each pointer line a `LinkLabel`-style row whose Enter closes the dialog and runs the named command through its `Command.RunAsync`; name page 1 for what it holds (for example "Display and themes") and fold page 2 into it, which also frees a number. Keep the numbers stable, or update `Settings.Hint` and the documentation.
   - Effort: M.

### What works well

- Changes apply as made and Esc loses nothing.
- The footer names the page keys.
- Spacer rows collapse on a short terminal.

### Research cross-reference

- Library comparison item 124 and survey item 148 apply.

### Suggested order

1. Findings 142 (wrap in `TextBlock`), then 141.
2. Findings 140, then 143 and 145.

## Settings theme and language pickers: the theme manager and the language dialog

Scope: the XAML theme and language dialogs. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Two Low findings about trying a theme (155) and the letters in the language list (156).

### Findings

155. **The theme manager keeps what the user tried: Esc does not go back, and nothing previews** - Severity: **Low**. Kind: usability (error recovery).
   - Where: [ThemeDialog.cs:31](../../iTerminal.Presentation.Xaml/Dialogs/ThemeDialog.cs) to `:37` (apply and save at once; no preview; Esc does not revert).
   - Problem: To see a theme the user must apply it, and applying saves it for the next start. Esc closes the dialog but leaves the last theme tried in force, so a theme that is hard to read cannot be undone with Esc. Heuristic: User control and error recovery.
   - Improvement: remember the theme at open; apply on Up and Down as a preview without saving (one `GetRootControl()?.Refresh()` per move, as `ApplySelected` already does), save on Enter, and restore the old theme on Esc. If previewing is too costly on a slow terminal, keep Enter and change the footer to say "Esc: close (the theme stays)".
   - Effort: S.

156. **The language dialog takes no letter** - Severity: **Low**. Kind: consistency.
   - Where: [LanguageDialog.cs:64](../../iTerminal.Presentation.Xaml/Dialogs/LanguageDialog.cs) to `:72` (arrows, Home, End, Space, Enter; no type-ahead).
   - Problem: the two pickers opened from neighbouring menu entries still differ in one thing a user feels: a letter jumps to a theme but does nothing in the language list, which has six rows and is the picker a person who cannot read the current language needs most. Which picker stays open (the theme manager) and which closes (the language dialog) is not written in `key-patterns.md`. Heuristic: Consistency.
   - Improvement: show the languages in a `ListBox<LanguageInfo>` and turn on its type-ahead (the list shows each language in its own name, so a letter works in any language), and add one line to `key-patterns.md` on which picker stays open and why.
   - Effort: S.

### What works well

- Both lists show a cursor bar and apply with Enter or Space.
- The language dialog fits a short screen.

### Research cross-reference

- Survey items 153 and 154 (follow the terminal, user themes).

### Suggested order

1. Findings 155, then 156.

## System dialogs: Disk manager, Network manager and System information

Scope: the XAML Disk manager, Network manager and System information. Checked on 2026-12-31 at `61bf425c`; no run-time check.

### Summary

- Consistency and efficiency only; nothing High.

### Findings

166. **The three monitor dialogs answer Esc, the first focus and the key line differently from each other and from the Process manager** - Severity: **Low**. Kind: consistency.
   - Where: [NetworkDialog.cs:106](../../iTerminal.Presentation.Xaml/Dialogs/NetworkDialog.cs) (focus on the table), [ProcessesDialog.cs:107](../../iTerminal.Presentation.Xaml/Dialogs/ProcessesDialog.cs) (focus on the filter), [DiskManagerDialog.cs:156](../../iTerminal.Presentation.Xaml/Dialogs/DiskManagerDialog.cs) (hints, English literals), [DiskManagerModel.cs:183](../../iTerminal.Presentation.Xaml/Models/DiskManagerModel.cs) (a footer of its own).
   - Problem: All three clear the filter on the first Esc, but their first focus and key line differ, and the Disk manager's hints are English. The Disk manager filters only after `/` (its box has `RequiresFocus`), where a letter typed on the other two lists goes to the filter. Heuristic: Consistency.
   - Improvement: pick the Network and Process manager's model, which is the panel's and the better for a short list: a typed letter filters, Esc clears the text first, and the next closes. Give the Disk manager's actions Ctrl+letter or buttons-only keys while the filter has the focus, or make `E`, `F` and `M` need the table focus (the eject question stays). Draw the footer of all three from `GetKeyHints()` through `StringHelper.FitHints`, as `key-patterns.md` ("A dialog's footer shows its status and its keys") describes.
   - Effort: M.

169. **System information has no way to find a word in its report** - Severity: **Low**. Kind: usability (discoverability, efficiency). **Unverified** for the F1 list (the viewer's scroll keys are listed by `TextViewerControl.GetKeyHints`; whether the dialog shows them was not traced).
   - Where: [SystemInfoDialog.cs:102](../../iTerminal.Presentation.Xaml/Dialogs/SystemInfoDialog.cs) (hints for V and Esc only).
   - Problem: The report is well over a screen long, has no find and no section jump, and the key hints name only V and Esc, not the scroll keys. Heuristic: Efficiency. **Unverified** at run time.
   - Improvement: List the scroll keys and Find in `GetKeyHints`, attach the viewer's `SearchModel` and the F3 viewer's find commands the way `FileViewerDialog` does, and add keys that jump to the previous and next section header.
   - Effort: M.

172. **The Disk manager and System information rebuild text more often than it changes** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
   - Where: [DiskManagerDialog.cs:88](../../iTerminal.Presentation.Xaml/Dialogs/DiskManagerDialog.cs) to `:100` and [DiskManagerModel.cs:214](../../iTerminal.Presentation.Xaml/Models/DiskManagerModel.cs) (six detail lines and the summary built on every idle pass), [SystemInfoDialog.cs:241](../../iTerminal.Presentation.Xaml/Dialogs/SystemInfoDialog.cs) to `:251` (the report built twice per sample), `:45` (fixed cyan).
   - Problem: small repeated allocations on the UI thread, and a trend colour that ignores the theme. **unverified** (no timing). Heuristic: Performance.
   - Improvement: rebuild the detail lines only when the cursor or the facts moved; cache the label width; take the colour from `ColorScheme`.
   - Effort: S.

### What works well

- Reads run off the UI thread and the cursor follows its item.
- Eject and Format ask first.
- Secrets are masked in System information.

### Research cross-reference

- Network overview item 5 (Wake-on-LAN) needs a selectable MAC address.

### Suggested order

1. Findings 172.
2. Findings 166 and 169.

## AI dialogs: approval, AI manager, tools, MCP server and agent forms

Scope: `ApprovalDialog`, `AiModelsDialog` (Ctrl+F2), `AiExtensionsDialog`, `AiToolsDialog`, `AiMcpServerDialog`, `AiAgentDialog`, their models, and the approval lines built in `AiExtensions` and `AiPanelTools`. Read on 2027-01-01 at `56c1c4fc`; no run-time check. The AI bar itself was not reviewed.

### Summary

- The approval dialog can cut off what is being approved (243) and takes a `y` typed a moment before it was seen (244).
- At 80x24 the AI manager shows no model rows (245).
- Win: an MCP call is shown whole, wrapped and cleaned of control characters, and Enter never approves.

### Findings

243. **A built-in action can be approved without its targets being readable** - Severity: **High**. Kind: usability (error prevention).
   - Where: [ApprovalDialog.xaml:6](../../iTerminal.Presentation.Xaml/Dialogs/ApprovalDialog.xaml) and `:7` (a one-line summary label and a list that cuts each row; no wrap, no sideways scroll), [AiPanelTools.cs:862](../../iTerminal.Presentation/AI/AiPanelTools.cs) (delete: full URLs), [AiPanelTools.ArchivesAndFolders.cs:440](../../iTerminal.Presentation/AI/AiPanelTools.ArchivesAndFolders.cs) (sync: both URLs in the summary). Survey item 235.
   - Problem: on 80 columns "AI requests moving 3 item(s) from file:///... to the recycle bin. Review every target below." ends mid-path, and a long target loses its end, which is the file name. The user is asked to review what is not on screen. MCP calls do not have this problem, because `ApprovalLines` wraps them. Heuristic: Error prevention, Visibility of status.
   - Improvement: move the `Wrap` helper of `AiExtensions` to a shared place, wrap every request's summary and actions to the dialog's inner width, and put the summary in the list so it scrolls with them. Test at 80x24 with a 150-character path.
   - Effort: S to M. **Unverified**: arithmetic from the layout, not drawn.

244. **A `y` typed as the approval dialog appears approves the action** - Severity: **High**. Kind: usability (error prevention).
   - Where: [ApprovalDialog.cs:43](../../iTerminal.Presentation.Xaml/Dialogs/ApprovalDialog.cs) onwards (the first `y` key approves; no delay, no check that the dialog has been drawn).
   - Problem: the dialog opens when the model decides to act, seconds after the question, while the user may be typing the next one. It takes the keyboard, and the next `y` of a sentence approves a delete, a sync or a tool, and for an MCP tool every later call of it. Heuristic: Error prevention. Finding 191 is the same weakness in the wipe dialog.
   - Improvement: ignore keys until the dialog has been drawn and about 500 ms have passed (`ITimeProvider`), and drop keys queued before it opened. Test with a virtual clock.
   - Effort: S. **Unverified**: confirm with a `ConsoleAppDriver` test that types while a fake model requests an action.

245. **At 80x24 the AI manager has no room for a model** - Severity: **High**. Kind: usability (resilience to size).
   - Where: [AiModelsDialog.cs:42](../../iTerminal.Presentation.Xaml/Dialogs/AiModelsDialog.cs) (four fifths of the screen), [AiModelsDialog.xaml:16](../../iTerminal.Presentation.Xaml/Dialogs/AiModelsDialog.xaml) (the model list is the only `Fill` row, among 19 fixed rows). Survey item 147.
   - Problem: four fifths of 24 rows leaves about 17 inside the frame. The model list gets none, and the last rows, with the Tools & agents and Close buttons, are squeezed out too. Choosing a model is the dialog's main task. The end-to-end tests of this dialog run at 80x30. Heuristic: Resilience to size.
   - Improvement: fill the screen below about 30 rows, drop the four blank rows and fold the four header lines into two, and give the model list a minimum height (`SizeRule.WithMin`). Test at 80x24 with `ScreenBuffer`.
   - Effort: S. **Unverified**: arithmetic from the markup and the `StackPanel` shrink rule, not drawn.

246. **Approving an MCP tool once approves it for the session, unseen and with no way back** - Severity: **Medium**. Kind: usability (error prevention, visibility).
   - Where: [AiExtensions.cs:318](../../iTerminal.Infrastructure/AI/AiExtensions.cs) (the warning line), `:538` and `:556` (`_approved`, kept per server and tool). Survey items 235 to 237.
   - Problem: the only yes allows later calls with any arguments. The user cannot allow one call, cannot see which tools are already allowed, cannot withdraw one except by changing the server or restarting, and later calls run with no sign on screen. The dialog says the scope, which helps. Heuristic: User control, Visibility of status.
   - Improvement: two answers, `Y` for this call and `A` for the session; mark allowed tools in the tools list and let a key withdraw the mark; show the tool's name in the AI bar while it runs. This needs `ConfirmAsync` to return more than a `bool`.
   - Effort: M.

247. **The tools list leaves about eight cells for a description and has no way to read or find one** - Severity: **Medium**. Kind: usability.
   - Where: [AiToolsModel.cs:11](../../iTerminal.Presentation.Xaml/Models/AiToolsModel.cs) (name padded to 32, source to 10, cost to 5), [AiToolsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/AiToolsDialog.xaml) (no detail line, no filter, type-ahead off).
   - Problem: on 80 columns the row is 54 cells before the description starts, so the user turns tools on and off by name alone; a name longer than 32 moves the columns; several dozen tools are walked row by row. Heuristic: Recognition rather than recall, Efficiency.
   - Improvement: add a wrapped detail of two or three lines for the highlighted tool, size the name column from the names, turn on `EnableTypeAhead`, and use `TextWidth.Fit`.
   - Effort: S to M.

248. **Turning a tool on or off can move the list under the cursor** - Severity: **Low**. Kind: usability, consistency.
   - Where: [ItemsListBox.cs:56](../../iConsole.Xaml/ItemsListBox.cs) (new items that do not equal the current one reset the scroll to the top), [AiToolsModel.cs:102](../../iTerminal.Presentation.Xaml/Models/AiToolsModel.cs) (Space replaces the row with a changed record, then selects it).
   - Problem: in a scrolled list the highlighted row jumps to the bottom of the view on every Space, so toggling a run of neighbours means finding the place again. Heuristic: User control.
   - Improvement: in `ItemsListBox.ItemsSource`, keep the scroll position and cursor index when the count is unchanged; this also serves other lists that replace a row. Test: toggle the tenth row of a scrolled list, the first visible row stays.
   - Effort: S. **Unverified**: read from source, not drawn.

249. **Editing an agent's instructions in the form joins all its lines** - Severity: **Medium**. Kind: usability (data loss).
   - Where: [AiAgentModel.cs:29](../../iTerminal.Presentation.Xaml/Models/AiAgentModel.cs) and `:39` (`OneLine`; the original is kept only when the field is untouched).
   - Problem: instructions of several lines, for example copied from an agent file, are shown as one line, and correcting one letter saves them without line breaks. Nothing says so. Heuristic: Error prevention.
   - Improvement: edit Instructions in a multi-line `TextEditorControl`, or refuse to edit a multi-line value in the one-line box and say why.
   - Effort: M.

250. **The server and agent forms do not say how to save or leave, and show fields that do not apply** - Severity: **Low**. Kind: consistency, discoverability.
   - Where: [AiMcpServerDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/AiMcpServerDialog.xaml) (command, arguments and folder beside URL and token; no buttons), [AiAgentDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/AiAgentDialog.xaml), [FormXamlDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/FormXamlDialog.cs) (hints list Tab only).
   - Problem: Enter saves and Esc discards, but neither is on screen; an HTTP server shows three fields it ignores; the form does not say that a token can come from the password store under `ai:mcp:<name>`. Heuristic: Discoverability, Consistency.
   - Improvement: disable the fields of the other transport, add a hint line "Enter: save, Esc: cancel" and one naming the password entry.
   - Effort: S.

251. **A folder path that is refused is lost, and one that does not exist is accepted** - Severity: **Low**. Kind: usability (error recovery).
   - Where: [AiExtensionsModel.cs:311](../../iTerminal.Presentation.Xaml/Models/AiExtensionsModel.cs) to `:325` (`FullPath` runs after the prompt has closed; existence is not checked).
   - Problem: a relative or `~` path closes the prompt and leaves only a status line, so the path is typed again; a mistyped folder is listed as on and gives nothing. Heuristic: Error recovery.
   - Improvement: expand `~`, validate inside the prompt and keep it open, and mark a missing folder in its row after a background check.
   - Effort: S.

### What works well

- An MCP approval names the server and tool, shows every argument wrapped to 70 cells, says how many lines there are, and strips control and format characters.
- `Y` approves, `N` or Esc refuses, Enter does nothing, and closing any other way refuses.
- Model listing, downloads, connection tests and tool discovery run on their own tasks and are cancelled on close.
- Delete asks in the status line; entries from `appSettings.json` are labelled and cannot be deleted.
- The tools list states what the enabled tools cost in tokens and warns when a local model has too little room.

### Research cross-reference

- AI overview item 16 (a shared tool-approval shape) is the place for the richer answer of finding 246.
- Home automation overview item 27 (ask on every call that changes a device) needs findings 246 and 244 settled first.
- Survey items 235 to 238 are the design side of findings 243, 244 and 246.

### Suggested order

1. Findings 244, 245 and 243.
2. Findings 246, 249 and 247.
3. Findings 248, 250 and 251.

## Information widgets: report window and alarms

Scope: `ReportDialog` (Sun and Moon, Earthquakes, Swiss Alerts, Air Quality and UV), `ReportTexts`, `EarthquakeAlarmJob`, `SwissWarningAlarmJob` and their settings. Read on 2027-01-01 at `56c1c4fc`; no run-time check. The weather, stocks, map and other widget windows were not reviewed.

### Summary

- A severe warning is a toast of six seconds that is never repeated (252).
- The report window cannot scroll (253), and outside Switzerland it reports that no warning covers the place (254).
- Win: reports load in the background with a spinner, only the newest load lands, and air quality and UV come with words, not colour.

### Findings

252. **A severe warning or a strong quake is shown for a few seconds and never again** - Severity: **High**. Kind: usability (feedback).
   - Where: [SwissWarningAlarmJob.cs:106](../../iTerminal.Presentation.Widgets/Jobs/SwissWarningAlarmJob.cs) to `:110` (always `Warning`, extreme included), [EarthquakeAlarmJob.cs:108](../../iTerminal.Presentation.Widgets/Jobs/EarthquakeAlarmJob.cs), [NotificationService.cs:54](../../iConsole/Services/NotificationService.cs) (6 s for a warning, 10 s for an error), `:93` of the Swiss job (what stands at start is recorded and not announced). Finding 30, survey item 239.
   - Problem: a user who looks away, is in another window or starts the app after the warning was issued is never told. The toast history has no screen. The app's own wake-up alarm and to-do reminders stay until dismissed. Heuristic: Visibility of status, Consistency.
   - Improvement: pass `Timeout.InfiniteTimeSpan` for severe, extreme and magnitude 6 and above, use `Error` for extreme, as `WatchAlarmJob` does for its alarm, and send the same text through `ITerminalNotificationService`. Announce a standing extreme warning once at start.
   - Effort: S.

253. **A report longer than the window is cut with no sign and no scrolling** - Severity: **Medium**. Kind: usability (resilience to size).
   - Where: [ReportDialog.xaml:5](../../iTerminal.Presentation.Widgets.Xaml/Dialogs/ReportDialog.xaml) (`TextBlock`), [TextBlock.cs:45](../../iConsole/Controls/TextBlock.cs) (rows past the height are not drawn, long lines are cut), [ReportTexts.cs:24](../../iTerminal.Presentation.Widgets.Xaml/Reports/ReportTexts.cs) (up to 25 quakes). Finding 142 is the same control.
   - Problem: on 80x24 the last quakes, or warnings after the first few and the source line, cannot be reached, and nothing says there are more. Heuristic: Visibility of status, Keyboard.
   - Improvement: show the report in the read-only text viewer control, which scrolls and wraps (`TextViewerControl`), or in a `ListBox` of lines. Test: 25 quakes at 80x24, End shows the last.
   - Effort: S to M. **Unverified**: not drawn.

254. **"No warning" and "Alarm on" are shown when nothing can be watched** - Severity: **Medium**. Kind: usability (visibility of status).
   - Where: [ReportTexts.cs:143](../../iTerminal.Presentation.Widgets.Xaml/Reports/ReportTexts.cs) ("No warning covers {0} now." for any home place), [ReportModel.cs:107](../../iTerminal.Presentation.Widgets.Xaml/Models/ReportModel.cs) (the alarm line reads the switch only), [SwissWarningAlarmJob.cs:78](../../iTerminal.Presentation.Widgets/Jobs/SwissWarningAlarmJob.cs) and `:60` (returns with no home; a failed check goes to `Debug.WriteLine`).
   - Problem: with a home in another country the Swiss Alerts window says no warning covers it, which reads as "you are safe". With no home place, or a feed that fails for days, the line still says the alarm is on. Heuristic: Match between the system and the real world, Visibility of status.
   - Improvement: say "Swiss warnings cover Switzerland only" when the home's country is another one; in the alarm line add "no home place" or "last checked HH:mm" or "last check failed", and log through `Serilog.ILogger`.
   - Effort: S.

255. **Times lack their day, and a warning's start, status and type are not shown or used** - Severity: **Medium**. Kind: usability.
   - Where: [ReportTexts.cs:127](../../iTerminal.Presentation.Widgets.Xaml/Reports/ReportTexts.cs), `:148` and `:179` (`HH:mm` only), [SwissWarning.cs:25](../../iTerminal.Presentation.Widgets/Services/Alerts/SwissWarning.cs) (active means not expired; `Onset` is read and not used) and `:97` (the feed's status and message type are not read). Survey item 240.
   - Problem: "until 06:00" may be tomorrow or past midnight the day after; a warning that starts tomorrow is listed with no start; a quake list across midnight gives no date. A test or cancellation message, if the feed sends one, would be treated as a warning (**unverified**). Heuristic: Recognition, Error prevention.
   - Improvement: add the date when it is not today, show "from ... until ..." for a future warning, and skip entries whose status is not actual or whose type is a cancellation.
   - Effort: S.

256. **The alarms start on by themselves and their limits cannot be changed in the app** - Severity: **Medium**. Kind: usability (user control, discoverability).
   - Where: [AlarmSettings.cs:23](../../iTerminal.Presentation.Widgets/Services/Alarms/AlarmSettings.cs) (on unless the setting says off), `:18` and `:21` (magnitude 4.5, 500 km; no screen writes them), [ReportTexts.cs:42](../../iTerminal.Presentation.Widgets.Xaml/Reports/ReportTexts.cs) (the list uses the default radius, not the setting the alarm uses). Survey item 241.
   - Problem: the only switch is `A` inside two report windows the user may never open, and the Swiss feed, about 2.7 MB when read on 2027-01-01, is then fetched every 15 minutes once a home place is set. Heuristic: User control, Discoverability.
   - Improvement: add an Alarms group to Settings with both switches, magnitude and radius, ask when a home place is first set, and have the list read the same radius.
   - Effort: M.

257. **Warning severity and event come through untranslated in translated sentences** - Severity: **Low**. Kind: localization.
   - Where: [SwissWarningAlarmJob.cs:108](../../iTerminal.Presentation.Widgets/Jobs/SwissWarningAlarmJob.cs), [ReportTexts.cs:149](../../iTerminal.Presentation.Widgets.Xaml/Reports/ReportTexts.cs).
   - Problem: a German user reads "Severe warning:" inside a German sentence. The report says the feed is in English; the toast does not. Heuristic: Consistency.
   - Improvement: map the four severity words to `UiText` keys, as the air quality bands are; leave the feed's own event text.
   - Effort: S.

### What works well

- Loads run on a background task with "Loading..." and a spinner; closing cancels them and only the newest result lands.
- With no home place the report says exactly how to set one.
- Air quality and UV values carry a word for their band, and no meaning rests on colour.
- The alarms do not announce the day's old events on every start.

### Research cross-reference

- Home automation overview item 23 (sensor and event alerts) plans a job like the Swiss warning job; findings 252 and 254 should be fixed before it is copied.

### Suggested order

1. Findings 252, 254 and 255 (small, and about safety).
2. Findings 253, then 256 and 257.

## Surveys

Patterns taken from documentation, README and guideline pages, not from run-time behaviour. "Not found" means a case-insensitive search of `iConsole/`, `iTerminal.Application/`, `iTerminal.Domain/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/`, `iTerminal.Presentation.Xaml/`, `iTerminal.Composition/` and `iTerminal/` (`*.cs` and `*.xaml`, build output left out) at `61bf425c` found nothing for the terms listed. Anything marked **unverified** rests on a search snippet, a secondary source or reading alone.

### Sources

| Source | Kind | Version or date | Pattern used here | Source URL |
| --- | --- | --- | --- | --- |
| macOS Finder, organise files | platform file manager | User Guide for macOS 27 | icon, list, column and gallery views, sidebar, preview pane, sort and group, folders on top, tags, smart folders | https://support.apple.com/guide/mac-help/mchle9f0a1b2/mac |
| macOS Finder, Quick Look | platform file manager | macOS 27 (from the page's version selector) | Space previews the selection and closes again, arrows step through several items, index sheet, zoom, rotate, trim, markup | https://support.apple.com/guide/mac-help/mh14119/mac |
| Mac keyboard shortcuts | platform reference | 2026-09-14 | Command-Z and Shift-Command-Z, back and forward, enclosing folder, path, status and preview bars, Get Info, Go to Folder, duplicate, new folder from selection, four view keys | https://support.apple.com/102650 |
| macOS Finder, sort, rename, Trash | platform file manager | macOS 27 | sort settings kept per folder, header click reverses, batch rename (replace, add, format with counter), Trash with Put Back and a confirmation on emptying | https://support.apple.com/guide/mac-help/mchlp1745/mac, https://support.apple.com/guide/mac-help/mchlp1144/mac, https://support.apple.com/guide/mac-help/mchlp1093/mac |
| macOS Finder, status and path bar | platform file manager | **unverified** (search snippet) | the status bar shows the number of items and the free space; the path bar shows the enclosing folders | https://support.apple.com/guide/mac-help/mchlp1774/mac |
| Apple HIG, Undo and redo | guideline | read 2026-12-31 | name what undo will reverse, show its result, many levels | https://developer.apple.com/design/human-interface-guidelines/undo-and-redo |
| Apple HIG, Progress indicators | guideline | change log 2023-09-12 | determinate where possible, keep it moving, offer cancel and warn when cancelling loses work | https://developer.apple.com/design/human-interface-guidelines/progress-indicators |
| Apple HIG, Accessibility | guideline | change log 2025-06-09 | 4.5:1 text contrast, never colour alone, keyboard-only use, avoid views that vanish on a timer | https://developer.apple.com/design/human-interface-guidelines/accessibility |
| Apple HIG, Alerts | guideline | 2024-02-02 | no alert for what can be undone, a Cancel beside every destructive action | https://developer.apple.com/design/human-interface-guidelines/alerts |
| clifm | terminal file manager | v1.29, 2026-09-18 | entry numbers, directory history, bookmarks, autosuggestions, fuzzy completion, previews, help keys | https://github.com/leo-arch/clifm |
| Midnight Commander | terminal file manager | 4.8.33, 2025-01-23 | detailed replace question, ignore, retry and abort, skip and background, configurable confirmations | https://source.midnight-commander.org/man/mc.html |
| Double Commander | twin-panel file manager | 1.2.11, 2026-11-08 | operations viewer, locked tabs, quick search and filter, settings filter | https://doublecmd.github.io/doc/en/help.html |
| Far Manager | terminal file manager | 3.0.6666, 2026-03-24 (secondary source) | a key bar that follows the modifier keys | https://en.wikipedia.org/wiki/Far_Manager |
| ranger, lf | terminal file managers | ranger 1.9.4, lf r42 | preview column, file-operation progress, quick filters | https://github.com/ranger/ranger, https://github.com/gokcehan/lf |
| yazi, nnn, broot, superfile, vifm, elio | terminal file managers | releases of 2026 | task list, contexts with colours, one-column mode, search prefixes, git-changed listing, theme files, Esc clears the selection, help keys | https://yazi-rs.github.io/docs/quick-start, https://github.com/jarun/nnn, https://github.com/Canop/broot, https://superfile.dev/, https://github.com/vifm/vifm, https://github.com/elio-fm/elio |
| lazygit, k9s, gitui, Helix, Zellij, fzf | terminal applications | releases of 2026 | width-driven layout, searchable key list, reload of bindings, key presets, forced capabilities, preview size keys, colour scheme following | https://github.com/jesseduffield/lazygit, https://k9scli.io/topics/hotkeys/, https://github.com/gitui-org/gitui, https://docs.helix-editor.com/editor.html, https://zellij.dev/documentation/keybinding-presets, https://github.com/junegunn/fzf |
| htop, btop, bottom, ncdu, gdu, xplr | terminal applications | releases of 2026 | polite kill, column chooser, refresh interval, layout presets, scan flags and export, read-only run, key tables with help | https://man7.org/linux/man-pages/man1/htop.1.html, https://github.com/aristocratos/btop, https://github.com/ClementTsang/bottom, https://dev.yorhel.nl/ncdu/man2, https://github.com/dundee/gdu, https://xplr.dev/en/configure-key-bindings |
| Textual | terminal UI framework | 8.2.8, 2026-06-30 | unavailable actions hidden or dimmed in the footer | https://textual.textualize.io/guide/actions/ |
| Terminal specifications | specification | no date on the pages | Kitty keyboard protocol, colour-scheme notices (mode 2031), a proposed screen-reader sequence (Windows Terminal #13666) | https://sw.kovidgoyal.net/kitty/keyboard-protocol/, https://raw.githubusercontent.com/contour-terminal/contour/master/docs/vt-extensions/color-palette-update-notifications.md |
| WCAG 2.2 | guideline | Understanding pages | use of colour, non-text contrast, focus not obscured, reflow, error suggestion, timing, status messages | https://www.w3.org/WAI/WCAG22/ |
| Other guidelines | guideline | various | Nielsen's heuristics, NO_COLOR, Command Line Interface Guidelines, WAI-ARIA keyboard practice, GNOME dialogs and configuration, Windows confirmations and progress | https://www.nngroup.com/articles/ten-usability-heuristics/, https://no-color.org, https://clig.dev/, https://www.w3.org/WAI/ARIA/apg/practices/keyboard-interface/, https://developer.gnome.org/hig/, https://learn.microsoft.com/en-us/windows/win32/uxguide/mess-confirm |
| Model Context Protocol, tools | specification | 2026-07-28 | a person can refuse a call, tool inputs shown first, clear sign when a tool runs, which tools are exposed | https://modelcontextprotocol.io/specification/latest/server/tools |
| Claude Code, permissions | terminal application | read 2027-01-01 | once or do-not-ask-again, a note with the answer, a screen to view and remove rules | https://code.claude.com/docs/en/permissions |
| VS Code, approvals | editor | page dated 2026-12-15 | allow once, for the session or always; manage and reset approvals | https://code.visualstudio.com/docs/agents/run/approvals |
| Apple HIG, Managing notifications | guideline | read 2027-01-01 | urgency levels matched to importance, in-app control of notification choices | https://developer.apple.com/design/human-interface-guidelines/managing-notifications |
| GNOME HIG, Notifications | guideline | read 2027-01-01 | remove what is no longer valid, do not rely on a notification alone, a way to turn them off | https://developer.gnome.org/hig/patterns/feedback/notifications.html |
| WAI-ARIA APG, Alert dialog | guideline | read 2027-01-01 | a modal alert carries its message as the description | https://www.w3.org/WAI/ARIA/apg/patterns/alertdialog/ |
| Google public alerts, CAP changes | guideline | undated | update and cancel messages replace earlier alerts | https://developers.google.com/public-alerts/guides/additional-guidelines/event-changes-expiration |
| Krusader handbook | twin-panel file manager | development version, undated | job queue that runs copy, move and pack one at a time | https://docs.kde.org/trunk_kf6/en/krusader/krusader/basic.html |
| termscp | terminal file transfer | 0.19.0, 2025-11 (**unverified**, search result) | desktop notification when a large transfer ends | https://raw.githubusercontent.com/veeso/termscp/main/README.md |

Skipped: third-party Finder tutorials and Apple Community threads (not Apple's documentation, so Finder's merge and "Keep Both" prompt is not claimed here), Total Commander (covered by `Documentation/mc-parity.md`), the Haskell package also named clifm (a different project), joshuto, and forks and third-party cheat sheets of the tools above.

### macOS Finder compared

This table covers the design side (layout, views, Quick Look, navigation, feedback, accessibility). The feature-by-feature columns are in [file-manager-comparison.md](../file-manager-comparison.md).

| Area | Finder | iTerminal | Reference |
| --- | --- | --- | --- |
| Layout | one window with sidebar and optional preview pane, path bar and status bar | two panels, menu bar, key bar, command line; folder selector (Ctrl+F1) in place of a sidebar | 100, 227, 230 |
| Views | icons, list, columns, gallery; grouping | Full, Brief, Long and Info listings; no thumbnails or grouping | 225 |
| Sorting | per folder; header click reverses; folders on top optional | per panel, saved; folders first optional; reverse sort | 225, 232 |
| Quick Look | Space previews any common type, arrows step on, zoom and light editing | Ctrl+F3 quick view follows the cursor but shows text only; F3 has viewers for pictures, video, audio and documents | 224, 233 |
| Navigation | back and forward, enclosing folder, Go to Folder, path bar | Enter, Backspace, folder selector with history and favourites; no back and forward keys | 221, 222, 226 |
| File actions | duplicate, new folder from selection, batch rename, Get Info | F5 to a new name, F6, multi-rename with a preview, Ctrl+F12 properties | 228, 229 |
| Trash and undo | Command-Delete to Trash, Put Back, Command-Z | delete goes to the Trash; on macOS the app cannot list or restore it (`UnavailableRecycleBinStore`), so Put Back is done in Finder; Ctrl+Z undoes one rename | 190, 198 |
| Tags and searches | colour tags, smart folders | own colour labels and tags (not Finder's), saved searches | 231 |
| Feedback | determinate progress with cancel | progress window for transfers only, per top-level item | 185, 186, 189 |
| Accessibility | VoiceOver, Full Keyboard Access, never colour alone | keyboard driven; no screen-reader support; some colour-only states | 34, 78, 161, 205 |

### Open items

**Layout**

- 99. **A key line that follows the modifier keys** - The XAML key bar switches layers from the physical keyboard on Windows; elsewhere it shows the modifiers of the last key pressed, because a terminal reports no modifier on its own ([KeyBar.cs:181](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs)). Missing on Linux and macOS: a way to show the Shift, Ctrl and Alt layers before pressing. Seen in: Far Manager (secondary), lazygit.
- 100. **A one-panel or condensed layout chosen by width** - Ctrl+Shift+Z zooms one panel by hand; nothing switches on its own when two panels cannot show a name and a size. Not found: `PortraitMode`, `OnePanel`, `SinglePanel`, `BasicMode`, `CompactMode`. Seen in: nnn, lazygit, bottom (basic mode **unverified**).
- 147. **A smallest supported size, and a message below it** - Some controls shed rows or text by width, but no screen or dialog says the terminal is too small. Not found: `TooSmall` as a screen rule, `MinimumTerminal`, `MinTerminal`, `resize your terminal`. Findings 141 and 142 show the cost. Seen in: WCAG 1.4.10.
- 216. **A preview whose size and place change by a key** - Ctrl+F3 uses the other panel's width. Not found: `PreviewSize`, `PreviewRatio`, `SplitRatio`, `PanelRatio`. Seen in: fzf. Low.
- 122. **A layout chosen by one key** - Workspaces (Ctrl+Shift+F2) restore layouts by digit inside the dialog; no chord jumps to workspace N. Not found: `SwitchWorkspace` outside the dialog's hint, `WorkspaceNumber`, `ApplyPreset`. Seen in: btop. Low.
- 108. **A colour for each workspace** - Not found: `TabColor`, `TabAccent`, `PanelColor`. Seen in: nnn. Low.

**Navigation and keys**

- 226. **Back and forward through visited folders** - Visited folders are on the folder selector's History page; no key steps back or forward. Not found: `GoBack`, `NavigateBack`, `BackCommand`, `ForwardCommand`, `NavigationHistory`. Seen in: Finder, clifm.
- 230. **Jump to an enclosing folder from the path** - The panel frame shows the path, shortened when long; no ancestor can be chosen from it. `iConsole` has a `Breadcrumb` control that no panel uses. Not found: `PathBar`, `AncestorFolder`. Seen in: Finder.
- 233. **Step to the next file inside the viewer** - Quick Look moves through a selection with the arrows. The F3 viewers use the arrows for scrolling and sections and have no next-file key. Not found: `NextFile`, `PreviousFile`, `NextPicture`. Seen in: Finder. Low.
- 234. **Suggest a command from history while typing** - The command line recalls history with Alt+P and Alt+N. Not found: `AutoSuggest`, `HistorySuggestion`, `InlineSuggestion`. Seen in: clifm. Low.
- 101. **A filter in the F1 key list** - F1 lists the focused control's keys and Shift+F1 searches commands; the F1 list itself has no filter box. Seen in: lazygit, yazi, k9s. Low.
- 103. **Key bindings that reload without a restart** - `keymap.json` is read once at start. Not found: a watcher on the file. Seen in: k9s.
- 217. **Key presets** - Only a hand-written `keymap.json`; finding 14's template writer is the first step. Not found: `KeyMapPreset`, `KeyPreset`, `BindingPreset`, `KeymapProfile`. Seen in: Zellij.
- 126. **The conventional context menu key** - The Menu key and Edit | Context Menu open the panel menu; Shift+F10 opens the user menu by decision, which nothing on screen explains. Seen in: WAI-ARIA.
- 149. **Modifier-only key reports from the terminal** - The Kitty protocol's flag 1 is on; flags 2 and 8 and a decoder for modifier codes would feed item 99. It changes text input too. Not found: `ReportAllKeys`, `57441`, `ModifierOnly`, `EventTypes`. Seen in: Kitty keyboard protocol.
- 159. **Esc clears the marks** - "Unmark All" has no key; Esc should clear the command line or filter first, then the marks. Seen in: vifm.
- 148. **Settings in the command palette** - No palette entry opens a settings page, and the Settings dialog has no filter. One entry per page ("Settings: Panels") is the cheapest form. Not found: `OpenSettingsPage`, `SettingsSearch`, `FilterSettings`, `CommandGroup`. Seen in: Windows Terminal, Double Commander (**unverified**).
- 150. **A panel of only the files git reports as changed** - The Git client lists them; no panel filter does. Not found: `GitStatusFilter`, `OnlyChanged`, `GitChangedOnly`. Seen in: broot. Low.
- 160. **"Not containing" in Find files** - The dialog has name patterns, a text condition and regular expressions, but no exclusion. Not found: `NotContaining`, `ExcludeText`. Seen in: broot. Low.
- 177. **Mark several rows in the monitor dialogs** - File panels mark rows; the Process manager, Task Manager and Disk manager act on the cursor row only. Seen in: htop. Low.
- 123. **Reverse and count sort in Disk usage** - `S` only switches between name and size. Seen in: ncdu.

**Files and panels**

- 227. **Free space in the panel** - The frame shows entry and marked counts; the drive's free space appears only in other screens. Not found: `AvailableFreeSpace` or `FreeSpace` in the XAML panel code. Seen in: Finder (status bar, **unverified**). See finding 187.
- 228. **New folder with the marked files** - One key makes a folder and moves the selection into it. Not found: `NewFolderWithSelection`, `FolderFromSelection`. Seen in: Finder. Low.
- 229. **Duplicate in place** - F5 can copy to the same folder under a typed name; no command makes a numbered copy. Not found: `DuplicateSelected`, `DuplicateItem`, `DuplicateFileCommand`. Seen in: Finder. Low.
- 231. **Finder tags on macOS** - Colour labels and tags are kept in the app's database, so tags set in Finder do not show and the app's do not show in Finder. Not found: `_kMDItemUserTags`, `FinderTag`. Seen in: Finder.
- 232. **A sort order remembered per folder** - The order belongs to the panel. Not found: `FolderSort`, `SortByFolder`, `FolderViewSettings`. Seen in: Finder. Low.

**Feedback and error recovery**

- 127. **A refresh interval the user can change** - The Process manager samples every second, fixed. Not found: `UpdateMs`, `SampleInterval`, `RefreshRate`, `RefreshSeconds`. Seen in: btop. Low.
- 129. **A flag on each row that could not be counted** - Disk usage shows a `PARTIAL` badge; rows carry no flag for a read error, another filesystem, a link or a hard link, and links are left out. Seen in: ncdu. See finding 112.
- 132. **Save a scan and open it again** - Not found: `SaveScan`, `LoadScan`, `ExportScan`. Seen in: ncdu. Low.
- 180. **An error that says what to do next** - "Could not copy the address: {0}" in the Network manager prints the exception and no next step; finding 188 covers the file operations. Seen in: WCAG 3.3.3.
- 178. **A column chooser** - The Disk, Network and Process managers choose columns by width only. Not found: `ColumnChooser`, `ChooseColumns`, `ColumnPicker`, `ColumnVisibility`. Seen in: htop.
- 176. **A polite end before a hard kill** - The Process manager only calls `Process.Kill`. Not found: `CloseMainWindow`; no SIGTERM for processes. Seen in: htop.
- 193. **More answers to "the file exists"** - Missing: overwrite when the size differs, append, resume. Not found: `SizeDiffers`, `ResumeCopy`, `AppendToTarget`. The facts missing from the question are finding 47. Seen in: Midnight Commander.

**Safety**

- 196. **The safe answer as default for what cannot be undone** - Enter confirms a permanent delete from anywhere in the delete dialog. Put the focus on Cancel, or ask for a second key, when the delete is for good. Seen in: Midnight Commander, GNOME, Apple and Windows guidance.
- 198. **Undo before confirmation** - A delete to the bin can be restored from the recycle drive on Windows and Linux, not on macOS, and Ctrl+Z undoes one rename. An undo of the last delete and move would need the app to keep the origin itself. Not found: `UndoDelete`, `UndoMove`, `UndoTransfer`. Seen in: Finder, GNOME, Apple.
- 197. **A choice not to confirm a delete to the Recycle Bin** - Every delete asks; permanent deletes must keep asking. Not found: `AskBeforeDelete`, `ConfirmDeleteSetting`. Seen in: Midnight Commander. Low; needs a decision on the rule in `CLAUDE.md`.
- 182. **A read-only run** - No switch makes the whole app read-only. Not found: `NoDelete`, `ReadOnlyMode`, `SafeMode`, `Kiosk`. Seen in: gdu.

**Accessibility, colour and settings**

- 161. **Tell the screen reader what to read** - No screen-reader support. Not found: `ScreenReader`, `Narrator`, `VoiceOver`, `]200;`. Whether the terminal cursor sits on the focused list row, which would let the terminal announce it, is **unverified**. Seen in: Windows Terminal #13666 (a proposal), Apple HIG.
- 179. **A test that every dialog lists its keys** - Some dialogs rely on an inherited list or a footer of their own, and nothing checks that each has hints (which dialogs lack them is **unverified**). Seen in: xplr.
- 107. **A theme that follows the terminal's light or dark setting** - Three fixed themes. Not found: `PrefersDark`, `OsTheme`, `AppleInterfaceStyle`. Seen in: lazygit, gitui, Apple HIG.
- 153. **Ask the terminal for light or dark** - The mechanism for item 107: mode 2031 and `CSI ? 996 n`. Not found: `?2031`, `?996`. Seen in: the Contour specification.
- 154. **User colour schemes** - `ThemeService` builds three schemes in code. Not found: `CustomTheme`, `ThemeFile`, `theme.json`, `LoadTheme`. Seen in: superfile.
- 220. **A setting to force a terminal feature on or off** - Environment variables such as `ITERMINAL_PROGRESS` and `ITERMINAL_SIXEL` do it; no Settings page shows them. Finding 28 is one case. Seen in: Helix.

### Already covered elsewhere

- `NO_COLOR` and `COLORTERM`: console overview item 3 and library comparison item 3; still not found in `iConsole/`.
- A high-contrast theme, reduced motion, a plain mode and a no-Unicode mode: library comparison items 26 and 78.
- Panel tabs and locked or favourite tabs: `mc-parity.md` (absent).
- Both files' dates and sizes in the replace question: finding 47. Failed and skipped files staying marked: finding 53.
- Running work with progress, pause and failures: findings 110, 115, 185, 186 and 189. Delete from the size view: finding 111.
- Disk usage against file length, and staying on one filesystem: finding 112.
- A toast over the focused row, or gone before it is read (WCAG 2.4.11 and 2.2.1, Apple HIG): finding 30.
- A text setting saved on leaving the field: finding 140. Plain topic names for settings pages: finding 145.
- Menu entries that cannot run: finding 79. The key list showing the user's own bindings: finding 12.
- A busy mark while a folder loads: finding 203. State by colour alone: findings 34, 37, 78, 96, 113 and 205.
- Batch rename, saved searches, hidden files, Get Info and Go to Folder (Finder): present as multi-rename, saved searches, Ctrl+Shift+S, Ctrl+F12 and Ctrl+F1.

### Suggested order

1. Items 196, 180 and 126 (small and about safety or a dead end).
2. Items 226, 227 and 159 with findings 221 and 222 (everyday panel use).
3. Items 148 and 147, with findings 140 to 142.
4. Items 198, 176 and 193 with the file-operation findings.
5. Items 153, 154 and 107 together; then 231 if macOS users ask for Finder tags.
6. The rest, which are low or need a decision first (182, 197, 149, 161).

### Survey 8: agent approvals (MCP, Claude Code, VS Code), notification guidance (Apple, GNOME, CAP alerts), Krusader and termscp

Sources: the last nine rows of the table above, read on 2027-01-01. Basis: documentation, guideline pages and README, not run-time behaviour. "Not found" means a case-insensitive search of `iConsole/`, `iTerminal.Application/`, `iTerminal.Domain/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/`, `iTerminal.Presentation.Xaml/`, `iTerminal.Presentation.Widgets/`, `iTerminal.Presentation.Widgets.Xaml/`, `iTerminal.Composition/` and `iTerminal/` (`*.cs` and `*.xaml`, build output left out) on `feature/sun-quake-swiss-air-widgets` at `56c1c4fc`. Skipped: Far Manager (already covered), third-party write-ups and issue trackers about the agent tools (not their documentation).

**Approvals**

- 235. **The person chooses how long a yes lasts** - Partly present: an MCP yes lasts the session and says so; a built-in action is asked each time; there is no choice. Seen in: VS Code, Claude Code. See finding 246.
- 236. **A place to see and withdraw what was allowed** - Missing. Not found: `RevokeApproval`, `ResetApproval`, `ClearApprov`, `ManageApproval`, `ForgetApproval`. Seen in: VS Code, Claude Code.
- 237. **A visible sign when the model runs a tool** - Missing for calls that need no new approval. Not found: `FunctionCallContent`, `ToolInvoked`, `ToolCall`, `Running tool`. Seen in: MCP specification.
- 238. **A note sent with a refusal** - A refusal only says the user did not allow it. Not found: `DenyReason`, `RefusalReason`, `ApprovalNote`. Seen in: Claude Code. Low.

**Notifications and alerts**

- 239. **A desktop notification for what matters while the terminal is not in view** - Partly present: `ITerminalNotificationService` writes OSC 9 or 777 and is registered, and no code in the application calls it. Seen in: termscp (**unverified** version), GNOME.
- 240. **A warning that is cancelled or updated is withdrawn** - Missing. Not found: `message_type`, `msgType`, `MessageType`; `Dismiss(` has no caller in the alarm jobs. Seen in: Google public alerts, GNOME. See finding 255.
- 241. **Notification choices in the settings** - Partly present: a switch inside two report windows; no Settings entry for any alarm. Seen in: Apple HIG, GNOME. See finding 256.

**File operations**

- 242. **A queue for copies and moves** - Each operation runs at once, and the XAML file commands bypass the task manager (finding 186). Not found: `JobQueue`, `QueueMode`, `QueueCopy`, `Add to queue`. Seen in: Krusader. Low; follows finding 186.

#### Suggested order

1. Item 239 with finding 252 (the service exists).
2. Items 237, 235 and 236 with finding 246.
3. Items 241 and 240 with findings 256 and 255.
4. Items 238 and 242.

#### Already covered

- The least destructive choice as default: item 196. The APG alert description for screen readers: item 161.
- Turning off the delete confirmation (Krusader): item 197. Reading a notification again (GNOME): finding 30.
- Showing which tools are exposed and their inputs before a call (MCP): present in the tools list and the MCP approval dialog.

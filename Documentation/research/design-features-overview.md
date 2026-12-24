# Design features and review

Design and usability work for iTerminal, in one document. It has two parts that share one number space:

- **Review**: findings on the iConsole controls and the iTerminal dialogs and panels, one section per scope, every finding numbered once across the document. A finding that is fixed, or that no longer applies, is removed from its section and listed under [Resolved](#resolved), and its number stays retired. Earlier references (for example "R2 finding 5") map to the numbers used now in the table under "Earlier finding numbers".
- **Surveys**: how other terminal file managers, terminal applications and design guidelines handle layout, navigation, feedback, accessibility and usability, checked against iTerminal. Survey items continue after the highest finding number and are never reused. An item that has been built is removed and listed under Resolved.

This version was written on 2026-12-24 at commit `ecd1c8c3`, by reading the source only (no build, no tests, no run). Every open finding was checked against the XAML pages in `iTerminal.Presentation.Xaml/` that replaced the console dialogs, and the source links point at the current files; the Problem and Improvement text of an older finding may still use the name of a retired class. The older surveys keep the branch, commit and project names of their own date (`iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`).

## Scopes

| Scope | Open findings |
| --- | --- |
| [iConsole list and text-input controls](#iconsole-list-and-text-input-controls) | 1, 2, 4, 5, 8 to 10, 205 |
| [Key map, evidence notebook, tab progress and folder selector](#key-map-evidence-notebook-tab-progress-and-folder-selector) | 12 to 14, 17, 19, 28, 210 to 213 |
| [Feedback controls, dialog shell, and the Git, remote, palette and file panel screens](#feedback-controls-dialog-shell-and-the-git-remote-palette-and-file-panel-screens) | 30, 34, 37 to 43, 209 |
| [File panels: listing a local folder](#file-panels-listing-a-local-folder) | 202, 203 |
| [File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe](#file-operation-dialogs-copy-and-move-delete-rename-multi-rename-conflict-prompt-secure-wipe) | 46, 47, 49, 50, 53, 54, 184 to 192, 214 |
| [Music player: F3 music viewer, playlist and catalog panels, audio output](#music-player-f3-music-viewer-playlist-and-catalog-panels-audio-output) | 62 to 64 |
| [Dialog set: tables, live data and labels across the dialogs](#dialog-set-tables-live-data-and-labels-across-the-dialogs) | 68, 69, 207 |
| [Menus: menu bar, drop-downs, context menu and the file panel's right-click menu](#menus-menu-bar-drop-downs-context-menu-and-the-file-panels-right-click-menu) | 74, 77 to 83 |
| [F3 viewer and F4 editors](#f3-viewer-and-f4-editors) | 201, 204, 206, 208, 215 |
| [List-and-form dialogs: contact manager, environment variables editor, workspace manager](#list-and-form-dialogs-contact-manager-environment-variables-editor-workspace-manager) | 86 to 88, 90 to 93, 95 to 98 |
| [Monitoring dialogs: Task Manager, Disk usage and Process manager](#monitoring-dialogs-task-manager-disk-usage-and-process-manager) | 110 to 113, 115, 117, 119, 120 |
| [Settings dialog: the eight pages, their text fields and their small-terminal layout](#settings-dialog-the-eight-pages-their-text-fields-and-their-small-terminal-layout) | 140 to 143, 145 |
| [Settings theme and language pickers: the theme manager and the language dialog](#settings-theme-and-language-pickers-the-theme-manager-and-the-language-dialog) | 155, 156 |
| [System dialogs: Disk manager, Network manager and System information](#system-dialogs-disk-manager-network-manager-and-system-information) | 166, 169, 172 |

Totals: 94 open findings (8 High, 43 Medium, 43 Low; numbers 1, 2, 4, 5, 8 to 10, 12 to 14, 17, 19, 28, 30, 34, 37 to 43, 46, 47, 49, 50, 53, 54, 62 to 64, 68, 69, 74, 77 to 83, 86 to 88, 90 to 93, 95 to 98, 110 to 113, 115, 117, 119, 120, 140 to 143, 145, 155, 156, 166, 169, 172, 184 to 192, 201 to 215). 63 findings are resolved and removed; their numbers stay retired: 3, 6, 7, 11, 15, 16, 18, 20 to 27, 29, 31 to 33, 35, 36, 44, 45, 48, 51, 52, 55 to 61, 65 to 67, 70 to 73, 75, 76, 84, 85, 89, 94, 109, 114, 116, 118, 139, 144, 146, 157, 162 to 165, 167, 168, 170, 171, 173 (see [Resolved](#resolved)). Numbers 99 to 103, 105 to 108, 122 to 132, 138, 147 to 154, 158 to 161, 174 to 183, 193 to 198, 200 and 216 to 220 are survey items.

## Earlier finding numbers

Each finding from an earlier pass, with its number in this document. "Open (partly fixed)" means a status check found part of the finding fixed; the finding stays open.

| Earlier reference | Number now | State |
| --- | --- | --- |
| R1 finding 1 | 1 | open (partly fixed) |
| R1 finding 2 | 2 | open |
| R1 finding 4 | 4 | open |
| R1 finding 5 | 5 | open |
| R1 finding 6 | 6 | fixed (see Resolved) |
| R1 finding 7 | 7 | fixed (see Resolved) |
| R1 finding 8 | 8 | open (partly fixed) |
| R1 finding 9 | 9 | open |
| R1 finding 10 | 10 | open |
| R2 finding 2 | 12 | open |
| R2 finding 3 | 13 | open |
| R2 finding 4 | 14 | open |
| R2 finding 6 | 16 | no longer applies (see Resolved) |
| R2 finding 7 | 17 | open |
| R2 finding 8 | 18 | no longer applies (see Resolved) |
| R2 finding 9 | 19 | open |
| R2 finding 10 | 20 | no longer applies (see Resolved) |
| R2 finding 13 | 23 | no longer applies (see Resolved) |
| R2 finding 14 | 24 | no longer applies (see Resolved) |
| R2 finding 15 | 25 | fixed (see Resolved) |
| R2 finding 16 | 26 | fixed (see Resolved) |
| R2 finding 17 | 27 | fixed (see Resolved) |
| R2 finding 18 | 28 | open |
| R3 finding 1 | 29 | fixed (see Resolved) |
| R3 finding 2 | 30 | open |
| R3 finding 3 | 31 | fixed (see Resolved) |
| R3 finding 4 | 32 | fixed (see Resolved) |
| R3 finding 5 | 33 | fixed (see Resolved) |
| R3 finding 6 | 34 | open |
| R3 finding 7 | 35 | fixed (see Resolved) |
| R3 finding 9 | 37 | open |
| R3 finding 10 | 38 | open |
| R3 finding 11 | 39 | open |
| R3 finding 12 | 40 | open |
| R3 finding 13 | 41 | open |
| R3 finding 14 | 42 | open |
| R3 finding 15 | 43 | open |
| R4 finding 3 | 46 | open |
| R4 finding 4 | 47 | open |
| R4 finding 5 | 48 | fixed (see Resolved) |
| R4 finding 6 | 49 | open (partly fixed) |
| R4 finding 7 | 50 | open |
| R4 finding 10 | 53 | open |
| R4 finding 11 | 54 | open |
| R5 finding 26 | 62 | open |
| R5 finding 27 | 63 | open |
| R5 finding 28 | 64 | open |

## iConsole list and text-input controls

Scope: the controls that show rows or take a line of text (`ListBox`, its file-panel subclass `EntryList`, `PopupListView`, `AutoCompletion`, `TextBox`, `SearchBox`) and the theme colours they and the form controls share. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- The biggest problem is colour: in two of the three themes the focused check box cannot be seen (finding 205).
- The file panel now runs through `ListBox`, so the per-row list copy is on the busiest screen (finding 2).
- Counting characters instead of cells remains in the panel, the text box and `LinesControl` (finding 4).
- Win: `AutoCompletion` now parks its visibility for the UI thread (finding 7 is resolved), and Esc still closes one layer at a time.

### Findings

205. **The focused check box and the menu letter are drawn black on black in the Dark and Mainframe themes, and so is the focused button in Mainframe** - Severity: **High**. Kind: accessibility.
   - Where: [ColorScheme.cs:32](../../iConsole/Display/ColorScheme.cs) (`SelectedFocusedForeground` is black), [ThemeService.cs:40](../../iConsole/Services/ThemeService.cs) to `:64` (Dark sets the background to black and keeps that foreground; Mainframe sets both to black), [CheckBox.cs:124](../../iConsole/Controls/CheckBox.cs) (focused box: that colour on `Background`), [Button.cs:291](../../iConsole/Controls/Buttons/Button.cs) (focused button: on `ButtonBackground`), [MenuItem.cs:832](../../iConsole/Controls/MenuBar/MenuItem.cs) (the menu bar letter). The same role is used on a plain or button background by `Tab`, `ComboBox`, `TextBox`, `NumericUpDown`, `RadioButton`, `SearchBox`, `LinkLabel` and several dialogs.
   - Problem: the colour was chosen for the cursor row (black on cyan) and many controls use it as an accent on the ordinary background. In Dark and Mainframe a keyboard user cannot see which check box has the focus, and the menu letters vanish; the focused button is invisible in Mainframe and black on dark blue in Dark and Default. The existing test covers only the pair with `SelectedFocusedBackground`. Heuristic: Accessibility, Visibility of status (WCAG 1.4.3, 1.4.11).
   - Improvement: add an accent role to `ColorScheme` (foreground on `Background` and on `ButtonBackground`), give each theme its value, use it in every place that pairs `SelectedFocusedForeground` with a background other than `SelectedFocusedBackground`, and extend `ColorSchemeTest` to check each theme against both backgrounds with the `XtermContrast` helper.
   - Effort: M

1. **Text well uses fixed ANSI colours, not the theme** - Severity: **Low**. Kind: accessibility.
   - Where: [TextBox.cs:783](../../iConsole/Controls/TextBox.cs) to `:785` (black on yellow or dark yellow), `:809` (ghost text).
   - Problem: every text field keeps a yellow well whatever the theme is, so a user cannot repair it through a theme. Heuristic: Accessibility, Consistency.
   - Improvement: take the well colours from `ColorScheme` (add `InputForeground`, `InputBackground`, `InputReadOnlyBackground` and use `PlaceholderForeground` or `DisabledForeground` for the ghost text), as `ListBox.GetColor` does. Keep `colorScheme.Error` for invalid. Add a `ScreenBuffer` assertion per theme that the value and placeholder colours differ from the well.
   - Effort: M. **Unverified**: the actual contrast needs a render dump (`ITERMINAL_RENDER_DUMPS=1`) on a 16-colour terminal.
   - Status: open, partly fixed: the values are readable now; the well colours still do not come from the theme.

2. **`ListBox.Draw` copies the whole list once per visible row** - Severity: **Medium**. Kind: performance.
   - Where: [ListBox.cs:330](../../iConsole/Controls/ListBox.cs) (`ListItems.ToList()`), `:424` (`ListItems[index]` for each row), [ListBoxModel.cs:46](../../iConsole/Model/ListBoxModel.cs) (`ListItems` is a full snapshot), [EntryList.cs:46](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) and `:48` (the file panel paints through `base.Draw`, then copies the list again and repaints each row; `:109`, `:144`, `:146` copy per key or mouse event).
   - Problem: the XAML file panel is a `ListBox`, so this is now on the main screen: each frame makes about one full copy of the listing per visible row, plus more in `EntryList`. With the 10 000-row cap (finding 202) and 30 rows that is dozens of 80 KB arrays for each cursor move. Heuristic: Performance.
   - Improvement: take one snapshot per `Draw` and per event and pass it down; add `Count` to `IListBoxModel<T>`; let `EntryList` paint each row once through a `ListBox` row hook instead of over the base paint. Test with a model that counts `ListItems` reads.
   - Effort: S to M. **Unverified**: no timing was taken; confirm with a `RecordingStopwatchFactory` test over 20 000 items.
   - Status: open; checked against the source on 2026-12-24.

4. **Wide characters are column-aware in the renderer but not in the controls** - Severity: **Medium**. Kind: usability (resilience to content).
   - Where: [TextBox.cs:803](../../iConsole/Controls/TextBox.cs) to `:806` (cuts by `char`), [EntryList.cs:93](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) and `:172` (names cut by `value[..length]`), [LinesControl.cs:33](../../iTerminal.Presentation.Xaml/Controls/LinesControl.cs) (pads and cuts by `char`; used by the music viewer, the Office editor and the folder selector strip).
   - Problem: a CJK or emoji name draws wider than its column in the panel, the text box cursor sits left of its real place, and columns to the right move. Heuristic: Resilience to content.
   - Improvement: use `TextWidth.Fit` and `TextWidth.Of` in `EntryList`, `LinesControl` and `TextBox`; add a `ScreenBuffer` test with a CJK file name.
   - Effort: M (S for the popup list alone). **Unverified**: not run; the `TextBox.Draw` path was read, not drawn. Whether `ConxelString.Append` pads or clips the overflow was not traced.
   - Status: open, partly fixed: `PopupListView` uses `TextWidth.Fit`.

5. **Pasting several lines from the terminal presses Enter for each line** - Severity: **Medium**. Kind: usability.
   - Where: no bracketed paste in `iConsole` or the input plug-ins (`2004` finds only a terminal emulator test); [TextBox.cs:399](../../iConsole/Controls/TextBox.cs) (`InsertText` already turns line breaks into blanks).
   - Problem: Ctrl+V works (clipboard service), but a terminal paste (Ctrl+Shift+V, right-click, middle-click) arrives as keys. Newlines in the pasted text are Enter, which in a dialog is the default button. Pasting two lines of paths can confirm a dialog after the first one. Heuristic: Error prevention, Efficiency. This adds a usability case to the research item, which only lists correctness.
   - Improvement: enable `ESC[?2004h` in the input source, deliver the paste as one event, and route it to the focused control's `InsertText` (or ignore it if the control takes no text). `IInputInjector` should have a paste method so a `ConsoleAppDriver` test can cover it. The existing `TextBox.InsertText` is the sink; no new text logic is needed.
   - Effort: M. **Unverified**: confirm with `ITERMINAL_KEY_TRACE=1` while pasting two lines into a dialog box.
   - Status: open; checked against the source on 2026-12-24.

8. **`ListBox` type-ahead is on in one dialog out of about thirty-four users** - Severity: **Low**. Kind: usability (efficiency).
   - Where: [ListBox.cs:137](../../iConsole/Controls/ListBox.cs) (`EnableTypeAhead`, off by default); only [ThemeDialog.xaml:7](../../iTerminal.Presentation.Xaml/Dialogs/ThemeDialog.xaml) and `ToolsDialog.xaml` turn it on; `FolderSelectorDialog.xaml` does not.
   - Problem: long lists (folders, drives, branches, packages) cannot be jumped through by letter, while the file panel can. Heuristic: Efficiency, Consistency.
   - Improvement: review the long lists (git branches and stashes, package manager, encoding choice, favourites) and set `EnableTypeAhead = true` on those where the dialog has no letter hot keys; the hint row already lists "Letters". One `/incremental-improvement` per dialog family.
   - Effort: S per dialog. **Unverified**: which dialogs have letter hot keys was not checked.
   - Status: open; the folder selector lost its type-to-find in the XAML rewrite.

9. **`ListBox` acts on a single click and on a right-click; `Table` needs a second click** - Severity: **Low**. Kind: consistency.
   - Where: [ListBox.cs:291](../../iConsole/Controls/ListBox.cs) to `:305` (a left or a right click runs the select command), [Table.cs](../../iConsole/Controls/Table.cs) (a second click activates).
   - Problem: a click on a list row selects it (as Enter does) at once, and a right-click does too, where `Control.ContextMenu` opens a menu on right-click. A stray click on a row that has a default action runs it. Heuristic: Consistency, Error prevention.
   - Improvement: make a first click move the cursor only and a second click on the cursor row raise the command, as `Table` and `VirtualRowsControl` do; leave right-click to `ContextMenu`. Keep a switch (`ActivateOnClick`) for the lists that rely on the old behaviour; correct the documentation line.
   - Effort: S. **Unverified**: dialogs that depend on single-click selection were not searched.
   - Status: open; checked against the source on 2026-12-24.

10. **`PopupListView` builds a new `ConxelString` for every row on every draw** - Severity: **Low**. Kind: performance.
   - Where: [PopupListView.cs:156](../../iConsole/Controls/PopupListView.cs).
   - Problem: a combo-box drop-down allocates a list of cells per row per repaint while open. It is small (six rows by default) and below the 200 ms budget by a wide margin, so this is polish only. Heuristic: Performance.
   - Improvement: keep one scratch `ConxelString` and `Reset` it, as `ListBox.Draw` does; do it together with finding 4.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

### What works well

- Rows and blanks are repainted every frame and `EmptyText` wraps.
- The cursor row shows the focused highlight only while the list has the focus.
- `AutoCompletion` and `SearchBox` implement `ITransientOverlayHost`, so Esc closes one layer.
- `TextWidth` has an allocation-free ASCII path and `PopupListView` uses it.

### Research cross-reference

- Console survey item 1 (wide characters) and item 2 (bracketed paste) are still confirmed by findings 4 and 5.
- Survey 1 item 106 (a 3:1 state indicator): the cursor row passes now; finding 205 is what is left.

### Suggested order

1. Finding 205 (one new colour role and a theme test).
2. Finding 2, then finding 4.
3. Finding 5, then 8, 9, 10 and 1.

## Key map, evidence notebook, tab progress and folder selector

Scope: the user key map, the evidence commands, the OSC 9;4 tab progress and the XAML folder selector. The grid query line, which this section also covered, is not in the XAML viewers (finding 206). Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- The evidence commands promise more than they do (finding 211) and copy without progress (17).
- A remapped key leaves the bar naming and pressing the old one (12).
- The folder selector hides most of its keys and is English only (210).

### Findings

17. **"Add evidence" copies and hashes whole files with no progress and no way to stop** - Severity: **Medium**. Kind: usability (feedback), performance.
   - Where: [EvidenceCommands.cs:73](../../iTerminal.Presentation.Xaml/Commands/EvidenceCommands.cs) (the command), [FileCommands.cs:61](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (`Begin` runs it on a bare `Task.Run`).
   - Problem: copying and hashing a large file takes minutes with no progress, no tab indicator and no way to stop it. Heuristic: Visibility of status, user control.
   - Improvement: run the copy as a `BackgroundTask` through `TaskManager` (as `CopyDialogCommand` does), report bytes read as progress and honour a cancellation token in `AddFileAsync`. The tab indicator from #684 then works for free.
   - Effort: M.
   - Status: open; checked against the source on 2026-12-24.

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
   - Status: open; checked against the source on 2026-12-24.

12. **After a remap, the footer buttons and the F1 start list still show the old key** - Severity: **Medium**. Kind: consistency.
   - Where: [KeyBar.cs:22](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs) (the button titles are literals such as "F5-Copy", and `KeyOf` derives the pressed key from them), [HelpModel.cs:116](../../iTerminal.Presentation.Xaml/Models/HelpModel.cs), [HelpDialog.cs:139](../../iConsole/Dialogs/HelpDialog.cs).
   - Problem: after a remap the bar still names the old key and its button presses the old key. Heuristic: Consistency, Error prevention. **unverified** at run time.
   - Improvement: give each button its command and take title and key from `ActiveKey`; build the start-help key names from `KeyDisplayText`.
   - Effort: M. **Unverified**: no render was taken; the title literal and the layer test were read.
   - Status: open; checked against the source on 2026-12-24.

13. **A binding onto another command's default key is accepted without a word** - Severity: **Medium**. Kind: usability (error prevention).
   - Where: [KeyMapFile.cs:105](../../iTerminal.Application/Services/KeyBindings/KeyMapFile.cs) to `:113` (only the file's own keys are compared).
   - Problem: `"CopyCommand": "F8"` is accepted, and Delete then competes with Copy for F8; the router picks one and the other becomes unreachable, with no message at start-up or later. This is the same failure as the Ctrl+Shift+X clash fixed in #695, created on purpose by the user. Heuristic: Error prevention and recovery.
   - Improvement: after the first layout, walk the tree with the logic of `CommandCatalog.Walk` (it already tracks `keysTaken` per control) and report each `ActiveKey` shared by two commands that can run in the same control chain, through the same notification the start-up service uses. No registry of defaults is needed if the check runs on the built tree.
   - Effort: M.
   - Status: open; checked against the source on 2026-12-24.

14. **Writing `keymap.json` needs C# type names the app never shows, and the reasons for a refusal are only in the log** - Severity: **Medium**. Kind: usability (discoverability, error recovery).
   - Where: [KeyMapStartupHostedService.cs:66](../../iTerminal.Infrastructure/Services/KeyBindings/KeyMapStartupHostedService.cs) to `:72` (reasons go to the log; the toast says "The log says why").
   - Problem: a user who wants F5 on another key must find `CopyCommand` in the source tree, guess the file's folder, restart to try it, and read the log (whose location is not stated in the toast) to learn why Ctrl+M was refused. Heuristic: Discoverability, Error recovery ("errors say what to do next").
   - Improvement: add a palette command "Write key map template" that writes `keymap.json` with every current binding (use `CommandCatalog.Collect` for command, `FullName`, `ActiveKey`), and put the first refusal's reason in the toast text (the strings already exist in `KeyBindingRules`; localise them with `UiText.Get`). Name the log folder in the toast.
   - Effort: M.
   - Status: open; checked against the source on 2026-12-24.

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
   - Status: open; checked against the source on 2026-12-24.

### What works well

- The key map refuses the chords `CLAUDE.md` forbids and reports problems in a toast.
- Tab progress is off where a terminal does not take it.
- The folder selector asks before removing a favourite and keeps the drives read off the UI thread.

### Research cross-reference

- Library comparison item 25 (key bindings) is built; its conflict report is finding 13.
- Item 129 (OSC 9;4) is built.
- Survey 7 item 219 covers finding 28 as a settings page.

### Suggested order

1. Findings 211, 212 and 19 (small).
2. Findings 210, 12, 13, 14 and 17.
3. Findings 213 and 28.

## Feedback controls, dialog shell, and the Git, remote, palette and file panel screens

Scope: the reporting and confirming controls (`Toast`, `Button`, `CheckBox`, `Table`), the key bar, and the Git, palette, completion and file-mark behaviour. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- A failed operation's toast cannot be read again or dismissed from the keyboard (30).
- Marks and focus are told by colour alone (34, 37).
- The key bar works all the time (209).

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
   - Status: open; checked against the source on 2026-12-24.

34. **A marked row differs from an unmarked one only by colour** - Severity: **Medium**. Kind: accessibility.
   - Where: [EntryList.cs:158](../../iTerminal.Presentation.Xaml/Controls/EntryList.cs) to `:162` (a marked row is yellow or dark red and bold, no glyph; the colours are fixed and not from the theme).
   - Problem: the marks are what F5, F6 and F8 act on. On a terminal where bold yellow is close to the normal text colour (a monochrome or high-contrast palette, a light terminal background), the user cannot see which rows will be deleted. mc and Far give marked rows an extra glyph or a different background. Heuristic: Accessibility (no colour-only meaning), Error prevention.
   - Improvement: prefix marked rows with a glyph in the row's first cell (`*`, as mc does; `FormatItemName` already owns the prefix) or add an underline; keep the colour. Add a `ScreenBuffer` assertion that a marked and an unmarked row differ in text, not only colour.
   - Effort: S to M (column alignment of the name).
   - Status: open; checked against the source on 2026-12-24.

37. **Focus on a `Button` or `CheckBox` is shown by a foreground colour change only, and the default scheme makes it low contrast** - Severity: **Medium**. Kind: accessibility.
   - Where: [Button.cs:291](../../iConsole/Controls/Buttons/Button.cs), [CheckBox.cs:124](../../iConsole/Controls/CheckBox.cs).
   - Problem: focus is a colour change only; in two themes it cannot be seen at all (finding 205), and in Default the disabled foreground equals the normal one. Heuristic: Accessibility.
   - Improvement: add a non-colour focus cue: draw the focused button as `>Title<` or reverse video, and a leading `>` before the check mark; set `DisabledForeground` to `DarkGray` in the Default scheme. Add a third `HighContrast` scheme later (the theme manager lists schemes from `ColorSchemes`).
   - Effort: S for the cue, M for a scheme. **Unverified**: contrast depends on the terminal palette; confirm with a render dump on Windows Terminal's Campbell and a Linux xterm palette.
   - Status: open; checked against the source on 2026-12-24.

38. **Closing the Git client while a push or pull runs loses its result** - Severity: **Low**. Kind: usability (feedback).
   - Where: [GitDialog.cs:71](../../iTerminal.Presentation.Xaml/Dialogs/GitDialog.cs) to `:74` (Esc is left to the dialog while an action runs; no notification follows a closed dialog).
   - Problem: a slow push over a bad link, Esc to get on, and the user never learns whether it worked or why it failed. Heuristic: Feedback, consistency with the sync dialog.
   - Improvement: inject `INotificationService` (optional, as `GitSyncDialog` does) and notify from `RunAction` when the dialog is no longer open; or refuse to close while `_busy` and say so.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

39. **The palette omits commands that cannot run now without saying so, and Enter ignores a command that then refuses** - Severity: **Low**. Kind: usability (feedback).
   - Where: [CommandCatalog.cs:62](../../iTerminal.Application/Services/CommandPalette/CommandCatalog.cs) to `:73`, [CommandPaletteDialog.cs:110](../../iTerminal.Presentation.Xaml/Dialogs/CommandPaletteDialog.cs) (the result of `RunCurrentAsync` is dropped).
   - Problem: typing "extract" with a file panel on a folder shows "No command matches.", which reads as "this app cannot do it". The command exists; it needs a different cursor row. Heuristic: Discoverability, Feedback. The palette also shows no matched letters for a fuzzy hit (research item 22 says `FuzzyMatcher` returns positions), so "cfld" finding "Compare folders" looks arbitrary.
   - Improvement: collect unavailable commands too, flagged `IsAvailable = false`, drawn in `DisabledForeground` with the reason in the description line (`Description` already has a row); Enter on one keeps the palette open and says why. Highlight the matched positions in `PaletteList.Draw`.
   - Effort: M. **Unverified**: how many commands expose a reason for `CanExecute` false is not known; most would show only "not available here".
   - Status: open; checked against the source on 2026-12-24.

40. **Folder completion goes quiet when the listing is slow, and offers case-insensitive matches on case-sensitive file systems** - Severity: **Low**. Kind: usability.
   - Where: [DirectoryCompletionModel.cs:85](../../iTerminal.Presentation/Model/DirectoryCompletionModel.cs), used by the command line through `TerminalCompletion`.
   - Problem: on a dead share the list stays empty with nothing to say it timed out, which looks like "no subfolders". On Linux, typing `docs/` offers `Docs/` and Tab rewrites the typed case into a name that may not be the one wanted. A typed `~` is not expanded. Heuristic: Feedback, Resilience.
   - Improvement: let a timed-out update publish one placeholder row ("Still reading…", not selectable) through `MatchingValues`, or set the owner's status; compare with `Ordinal` where the file system is case-sensitive (`OperatingSystem.IsLinux()`); expand a leading `~` and environment variables before `TryParse`.
   - Effort: S to M. **Unverified**: the dialogs' target boxes may expand `~` elsewhere; not checked.
   - Status: open; checked against the source on 2026-12-24.

41. **`Table<T>`: the header looks like the unfocused cursor row, sorting needs the mouse, and cells are cut by characters** - Severity: **Low**. Kind: consistency, accessibility, localization.
   - Where: [Table.cs:246](../../iConsole/Controls/Table.cs) (header colours), `:144` (`GetKeyHints`, no sort key), `:297` (cells cut by characters).
   - Problem: an unfocused table cannot be told from its header, the control itself offers no key to sort (some dialogs add Ctrl+Left and Ctrl+Right of their own), and a wide character misaligns a row. Heuristic: Consistency, Keyboard.
   - Improvement: draw the header in a distinct style, put a sort key in `Table` itself with a hint, and cut with `TextWidth.Fit`.
   - Effort: S to M.
   - Status: open; checked against the source on 2026-12-24.

42. **Two check-mark styles, and the checked glyph is a near twin of the unchecked one** - Severity: **Low**. Kind: consistency, accessibility.
   - Where: [CheckBox.cs:42](../../iConsole/Controls/CheckBox.cs) ("▣ " and "□ "), [CheckList.cs:252](../../iConsole/Controls/CheckList.cs) ("[x] " and "[ ] ").
   - Problem: `▣` and `□` differ by a small inner square, which many fonts draw nearly alike; the same dialog can show `▣ Move to Recycle Bin` and `[x] item` for the same idea. Heuristic: Consistency, Accessibility (glyphs a basic terminal lacks).
   - Improvement: draw `[x]`/`[ ]` in `CheckBox` too (or `☑`/`☐` with an ASCII fallback chosen once in `TextWidth`/a glyph table); keep the strings in one constants class shared with `CheckList` and `RadioButton`.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

43. **Toasts keep fixed colours and count characters** - Severity: **Low**. Kind: consistency, accessibility.
   - Where: [Toast.cs:54](../../iConsole/Controls/Toast.cs) to `:57` (fixed colours), `:81` (ellipsis by `Length`).
   - Problem: the colours ignore the theme and a wide-character message is cut at the wrong place. Heuristic: Consistency, Resilience.
   - Improvement: add success, warning and information colours to `ColorScheme` and use `TextWidth.Fit`.
   - Effort: S to M.
   - Status: open, partly fixed: the language dialog now clamps to the screen and has a cursor bar.

### What works well

- Git asks before Push, Abort merge and every destructive action, and says when it is still working.
- Toasts pair colour with a severity mark.
- The palette finds commands by translated or English name and shows their keys.
- The panel footer no longer scans the listing under a lock (finding 33 resolved).

### Research cross-reference

- Console survey item 108 and finding 30: a history list comes before toast actions.
- Survey 7 item 216 is the timing side of finding 30.

### Suggested order

1. Findings 209, 42 and 38 (small).
2. Findings 30 and 34.
3. Findings 37, 39, 40, 41, 43.

## File panels: listing a local folder

Scope: how the XAML file panels read and show a local folder (`ShellViewModel`, `DirectoryLister`, `OpenCommand`). Drive listings arrive through `ShowDrive` and were not reviewed. First reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the source. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Both findings are High: a silent cut at 10 000 entries, and listing on the key path.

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

### What works well

- Folders first, natural number order and hidden files are settings that apply at once.
- Drive listings are read by the drive, off the key handler.
- Opening a plain file starts its program on a background task.

### Research cross-reference

- Survey 7 item 218 (a busy mark while a listing loads) is the visible half of finding 203.

### Suggested order

1. Finding 202, then finding 203.

## File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe

Scope: the dialogs a user opens most often to change files, with what runs after Enter: `TransferDialog`, `DeleteDialog`, `RenameDialog`, `MultiRenameDialog`, `ConflictPromptDialog`, `TransferProgressDialog` and `WipeDialog`, all now in `iTerminal.Presentation.Xaml`. Re-reviewed on 2026-12-24 at commit `dc1afac0`, because Survey 6 bears on it most and because the XAML pages and the operations behind them had not been reviewed. Read: `CLAUDE.md`, `FileOperationDialogs.cs`, `FileOperationModels.cs`, `FormXamlDialog.cs`, `FormButtons.cs`, the XAML pages, `ConflictPromptDialog.cs`, `ConflictPromptModel.cs`, `MultiRenameModel.cs`, `TransferProgressModel.cs`, `WipeModel`, the file commands, the transfer, delete and rename code of `ShellViewModel`, `PanelModel.Relist`, `FileSystemService`, `IFileSystem`, `FileConflictResolver` and `FileConflictPolicy`. Not done: no app launch, no tests run, no render dump, no key trace, no timing. Everything that rests on reading alone is marked **unverified**.

### Summary

- Two High findings: replacing a folder on a move or rename deletes the folder that was there, for good, while every word on screen speaks of files (finding 184); and Esc on the progress window does not stop a local copy or move of the item in hand, which then reports success (finding 185).
- Several safeguards of the console dialogs did not survive the move to XAML: the free-space check, undo of multi-rename and of moves, the progress of a delete, and the guard against a second Enter on the wipe (findings 186, 187, 190 and 191).
- Every operation that succeeds clears the marks in both panels (finding 53), and the first error ends a batch (finding 188).
- Wins: operations run off the key handler, the delete dialog names a permanent delete in words and colour, the multi-rename preview costs no disk access, and the overwrite question has no default answer.

The file-operation pages did not change between `dc1afac0` and `ecd1c8c3`; the line numbers were checked for that run, and finding 214 was added on 2026-12-24.

### Findings

184. **Replacing a folder on a move or rename deletes the folder that was there, and the question speaks of a file** - Severity: **High**. Kind: usability (error prevention, data loss).
   - Where: [FileSystemService.cs:188](../../iTerminal.Infrastructure/Services/FileSystemService.cs) (`Directory.Delete(target, recursive: true)`, then `Directory.Move`), [ShellViewModel.cs:190](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (the same question for a folder as for a file), [FileConflictResolver.cs:53](../../iTerminal.Application/Services/FileConflictResolver.cs), [FileOperationModels.cs:38](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs) ("Overwrite files that are already there"), `:360` (the same in Rename). Survey 6 items 196 and 198.
   - Problem: with `photos` on both sides, F6 asks "photos is already in the target folder."; Overwrite, or the ticked box, removes the whole target folder, past the Recycle Bin, before the source takes its place. A copy of the same folder merges into it, so the same answer means two things. Heuristic: Error prevention, Consistency.
   - Improvement: for a folder target, say what will happen ("The folder photos exists. Replace it and delete what is in it, or merge?") with Merge as a choice; send the replaced folder to the Recycle Bin where there is one; change the box label to name folders. Move the old folder aside and delete it only after `Directory.Move` has succeeded: .NET cannot move a directory across volumes, so there the delete would be followed by a failure (**unverified**). Test with a folder that holds a file the source does not have.
   - Effort: M.

185. **Esc on the progress window does not stop the item being copied, and the result says it was copied** - Severity: **High**. Kind: usability (error recovery, feedback).
   - Where: [TransferProgressDialog.cs:36](../../iTerminal.Presentation.Xaml/Dialogs/TransferProgressDialog.cs) (`Close` cancels and closes), [ShellViewModel.cs:176](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (the token is checked once per top-level row), `:203` and `:219`, [IFileSystem.cs:36](../../iConsole/Interfaces/IFileSystem.cs) (the default overload ignores the token, and `FileSystemService` does not override it). Relates to resolved finding 29. Survey 6 item 195.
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
   - Where: [ShellViewModel.cs:225](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (only cancellation is caught; `Reload` is after the loop, not in a `finally`), `:336` to `:343` (the same for delete), [FileCommands.cs:90](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (a message box with the exception text, for I/O and access errors only). Survey 6 item 194; Survey 5 item 180.
   - Problem: one locked file in two hundred stops the rest. The message does not say how many were done, there is no Retry or Skip, and the rows already moved or deleted stay listed. Another exception type is lost on the worker and nothing is shown. `MultiRenameAsync` already relists in a `finally`. Heuristic: Error recovery.
   - Improvement: catch per row, ask through `IErrorPromptService` (Skip, Skip all, Retry, Cancel), relist in a `finally`, and end with "Copied 199 of 200; not report.docx: in use".
   - Effort: M.

53. **Every operation clears the marks in both panels, the skipped and the other panel's included** - Severity: **Medium**. Kind: usability (error recovery).
   - Where: [PanelModel.cs:37](../../iTerminal.Presentation.Xaml/Models/PanelModel.cs) (`Relist` keeps the cursor by name and not the marks), [FilePanel.cs:92](../../iTerminal.Presentation.Xaml/Controls/FilePanel.cs), [ShellViewModel.cs:545](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`Reload` reads both panels). Survey 6 item 193 (mc keeps failed and skipped files tagged).
   - Problem: rows skipped at a conflict or left by a cancel lose their mark, so the batch cannot be repeated on the rest. Marks made in the other panel vanish after an F7 or a rename on this side. Heuristic: Error recovery, User control.
   - Improvement: in `Relist`, carry `IsMarked` over by name, then clear only the rows the operation finished.
   - Effort: S. **Unverified** at run time.

189. **The progress bar moves once per top-level item** - Severity: **Medium**. Kind: usability (feedback).
   - Where: [TransferProgressModel.cs:85](../../iTerminal.Presentation.Xaml/Models/TransferProgressModel.cs) (`RowDone`), [ShellViewModel.cs:219](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs); its class comment says so.
   - Problem: copying one folder of thousands of files, or one large file, between local folders shows 0% and "Files: 0/N" until it is over, which looks like a hang. Copies off a drive do report bytes. Heuristic: Visibility of status.
   - Improvement: the per-file walk of finding 185 gives a count and the current file name; report bytes through the `StreamToAsync` progress that the drive path already uses.
   - Effort: S once 185 is done.

190. **The menu says "Undo rename or move", and only one single rename can be undone** - Severity: **Medium**. Kind: usability (error recovery), consistency.
   - Where: [MainScreen.xaml:51](../../iTerminal.Presentation.Xaml/Screens/MainScreen.xaml), [ShellViewModel.Panels.cs:128](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.Panels.cs), [ShellViewModel.cs:355](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (`_renamed` is set only here), `:430` (`MultiRenameAsync` records nothing). `mc-parity.md` lists undo of rename, multi-rename and dialog moves. Survey 6 item 198.
   - Problem: after a multi-rename or an F6 move, Ctrl+Z says "Nothing to undo." or, worse, undoes an older rename. Heuristic: Error recovery, Consistency.
   - Improvement: record the list of done (from, to) pairs of the last rename, multi-rename or move and undo them in reverse, or forget the older record when another operation runs and rename the menu entry.
   - Effort: M.

191. **A second Enter wipes at once, before the total is shown** - Severity: **Medium**. Kind: usability (error prevention).
   - Where: [ProtectModels.cs:410](../../iTerminal.Presentation.Xaml/Models/ProtectModels.cs) (`Confirm` runs on the second call with no time or count check), [ProtectDialogs.cs:164](../../iTerminal.Presentation.Xaml/Dialogs/ProtectDialogs.cs). The console dialog ignored an Enter within 400 ms (one of the retired findings 44, 45, 51 and 52).
   - Problem: Enter pressed twice, or held long enough to repeat, destroys the files before the user has read the warning or the "written in total" line, which is counted in the background. Heuristic: Error prevention.
   - Improvement: ignore an Enter within 400 ms of arming and until `Measure` has ended, with an injected `ITimeProvider`; better, arm with Enter and run with Y. Test both.
   - Effort: S. **Unverified**: key repeat was not traced.

47. **The overwrite question names the file but not what differs, and it opens on the tick box** - Severity: **Medium**. Kind: usability.
   - Where: [FileConflictResolver.cs:53](../../iTerminal.Application/Services/FileConflictResolver.cs), [ConflictPromptDialog.cs:34](../../iTerminal.Presentation.Xaml/Dialogs/ConflictPromptDialog.cs) (`InitialFocus => ApplyToAllBox`), [ConflictPromptDialog.xaml:9](../../iTerminal.Presentation.Xaml/Dialogs/ConflictPromptDialog.xaml) (fixed white on dark red). Survey 6 item 193.
   - Problem: Keep newer and Keep larger are offered without either side's date or size, which mc and Microsoft's guidance both put in this question. Enter does nothing on the tick box, which takes Space only (**unverified** in the dialog). Heuristic: Recognition rather than recall, Consistency.
   - Improvement: two lines, "Source: 12.3 MB, 2026-11-14 10:02" and "Target: ...", from the two URLs; focus Skip first; take the error colours from the theme.
   - Effort: S to M.

46. **The multi-rename preview cannot be scrolled from the keyboard** - Severity: **Medium**. Kind: usability, accessibility.
   - Where: [FileOperationDialogs.cs:353](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (`PreviewList.CanFocus = false`), [MultiRenameModel.cs:110](../../iTerminal.Presentation.Xaml/Models/MultiRenameModel.cs) (the reason is trailing text in one colour).
   - Problem: rows below the first screenful cannot be read with the keyboard, so a blocked or duplicate name there is counted and not found; with long names the reason falls past the right edge. Heuristic: Keyboard, Error prevention.
   - Improvement: forward Up, Down, PageUp and PageDown from the three boxes to the list; start a row that will not be renamed with `!` and colour it with `ColorScheme.Error`.
   - Effort: S to M.
   - Status: partly fixed by #1100; a preview cut at 500 rows now ends with "… and N more rows".

192. **Much of what these dialogs and their results say is English only** - Severity: **Medium**. Kind: localization.
   - Where: [FileOperationModels.cs:246](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs) ("Delete N items", "Delete folder"), `:412` and the other validation messages, [FileOperationDialogs.cs:124](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (dialog titles), [ProtectModels.cs:354](../../iTerminal.Presentation.Xaml/Models/ProtectModels.cs) (the whole wipe screen), [TransferProgressModel.cs:125](../../iTerminal.Presentation.Xaml/Models/TransferProgressModel.cs) ("Files:", "Size:"), `:46` (`Progress.CancelFooter` has no key in any `.resx` file), [ShellViewModel.cs:233](../../iTerminal.Presentation.Xaml/Models/ShellViewModel.cs) (result lines), [GitModel.cs:272](../../iTerminal.Presentation.Xaml/Models/GitModel.cs).
   - Problem: a German or Hungarian user reads a translated form with an English title, error, warning and result; the text that says a wipe cannot be undone is among them. Heuristic: Consistency, Error recovery.
   - Improvement: `UiText.Get` with keys in all six files, the file operations first and the warnings before the status lines; add a test that opens each dialog in `de`.
   - Effort: M.

49. **A folder is deleted with no word of how much is in it** - Severity: **Low**. Kind: usability (error prevention).
   - Where: [FileOperationModels.cs:237](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs) (Recursive starts ticked), `:233` (several items are one line, "N items: a, b, c"), [FileOperationDialogs.cs:104](../../iTerminal.Presentation.Xaml/Dialogs/FileOperationDialogs.cs) (the box is scrolled to its end). Survey 6 item 198.
   - Problem: one Enter removes a tree whose size is unknown; for a long selection only the last names are in view. Heuristic: Error prevention.
   - Improvement: count files and bytes on a worker (`ShellViewModel.Measure`) and show "N files, X" when it lands.
   - Effort: S to M.
   - Status: partly fixed. The permanent delete is named on the button and on a warning line; the count is open.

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
   - Status: the other half is fixed: a name with a path separator is now refused with "cannot be a name".

214. **A second operation of the same kind is dropped without a word while the first runs** - Severity: **Low**. Kind: usability (feedback).
   - Where: [FileCommands.cs:61](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) to `:66` (`Begin` returns false), for example `:334` (delete ignores the result).
   - Problem: a delete shows no progress (finding 186), so the user presses F8 again, confirms, and nothing happens. Heuristic: Visibility of status.
   - Improvement: when `Begin` returns false, say "Still working on the previous operation" on the status line.
   - Effort: S

### What works well

- Copy, move, delete and rename run on a worker ([FileCommands.cs:67](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs)), and an I/O or access error reaches a message box.
- The delete dialog starts on the Recycle Bin or Trash where there is one; without it the button reads "Delete for good" in the error colour with a warning line, and the title and colour follow the tick at once.
- The overwrite question has no default button, offers Skip, Rename, Keep newer and Keep larger with a letter each, and Esc cancels the run.
- A folder cannot replace itself or a folder it is inside ([FileSystemService.cs](../../iTerminal.Infrastructure/Services/FileSystemService.cs)).
- The rename box selects the name without its extension; multi-rename plans from names alone, so typing never waits for the disk.
- The transfer box holds the full target path for one item, shows it under the box and accepts a new name; the typed error clears when the user types.
- The wipe dialog keeps its footer to the keys of the phase and says what an overwrite cannot reach.

### Research cross-reference

- **Survey 6 items 193 to 198** are the design side of findings 47, 53, 184, 185, 188 and 190.
- **Survey 5 item 180** (an error that says what to do next): finding 188 extends it to the file operations.
- **Survey 5 item 182** (a read-only run) would gate these commands; nothing here depends on it.
- **AI overview, a shared shape for approvals:** finding 49's counted summary would give it the data. Not re-checked in the research document.
- Layout decisions needed first: the folder question of finding 184 (one more answer in a three-by-two grid) and a hide key for the progress window (finding 185).
- `mc-parity.md` disagrees with the source on the free-space guard (finding 187) and on undo of multi-rename and moves (finding 190). It was not edited.

### Suggested order

1. Quick wins (S): finding 53 (keep marks), finding 191 (wipe guard), finding 187 (free space), findings 50 and 54.
2. High: finding 184 (folder replace), then finding 185 with 189 (per-file copy that can stop and report).
3. Medium: findings 188, 186, 190, 47, 46 and 192, then 49.

## Music player: F3 music viewer, playlist and catalog panels, audio output

Scope: the XAML F3 music viewer and the playlist and catalog panels. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Polish only: English text in the viewer (62), idle-pass work (63), wide characters (64).

### Findings

62. **The music viewer speaks English only, and the catalog names untagged folders in English** - Severity: **Low**. Kind: localization, accessibility.
   - Where: [MusicViewerModel.cs:19](../../iTerminal.Presentation.Xaml/Models/MusicViewerModel.cs) (`Footer`), `:140` to `:145` (tag text and playback line), [MediaDialogs.cs](../../iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs) (`GetKeyHints`), [MusicLibraryEntry.cs:19](../../iTerminal.Domain/Data/Music/MusicLibraryEntry.cs).
   - Problem: in the five other languages the viewer's text, hints and the "Unknown artist" and "Unknown album" folders stay English. Heuristic: Localization.
   - Improvement: take the strings from `UiText.Get` with keys in all six `.resx` files and translate the two folder names at display time.
   - Effort: S.
   - Status: open; rewritten for the XAML viewer. The two fixed colours are gone.

63. **The music viewer formats its playback line on every idle pass** - Severity: **Low**. Kind: performance.
   - Where: [MusicViewerModel.cs:145](../../iTerminal.Presentation.Xaml/Models/MusicViewerModel.cs) (`Tick` interpolates the line), [MediaDialogs.cs](../../iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs) (`OnIdle`).
   - Problem: a string is built about once a millisecond while the viewer is open, although it changes once a second. **unverified** (no measurement). Heuristic: Performance.
   - Improvement: build it only when the state, the second or the volume moved.
   - Effort: S. **Unverified**: no frame timing.
   - Status: open; checked against the source on 2026-12-24.

64. **Wide characters, a short terminal and a half-width footer are not handled** - Severity: **Low**. Kind: accessibility, resilience to content.
   - Where: [LinesControl.cs:33](../../iTerminal.Presentation.Xaml/Controls/LinesControl.cs) (tag rows cut by characters), [ContentModelMusicPlaylist.cs:551](../../iTerminal.Presentation/Model/ContentModels/ContentModelMusicPlaylist.cs) (`header.Length`), `:577` (the long footer).
   - Problem: wide titles break the columns, and in a narrow panel the middle of the footer (volume, repeat, shuffle) is what is cut. Heuristic: Resilience.
   - Improvement: use `TextWidth` in `LinesControl` and the header, and drop the footer hint before the state.
   - Effort: S to M. **Unverified**: all three by reading only; a `ScreenBuffer` test with a CJK title and an 80x12 buffer would show them.
   - Status: open; checked against the source on 2026-12-24.

### What works well

- One shared player: viewer, panels and queue agree, and seek applies only to the cued file.
- Tags are read on a background task.
- A refused action says why in the status line.

### Research cross-reference

- Library comparison item 110 (scrolling text) still fits the narrow playlist header.

### Suggested order

1. Findings 62 and 63, then 64.

## Dialog set: tables, live data and labels across the dialogs

Scope: tables, live data and labels across the XAML dialogs. Method: a text search over the dialog, model and page files, then a close read of the mail, benchmark, torrent and system information dialogs; not every dialog was read. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- The largest gap is localization (207).
- The Torrent list does not fit 80 columns (69).
- System information is resolved as a key and value text (70).

### Findings

207. **Many XAML screens are English only** - Severity: **Medium**. Kind: localization.
   - Where: [GitDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/GitDialog.cs) with `GitModel.cs` (no localizer call), [ViewerDialog.cs:151](../../iTerminal.Presentation.Xaml/Dialogs/ViewerDialog.cs), [TorrentsDialog.cs:50](../../iTerminal.Presentation.Xaml/Dialogs/TorrentsDialog.cs), [MediaDialogs.cs](../../iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs), [OfficeEditorDialog.cs:42](../../iTerminal.Presentation.Xaml/Dialogs/OfficeEditorDialog.cs), [FormatViewerModel.cs:11](../../iTerminal.Presentation.Xaml/Models/FormatViewerModel.cs). A search of each dialog with its page and model finds no localizer call for 29 of the files in `Dialogs/`; a few of those, such as `MessageDialog` and `PromptDialog`, only show the caller's text.
   - Problem: a user of German, French, Spanish, Italian or Hungarian gets translated menus and then English titles, labels, questions and key hints. `CLAUDE.md` asks for a key in all six files for every new string. Heuristic: Consistency, Localization.
   - Improvement: one increment per dialog family, moving literals to `UiText.Get`; add a test that switches the language and draws each dialog, comparing with the English frame.
   - Effort: L

68. **Two dialogs still paint their tables by hand: the mail inbox and message headers, and the benchmark results** - Severity: **Low**. Kind: consistency, maintainability.
   - Where: [MailDialog.cs:1033](../../iTerminal.Presentation.Xaml/Dialogs/MailDialog.cs) (header string with its spaces baked in), `:1056` (rows), `:1067` to `:1070` (`PadRight(9)`), `:1156` (`Put` cuts by characters), [BenchmarkDialog.cs:244](../../iTerminal.Presentation.Xaml/Dialogs/BenchmarkDialog.cs).
   - Problem: each dialog measures its own columns and pads text to them. A column cannot be sorted by a header click, a value that is longer than its column is cut by hand, and a wide character misaligns the row. Heuristic: Consistency, Data binding. The same job is done by `Table<T>`, which binds to a `ConcurrentObservableCollection`, redraws on `CollectionChanged`, and already has `SortColumn`/`SortRequested`, which `ProcessManagerDialog` uses.
   - Improvement: convert the mail inbox to `Table<MailListing>` with the listings applied on the UI thread in `OnIdle` (the inbox is written from a worker thread and needs that hand-off first), and the message headers to a `KeyValueList` (recommended); keep the benchmark's prompt, overall score and notes as text and make only the probe rows a table, which changes the 22-row test (recommended), or record the report as not a table. Each conversion needs its localized column headers in all six `.resx` files, inserted in sorted order, and its own tests.
   - Effort: M per dialog. **Unverified**: neither conversion has a test that reads a row back from the table yet.
   - Status: open.

69. **The Torrent manager has fixed columns that are cut on an 80-column screen, and no sort** - Severity: **Medium**. Kind: usability
   - Where: [TorrentsModel.cs:10](../../iTerminal.Presentation.Xaml/Models/TorrentsModel.cs) (the row format, about 98 cells), `:54` (`NameWidth = 45`), [TorrentsDialog.cs:68](../../iTerminal.Presentation.Xaml/Dialogs/TorrentsDialog.cs) (width at most 100).
   - Problem: at 80 columns the upload rate and the peers are off the right edge; the name column does not follow the width; the list cannot be sorted. Heuristic: Resilience to size. **unverified**: arithmetic from the format string.
   - Improvement: compute the name width from the list width, or bind a `Table<T>` with a sort.
   - Effort: S. **Unverified**: whether `Draw` and the base footer both paint the key line today; a render dump of the Torrent dialog would settle it.
   - Status: open; rewritten for the XAML dialog.

### What works well

- Lists are bound `ItemsListBox` or `Table` controls in most dialogs.
- Workers park results for `OnIdle`.

### Research cross-reference

- No research item covers dialog tables.

### Suggested order

1. Finding 69.
2. Finding 207, one dialog family at a time.
3. Finding 68.

## Menus: menu bar, drop-downs, context menu and the file panel's right-click menu

Scope: the menu bar and drop-downs (`iConsole`) and the XAML panel menu (`ContextMenuPopUp`, which replaced `ContextMenu` on the main screen). Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- A command that cannot run closes the menu in silence (79), and the menu letters are colour only (78).
- Win: the panel menu scrolls now, so finding 76 is resolved.

### Findings

79. **A menu entry cannot be disabled, and a command that cannot run closes the menu and says nothing** - Severity: **Medium**. Kind: usability, feedback.
   - Where: [MenuItem.cs:588](../../iConsole/Controls/MenuBar/MenuItem.cs) (the result of `RunAsync` is ignored and the menu closes).
   - Problem: Edit and File entries that need a file (Copy, Delete, Compress) or a drive that is not there are drawn as if they could run. The file keys say "Nothing selected" (`NothingToActOnTest`), but an entry that runs the same command from the menu may close the menu with no message, and a command that throws leaves no sign on screen. Heuristic: Feedback and visibility of status, Error prevention and recovery (Nielsen heuristics 1 and 9, Survey 1).
   - Improvement: when the drop-down opens, mark entries whose `CanExecute()` is false as disabled (drawn faint, skipped by Up and Down, as `ContextMenu` does); and when `RunAsync` returns false or throws, raise a toast through `INotificationService`. Measure the cost of 60 `CanExecute` calls on open first.
   - Effort: M. **Unverified**: which menu commands refuse without their own message; a `ConsoleAppDriver` test that chooses Copy from the Edit menu on the `..` row would show it.
   - Status: open; checked against the source on 2026-12-24.

78. **The menu bar shows its Ctrl+letter only by colour, and a translated title often has no such letter** - Severity: **Medium**. Kind: accessibility, localization.
   - Where: [MenuItem.cs:832](../../iConsole/Controls/MenuBar/MenuItem.cs), [ConxelString.cs:196](../../iConsole/Display/ConxelString.cs) (colour only, and nothing when the title lacks the letter), [MainScreen.xaml:10](../../iTerminal.Presentation.Xaml/Screens/MainScreen.xaml) (the letters).
   - Problem: the Ctrl+letter is shown by colour only, a translated title often lacks the letter, and in the Dark and Mainframe themes the letter is black on black (finding 205). Heuristic: Discoverability, Accessibility.
   - Improvement: let `HighlightHotKey` also set `IsUnderline` (as `ContextMenu` does), and when the title lacks the letter draw a suffix such as `Werkzeuge(T)` in the bar. The width code in `TerminalMenuBar.OnInitializeLayout` and the click code in `MenuBar` read `Text.Length`, so keep the suffix inside the title text, not in the draw only.
   - Effort: S to M. Related: the `&` marker for menu titles (console survey item 147) would give each language its own visible letter, but the keys would then differ by language, which `key-patterns.md` argues against; keep the key fixed and show it.
   - Status: open; checked against the source on 2026-12-24.

74. **The panel menu is one long unsorted run of text rows, with no groups or letter keys** - Severity: **Medium**. Kind: usability.
   - Where: [MainScreen.ContextMenu.cs:30](../../iTerminal.Presentation.Xaml/Screens/MainScreen.ContextMenu.cs) to `:104` (no separator and no hot key among the entries).
   - Problem: on a local file with three open-with and three edit-with programs the list can reach about 27 rows (Open, six programs, and up to 20 commands from View to Properties). There is no gap between "look at it", "change it", "pack it" and "dangerous" (Delete, Secure wipe sit between Move and Properties with no break), and no letter picks an entry although `ContextMenu` supports both. Heuristic: Error prevention (a destructive entry beside harmless ones), Efficiency.
   - Improvement: add `ContextMenuItem.Separator()` between look, change, pack and remove entries, and `&` hot keys.
   - Effort: M.
   - Status: open, partly fixed: a letter now jumps to an entry that starts with it.

77. **The drop-down menus have no letter jump, page keys or mouse wheel** - Severity: **Low**. Kind: usability, efficiency.
   - Where: [MenuItem.cs:772](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:794` (Up, Down, Enter, Home, End, Left, Right, Esc; no page keys, letter jump or wheel).
   - Problem: on 80x24 the top level of Tools still shows about 20 rows with the six submenus at the bottom, and a mouse user cannot scroll a drop-down at all. Reaching "Tetris" is Tools, Down to Games, Right, then Down presses. The key hint line of an open menu (`MenuItem.cs:595` to `:603`) does not name the command palette (Shift+F1), which is the real fast path; the Help menu lists it. Heuristic: Efficiency, Discoverability, Consistency (the context menu jumps by letter, the menu does not).
   - Improvement: in `MenuItem.HandleKeyEventAsync` add PageUp, PageDown and a first-letter jump (the code of `ContextMenu.JumpToLetter`, moved to a shared helper in `iConsole`), handle `WheelDelta` and hover next to `HandleDropDownClickAsync`, and add "Shift+F1 Command palette" to the open-menu hints. Test: Tools menu at 80x24, press "G" on the top level, the cursor is on Games.
   - Effort: M.
   - Status: open; checked against the source on 2026-12-24.

83. **Esc in a drop-down submenu closes the whole menu** - Severity: **Low**. Kind: consistency.
   - Where: [MenuItem.cs:794](../../iConsole/Controls/MenuBar/MenuItem.cs) (Esc closes the whole menu).
   - Problem: Left goes back one level, Esc closes every level. Heuristic: Consistency, user control (`CLAUDE.md`: one layer at a time). **unverified** at run time.
   - Improvement: make Esc close the open submenu first.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

82. **Menu widths and click positions count characters, not cells** - Severity: **Low**. Kind: resilience to content.
   - Where: [MenuBar.cs:114](../../iConsole/Controls/MenuBar/MenuBar.cs) and `:126`, [MenuItem.cs:88](../../iConsole/Controls/MenuBar/MenuItem.cs), [ContextMenuModel.cs:90](../../iTerminal.Presentation.Xaml/Models/ContextMenuModel.cs) to `:115`.
   - Problem: a title or an entry with a wide character (a CJK or emoji name from a plugin or a program name in "Open with") is counted as one cell, so the drop-down is too narrow and a click lands on the wrong title. The six shipped languages are all narrow, so nothing is wrong today. Heuristic: Resilience to content.
   - Improvement: replace `.Length` with `TextWidth.Of` in the width and hit-test code, and pad with the same helper. Test: a title with two wide characters, the drop-down has the right width and a click on its last cell opens it.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

81. **Draw of an open drop-down allocates on every frame** - Severity: **Low**. Kind: performance.
   - Where: [MenuItem.cs:83](../../iConsole/Controls/MenuBar/MenuItem.cs) (`GetEntryColumns` builds a list and formats each chord on every draw).
   - Problem: with the Tools menu open the pass does about 120 small allocations per frame for text that does not change while the menu is open. The cost is small against the 200 ms budget, but the menu is redrawn on every frame the layer is repainted. Heuristic: Performance.
   - Improvement: compute the column widths and the formatted entries once in `OpenMenu` (and again in `Localize`), and cache the parsed title in `ContextMenuItem`. Measure before and after with the profiler agent before spending time on it.
   - Effort: S. **Unverified**: no timing was taken.
   - Status: open; the context menu half is fixed, its rows are built once.

80. **Ctrl+H opens the Help menu, and some terminals send that byte for Backspace** - Severity: **Low**. Kind: usability, consistency with the key rules.
   - Where: [TerminalInputUtf8Decoder.cs:812](../../iConsole/Inputs/TerminalInputUtf8Decoder.cs) (a byte below 0x20 becomes Ctrl+letter, so 0x08 is Ctrl+H), `MainScreen.xaml` (Help is Ctrl+H).
   - Problem: the project already avoids Ctrl+M because a TTY sends the same byte as Enter. Ctrl+H is the same case for Backspace on terminals whose Backspace sends 0x08 (some serial and older SSH set-ups). There Backspace in a place that does not consume it would open the Help menu. Heuristic: Keyboard and focus.
   - Improvement: record it in `key-patterns.md` and check on such a terminal with a key trace. If confirmed, decode 0x08 as Backspace when no Ctrl was reported another way, and leave the Help menu on F1 and Ctrl+Shift letters.
   - Effort: S. **Unverified**: no terminal with a 0x08 Backspace was available; a key trace would confirm what arrives.
   - Status: open; checked against the source on 2026-12-24.

### What works well

- The panel menu offers only what can run, takes its titles from resource keys, shows keys from the commands, is modal and restores the focus.
- Its highlight skips separators and follows the pointer.

### Research cross-reference

- Survey 2 item 138 and finding 79 are the same gap.

### Suggested order

1. Findings 83, 82, 80 (small).
2. Findings 79 and 78.
3. Findings 74 and 77, then 81.

## F3 viewer and F4 editors

Scope: the XAML F3 text viewer, F4 text and hex editor, the format viewer footer and the F4 Office editor. It replaces the earlier log history scope. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Finding 201 loses data on an ordinary save and comes first.
- Large files are read on the key path (204).
- The XAML rewrite left viewer features behind (206).

### Findings

201. **Saving in the F4 editor destroys the characters of a file that is not UTF-8** - Severity: **High**. Kind: usability (data loss).
   - Where: [EditorModel.cs:42](../../iTerminal.Presentation.Xaml/Models/EditorModel.cs) (`Encoding.UTF8.GetString`, invalid bytes become U+FFFD), `:59` and [EditorDialog.cs:368](../../iTerminal.Presentation.Xaml/Dialogs/EditorDialog.cs) (saved back as UTF-8), [FileCommands.cs:424](../../iTerminal.Presentation.Xaml/Commands/FileCommands.cs) (text extensions open as text without any check).
   - Problem: a Windows-1250 or Latin-1 `.txt` or `.cs` file opens with replacement characters, and any save writes them over the original bytes; a UTF-16 file is damaged the same way. `media-and-documents.md` records this as a bug that was fixed once. No test covers a non-UTF-8 file. Heuristic: Error prevention.
   - Improvement: decode with `TextEncodings.Decode` and keep the encoding for the save; until then use `EditorModel.TryDecodeExactly` on load and open a file that does not round-trip read-only or in hex, saying why.
   - Effort: S for the guard, M for code pages

204. **F3 and F4 read the whole file on the key path with no size limit** - Severity: **High**. Kind: performance.
   - Where: [MainScreen.cs:958](../../iTerminal.Presentation.Xaml/Screens/MainScreen.cs), [ViewerModel.cs:78](../../iTerminal.Presentation.Xaml/Models/ViewerModel.cs) and `:101`, [EditorModel.cs:35](../../iTerminal.Presentation.Xaml/Models/EditorModel.cs), [FileSystemService.cs:149](../../iTerminal.Infrastructure/Services/FileSystemService.cs) (`File.ReadAllBytes`, returned as a finished task).
   - Problem: F3 on a large log or a disk image freezes the screen while the bytes are read, decoded and split, holds several copies in memory, and above the array limit fails with no message (**unverified**: no large file was opened). Heuristic: Performance (200 ms), Error recovery.
   - Improvement: read on a background task with a "Reading..." state, page large files (`PagedDataSource`) or refuse text mode above a size and open the hex view over a stream.
   - Effort: M to L

206. **The XAML viewer has no code pages, line wrap, follow, log history or query line** - Severity: **Medium**. Kind: usability.
   - Where: [ViewerDialog.cs:149](../../iTerminal.Presentation.Xaml/Dialogs/ViewerDialog.cs) (only F4 and F5), [ViewerModel.cs:101](../../iTerminal.Presentation.Xaml/Models/ViewerModel.cs) (UTF-8 only), [FormatViewerModel.cs:11](../../iTerminal.Presentation.Xaml/Models/FormatViewerModel.cs) (the format viewer footer has no query).
   - Problem: F8, F2, following a growing log, Ctrl+PageUp through earlier logs and the CSV or SQLite query line are described in `media-and-documents.md` and not reachable in the application. A non-UTF-8 file cannot be read correctly. Heuristic: Consistency, Efficiency.
   - Improvement: bring back code pages and wrap first (`TextEncodings`, `TextViewerControl.WrapLines` and the existing commands), then follow and log history, then the query line; correct the architecture page for what is not coming back.
   - Effort: L

208. **The Office editor does not mark the current cell, and its six columns do not fit 80 columns** - Severity: **Medium**. Kind: usability, accessibility.
   - Where: [OfficeEditorModel.cs:28](../../iTerminal.Presentation.Xaml/Models/OfficeEditorModel.cs) (`VisibleColumns = 6` of 16 cells each), `:359` (only the row gets a `>`).
   - Problem: in a spreadsheet nothing on the grid shows which column the cursor is in; only the address in the heading does. A row is about 101 cells, so on 80 columns the cursor moves into columns that are off the screen. Heuristic: Visibility of status. **unverified**: not drawn.
   - Improvement: take the number of columns from the view width and mark the current cell with brackets or the cursor-row colours.
   - Effort: S

215. **Closing the Office editor during a save can block the key handler for five seconds** - Severity: **Low**. Kind: performance.
   - Where: [OfficeEditorModel.cs:284](../../iTerminal.Presentation.Xaml/Models/OfficeEditorModel.cs) (`_save?.Wait`).
   - Problem: Esc, then y, while a large document is being written stops the screen until the write ends; a failed write also throws out of `Close`. Heuristic: Performance.
   - Improvement: keep the dialog open with "Saving..." until the task ends, or let the task finish on its own and dispose the document in its continuation.
   - Effort: S

### What works well

- The Office editor writes atomically, asks before a delete and before discarding, and reads and saves off the UI thread.
- The text editor keeps backups on a worker.
- The hex view refuses to turn bytes into text that would not round-trip.
- Format viewers read on background tasks.

### Research cross-reference

- Console survey items on viewers are unaffected.

### Suggested order

1. Finding 201.
2. Finding 204.
3. Findings 208 and 215.
4. Finding 206.

## List-and-form dialogs: contact manager, environment variables editor, workspace manager

Scope: the XAML contact manager, environment editor and workspace manager, which keep the hand-painted lists and one-line forms of the retired dialogs. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- The contact list re-sorts the store once per row (86, High, cost not measured).
- The forms have no cursor (88) and environment secrets show in clear (98).

### Findings

86. **The contact list sorts the whole store once per row on every draw and every cursor key** - Severity: **High**. Kind: performance. **Unverified** (cost not measured).
   - Where: [ContactsDialog.cs:110](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) (`Visible` calls `_store.Find` on each read), `:390` and `:485` (the `FindIndex` lambdas that read `Selected`), [Contact.cs:85](../../iTerminal.Presentation/Model/Contacts/Contact.cs).
   - Problem: `Selected?.Id` sits inside the predicate, so it is evaluated for every contact the search walks past, and each evaluation runs `Find`, a filter plus a two-key sort. For a highlight at row k of n contacts the cost is about k sorts of n items, per frame and per key. A few hundred contacts are fine; a few thousand (an imported address book) put the key handler and `Draw` past the 200 ms budget, and holding Down repeats it. Heuristic: Performance.
   - Improvement: read `Selected?.Id` once into a local before the lambda (an S change that removes the factor k). Then keep the sorted, filtered list the way `EnvironmentVariablesDialog.VisibleList` does (`:249`: rebuilt only when the rows or the filter changed), keyed on a change counter in `ContactStore` that `Add`, `Update` and `Remove` move. Test: a store of 3 000 contacts, highlight on the last, one `HandleKeyEventAsync(Down)` and one `Draw` each under 200 ms (assert on `PhaseDurations`), plus a test that the list refreshes after an add.
   - Effort: S for the local, M with the cache.
   - Status: open; checked against the source on 2026-12-24.

87. **A path-list variable such as `Path` is edited as one long string** - Severity: **Medium**. Kind: usability.
   - Where: [EnvironmentDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (one-line value form; no list editor).
   - Problem: since #894 the highlighted value wraps over several rows and ends with "…" when cut, list rows that are cut end with "…", the form shows the end of the value and takes up to 32 766 characters. What is left is that `Path`, `LD_LIBRARY_PATH`, `PSModulePath` and the like are lists of folders joined by `;` or `:`: changing one entry in the middle means deleting everything after it and typing it again (finding 88), and nothing shows the entries one by one. Heuristic: Efficiency, Error prevention.
   - Improvement: for a path-list variable (a name ending in `PATH`), a second step lists its entries with the separator of the system, so one entry can be added, moved or removed; it needs a layout decision first (inline rows or a second dialog; console survey item 144). Check the sentence in `dialogs.md` ("the highlighted one shown in full under the list") against the wrapped detail, which still cuts a very long value with "…".
   - Effort: L.
   - Status: open; checked against the source on 2026-12-24.

88. **The three forms have no cursor, and Esc throws the typed text away** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [ContactsDialog.cs:232](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) to `:266` (paste and delete word exist now; Esc discards), `:285` to `:293` (append only), [EnvironmentDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs).
   - Problem: a typo in the middle means deleting to it and retyping, nothing can be copied, and Esc drops a long edit with no question. Heuristic: Consistency, Error prevention.
   - Improvement: build each form from a `FormPanel` with `TextBox` fields, attached with `AddControl` only while the form is open, as the remote dialog does: five fields for a contact, name and value for a variable (name disabled while changing), one field for a workspace name (`SelectAll()` on open replaces the hand-made "selected" flag). Keep the field-by-field Enter flow through the form's own key handling. Ask "Discard the changes? (y/n)" on Esc when a field differs from its start value, reusing the snapshot comparison from the remote dialog. Test: a character typed in the middle of a field; copy and paste between fields; Esc on an unchanged form goes straight back, on a changed one asks.
   - Effort: M per dialog.
   - Status: open, partly fixed: paste, delete word and clear work.

90. **Restoring a workspace checks the folders with blocking calls on the key path and shows no busy state** - Severity: **Medium**. Kind: performance, feedback. **Unverified**.
   - Where: [WorkspaceLayoutService.cs:89](../../iTerminal.Presentation/Services/Workspaces/WorkspaceLayoutService.cs) (`Directory.Exists` and `File.Exists` before the first `await`).
   - Problem: a workspace that holds a mapped network drive, a UNC path or an NFS mount that is gone makes `Directory.Exists` wait for the system timeout (many seconds on Windows) inside the key handler's synchronous part. The dialog has already closed, so the screen shows the old panels and nothing says a restore is running. A slow remote panel does the same through `SetUrlAsync`. Heuristic: Performance (key handler 200 ms), Feedback and visibility of status.
   - Improvement: run the existence check as `await Task.Run(...)` with a short timeout (a timeout adds the "no longer exists" problem to the list that the toast already reports), and notify "Restoring 'X'…" when the restore starts through the existing `INotificationService`. Confirm with a `ConsoleAppDriver` test whose layout service blocks, asserting that the key handler returns within 200 ms.
   - Effort: S to M.
   - Status: open; checked against the source on 2026-12-24.

91. **Messages built in the services and a few labels are English literals, and the form picks its field by matching English words** - Severity: **Medium**. Kind: localization.
   - Where: [Contact.cs:35](../../iTerminal.Presentation/Model/Contacts/Contact.cs), [ContactsDialog.cs:430](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs) (`Contains("email")`, `Contains("phone")`), `:137`, [EnvironmentDialog.cs:306](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs:142](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs), `:712`, [WorkspaceLayoutService.cs:45](../../iTerminal.Presentation/Services/Workspaces/WorkspaceLayoutService.cs) and `:101`, [SessionEnvironment.cs:24](../../iTerminal.Application/Services/SystemSettings/SessionEnvironment.cs).
   - Problem: a German user sees the English validation text, the English words in the workspace detail line and in the "back, except:" toast, and the English success message after changing a session variable. Once the contact messages are translated, the `Contains("email")` test stops working, and the cursor no longer jumps to the field at fault. Heuristic: Consistency (text), Localization.
   - Improvement: give `Contact.Validate` a result that names the field (an `out` field index or a small enum next to the message), so the dialog never reads the text; take every message from `UiText.Get` with a key in all six `.resx` files in sorted position (the `SysVal.*` messages are the model). Use `DescribeBar` keys, translate the three layout-service problems, and use one localized "Any other key" label shared by the three dialogs. Test: switch the language to `de` and assert the contact error and the bar name differ from English.
   - Effort: S to M.
   - Status: open; checked against the source on 2026-12-24.

92. **Names, emails and values are cut and padded by UTF-16 length, so CJK, emoji and accented text misalign** - Severity: **Medium**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [ContactsDialog.cs:642](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs), [EnvironmentDialog.cs:1083](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs:743](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (all cut by `.Length`).
   - Problem: a contact named in Chinese or Japanese takes two columns a character, so its row is wider than its column, the email column moves right, and the right edge of the row is cut by the renderer. A workspace or variable name with an emoji does the same. Contacts are the most likely place in the app for non-Latin text. Heuristic: Resilience to content.
   - Improvement: replace each local `Fit`, `Clip` and the clipping half of `Put` with `TextWidth.Fit` (and `TextWidth.Of` for the width of the count at `ContactManagerDialog.cs:554`), the change `CsvGrid` already had. A table conversion (finding 93) gives the same result through `Table<T>`. Test: a row with `日本語` in the name column keeps the email at the same column as an ASCII row.
   - Effort: S per dialog.
   - Status: open; checked against the source on 2026-12-24.

93. **The three lists are hand-painted tables, and the workspace header is already out of line with its rows** - Severity: **Medium**. Kind: consistency, maintainability. Same family as finding 68. The header offset is **unverified** (counted by hand, not rendered).
   - Where: [ContactsDialog.cs:537](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs), [EnvironmentDialog.cs:852](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs), [WorkspacesDialog.cs:631](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (header string) against `:665` (computed widths).
   - Problem: the workspace header places its arrow at column 45 of the row and the rows place theirs at column 53, and a translated header (one resource string) breaks the alignment again. None of the three lists has a scroll bar, a sort by header, or a mouse path beyond a click and the wheel; each dialog re-implements scrolling, mouse hit-testing (`ContactAt`, `VariableAt`, the click maths at `:380`) and highlight-by-id. Heuristic: Consistency, Maintainability.
   - Improvement: convert in this order, each with its own tests and localized column headers in six `.resx` files: the environment variables (`Table<SystemEnvironmentVariable>`, a `SortRequested` on Name; `_loaded` becomes `EmptyText`), the contacts (`Table<Contact>`, the highlight by id stays through `ReplaceAll`), the workspaces (`Table<Workspace>` with the mark, number, name and two location columns). The filter, forms and status lines stay. The `1-9` keys of the workspace list stay as they are.
   - Effort: M per dialog.
   - Status: open; checked against the source on 2026-12-24.

95. **The workspace list reads and parses the saved JSON on every draw** - Severity: **Low**. Kind: performance.
   - Where: [WorkspacesDialog.cs:625](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) (`ActiveName` inside the draw), [WorkspaceService.cs:30](../../iTerminal.Infrastructure/Services/Workspaces/WorkspaceService.cs).
   - Problem: each frame deserializes every saved layout to learn a name the dialog already has, under the dialog's lock. With nine workspaces the cost is small, so this does not reach the budget, but it repeats on every key and every repaint, and it holds the lock that the key handler needs. Heuristic: Performance.
   - Improvement: use `_activeName` in `DrawList` (the condition at `:626` already checks it), and cache the `SameScreenAs(_now)` result per `Reload` for the rows instead of per row per frame.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

96. **Fixed colours, and the active scope is told apart by colour alone** - Severity: **Low**. Kind: accessibility. Related to finding 1.
   - Where: [EnvironmentDialog.cs:850](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (`Color.Cyan` header and the scope strip), [WorkspacesDialog.cs:692](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs) and `:699`.
   - Problem: cyan, dark green and dark yellow on a light theme background have low contrast and ignore the theme. On a 16-colour or monochrome terminal the scope strip shows " Session  User  Machine " with no sign of which one is active. The workspace state does carry its meaning in text and in `●` and `○`, which is the right pattern. Heuristic: Accessibility, Consistency.
   - Improvement: use `colorScheme.Foreground` bold or `SelectedForeground` for the header, and the existing `Error` and `DisabledForeground` for the two workspace notes (the text and glyph already say which is which). Show the active scope as `[User]` and the others as ` Machine `, or use `SegmentedControl` (as the remote form does). If a success colour is wanted it is a `ColorScheme` change, one place for every dialog.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

97. **Each dialog keeps two key lists, and they differ** - Severity: **Low**. Kind: consistency. **Unverified** (whether the shared footer and the dialog's own last row both appear is not confirmed).
   - Where: [EnvironmentDialog.cs:803](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (`FooterHint`) against `:291` (`GetKeyHints`), and the same pair in the other two.
   - Problem: `GetKeyHints` and the hand-drawn last row are written separately and already differ: the contact form footer leaves out Up/Down, the workspace question hint says "Any other key: Cancel" while its footer says "Esc keep", and the environment footer drops keys by hand with `Split("  ")` (`:830`) instead of `FitHints`. Heuristic: Consistency, Discoverability.
   - Improvement: draw the last row from `GetKeyHints()` through `StringHelper.FitHints` (it keeps the last hint, so put Esc last), as `key-patterns.md` describes for dialogs, and delete the three footer strings. A render dump of each dialog (`ITERMINAL_RENDER_DUMPS=1`) settles whether the shared footer shows as well.
   - Effort: S per dialog.
   - Status: open; checked against the source on 2026-12-24.

98. **Environment values are shown in clear, including tokens and keys** - Severity: **Low**. Kind: usability, privacy.
   - Where: [EnvironmentDialog.cs:852](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs) (rows print every value; no masking), against the masking already in `SystemInfoDialog`.
   - Problem: the Session and User scopes list `GITHUB_TOKEN`, `AWS_SECRET_ACCESS_KEY`, `OPENAI_API_KEY` and the like beside `Path`, in full, on a screen that may be shared or recorded, and the values also reach a render dump. Heuristic: Error prevention, Accessibility (screen sharing).
   - Improvement: reuse the System information rule for secret names (`********`, `V` to show).
   - Effort: S
   - Status: open; checked against the source on 2026-12-24.

### What works well

- Esc answers a pending question first and stays in the list.
- Destructive actions ask.
- The environment editor reads and writes off the UI thread.
- Restore failures are reported per panel.

### Research cross-reference

- Console survey items 141 and 144 apply as before.

### Suggested order

1. Finding 86 (read `Selected` once), 95, 98.
2. Findings 92, 96, 97.
3. Findings 88, 90, 91, 93, then 87.

## Monitoring dialogs: Task Manager, Disk usage and Process manager

Scope: the XAML Task Manager, Disk usage and Process manager. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Disk usage is still read-only and can give wrong totals on a system drive (111, 112).
- Task rows say little (110).

### Findings

110. **The Task Manager lists type names and English counts, with no progress and no queued or running mark** - Severity: **Medium**. Kind: usability, localization. **Unverified** at run time (read from source; the tests use a task that overrides `Name`).
   - Where: [TaskManagerModel.cs:10](../../iTerminal.Presentation.Xaml/Models/TaskManagerModel.cs) (a row is the paused mark and `DisplayName`), [BackgroundTask.cs:20](../../iConsole/Tasks/BackgroundTask.cs) (`Subject`, unused), `:77` (progress, unused).
   - Problem: a row is a task or type name with no progress and no queued or running mark, and the XAML application adds few real operations to the list at all (finding 186). Heuristic: Visibility of status.
   - Improvement: draw each row as a state mark (queued, running, paused; words or glyphs with a text fallback), a localized name from `Subject` or the first line of `Description`, and the percentage and remaining time when `ProgressPercentage` is above zero. `BackgroundTask` already has a `Subject` ([BackgroundTask.cs:20](../../iConsole/Tasks/BackgroundTask.cs), "what the task is being done to, in a few words") that the dialog does not read; the dialog can read it and the percentage from `BackgroundTask` (the one family that implements `IBackgroundTask`) or the interface can gain both. Give `CompressTask`, `ExtractTask`, `FolderSyncTask` and the discovery tasks a localized `Name`, turn the plural in `BatchOperationTask` into a `UiText` key with its count, and fold the panel's `Priority.Background` refresh tasks into one "n background refreshes" row, or hide them. Replace the `"[paused] "` literal with a key. Add a `ScreenBuffer` test with a real `BatchOperationTask` and a `CompressTask`, not the test's `NamedTask`.
   - Effort: M.
   - Status: open.

111. **Disk usage cannot be acted on: `r` rescans the root and drops the user's place, `g` closes the dialog, and nothing deletes** - Severity: **Medium**. Kind: usability (efficiency, feedback).
   - Where: [DiskUsageDialog.cs:75](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) (`Rescan` rescans the whole tree and only remembers the folder); no delete.
   - Problem: a person who reads the picture wants to free the space it shows. They go three levels down to a cache folder, see that it is the problem, and then have to close the view (`g`), delete in the panel, open Ctrl+Shift+F12 again and wait for a full scan of the whole tree, landing on the top level. `r` after a deletion does the same walk and the same jump back to the top, so the dialog's own "measure again" loses the place it was meant to refresh. The footer has no word for deleting. Heuristic: Efficiency, Visibility of status, Consistency with the duplicate finder.
   - Improvement: three steps, each one `/incremental-improvement`. (1) After a rescan lands, go back down to the folder and the cursor row the user was on (keep the path list of `_current`, apply it in the `OnIdle` branch that sets `_current`); S. (2) Let `r` re-measure only `_current` with `_service.Start(_current.Path)` and replace that subtree, then correct the sizes and counts of its ancestors; M. (3) Add Delete on the row under the cursor with a y/n in the footer, moving to the recycle bin where there is one (`IFileSystemService.DeleteFolder(moveToRecycleBin: true)`, as the duplicate finder does), then re-measure the parent; M to L. The end-to-end suite needs the `SandboxServices` recycle bin, as the duplicate finder's tests do.
   - Effort: S for (1), M each for (2) and (3).
   - Status: open, partly fixed: a rescan returns to the folder, with the cursor on its first row.

112. **The size model counts file lengths, and a scan of a whole system drive has no guard for pseudo-filesystems or other mounts** - Severity: **Medium**. Kind: usability (accuracy), performance. **Unverified** (no scan was run).
   - Where: [DiskUsageService.cs:147](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs), `:179` (only reparse points are skipped), `:199` (`file.Length`).
   - Problem: on Linux, `/proc`, `/sys` and `/dev` are plain directories, not links, so a scan started on `/` walks them. `/proc/kcore` reports a length of about 128 TiB (from memory of Linux behaviour, not measured here), which would put one row above the real contents and turn every percentage into a lie; a network mount under the tree is walked at network speed with a progress line that only counts files. A sparse disk image or database file shows its logical length, not the space it takes. The user is told neither that a mount was crossed nor that a size is logical. ncdu marks such entries and has a switch for the allocated size. Heuristic: Visibility of status, Error prevention.
   - Improvement: on Unix skip a folder whose mount is a pseudo type (`DriveInfo.DriveFormat` of the mounts `DriveInfo.GetDrives()` returns, the list `DriveInfoJob` already reads) and count it as an unreadable row with the PARTIAL badge; add a "stay on one drive" switch (a key in the footer) that skips any other mount; and say in the totals line that sizes are file lengths, with a key (`a`) that switches to allocated size where the platform gives it. Test with a fake `IDiskUsageService` tree for the badge and a unit test of the mount filter.
   - Effort: M.
   - Status: open; checked against the source on 2026-12-24.

113. **The disk usage bar uses fixed colours, one of which is the Default theme's background, and has no legend** - Severity: **Medium**. Kind: accessibility.
   - Where: [DiskUsageDialog.cs:50](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) (`SliceColors` includes blue, the Default background), `:157`.
   - Problem: in the Default theme the fifth biggest entry is blue on a blue background and cannot be seen. The one-row bar has no legend, so no colour is tied to a name, and the rows below do not carry the slice colour, so the bar says "five parts" and nothing more. In the Mainframe theme the bar and the cyan folder rows break the one-hue design. Meaning is carried by colour alone. Heuristic: Accessibility (no colour-only meaning), Consistency (every sibling control takes its colours from `ColorScheme`).
   - Improvement: pick the slice colours from a list that leaves out the scheme's `Background` and `Foreground`, and tie them to the rows by writing a coloured `■` swatch in front of each of the first six rows (the same glyph the legend uses), so the bar maps to the list. Take the cursor row colours from `ColorScheme.SelectedFocusedForeground` and `SelectedFocusedBackground`, the folder rows from `Foreground` (the trailing `/` already marks a folder without colour) and the "other" row from `DisabledForeground`; the `▶` already carries the cursor without colour. Add a `ScreenBuffer` test per theme that no slice colour equals the background.
   - Effort: S to M.
   - Status: open; checked against the source on 2026-12-24.

115. **Finished and failed tasks leave the Task Manager at once** - Severity: **Low**. Kind: usability (error recovery). **Unverified** (what the progress window and the error prompt keep was not traced).
   - Where: [TaskManager.cs:191](../../iConsole/Tasks/TaskManager.cs).
   - Problem: a copy that failed while the user was in another dialog is gone from the only screen that lists tasks, and with it the reason. Heuristic: Error recovery, Visibility of status.
   - Improvement: keep the last ten ended tasks in a second group under the running ones, with "done", "cancelled" or the `Error` text, cleared by a key; the dialog already has the Delete question pattern for the running ones.
   - Effort: M.
   - Status: open; checked against the source on 2026-12-24.

117. **Disk usage text is not localized, and it keeps two key lists** - Severity: **Low**. Kind: localization, consistency.
   - Where: [DiskUsageDialog.cs:260](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) to `:262` (totals), `:285` ("(empty)"), `:464` (footer) against `:307` (`GetKeyHints`).
   - Problem: the totals line under a folder's name, the most read line of the dialog, stays English in the five other languages, and the footer and the F1 list name different keys (the footer leaves out paging and Home/End). Heuristic: Consistency (text), Localization.
   - Improvement: one `DiskUsage.Totals` key with the size, file and folder counts as arguments (and `DiskUsage.PartialNote`, `DiskUsage.Percent`), in all six `.resx` files in sorted position; use `EmptyText` semantics for the empty folder; draw the footer from `GetKeyHints()` through `FitHints`, as `key-patterns.md` describes.
   - Effort: S.
   - Status: open.

119. **Disk usage cuts and pads names by UTF-16 length** - Severity: **Low**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [DiskUsageDialog.cs:293](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs).
   - Problem: file and folder names are user data and are the most likely place for CJK and emoji; a wide name pushes the bar, size and percentage columns right and the renderer cuts the row. Heuristic: Resilience to content.
   - Improvement: use `TextWidth.Fit` for the name cell, as `CsvGrid` does; the `FitPath` helper shortens a path by chars too (`Shrink`).
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

120. **Disk usage rebuilds every line on each idle pass while it scans, and sorts the children several times per key** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
   - Where: [DiskUsageDialog.cs:170](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs) to `:190` (`UpdateLines` on every idle pass while scanning), `:195` (`Rows` sorts on each call).
   - Problem: while a scan of a big tree runs, the dialog builds a line list and repaints at the idle rate although the counters change a few times a second; and a folder with thousands of sub-folders is sorted two or three times for each arrow key. Neither reaches the 200 ms budget with normal trees, but both are repeated work. Heuristic: Performance.
   - Improvement: during the scan call `UpdateLines` only when `FilesScanned` or `CurrentFolder` changed; cache `Rows()` per (folder, sort mode) and clear it in `StartScan`, `Enter`, `GoUp` and `S`. Confirm with a `PhaseDurations` test on a fake tree with 20 000 children.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

### What works well

- The scan and the process sample run off the UI thread.
- Ending a process asks first and reports a refusal.
- Cancel in the Task Manager asks and names the task.

### Research cross-reference

- Survey 2 items 128 to 132 map to findings 110, 111 and 112.

### Suggested order

1. Findings 117, 119, 120.
2. Findings 110, 113, 112, 111.
3. Finding 115.

## Settings dialog: the eight pages, their text fields and their small-terminal layout

Scope: the XAML Settings dialog, now nine pages including Audio; the eight-page layout findings carry over. The Audio page was not reviewed. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Folder boxes save and probe the disk on every keystroke (140).
- Hints are cut on small screens (142).

### Findings

140. **The folder boxes save on every keystroke and call `Directory.Exists` on the key handler** - Severity: **Medium**. Kind: performance, usability (error prevention).
   - Where: [SettingsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) (the Music and Documents boxes bind two-way), [SettingsPages.cs:120](../../iTerminal.Presentation.Xaml/Models/SettingsPages.cs) to `:138` (each keystroke stores the value; the hint calls `Directory.Exists`).
   - Problem: each character typed or pasted runs a disk probe inside the key handler, which on a mapped drive or a UNC path that is asleep can stall past the 200 ms budget, once per keystroke. The same keystroke writes the half-typed path into the setting, and the page's own comment says the indexing job polls that setting: `/` or `C:\` is a real folder, so a path typed from the root can point the indexer at a whole drive for a moment. Heuristic: Performance (blocking I/O in a handler), Error prevention. The GNOME guidance the survey read says to validate a text field when focus leaves it, not while it is typed in.
   - Improvement: write the setting on Enter (`Submitted`) and when the box loses focus, not on each change; keep the typed text as it is until then. Run the `Directory.Exists` check on a background task and park the result for `OnIdle`, with an "Checking…" text meanwhile (the pattern of `EnvironmentVariablesDialog`'s `Outcome`). Esc should still leave the saved value alone.
   - Effort: M. **Unverified**: how often and how soon the indexer reads the setting was not traced; a `ConsoleAppDriver` test that types a path and counts reads would show it.
   - Status: open; checked against the source on 2026-12-24.

141. **The Background page cuts its labels on an 80-column screen** - Severity: **Low**. Kind: usability (resilience to size). **Unverified**: arithmetic from the layout, not drawn.
   - Where: [SettingsDialog.xaml:89](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) to `:113` (label `Fill 3`, drop-down `Fill 2`).
   - Problem: the drop-downs have room now, but the label gets three fifths of the page, about 25 cells on 80 columns, and the longest labels are over 40 characters, so the reader sees which mode is chosen and not always for what. Heuristic: Resilience to size.
   - Improvement: shorten the labels (drop the repeated name in brackets), or put the drop-down under its label below a width threshold; assert on a drawn page at 80x24.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

142. **Hint text is cut at the page edge outside the General page** - Severity: **Medium**. Kind: usability (resilience to size), localization.
   - Where: [TextBlock.cs:34](../../iConsole/Controls/TextBlock.cs) (cuts each line, no wrap), [SettingsDialog.xaml:117](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml), `:131` (`TextBlock`), `:44`, `:57`, `:83`, `:142` (one-line `Label` hints).
   - Problem: the sentence that says when a change takes effect ("Applies the next time iTerminal starts…") is the one that must be read, and on a 42-cell page it ends in the middle of a word. The Music hint with a long default path loses the path. Heuristic: Resilience to size, Feedback (the note is the feedback).
   - Improvement: make `TextBlock` wrap to its width and use it for the hint lines; test each page at 80x24.
   - Effort: M. **Unverified**: not drawn; widths worked out as in finding 141.
   - Status: open, partly fixed: the General page wraps.

143. **The folder boxes have no completion and no browse key** - Severity: **Low**. Kind: usability (efficiency).
   - Where: [SettingsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) (bare `TextBox` for both folders).
   - Problem: a path of forty characters has to be typed in full; the hint tells only whether it exists afterwards. Heuristic: Efficiency, Consistency with the folder selector.
   - Improvement: attach the same completion with `WithAutoCompletion`, and let Ctrl+F1 or a "Browse" key choose a folder through the folder selector. Do it after finding 140, since both change the same handler.
   - Effort: S to M.
   - Status: open; checked against the source on 2026-12-24.

145. **Two of eight pages only point elsewhere, and the pointers cannot be used** - Severity: **Low**. Kind: usability (discoverability, efficiency).
   - Where: [SettingsDialog.xaml](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) (the General and Network pages hold pointers as plain text).
   - Problem: the first page the dialog opens on is a list of places where settings are, with one check box; the user must close the dialog and press the key shown. "Global" tells nothing, and the second pointer line ("Network manager.") gives no key although the command has one (Ctrl+F5, NetworkManagerDialogCommand.cs:12). Heuristic: Discoverability, Efficiency, Consistency (the other six pages edit what they name).
   - Improvement: make each pointer line a `LinkLabel`-style row whose Enter closes the dialog and runs the named command through its `Command.RunAsync`; add the missing key text; rename page 1 for what it holds (for example "Display and themes") and fold page 2 into it, which also frees a number. Keep the numbers stable for anyone who learned them, or accept the shift and update `Settings.Hint` and the documentation.
   - Effort: M.
   - Status: open, partly fixed: the first page is named General and the network pointer names its key.

### What works well

- Changes apply as made and Esc loses nothing.
- The footer names the page keys.
- Spacer rows collapse on a short terminal.

### Research cross-reference

- Library comparison item 124 and Survey 3 item 148 are unchanged.

### Suggested order

1. Finding 142 (wrap in `TextBlock`), then 141.
2. Finding 140, then 143 and 145.

## Settings theme and language pickers: the theme manager and the language dialog

Scope: the XAML theme and language dialogs. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Two Low findings; finding 157 is resolved.

### Findings

155. **The theme manager keeps what the user tried: Esc does not go back, and nothing previews** - Severity: **Low**. Kind: usability (error recovery).
   - Where: [ThemeDialog.cs:31](../../iTerminal.Presentation.Xaml/Dialogs/ThemeDialog.cs) to `:37` (apply and save at once; no preview; Esc does not revert).
   - Problem: to see a theme the user must apply it, and applying saves it for the next start. Esc closes the dialog but leaves the last theme tried in force and saved, so "I only wanted to look" costs a second visit to put the old theme back. The status line that says what happened, `{theme} theme applied.` (ThemeManagerDialog.cs:141), is a literal English string and has no `.resx` key. This is the usability angle of Survey 1 items 106 and 107 and finding 109: a theme that is hard to read cannot be undone with Esc either. Heuristic: User control and error recovery.
   - Improvement: remember the theme at open; apply on Up and Down as a preview without saving (one `GetRootControl()?.Refresh()` per move, as `ApplySelected` already does), save on Enter, and restore the old theme on Esc. If previewing is too costly on a slow terminal, keep Enter and change the footer to say "Esc: close (the theme stays)".
   - Effort: S.
   - Status: open, partly fixed: the messages are localized.

156. **The language dialog takes no letter** - Severity: **Low**. Kind: consistency. Extends finding 43. Partly fixed by #1011: Space now applies the language and a single click only moves the cursor.
   - Where: [LanguageDialog.cs:64](../../iTerminal.Presentation.Xaml/Dialogs/LanguageDialog.cs) to `:72` (arrows, Home, End, Space, Enter; no type-ahead).
   - Problem: the two pickers opened from neighbouring menu entries still differ in one thing a user feels: a letter jumps to a theme but does nothing in the language list, which has six rows and is the picker a person who cannot read the current language needs most. Which picker stays open (the theme manager) and which closes (the language dialog) is not written in `key-patterns.md`. Heuristic: Consistency.
   - Improvement: when finding 43's `ListBox<LanguageInfo>` replaces `InfoLines`, take type-ahead from it (the list shows each language in its own name, so a letter works in any language), and add one line to `key-patterns.md` on which picker stays open and why.
   - Effort: S.
   - Status: open; checked against the source on 2026-12-24.

### What works well

- Both lists show a cursor bar and apply with Enter or Space.
- The language dialog fits a short screen.

### Research cross-reference

- Survey 3 items 153 and 154 (follow the terminal, user themes) are unchanged.

### Suggested order

1. Finding 155, then 156.

## System dialogs: Disk manager, Network manager and System information

Scope: the XAML Disk manager, Network manager and System information. Re-reviewed on 2026-12-24 at commit `ecd1c8c3` by reading the XAML source; no build, no tests, no run. Not done: no app launch, no tests, no render dump, no key trace, no timing.

### Summary

- Nothing High; consistency and efficiency only.

### Findings

166. **The three monitor dialogs answer Esc, the first focus and the key line differently from each other and from the Process manager** - Severity: **Low**. Kind: consistency. Extends the Esc rule of resolved finding 118.
   - Where: [NetworkDialog.cs:106](../../iTerminal.Presentation.Xaml/Dialogs/NetworkDialog.cs) (focus on the table), [ProcessesDialog.cs:107](../../iTerminal.Presentation.Xaml/Dialogs/ProcessesDialog.cs) (focus on the filter), [DiskManagerDialog.cs:156](../../iTerminal.Presentation.Xaml/Dialogs/DiskManagerDialog.cs) (hints, English literals), [DiskManagerModel.cs:183](../../iTerminal.Presentation.Xaml/Models/DiskManagerModel.cs) (a footer of its own).
   - Problem: Esc now clears the filter first in all three, but the first focus and the key line still differ, and the Disk manager's hints are English. Heuristic: Consistency.
   - Improvement: pick the Network and Process manager's model, which is the panel's and the better for a short list: a typed letter filters, Esc clears the text first, and the next closes. Give the Disk manager's actions Ctrl+letter or buttons-only keys while the filter has the focus, or make `E`, `F` and `M` need the table focus plus the eject question that finding 162 added (now in place). Draw the footer of all three from `GetKeyHints()` through `StringHelper.FitHints`, as `key-patterns.md` ("A dialog's footer shows its status and its keys") describes.
   - Effort: M.
   - Status: open, partly fixed.

169. **System information has no way to find a word in its report** - Severity: **Low**. Kind: usability (discoverability, efficiency). **Unverified** for the F1 list (the viewer's scroll keys are listed by `TextViewerControl.GetKeyHints`; whether the dialog shows them was not traced).
   - Where: [SystemInfoDialog.cs:102](../../iTerminal.Presentation.Xaml/Dialogs/SystemInfoDialog.cs) (hints for V and Esc only).
   - Problem: the report is well over a screen long and has no find and no section jump, and the hints do not name the scroll keys. Heuristic: Efficiency. **unverified**.
   - Improvement: list Esc, scrolling and Find in `GetKeyHints`, attach the viewer's `SearchModel` and the F3 viewer's find commands the way `FileViewerDialog` does, and add Ctrl+Up and Ctrl+Down (or `[` and `]`) to jump to the previous and next section header.
   - Effort: M.
   - Status: open, partly fixed: the key line exists.

172. **The Disk manager and System information rebuild text more often than it changes** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
   - Where: [DiskManagerDialog.cs:88](../../iTerminal.Presentation.Xaml/Dialogs/DiskManagerDialog.cs) to `:100` and [DiskManagerModel.cs:214](../../iTerminal.Presentation.Xaml/Models/DiskManagerModel.cs) (six detail lines and the summary built on every idle pass), [SystemInfoDialog.cs:241](../../iTerminal.Presentation.Xaml/Dialogs/SystemInfoDialog.cs) to `:251` (the report built twice per sample), `:45` (fixed cyan).
   - Problem: small repeated allocations on the UI thread, and a trend colour that ignores the theme. **unverified** (no timing). Heuristic: Performance.
   - Improvement: rebuild the detail lines only when the cursor or the facts moved; cache the label width; take the colour from `ColorScheme`.
   - Effort: S.
   - Status: open; the drive-list polling half is fixed.

### What works well

- Reads run off the UI thread and the cursor follows its item.
- Eject and Format ask first.
- Secrets are masked in System information.

### Research cross-reference

- Network overview item 5 (Wake-on-LAN) still needs a selectable MAC address.

### Suggested order

1. Finding 172.
2. Findings 166 and 169.

## Resolved

Resolved on 2026-12-24 (checked in the source at `ecd1c8c3`, no run):

- **7. `AutoCompletion` changed the control tree from a worker** (scope: iConsole controls). Fixed: the visibility is parked for the UI thread and blocking models run on a task ([AutoCompletion.cs](../../iConsole/Controls/AutoCompletion.cs)).
- **16, 20, 23, 24. Grid query findings** (scope: Key map and grid queries). No longer apply: the XAML viewers have no query line (finding 206).
- **18. The voice recording prompt for evidence** (scope: evidence). No longer applies: the XAML commands do not record (finding 211).
- **25, 26, 27. Folder selector rows, empty text and wording** (scope: folder selector). Gone with the rewrite ([FolderSelectorDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/FolderSelectorDialog.cs)); the new problems are findings 210, 212 and 213.
- **33. Marked rows made every draw scan the listing under a lock** (scope: Feedback controls). Fixed: the panel footer reads a flag per row; the remaining per-draw cost is in finding 2.
- **70. System information was a key and value list written as text** (scope: Dialog set). Fixed: the widest label is measured and `V` and `Esc` are listed; search remains as finding 169.
- **72. The music viewer built the device name on every idle pass** (scope: Music). Gone: the XAML viewer has no device line.
- **76. `ContextMenu` could not scroll** (scope: Menus). No longer applies to the panel menu, which is a scrolling list ([ContextMenuPopUp.cs](../../iTerminal.Presentation.Xaml/Controls/ContextMenuPopUp.cs)).
- **84, 85. Log history hints and keys in the F3 viewer** (scope: log history). No longer apply: the XAML viewer has no log history (finding 206).
- **157. Zero-height controls on the Panels settings page could take focus** (scope: Pickers). No longer applies: only the spacer labels collapse in the XAML dialog ([SettingsDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.cs)).
- **Survey items built and removed**: 104 (list of background work, `TaskManagerDialog`), 121 (preview panel, Ctrl+F3), 133 (end a process with a confirmation, `ProcessesDialog`; a softer end is item 176), 134 (a failed file operation shows its reason in a dialog), 135 (confirmation scaled to risk, format asks for the drive letter), 136 (selection apart from focus), 137 (focus restored after a dialog), 199 (the key bar greys a button that cannot act).

Resolved earlier:

- **32. Git client keys pressed while an action runs are dropped without a word** (scope: Feedback controls). Fixed by #1100: Enter, Space, a letter or a digit pressed while an action runs puts "Git is still working; try again." on the status line ([GitDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/GitDialog.cs), [GitModel.cs](../../iTerminal.Presentation.Xaml/Models/GitModel.cs)). The key is not queued, and the sentence is not localized (finding 192).
- **71. A rescan no longer reports its result** (scope: Music). Fixed by #1100: "N outputs found." is shown when the probe that the rescan asked for lands ([ContentModelMusicPlaylist.cs](../../iTerminal.Presentation/Model/ContentModels/ContentModelMusicPlaylist.cs)).
- **75. "Open" and command titles in the panel menu are not translated** (scope: Menus). Fixed: the XAML panel menu takes every entry from a `Ctx.*` or `Menu.*` key or `UiText.Title` ([MainScreen.ContextMenu.cs](../../iTerminal.Presentation.Xaml/Screens/MainScreen.ContextMenu.cs)).
- **94. Esc during a y/n question closes the whole dialog** (scope: List-and-form dialogs). Fixed by #1100: Esc withdraws the delete question and stays in the list ([ContactsDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/ContactsDialog.cs), [EnvironmentDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/EnvironmentDialog.cs)).
- **114. The Process manager opens on "No process matches the filter."** (scope: Monitoring dialogs). Fixed by #1100: "Reading processes…" until the first sample, a failed first sample says so, and an empty sample says "No processes listed." ([ProcessesDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/ProcessesDialog.cs)).
- **118. Esc in the Process manager's filter closes the dialog** (scope: Monitoring dialogs). Fixed by #1100: Esc clears the filter first ([ProcessesDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/ProcessesDialog.cs)).
- **173. Ending a process that the system refuses says nothing** (scope: Monitoring dialogs). Fixed: `ProcessService.Exists` tells a refused kill from a process that has gone, and the Process manager puts `Could not end X (PID n): access denied. …` on the summary line until the next key; Delete on the dialog's own process now says why it is refused ([ProcessesDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/ProcessesDialog.cs)).
- **139. The default music folder on Linux is one developer's home path** (scope: Music). Fixed: the system Music folder is used on every platform, with `~/Music` when none is registered ([MusicLibraryPaths.cs](../../iTerminal.Application/Services/Music/MusicLibraryPaths.cs)). Test: `MusicFolder_IsNeverAHardCodedDeveloperPath`.
- **163. System information prints every environment variable's value, tokens and keys included** (scope: System dialogs). Fixed: names containing TOKEN, SECRET, PASSWORD, PASSWD, PWD, CREDENTIAL or KEY show `********`; `V` shows or hides them for the session, and the section says which ([SystemInfoDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/SystemInfoDialog.cs)). Tests: `SystemInfoSecretsTest`.
- **164. The Drives and Network Interfaces lines run off an 80-column terminal** (scope: System dialogs). Fixed by wrapping the report (`WrapLines`), so the free space and the interface status stay on screen. The line order was not changed.
- **146. The key hint does not mention the page numbers** (scope: Settings). Fixed: the footer starts with `Ctrl+1..9:page` ([SettingsModel.cs](../../iTerminal.Presentation.Xaml/Models/SettingsModel.cs)). Test: `SettingsFooterTest`.
- **144. "Immediately" is not translated** (scope: Settings). Fixed: the option is in all six `.resx` files. The pages still read their text once at construction, so a language change while Settings is open is not yet shown there.
- **165. A filter matches columns the Disk manager hides, with nothing to say why** (scope: System dialogs). Fixed: with a filter typed the summary line says `N of M drives match "text"` ([DiskManagerModel.cs](../../iTerminal.Presentation.Xaml/Models/DiskManagerModel.cs)). The column reflow was not changed.
- **171. The Disk manager's Close button runs past its frame on a narrow terminal** (scope: System dialogs). Fixed: buttons that would push Close out of the frame are hidden, the last one first, and Close stays inside it ([DiskManagerDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/DiskManagerDialog.cs)). The Network manager's minimum height was not addressed.
- **169. System information has no key line** (scope: Monitoring). Partly fixed: the dialog lists `V` and `Esc`. Find in the report and the section jump are not done.
- **170. Copy address copies only the first IPv4 address** (scope: System dialogs). Fixed: Ctrl+C copies the first IPv4 address, else IPv6, the gateway or the MAC, and says which ([NetworkDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/NetworkDialog.cs), `CopyableField`). Test: `NetworkCopyableFieldTest`.

- **31. Caps Lock turns pull into push in the Git client; push and abort-merge never ask** (scope: Feedback controls). Fixed by the XAML rewrite, verified on 2026-12-20: `GitModel.Push` and `GitModel.AbortMerge` ask `(y/n)` in the footer before they run, and `Answer` runs nothing on any other key ([GitModel.cs](../../iTerminal.Presentation.Xaml/Models/GitModel.cs)).
- **35. The remote manager's delete hint lies: D and Delete re-ask, only y deletes** (scope: Feedback controls). Fixed: while the question is up the hint names `Y` only, and `D` or Delete asks again without deleting ([ConnectionsDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/ConnectionsDialog.cs)). Test: `Connections_AddsOne_ConnectsOnTheSandboxShell_AndAsksBeforeRemoving` presses `d` and checks the connection stays.
- **89. In the workspace manager, answering "n" to a delete or update question opens the save form** (scope: List-and-form dialogs). Fixed: a pending question is answered by y; any other plain key withdraws it and is spent on that, so n, d and the digits no longer also run their command ([WorkspacesDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/WorkspacesDialog.cs), `HandleListKey`). Test: `Workspaces_SavesTheScreen_PutsItBackByNumber_RenamesAndDeletes` answers n to the delete question.
- **109. The cursor row of every menu is dark green on dark yellow, a pair with very little contrast** (scope: Menus). Fixed: the default cursor row is black on cyan, about 16:1 on the xterm palette; the dark theme inherits it, and the press feedback uses the same pair. Test: `CursorRowMeetsThreeToOneOnTheXtermPalette` (Default, Dark and Mainframe) in `ColorSchemeTest`, on the shared palette helper `iConsole.Test.Core.Display.XtermContrast`. The Mainframe pair is unchanged.
- Finding 49 is partly fixed (see its status): the permanent delete is named on the button and the warning line. The folder item count is still open.
- Finding 1 is partly fixed (see its status): the typed value and the read-only well are black on yellow in `TextBox`, `ComboBox`, `NumericUpDown` and `TimePicker`, checked by `TextBox_TypedValueReadsAtFourPointFiveToOneOrMoreOnTheWell` in `TextInputRenderTest`.
- **116. The Process manager can only look: no end-process key, no detail** (scope: Monitoring dialogs). Fixed by #984 and #991: Delete or the Kill button asks `End {name} (PID {id})?  y:yes  n:no` on the summary line, and y ends the process on a worker; the dialog's own process is refused and Esc takes the question down (ProcessManagerDialog.cs:398). The rest of the finding (a detail view, refusing a system process by name) was not done; the silent failure is finding 173.
- **162. A bare E ejects the drive under the cursor** (scope: System dialogs). Fixed: `E` asks `Eject X?  y:yes  n:no` on the summary line for any drive except a removable one that no panel shows, and for a drive a panel shows it asks `… is open in a panel. Eject it?`. y ejects; n, Esc or any other key cancels. Only a removable drive that no panel shows is ejected at once (DiskManagerDialog.cs, `Eject` and `RunEjectAsync`). Test: `EjectOfAFixedDrive_AsksFirst_AndOnlyYEjects`.
- **168. A Disk manager message never goes away** (scope: System dialogs). Fixed: the summary line keeps a message until the next key, and moving the cursor to another drive clears it and cancels an eject question (DiskManagerDialog.cs, `HandleKeyEventAsync` and `FollowCursor`). The count comes back when the message clears. Test: `AMessage_IsClearedByTheNextKey`.
- **167. Words from constants and enums stay English in five languages** (scope: System dialogs). Fixed: the Disk manager's empty, loading and working texts, the Network manager's Status column (its sort and its filter too, through `NetworkStatusText`), the drive types and interface status in System information, and the 64-bit line are translated. Seventeen keys went into the six `.resx` files in sorted position. The language-switch test the finding asked for is not written yet.
- **6. `SearchBox` advertises "Esc: Clear the search", and a `Dialog` never lets it run** (scope: iConsole list and text-input controls). Fixed: `SearchBox` implements `ITransientOverlayHost`, so inside a dialog the first Esc clears a non-empty query and the next Esc closes the dialog. Test: `Escape_InADialog_ClearsTheQueryFirst_ThenClosesTheDialog` in `SearchBoxTest` ([SearchBox.cs](../../iConsole/Controls/SearchBox.cs)).
- **29. Esc on the progress window cancels the running operation without asking** (scope: Feedback controls). Fixed: Esc closes the window and leaves the task running, and it stays in the task manager. Cancelling is the button's hot key `C`, and the window's key hints show `Esc: Close` and `C: Cancel` ([ProgressWindow.cs](../../iTerminal.Presentation/Controls/PopUpWindows/ProgressWindow.cs)). Test: `EscWhileTheTaskRunsClosesTheWindowAndLetsTheTaskGoOn`.
- **48. The "Overwrite" box in Copy and Move means more than it says** (scope: File-operation dialogs). Fixed: the box reads "Overwrite files that are already there" (the translated `Field.OverwriteExisting`), in the Copy/Move and Rename dialogs ([FileOperationModels.cs](../../iTerminal.Presentation.Xaml/Models/FileOperationModels.cs)). The XAML box has no hot key, so the wrong-letter part of the finding no longer applies.
- Earlier fixes (3, 11, 15, 21, 22, 36, 44, 45, 51, 52, 55 to 61, 65 to 67 and 73) were removed with their text when they were fixed; only their numbers remain, in the totals line above.
- Partly fixed and still open: finding 156 (Space and the single click, by #1011; the type-ahead remains).

## Surveys

Survey items continue after the highest finding number; the numbers are shared with the review findings and never reused. Item numbers 99 to 108 are Survey 1 and finding 109 was written in the same run; item numbers 121 to 138 are Survey 2 and findings 110 to 120 were written in the same run; item numbers 147 to 154 are Survey 3 and findings 139 to 146 were written in the same run; item numbers 174 to 183 are Survey 5 and findings 162 to 173 were written in the same run (Survey 4's items 158 to 161 came with findings 155 to 157).

### Survey 1: lazygit, yazi, nnn, k9s, Far Manager, NO_COLOR, WCAG 2.2 and Nielsen's heuristics

Surveyed on 2026-11-28 from each source's documentation, README or guideline page, not from run-time behaviour. Eight sources: five terminal applications and three guidelines. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Core/` and `iTerminal/` (`*.cs`) on branch `fix/screen-saver-keys` at commit 7ce9b55a returned nothing for the terms listed. Every pattern below was read on the page named in the table; none rests on a search snippet alone, except where an item says **unverified**. The Far Manager row rests on a secondary source (Wikipedia), because the official manual was not read.

| Source | Kind | Link | Version or date | Design pattern | Source URL |
| --- | --- | --- | --- | --- | --- |
| lazygit | terminal application | https://github.com/jesseduffield/lazygit | v0.66.3, 2026-11-07 | key line along the bottom (`showBottomLine`), `?` keybinding menu, `/` filter with a substring or fuzzy mode, "5 of 20" list footer, half and full screen modes with a portrait layout, icons off until a Nerd Font level is set, `auto` light or dark colour scheme, per-warning confirmation switches | https://raw.githubusercontent.com/jesseduffield/lazygit/master/docs/Config.md |
| yazi | terminal application | https://github.com/sxyazi/yazi | v26.9.1, 2026-09-01 | `w` opens the task manager for running and failed background tasks, F1 or `~` opens help, `f` filters, `v` and `V` select ranges | https://yazi-rs.github.io/docs/quick-start |
| nnn | terminal application | https://github.com/jarun/nnn | v5.3, 2026-08-15 | contexts (tabs) with their own colours, string, fuzzy and regex filters, a one-column mode for small terminals, 8-colour support | https://raw.githubusercontent.com/jarun/nnn/master/README.md |
| k9s | terminal application | https://github.com/derailed/k9s | v0.51.0, 2026-06-06 | user hot keys listed in the `?` help view and reloaded when the file changes | https://k9scli.io/topics/hotkeys/ |
| Far Manager | terminal application | https://github.com/FarGroup/FarManager | CI build 3.0.6758.5048, 2026-11-26 (stable 3.0.6666, 2026-03-24, per Wikipedia) | a key bar that shows the function-key actions for the modifier keys held down | https://en.wikipedia.org/wiki/Far_Manager (secondary source) |
| NO_COLOR | convention | https://no-color.org | page updated 2026-11-25 | software that adds ANSI colour by default checks for a non-empty `NO_COLOR` and adds none; a user config or flag may turn colour back on | https://no-color.org |
| WCAG 2.2 | guideline | https://www.w3.org/WAI/WCAG22/ | Understanding pages, WCAG 2.2 | 1.4.1 Use of Color (A): colour is never the only cue; 1.4.11 Non-text Contrast (AA): the indicator of a control's state, such as selected or focused, reaches 3:1 against its neighbours | https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html and https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html |
| Nielsen's ten usability heuristics | guideline | https://www.nngroup.com/articles/ten-usability-heuristics/ | 1994, expanded 2020, reviewed 2024-01-30 | visibility of status, error prevention, recognition rather than recall, flexibility and efficiency, help users recover from errors, searchable help | https://www.nngroup.com/articles/ten-usability-heuristics/ |

Sources considered and skipped: Double Commander, ranger, lf, ncdu and btop (not read in this run; candidates for the next survey), Midnight Commander (covered by `Documentation/mc-parity.md`), the unofficial yazi forks that the search returned (not the project), and a PDF cheat sheet for yazi that its own page says was generated by a tool.

**Layout**

99. **A key line that follows the modifier keys** - The line of hints at the bottom shows the actions of the keys held down: Far's key bar changes with Shift, Ctrl and Alt, and lazygit shows the options of the current context. **Partly present**: `HotKeys` swaps its button layer with the modifier state ([HotKeys.cs:559](../../iTerminal.Presentation/Controls/StatusBar/HotKeys.cs)), but it learns the state only on Windows, from `WindowsPhysicalKeyboard` in `OnIdle` ([HotKeys.cs:810](../../iTerminal.Presentation/Controls/StatusBar/HotKeys.cs) to `:822`); on Linux and macOS the layers never switch by themselves. Missing: a way to show the Shift, Ctrl and Alt layers where a terminal reports no modifier-only keys (a key that flips the layer, or the kitty keyboard protocol). Seen in: Far Manager (secondary source), lazygit.
100. **A one-panel layout chosen by width** - nnn has a one-column mode for a small terminal, and lazygit chooses a portrait layout and a half or full screen mode from the terminal's size. **Partly present**: Ctrl+Shift+Z zooms the focused panel to the whole width ([TogglePanelZoomCommand.cs](../../iTerminal.Presentation/Commands/TogglePanelZoomCommand.cs), `Content.ToggleZoomedPanel`), but only by hand. Missing: switching on its own below a width at which two panels cannot show a name and a size. Searched: `PortraitMode`, `OnePanel`, `SinglePanel`, `Narrow` (the hits in `iConsole/` are unrelated search and help dialogs). Seen in: nnn, lazygit.

**Navigation and keys**

101. **A key list that can be searched** - A help view opened by one key, in which the list can be filtered: lazygit's `?` menu takes `/`, yazi has F1 or `~`, and k9s lists custom keys in `?`. **Partly present**: F1 opens `HelpDialog`, a context-aware list of the keys the focused control answers to ([HelpDialog.cs:11](../../iConsole/Dialogs/HelpDialog.cs); `key-patterns.md`, "F1 help lists what a key would do"), and Shift+F1 searches every command by name in the command palette. Missing: a filter box in the F1 list itself, which is a `TextViewerControl` with no input. The palette covers the need for commands, so this is Low. Searched: `Filter`, `TextBox`, `Search` in `HelpDialog.cs` (nothing). Seen in: lazygit, yazi, k9s. Heuristic: Nielsen 6 and 10.
102. **A choice of filter mode** - lazygit's `gui.filterMode` picks substring or fuzzy matching, and nnn offers string, fuzzy and regex filters. **Partly present**: the panel takes Alt+printable for a type-to-search `Filter` (ContentBrowser.cs:1379 to `:1410`), and `FuzzyMatcher` serves the palette and the completion lists ([FuzzyMatcher.cs](../../iConsole/Helper/FuzzyMatcher.cs)). Not found: a way to choose the mode of the panel filter (searched: `RegexFilter`, `FilterMode`, `QuickFilter`). How the panel filter matches was not read, so the gap is **unverified**. Seen in: lazygit, nnn.
103. **Key bindings that reload without a restart** - k9s reloads its hot key file when it changes and lists the hot keys in `?`. **Partly present**: `keymap.json` rebinds commands and the help screen prints them, but it is read once at start-up and "edits take effect at the next start" (`key-patterns.md`, "User key map"; [KeyMapStartupHostedService](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs) at `:166`). Searched for a watcher on the file: `FileSystemWatcher` near `keymap` (nothing). Seen in: k9s.

**Accessibility**

105. **No meaning carried by colour alone** - WCAG 1.4.1 asks for a second cue, such as text, an underline or a mark, wherever colour says something. **Partly present**: the selected menu row keeps its `<…>` marks, disabled context-menu rows are dimmed as well as recoloured ([ContextMenu.cs:294](../../iConsole/Controls/ContextMenu.cs)), and a dialog's status line carries words in its severity colour. Missing: the menu bar's Ctrl+letter hint is colour only (finding 78). Seen in: WCAG 2.2 (1.4.1; the page names techniques G14 and G182 for text cues).
106. **A state indicator that reaches 3:1** - WCAG 1.4.11 asks that the cue showing which control is selected or focused contrasts with what is next to it by at least 3:1. **Partly present**: the Mainframe theme uses black on bright green; the Default and Dark themes use dark green on dark yellow for the cursor row, a pair with very little contrast on common palettes (finding 109). Seen in: WCAG 2.2 (1.4.11).

**Colour and themes**

107. **A theme that follows the terminal's light or dark setting** - lazygit's `colorScheme` is `auto` by default and takes a `darkTheme` or `lightTheme`. **Not found as automatic**: `ThemeService` holds three fixed themes (Default, Dark, Mainframe), `ThemeManagerDialog` picks one and `ThemePersistence` keeps it; none is chosen from the terminal. Searched: `PrefersDark`, `OsTheme`, `DarkTheme`, `LightTheme` (the hits are the theme names and unrelated dialogs). The terminal's colour-scheme notice is library comparison item 60; this item is the design use of it. Seen in: lazygit.
108. **A colour for each workspace or tab** - nnn gives each context its own colours, so that two contexts are told apart at a glance. **Not found**: the workspace manager and the tab progress exist, but no accent colour per workspace. Searched: `TabColor`, `TabAccent`, `PanelColor` (nothing). Low value: the terminal width already shows both panels' paths. Seen in: nnn.

**Suggested order**

1. Item 106 (finding 109): two colour values and a ratio test; the largest accessibility gain for the least work.
2. Item 105: the underline and suffix of finding 78.
3. Item 99 on Linux and macOS (a layer key), then item 100 (automatic one-panel layout).
4. Item 101 (a filter in the F1 list), item 103 (reload the key map), item 102 (filter mode, after reading how the filter matches).
5. Item 107 (follow the terminal), item 108.

**Candidates already covered**

- `NO_COLOR` (no-color.org): console overview item 3 and library comparison item 3; still missing (no `NO_COLOR` or `COLORTERM` in `iConsole/`, the renderer writes the 16 ANSI colours only). The convention's reading of an empty value (an empty `NO_COLOR` has no effect, per the site) belongs in that item.
- A high-contrast theme, reduced motion and a plain mode: library comparison items 26 and 78; item 106 here is the narrower check of the default pair.
- Glyph fallback (lazygit shows no icons until `nerdFontsVersion` is set; nnn runs on 8 colours): library comparison item 26 ("no Unicode art" mode); not repeated.
- The task list (yazi `w`): item 104, built. A list footer such as "5 of 20": the file panel footer already shows counts (`key-patterns.md`, "Panel footers are shrunk by the control").
- Per-warning confirmation switches (lazygit `skip*Warning`, `confirmOnQuit`): not adopted; `CLAUDE.md` makes a destructive key ask first, and Nielsen heuristic 5 (error prevention) agrees.
- Command mode with aliases (k9s `:`): the command palette (Shift+F1, `CommandCatalog`); user aliases were not searched.
- Nielsen heuristics 1, 3 and 9 (status, user control, error recovery): findings 79 and 83 apply them to the menus; the rest of the review sections name the heuristic in each finding.

#### Status after the pull of 2026-12-02

- Item 99: the "kitty keyboard protocol" option is partly built. `KittyKeyboardProtocol` ([KittyKeyboardProtocol.cs](../../iConsole/Inputs/KittyKeyboardProtocol.cs), registered in [TerminalProtocols.cs:32](../../iConsole/Services/TerminalProtocols.cs)) asks for flag 1 (disambiguate escape codes) and can be switched off with `ITERMINAL_KITTY_KEYBOARD=0`, but a lone Shift, Ctrl or Alt is still not reported, so `HotKeys` still learns the modifier state only on Windows ([HotKeys.cs:820](../../iTerminal.Presentation/Controls/StatusBar/HotKeys.cs)). See Survey 3 item 149. Items 100 to 108 were searched again (`PortraitMode`, `PrefersDark`, `OsTheme`, `TabAccent`, `RegexFilter`) and none changed.

### Survey 2: Double Commander, ranger, lf, ncdu, btop, the Command Line Interface Guidelines and the WAI-ARIA keyboard guidance

Surveyed on 2026-11-29 from each source's documentation, README or guideline page, not from run-time behaviour. Seven sources: five tools and two guidelines. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Core/` and `iTerminal/` (`*.cs`, test files left out) on branch `docs/design-monitoring-dialogs` at commit 6e467c64 returned nothing for the terms listed. Every pattern below was read on the page named in the table, except the two marked **unverified**, which rest on a search snippet. Release versions and dates come from the GitHub releases API where the project has one.

| Source | Kind | Link | Version or date | Design pattern | Source URL |
| --- | --- | --- | --- | --- | --- |
| Double Commander | graphical twin-panel file manager | https://github.com/doublecmd/doublecmd | v1.2.11, 2026-11-08 | tabs that can be locked and saved as favourite tabs, breadcrumb bar, quick search that moves the cursor against quick filter that hides rows (Esc resets), directory hotlist, directory synchronisation, multi-rename with old and new names, an Operations Viewer that reorders, pauses and stops operations; a filter by parameter name in the settings window and F1 opening the matching help section (**unverified**, from a search snippet) | https://doublecmd.github.io/doc/en/help.html |
| ranger | terminal application | https://github.com/ranger/ranger | tag v1.9.4 (release date not read; the repository had a push on 2026-11-26) | three columns (parent, current, preview of the current file), bookmarks, tabs, vi-style keys, renaming many files at once | https://raw.githubusercontent.com/ranger/ranger/master/README.md |
| lf | terminal application | https://github.com/gokcehan/lf | r42, 2026-07-31 | `preview`, `info` columns per item, a status line template that can show the progress of file operations, filter and search by text, glob or regex with `smartcase`, `incfilter`, `delete` deliberately without a default key, F1 opens the documentation, an error message line with its own format | https://raw.githubusercontent.com/gokcehan/lf/master/doc.md |
| ncdu | terminal application | https://dev.yorhel.nl/ncdu | manual for 2.9 (release date not read) | one-character flags on rows (read error, other filesystem, Linux pseudo filesystem, link, hard link already counted, empty), `a` toggles disk usage and apparent size, `g` cycles percent and graph, a sort key pressed again reverses and `t` puts folders first, `d` deletes with a confirmation that can be turned off, scan export and import, scan progress levels, `b` opens a shell in the folder | https://dev.yorhel.nl/ncdu/man2 (redirects to the current manual) |
| btop | terminal application | https://github.com/aristocratos/btop | v1.4.8, 2026-10-25 (the README's sample configuration says 1.4.5) | layout presets 0 to 9 and `shown_boxes`, an options menu that edits every setting, clickable highlighted keys, `force_tty` (16 colours, `tty` graph symbols, automatic on a real TTY), `graph_symbol` with block and tty fallbacks, `vim_keys`, `update_ms`, `background_update`, signals to the selected process | https://raw.githubusercontent.com/aristocratos/btop/main/README.md |
| Command Line Interface Guidelines | guideline | https://clig.dev/ | no date on the page; footer copyright 2026 | respond within 100 ms, progress for long work, show the logs when a hidden task fails, plain-language errors with a fix, confirmation scaled to risk (a mild action none, a moderate one a prompt and a dry run, a severe one a typed name), do not echo passwords, make it obvious how to cancel | https://clig.dev/ |
| WAI-ARIA Authoring Practices: developing a keyboard interface | guideline | https://www.w3.org/WAI/ARIA/apg/practices/keyboard-interface/ | no date on the page; footer copyright 2026 | focus moves to a logical element after a dialog closes or an item is deleted, selection looks different from focus, the focus indicator is always visible, Shift+F10 is the conventional context menu key, a control that must stay discoverable stays focusable while disabled | https://www.w3.org/WAI/ARIA/apg/practices/keyboard-interface/ |

Sources considered and skipped: Midnight Commander and Total Commander (covered by `Documentation/mc-parity.md`), Far Manager, yazi, nnn, lazygit, k9s (Survey 1), vifm, broot and superfile (not read in this run; candidates for the next survey), GNOME's human interface guidelines and Microsoft's Windows Terminal accessibility pages (not read), and the third-party mirrors that the ranger and btop searches returned (not the projects).

**Layout**

122. **A layout chosen by one key** - btop's presets 0 to 9 switch the set of boxes with one key. **Partly present**: `WorkspaceManagerDialog` (Ctrl+Shift+F2) saves and restores whole layouts, with the digits 1 to 9 inside the dialog (WorkspaceManagerDialog.cs:247), and Ctrl+Shift+Z zooms a panel (Survey 1 item 100). Not found: a chord outside the dialog that jumps to workspace N. Searched: `SwitchWorkspace`, `WorkspaceNumber`, `ApplyPreset`. Seen in: btop. Low value; two panels need few layouts.

**Navigation and keys**

123. **A sort key pressed again reverses the order, and a sort by count or date** - ncdu reverses on the second press and sorts by name, size, item count and modified time; Double Commander does it by header click. **Partly present**: the Process manager and `Table` reverse on the same column (ProcessManagerDialog.cs:231); Disk usage only toggles name and size with `S` (DiskUsageDialog.cs:355). Missing there: reverse, sort by file count. Seen in: ncdu. Related: finding 111.
124. **Vi-style movement keys in lists** - ranger, lf, ncdu and btop (`vim_keys`) take h, j, k and l. **Not adopted, and not a gap for the panel**: plain letters in the panel type into the command line, so h, j, k and l cannot move the cursor there. A dialog with no text input could accept j and k, but the dialogs' own letter keys (`s`, `r`, `g`, `n`, `e`, `d`) would then need a map per dialog. Searched: `VimKeys`, `ViMode`, `vim_keys`, `hjkl` (nothing). Seen in: ranger, lf, ncdu, btop. Skip unless a user asks.
125. **A filter box in the settings** - Double Commander's configuration window has a filter by parameter name (**unverified**, from a search snippet). **Not found**: `SettingsDialog` is a set of tab pages (global, panels, music, documents, network, background, quotes, screen saver) with no filter, and the command palette finds commands, not settings. Searched: `SettingsFilter`, `SettingSearch`, `FilterSettings`, `SearchSettings`, and `Filter` or `Search` in the `Settings*TabPage` files (only comments about the document and music folders). Seen in: Double Commander. Heuristic: Nielsen 6 (recognition) and 7 (efficiency). A setting that is easy to find is also easier to put under the NO_COLOR, theme and key-map items of Survey 1.
126. **The context menu key** - the WAI-ARIA guidance names Shift+F10 as the conventional key for the context menu. **Partly present**: the Menu key and Edit | Context Menu open the panel's menu ([PanelContextMenuCommand.cs](../../iTerminal.Presentation/Commands/PanelContextMenuCommand.cs), Resolved 73), but Shift+F10 is the user menu (mc's F2, UserMenuDialogCommand.cs) by decision, so a person who expects the common key gets a different dialog. Not changed; worth a line in the Help menu or in the user menu's title, so the choice is findable. Seen in: WAI-ARIA keyboard guidance.

**Feedback**

127. **A refresh interval the user can change** - btop has `update_ms` and `background_update`. **Not found** for the live dialogs: the Process manager's `RefreshInterval` is an `internal static readonly` one second (ProcessManagerDialog.cs:22). Searched: `UpdateMs`, `SampleInterval`, `RefreshRate`, `RefreshSeconds` (nothing); `RefreshInterval` finds only constants of the clock, the music session and the document indexer. Seen in: btop. Low; the test suite would also gain from a constructor argument (the profiling overview lists `ProcessManagerDialogTest` among the slow classes).
128. **A list of work that shows progress and what failed** - lf's status line shows file-operation progress, and Double Commander's Operations Viewer lists operations and lets the user reorder, pause and stop them. **Partly present**: `TaskManagerDialog` pauses (`P`), reorders (Ctrl+↑/↓) and cancels (Del, then y), but a row has no progress or state and an ended task leaves at once (findings 110 and 115). Seen in: lf, Double Commander (and yazi, Survey 1 item 104).
129. **Flags on rows for what could not be counted** - ncdu marks a row with one character for a read error, another filesystem, a Linux pseudo filesystem, a link, a hard link already counted and an empty folder. **Partly present**: a folder that could not be read is flagged `Inaccessible` and the view shows the `PARTIAL` badge and "some of it could not be read" (DiskUsageDialog.cs:257); links are skipped without a row ([DiskUsageService.cs:179](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs)). Missing: a flag per row. Searched: `OtherFilesystem`, `OneFileSystem`, `CrossDevice`, `SameDevice` (the hits are the URL scheme code and the iPhone drive), `HardLink` (the link dialogs and `LinkService`, not the size view). Seen in: ncdu. See finding 112.
130. **Disk usage against apparent size** - ncdu's `a` switches between the space on disk and the file lengths. **Not found**: `DiskUsageService` counts `FileInfo.Length` only ([DiskUsageService.cs:199](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs)). Searched: `SizeOnDisk`, `AllocationSize`, `BlocksUsed`, `StatBlocks`, `ApparentSize`. Seen in: ncdu. See finding 112.
131. **Delete from the size view, with a confirmation** - ncdu's `d` deletes the row under the cursor and asks first. **Not found in `DiskUsageDialog`**; the pattern exists in `DuplicateFinderDialog` (Delete, then y/n, recycle bin) and in `TaskManagerDialog`. Searched: `Delete`, `Recycle`, `DeleteFolder` in `DiskUsageDialog.cs` (nothing). Seen in: ncdu. See finding 111.
132. **Save a scan and open it again** - ncdu exports a scan to JSON or a binary file (`-o`) and imports it (`-f`), and disables refresh, delete and shell for an imported scan. **Not found**. Searched: `SaveScan`, `LoadScan`, `ExportScan`, `ScanToJson`. Seen in: ncdu. Low; useful for a scan of a network or a remote machine that takes a long time.

**Accessibility**

138. **A control that cannot act stays findable** - the guidance keeps a disabled control focusable when its presence cannot be guessed from its neighbours. **Partly present**: `ContextMenuItem.IsEnabled` dims an entry and keeps it ([ContextMenu.cs:294](../../iConsole/Controls/ContextMenu.cs)); `MenuItem` has no disabled state, and a command that cannot run closes the menu in silence (finding 79). The Task Manager takes the other route and hides the task keys when no task is under the cursor (the guidance allows this when the keys can be inferred). Seen in: WAI-ARIA keyboard guidance.

**Suggested order**

1. Item 128 with findings 110 and 115, and item 131 with finding 111: the two screens a person opens to see what is going on, and the one step each from "look" to "do something".
2. Items 129 and 130 with finding 112 (a scan of a whole drive that can report a wrong number).
3. Item 125 (a filter in the settings), then item 123 (reverse and count sort in Disk usage), then item 127 (a refresh interval, also a test seam).
4. Item 126 (say where Shift+F10 went), item 132 (save a scan).
5. Items 122 and 124: not needed unless a user asks.

**Candidates already covered**

- Colour support and `NO_COLOR` (the Command Line Interface Guidelines also name `TERM=dumb` and animations off when output is not a terminal; btop's `force_tty`): console overview item 3 and library comparison items 3 and 26; still missing (no `NO_COLOR`, `COLORTERM` found in `iConsole/`, `iTerminal.Core/` or `iTerminal/`, and Survey 1's `PrefersDark`, `OsTheme` search again returned nothing).
- Glyph fallback (btop `graph_symbol` with block and tty symbols): library comparison item 26 ("no Unicode art" mode). The disk usage bar and the breakdown chart use `█`, `░`, `■` and `▶` with no fallback; searched `ForceTty`, `GraphSymbol`, `AsciiOnly`, `UseAscii`, `AsciiFallback` (nothing).
- A key list that can be searched (lf F1, btop's help menu): Survey 1 item 101; F1 and Shift+F1 are unchanged (no filter in `HelpDialog.cs`).
- Tabs per panel, locked tabs and favourite tabs (Double Commander, ranger): `mc-parity.md` ("Panel tabs. Confirmed absent."); the workspace manager is the nearest feature.
- Quick filter against quick search (Double Commander, lf's `filtermethod` and `smartcase`): Survey 1 item 102 (the panel's matching mode was not read; still unverified).
- Directory hotlist, bookmarks (Double Commander, ranger): the folder selector's Favourites and Places pages.
- Multi-rename with a preview (Double Commander, ranger): `MultiRenameDialog`, reviewed in the file-operation scope.
- Do not echo passwords, no secrets in environment variables (the guidelines): `PasswordBox`; the environment editor still shows secrets in clear (finding 98).
- The status of Survey 1 items 99 to 108 was re-checked by search on this branch and none changed: `PortraitMode`, `PrefersDark`, `NO_COLOR` and `TabAccent` still find nothing, the F1 help has no filter box, and `ColorScheme` still has the dark green on dark yellow cursor pair of finding 109.

#### Status after the pull of 2026-12-11

- Items 122 to 132 and 138 were not re-checked, except by the searches under Survey 5 (`NO_COLOR`, `PrefersDark`, `PortraitMode`, `TabAccent` still find nothing).

### Survey 3: broot, superfile, vifm, the Kitty keyboard protocol, colour-scheme notifications, GNOME's configuration guidance, WCAG reflow and the Windows Terminal command palette

Surveyed on 2026-12-02 from each source's documentation, README or guideline page, not from run-time behaviour. Eight sources were chosen and seven were read: three terminal file managers, two terminal protocol specifications, one terminal application's palette documentation and two guidelines. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Core/` and `iTerminal/` (`*.cs`, build output left out) on branch `docs/design-settings-dialog` at commit 4af5bc13 returned nothing for the terms listed. Where a page gave no version or date, the table says so.

| Source | Kind | Link | Version or date | Design pattern | Source URL |
| --- | --- | --- | --- | --- | --- |
| broot | terminal file manager | https://github.com/Canop/broot | not shown on the README page (a search snippet names 1.56.3 on docs.rs: **unverified**) | one box for text search, `/` for a regular expression, `c/` for content, with `&` and `|` between terms; the search is interrupted by any key; a preview panel and a second panel; a staging area to run one command on many files; `:gs` shows only the files `git status` lists; a space-usage mode; hidden and ignored-file toggles | https://raw.githubusercontent.com/Canop/broot/main/README.md |
| superfile | terminal file manager | https://github.com/yorukot/superfile | v1.6.1 (site) | 23 built-in themes and custom themes as TOML colour files, `?` opens a help menu listing every hotkey, a process panel, a clipboard panel and a metadata panel, the system trash, an icon set that needs a Nerd Font | https://superfile.dev/ |
| vifm | terminal file manager | https://github.com/vifm/vifm | version 0.15, README updated 2026-06-17 | Vim-like modes, options, registers and commands; colour schemes in a separate repository. The README does not describe views, filters or undo, so none is claimed here | https://raw.githubusercontent.com/vifm/vifm/master/README |
| Kitty keyboard protocol | terminal specification | https://sw.kovidgoyal.net/kitty/keyboard-protocol/ | no date on the page | five progressive flags (disambiguate, event types, alternate keys, all keys as escape codes, associated text); a lone Shift, Ctrl or Alt is reported only with the "all keys" flag; key release only with the "event types" flag; an application finds support by sending the flags query followed by a device-attributes request | https://sw.kovidgoyal.net/kitty/keyboard-protocol/ |
| Colour-palette update notifications (mode 2031) | terminal specification | https://github.com/contour-terminal/contour | no date on the page | `CSI ? 996 n` asks for the light or dark mode and the answer is `CSI ? 997 ; 1 n` (dark) or `; 2 n` (light); `CSI ? 2031 h` subscribes to a notice whenever the palette changes, from the OS or from a profile change. A search snippet names Contour, Ghostty, a Windows Terminal pull request and a Konsole request as users: **unverified** | https://raw.githubusercontent.com/contour-terminal/contour/master/docs/vt-extensions/color-palette-update-notifications.md |
| GNOME HIG, configuration planning page | guideline | https://wiki.gnome.org/Design/HIG/Planning/Configuration | planning page; the page says its patterns may change | preferences take effect at once; an Apply button only for a change that takes about a second or must be made together; do not validate a text field until focus leaves it; good defaults are vital; group by topic, not by skill level, and avoid labels such as "General", "Options" and "Advanced"; most-used options in the first tab; avoid nested tabs | https://wiki.gnome.org/Design/HIG/Planning/Configuration |
| WCAG 2.2, 1.4.10 Reflow | guideline | https://www.w3.org/WAI/WCAG22/ | Understanding page, WCAG 2.2, level AA | content works at 320 CSS pixels wide without scrolling in two directions and with no loss of information or function; exceptions include maps, diagrams, video, games and data tables; headings, search fields and pagination are not excepted | https://www.w3.org/WAI/WCAG22/Understanding/reflow.html |
| Windows Terminal command palette | terminal application | https://learn.microsoft.com/en-us/windows/terminal/command-palette | page dated 2025-11-10 | Ctrl+Shift+P opens a palette whose box starts with `>`; deleting the `>` turns it into a command-line box; commands can be nested under one entry; one command can be generated for each profile and each colour scheme; a command can be hidden from the palette | https://learn.microsoft.com/en-us/windows/terminal/command-palette |

Sources considered and skipped: vifm's features beyond the README (its wiki and manual were not read; it returned a rate-limit error on the project's own site, and the README names none of the usability patterns, so no item rests on it), Midnight Commander and Total Commander (covered by `Documentation/mc-parity.md`), and every tool of Surveys 1 and 2. A GNOME page for the current HIG (`developer.gnome.org/hig/...preferences`) returned "not found", so the older planning page was read instead and its age is noted in the table; the 2001 to 2009 mailing list threads that the search returned were not used.

**Layout**

147. **A smallest supported size, and a message below it** - WCAG's reflow criterion asks for the content to stay usable at a narrow width instead of needing a second scroll direction. **Partly present**: some controls shed rows or text by width (the Panels settings page drops its spacer rows below `RoomyHeight`, the Global page wraps with `WrapWords`, `AiPromptBar` hides its microphone button below `MinWidthForMicButton`), but nothing states a smallest terminal size for the app or for a dialog, and no dialog says "enlarge the terminal". Searched: `TooSmall`, `MinimumTerminal`, `MinTerminal`, `MinScreen`, `terminal is too`, `resize your terminal` (only per-control minimums, such as `ThemeManagerDialog.MinimumWidth`). The review of the Settings dialog (findings 141 and 142) shows the cost: pages that do not shed anything. Seen in: WCAG 1.4.10. Heuristic: Resilience to size.

**Navigation and keys**

148. **Settings and nested groups in the command palette** - the Windows Terminal palette generates one entry per colour scheme and per profile, nests related commands under one item and has a command-line mode in the same box. **Partly present**: Shift+F1 opens `CommandPaletteDialog`, which searches every command by name (Survey 1 item 101). Not found: an entry for each settings page or setting, groups, a command-line mode. Searched: `SettingEntries`, `SettingsCommand`, `OpenSettingsPage`, `SettingsSearch`, `CommandLineMode`, `PaletteMode`, `NestedCommand`, `CommandGroup`, `SubCommands`. The cheapest form: one palette entry per settings page ("Settings: Panels"), which opens the dialog on that page; it reaches the goal of Survey 2 item 125 (a filter in the settings) without a filter box. Seen in: Windows Terminal command palette. Heuristic: Efficiency, Discoverability.
149. **Modifier-only key reports from the terminal** - the Kitty protocol reports a lone Shift, Ctrl or Alt (and a key release) when the "all keys as escape codes" and "event types" flags are on; this is the only way for a Linux or macOS terminal program to know that a modifier is held. **Partly present**: flag 1 is on (`KittyKeyboardProtocol.Push`, [KittyKeyboardProtocol.cs](../../iConsole/Inputs/KittyKeyboardProtocol.cs)), so modified keys arrive as `CSI u`. Not found: flags 2 and 8, a decoder for modifier key codes, and a feed from the decoder into `HotKeys`. Searched: `ReportAllKeys`, `57441`, `ModifierOnly`, `EventTypes`. This is the "kitty keyboard protocol" way of Survey 1 item 99. Care is needed: flag 8 also turns text keys into escape codes, which `TextBox` typing and the Alt+printable type-to-search would then have to read from the "associated text" flag (16), so it is a change to the input decoder, not only to the footer. Seen in: Kitty keyboard protocol. Heuristic: Feedback and visibility of status, Consistency across platforms.
150. **A listing of only the files a version-control tool reports as changed** - broot's `:gs` shows just the files `git status` lists. **Partly present**: the Git client dialog lists the working tree's status (`GitFileStatus`, [GitFileStatus.cs](../../iTerminal.Domain/Model/Git/GitFileStatus.cs)). Not found as a filter of a file panel. Searched: `GitStatusFilter`, `OnlyChanged`, `GitChangedOnly`, `ChangedFiles`, `GitStatus`, `GitBadge` (`GitFileStatus` only). Low value for a twin-panel manager, where the Git client is one key away; useful as a panel filter of the existing type-to-search. Seen in: broot. Heuristic: Efficiency.

**Settings**

151. **A text setting is saved and checked when the field is left** - the GNOME page says to apply a preference at once, but not to validate a text field until focus leaves it, and to keep Apply for a change that takes about a second. **Partly present**: every page of the Settings dialog applies at once and has no OK. Not present for text: the Music and Documents folder boxes save and probe the disk on every keystroke (finding 140). Seen in: GNOME HIG. Heuristic: Error prevention, Performance.
152. **Group by topic, with plain names** - the GNOME page asks for topic names rather than "General", "Options" or "Advanced", and the most-used options first. **Partly present**: pages 3 to 8 are named for their topic. Page 1 is "Global" and holds one check box and three pointers (finding 145). Seen in: GNOME HIG. Heuristic: Discoverability.

**Colour and themes**

153. **A theme that follows the terminal, by asking it** - mode 2031 gives the program a notice when the terminal's palette changes, and `CSI ? 996 n` asks for the current mode once. **Not found**: no query, no subscription, no handler for the answer. Searched: `?2031`, `?996`, `997;`, `ColorSchemeChanged`, and Survey 1's `PrefersDark`, `OsTheme`. `TerminalProtocols` already lists the sequences the app switches on and off, with one environment switch each ([TerminalProtocols.cs:25](../../iConsole/Services/TerminalProtocols.cs)), so a new entry would follow the Kitty keyboard one. This is the mechanism for Survey 1 item 107 and library comparison item 60. A terminal that does not know the mode ignores the query, so the Default theme stays. Seen in: the Contour specification (the other terminals named in the table row are unverified). Heuristic: Accessibility, Consistency with the terminal.
154. **Colour schemes the user can supply** - superfile ships 23 themes and reads custom ones from colour files. **Not found**: `ThemeService` builds three schemes in code (`Default`, `Dark`, `Mainframe`; [ThemeService.cs:39](../../iConsole/Services/ThemeService.cs)) selected by a `Theme` enum. Searched: `CustomTheme`, `ThemeFile`, `theme.json`, `LoadTheme`, `ImportTheme`, `UserTheme`, `ThemesFolder`. A theme file would let a person with a low-vision or 16-colour setup repair the pairs of findings 1 and 109 without a release. It would need the `ColorScheme` members listed in a file format and a place for the file next to `keymap.json`. Seen in: superfile (the format is named on the site; the file layout was not read). Heuristic: Accessibility, Flexibility.

**Suggested order**

1. Item 151 (with finding 140) and item 148 (settings pages in the palette): both small, both lift the Settings dialog.
2. Item 147 (a smallest size, a message below it), with findings 141 and 142: one rule for the dialogs, then one test per page.
3. Item 153 (ask the terminal for light or dark), then item 154 (theme files), which together close Survey 1 item 107 and make findings 1 and 109 something a user can fix.
4. Item 149 (modifier reports): the largest change, to the input decoder, and only a Linux and macOS gain; do it after the decoder has a test with the "associated text" flag.
5. Items 152 and 150: low.

**Candidates already covered**

- A help menu opened by `?` that lists every hotkey (superfile): Survey 1 item 101 (F1 `HelpDialog`, Shift+F1 palette).
- Search with a regular expression or by content, typed with a prefix in one box (broot `/` and `c/`): Survey 1 item 102; the panel filter's matching mode is still unread (**unverified**).
- A preview panel and a second panel (broot, superfile): Survey 2 item 121 (Ctrl+F3).
- A staging area, a command on many files (broot): marking with Insert, Space and Shift+arrows, `file-operations.md`.
- A space-usage mode (broot `:fs`, whale-spotting): `DiskUsageDialog`, Survey 2 items 129 to 132 and findings 111 and 112.
- A process panel (superfile): `TaskManagerDialog` and `ProcessManagerDialog`, Survey 1 item 104.
- A clipboard panel (superfile): not found as a panel (searched `ClipboardHistory`, `ClipboardPanel`, `ClipboardManager`); the file clipboard exists (`file-operations.md`). Low.
- The system trash (superfile): the Recycle Bin drive and the delete dialog's default (`panels-and-drives.md`).
- An update-check switch (superfile `auto_check_update`): the Background settings page lists "Update check" with its three start modes.
- An icon set that needs a Nerd Font (superfile): library comparison item 26 ("no Unicode art" mode), Survey 2 "candidates already covered".
- Colour reduced to what the terminal can show, `NO_COLOR` and `COLORTERM`: console overview item 3, library comparison items 3 and 26; `NO_COLOR` and `COLORTERM` were searched again with the same result (nothing in `iConsole/`, `iTerminal.Core/` or `iTerminal/`).
- The status of Survey 2 items 121 to 138 was not re-checked in this run.

### Survey 4: a toast that covers the focused row, Esc on marks, a regular expression in the Find files dialog, and a screen-reader sequence

Surveyed on 2026-12-07 from the WCAG 2.2 criterion 2.4.11 (Focus Not Obscured), the vifm documentation, the broot README and the Windows Terminal specification #13666 (a proposal, created 2022-11-03). Read from the source at commit `839b5bf3`. Of the Survey 3 items of that branch, the git-changed listing (item 151), the trash (155) and the update check (156) were dropped because survey 3 already covers them or they are present; the status line (149), the restart of a search (152) and the theme file (158) were dropped as low value, already covered, or not verifiable here.

158. **Floating overlays do not hide the focused item** - WCAG 2.4.11 fails a non-modal overlay that can cover the focused item and cannot be dismissed without moving focus; a modal dialog and an overlay that Esc closes pass. **Partly present**: modal dialogs take focus, but a toast is a non-modal overlay in the top right corner (`ToastHost.TopOffset = 1`, `MaxToastWidth = 50`, up to four stacked, 4 to 10 seconds, dismissed by a click only; `notifications.md`), which can sit over the first rows of the right panel where the cursor is. Missing: a key that dismisses it, which is finding 30. Seen in: WCAG 2.2 (2.4.11). Heuristic: Keyboard and focus.

159. **Esc clears the marks** - vifm's Escape clears the selection, and its commands reset it. **Partly present**: `ClearMarksCommand` ("Unmark all") is in the Edit menu and the command palette and has no key ([ClearMarksCommand.cs:6](../../iTerminal.Presentation/Commands/Marks/ClearMarksCommand.cs), EditMenuItem.cs:80); Esc in the file panel clears a filter and nothing else (ContentBrowser.cs:1415). The rule to keep is `CLAUDE.md`'s "Esc closes one layer at a time": the filter first, then the marks. Searched for a key: `ClearMarks` with `Key` or `Escape` in `iTerminal.Core/Commands/Marks` (none). Seen in: vifm. Efficiency: after a copy the marks are consumed by the operation (finding 53), but a person who marked by mistake must open a menu.

160. **A "not containing" condition and combined terms in Find files** - broot combines search terms with `!`, `&` and `|`. **Partly present**: the Find files dialog has separate boxes, and a "Regular expression" check box for the "Containing" text (#1011, [FindFilesModel.cs](../../iTerminal.Presentation.Xaml/Models/FindFilesModel.cs)). Not found: "not containing" (searched: `NotContaining`, `Exclude` in `FindFilesModel.cs` and `FileSearch.cs`). Seen in: broot. Low.

161. **The application tells the screen reader what to read** - the Windows Terminal specification proposes OSC 200, 201 and 202 so that a list that moves its cursor is announced once, not re-read whole; the page does not say it shipped, so this is a **proposal**. **Not found**: no screen-reader support in iConsole. Searched: `ScreenReader`, `Narrator`, `Announce` (only text-viewer and dialog comments about announcing a change), the sequence `]200` and `OSC 200` (nothing). A related and checkable pattern is to keep the terminal's cursor on the focused row so the terminal's UI Automation events point at it: `Control.OnFocusChanged` sets `IsCursorVisible` for a focused control ([Control.cs:571](../../iConsole/Controls/Control.cs)) and `TextBox` shows it ([TextBox.cs:819](../../iConsole/Controls/TextBox.cs)); `ListBox.cs`, `ComboBox.cs` and `ContentBrowser.cs` have no cursor call, so whether a list row has the terminal cursor on it is **unverified** (a `ITERMINAL_RENDER_DUMPS=1` dump or a `ConsoleAppDriver` test of the cursor position would show). Extends library comparison items 26 and 78 (roles and a plain mode). Seen in: Windows Terminal specification #13666.

#### Status after the pull of 2026-12-11

- Item 160 (a regular expression in the Find files dialog): built by #1011. `FileSearchQuery.ContainingIsRegex` matches the "Containing" text line by line, ignoring case ([FileSearch.cs:19](../../iTerminal.Application/Services/Search/FileSearch.cs)); an invalid pattern is refused with a message and a match that takes over a second counts as no match. "Not containing" is still not found.
- Items 158, 159 and 161 were searched again and none changed: `ClearMarksCommand` still has no key (item 159), the toast still has no key to dismiss it (finding 30; `INotificationService.DismissAll` exists but nothing calls it), and no `ScreenReader` or `Announce` code exists (item 161).

### Survey 5: htop, gdu, xplr, bottom, WCAG error suggestion and WCAG target size

Surveyed on 2026-12-11 from each source's documentation, README or guideline page, not from run-time behaviour. Six sources: four terminal applications and two guidelines. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Application/`, `iTerminal.Domain/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/`, `iTerminal.Composition/` and `iTerminal/` (`*.cs`, test files and build output left out) on branch `chore/upgrade-nuget-packages` at commit `11af4df9` returned nothing for the terms listed; `iTerminal.Core/` is now empty (the layer split, #996), so the earlier convention of searching it finds nothing, and the layer folders replace it. Release versions and dates come from the GitHub releases API. Every pattern was read on the page named in the table, except those marked **unverified**, which rest on a search snippet.

| Source | Kind | Link | Version or date | Design pattern | Source URL |
| --- | --- | --- | --- | --- | --- |
| htop | terminal application | https://github.com/htop-dev/htop | 3.5.3, 2026-08-16 (the manual page read is a 3.6.0 development build) | the function keys are the interface: F1 help, F2 setup (meters, display options, colour schemes, which columns and in what order), F3 or `/` search that moves the highlight and cycles with F3 and Shift+F3, F4 or `\` filter that hides non-matching rows and is cancelled by Esc, F5 tree view, F9 menu that picks a signal and sends it to the tagged processes or the selected one, Space tags, monochrome through `--no-color` | https://man7.org/linux/man-pages/man1/htop.1.html |
| gdu | terminal application | https://github.com/dundee/gdu | v6.0.0, 2026-12-07 | `d` deletes, `D` moves to the trash, `e` empties a directory; `--no-delete`, `--no-view-file` and `--no-spawn-shell` together make a read-only run; `--show-apparent-size` switches size kind; `--no-unicode` gives an ASCII size bar; `--no-color`; `-x` does not cross filesystems; an experimental delete in the background; stats-only non-interactive output | https://raw.githubusercontent.com/dundee/gdu/main/README.md |
| xplr | terminal application | https://github.com/sayanarijit/xplr | v1.2.2, 2026-10-25 | every mode has its own table of key bindings, and an action with no help text is left out of the help menu; the README says only "hackable, minimal, fast", so the key page was read instead | https://xplr.dev/en/configure-key-bindings |
| bottom | terminal application | https://github.com/ClementTsang/bottom | 0.15.0, 2026-11-01 (the README's install commands say 0.14.9) | the README names an htop-inspired basic mode, a single focused widget, `?` for key and mouse bindings, built-in colour themes by flag and a generated config file; that basic mode drops the charts and shows one table at a time is from a search snippet: **unverified** | https://raw.githubusercontent.com/ClementTsang/bottom/main/README.md |
| WCAG 2.2, 3.3.3 Error Suggestion | guideline | https://www.w3.org/WAI/WCAG22/ | Understanding page, WCAG 2.2, level AA | when an input error is detected and a correction is known, say what it is, unless that would jeopardise the security or the purpose of the content; sufficient techniques include suggested correction text | https://www.w3.org/WAI/WCAG22/Understanding/error-suggestion |
| WCAG 2.2, 2.5.8 Target Size (Minimum) | guideline | https://www.w3.org/WAI/WCAG22/ | Understanding page, WCAG 2.2, level AA | pointer targets are at least 24 by 24 CSS pixels, or have 24 pixels of space around them; exceptions: spacing, an equivalent control, inline, a size set by the user agent, essential; the page says nothing of keyboard use | https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum |

Sources considered and skipped: Midnight Commander and Total Commander (covered by `Documentation/mc-parity.md`), every tool and guideline of Surveys 1 to 4, the forks of gdu that the search returned (`godu`, `cdu`: not the project, and one of them was the only place the search showed a key list), the WCAG 2.0 Understanding pages (superseded by the 2.2 pages used here), and xplr's README (a header only, no patterns).

**Layout**

174. **A basic mode for a small terminal** - bottom's basic mode is htop-inspired, and the project's README names it. **Partly present**: Ctrl+Shift+Z zooms one panel to the whole width ([TogglePanelZoomCommand.cs](../../iTerminal.Presentation/Commands/TogglePanelZoomCommand.cs)), and the Disk manager, the monitoring dialogs and the Settings Panels page drop columns or rows by width; nothing switches the whole screen to a condensed form. Searched: `BasicMode`, `CompactMode`, `Condensed` (nothing); the related terms of Survey 1 item 100 (`PortraitMode`, `OnePanel`, `SinglePanel`) were searched again with the same result. The detail of bottom's mode is **unverified**. Same family as Survey 1 item 100 and Survey 3 item 147. Seen in: bottom.

**Navigation and keys**

175. **Search that moves and cycles, apart from a filter that hides** - htop has both: F3 finds and moves the highlight and F3 or Shift+F3 goes to the next or the previous match, F4 hides the rows that do not match and Esc cancels it. **Partly present**: the file panel's Alt+letter filter hides the rows that do not match and puts the cursor on the first match, and Esc clears it (ContentBrowser.cs:1432 to `:1470`, `ContentModelBase.FilteredEntries`); this settles the "unverified" in Survey 1 item 102: the panel's quick find is a hiding filter. Missing: a way to keep all rows and jump from hit to hit. Searched: `SearchNext` (nothing), `NextMatch` and `FindNext` (the text editor, the viewers and `LogView`, not the panel). Seen in: htop. Heuristic: Efficiency, Flexibility.
176. **A polite end before a hard kill, and the choice shown** - htop's F9 opens a list of signals and sends the one chosen. **Partly present**: the Process manager asks y or n and then ends the process with `Process.Kill(entireProcessTree: false)` ([ProcessService.cs:30](../../iConsole/Services/ProcessService.cs)), with no softer first step and no result shown (finding 173). Not found: `CloseMainWindow`, `SIGTERM` (nothing in non-test source). On Windows the polite form is `CloseMainWindow`; on Linux and macOS it is SIGTERM, which a person ending a stuck editor wants before SIGKILL. Seen in: htop. Heuristic: Error prevention, Flexibility.
177. **Tag several rows and act on all of them** - htop tags with Space and F9 sends to every tagged process. **Present for files**: Insert, Space and Shift+arrows mark panel entries and file operations act on them (`file-operations.md`). Not present in the Process manager, the Task Manager or the Disk manager, which act on the row under the cursor only. Low; ending a process group by name is rare. Seen in: htop.

**Settings**

178. **A column chooser** - htop's setup screen picks the columns and their order, and the colour scheme. **Not found**: the Disk manager, the Network manager and the Process manager choose their columns by width only (`ColumnsFor`, `ConfigureColumns`), and a user cannot make the label or the file system the column that stays. Searched: `ColumnChooser`, `ChooseColumns`, `ColumnPicker`, `ColumnVisibility` (the `VisibleColumns` hits are the Disk manager's own list and the text viewer's). The cheaper form for the finding 165 case: one key (`C`) that cycles which optional column stays at a narrow width. Seen in: htop. Heuristic: Flexibility.

**Feedback**

179. **A table of keys for each mode, with a help text on every action** - xplr keeps a key table per mode and leaves an action with no help text out of the help menu, so a key without text is invisible. **Partly present**: every control and dialog lists its keys through `GetKeyHints`, F1 shows them (`key-patterns.md`, "F1 help lists what a key would do"), and the hot key bar swaps its layers. A dialog without `GetKeyHints` (System information, finding 169) has no list. A test that every public `Dialog` subclass yields at least one hint, in the style of `DialogKeyHintsBatch22Test`, would keep it so. Searched: the files that declare a `Dialog` or `SplitPaneDialog` subclass in `iTerminal.Presentation/Dialogs/` and `iConsole/Dialogs/` and do not contain `GetKeyHints`: ten (`AboutDialog`, `ScreenManagerDialog`, `SettingsDialog`, `SplitPaneDialog`, `SystemInfoDialog`, `TerminalDialog`, `ConflictPromptDialog`, `ErrorPromptDialog`, `ReplaceTextDialog`, `SplashDialog`); some are prompts with a footer of their own and some inherit a list, so the count is a list to check, not a count of gaps (**unverified**). Seen in: xplr.
180. **An error that says what to do next** - WCAG 3.3.3 asks for the correction to be suggested where one is known, except when that would weaken security. **Partly present**: the Disk manager says "Choose a drive to eject." and gives the reason Format is refused, and `key-patterns.md` asks for errors that say what to do. Not so for "Could not read {0}: {1}" (DiskManagerDialog.cs:499), "Could not copy the address: {0}" (NetworkManagerDialog.cs:194) and the silent kill failure (finding 173): each prints the exception text and no next step. Seen in: WCAG 2.2 (3.3.3). Heuristic: Error recovery.
181. **Delete and move to the trash on two keys, and empty a folder** - gdu uses `d`, `D` and `e`. **Partly present**: `DeleteDialog` offers "Move to Recycle bin", ticked by default where one exists (`key-patterns.md`); Disk usage cannot delete at all (finding 111). When finding 111's Delete is added, the trash-by-default rule of `CLAUDE.md` applies and no second key is needed. Seen in: gdu.

**Accessibility and safety**

182. **A read-only run** - gdu's `--no-delete`, `--no-view-file` and `--no-spawn-shell` make a session in which nothing can be changed, for a shared or supervised screen. **Not found**: no switch makes the whole app read-only; the editor and the Notes have their own read-only state. Searched: `NoDelete`, `ReadOnlyMode`, `SafeMode`, `Kiosk`, `--read-only` (only the text editor's and the dirty indicator's read-only flags). None of the five research overviews or `mc-parity.md` names it. It fits the destructive commands, which already gate on `CanExecute`, so one setting could turn them all off. Seen in: gdu. Heuristic: Error prevention.
183. **Pointer target size and spacing** - WCAG 2.5.8 asks 24 pixels or 24 pixels of space for a pointer target. **Not applicable as a size rule**: a terminal cell is the smallest target and its pixel size is the user's. Mouse input was switched on for the Windows driver in #1008, so spacing is worth keeping: the Disk manager and the Network manager leave a blank column between their buttons, and every button's function has a key, which is the criterion's "equivalent" exception. The menu rows touch (one row each); a click lands on the row's own entry, so it is as the criterion's "inline" case. No action needed. Seen in: WCAG 2.2 (2.5.8).

**Suggested order**

1. Item 180 and finding 173 (say why it failed and what to do): small, and the user-facing half of the Process and Disk managers.
2. Item 179 (a test that every dialog has key hints) with finding 169; item 176 (a polite end before the hard one).
3. Item 175 (next and previous match in the panel's find), item 178 (one key to choose the narrow-width column).
4. Item 182 (a read-only run): needs the planner's decision on scope before any code.
5. Items 174 and 177: low; item 181 follows finding 111; item 183 needs no action.

**Candidates already covered**

- `NO_COLOR`, an ASCII bar and a no-colour switch (gdu `--no-unicode` and `--no-color`, htop `--no-color`, bottom's themes): console overview item 3, library comparison items 3 and 26, Survey 1 and 2 "candidates already covered"; `NO_COLOR` and `PrefersDark` were searched again (nothing).
- A key list opened by `?` or F1 (bottom, htop F1): Survey 1 item 101.
- Do not cross filesystems and apparent size (gdu `-x`, `-a`): Survey 2 items 129 and 130, finding 112.
- A theme chosen by flag (bottom): Survey 3 items 153 and 154, finding 155.
- A single focused widget (bottom): Ctrl+Shift+Z, Survey 1 item 100.
- Delete in the background (gdu, experimental): `BatchOperationTask` and the progress window (`key-patterns.md`, "The copy/move/delete dialogs close on Enter").
- Stats-only, non-interactive output (gdu `-n`, `-s`): not applicable to the interactive app; `iTerminal` has no batch mode (not searched).

### Survey 6: Midnight Commander, elio, Textual, and the GNOME, Apple and Windows guidance on confirmations

Surveyed on 2026-12-24 from each source's manual, documentation, README or guideline page, not from run-time behaviour. Six sources: two terminal file managers, one terminal framework and three guidelines, chosen around one question: what a user is told and can do when a file operation is about to destroy something or goes wrong. Midnight Commander was compared by feature in `mc-parity.md` but its manual had not been read here for design patterns. "Not found" means a case-insensitive grep of `iConsole/`, `iConsole.Xaml/`, `iTerminal.Application/`, `iTerminal.Domain/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/`, `iTerminal.Presentation.Xaml/`, `iTerminal.Composition/` and `iTerminal/` (`*.cs`, build output left out) at commit `dc1afac0` returned nothing for the terms listed.

| Source | Kind | Link | Version or date | Design pattern | Source URL |
| --- | --- | --- | --- | --- | --- |
| Midnight Commander | terminal file manager | https://github.com/MidnightCommander/mc | tag 4.8.33, 2025-01-23; repository active 2026-12 | the replace question shows both files' dates and sizes and offers older, smaller, size differs, append and resume; skip, suspend and abort while running; copy in the background; failed and skipped files stay tagged; ignore, ignore all, retry or abort on an error; "safe delete" and "safe overwrite" make No the default; the user picks which actions confirm | https://source.midnight-commander.org/man/mc.html |
| elio | terminal file manager | https://github.com/elio-fm/elio | v1.16.0, 2026-12-12 | `d` trashes, `r` restores from the trash, `D` deletes for good; `?` shows the bindings, the user's overrides included | https://raw.githubusercontent.com/elio-fm/elio/main/README.md |
| Textual | terminal UI framework | https://github.com/Textualize/textual | v8.2.8, 2026-06-30 | an action that cannot run is either hidden from the footer or shown dimmed, and the footer follows the state | https://textual.textualize.io/guide/actions/ |
| GNOME HIG, Dialogs | guideline | https://developer.gnome.org/hig/ | no date on the page | prefer undo to confirmation; where there is none, say exactly what will happen; a specific verb on the button; no default for a destructive action | https://developer.gnome.org/hig/patterns/feedback/dialogs.html |
| Apple HIG, Alerts | guideline | https://developer.apple.com/design/human-interface-guidelines/ | last change 2024-02-02 | no alert for common actions that can be undone; a button title that names the result; a Cancel beside every destructive action, and no default where the text must be read | https://developer.apple.com/design/human-interface-guidelines/alerts |
| Windows, Confirmations | guideline | https://learn.microsoft.com/en-us/windows/win32/uxguide/mess-confirm | updated 2025-07-24; written for Windows 7 | give all the facts needed to answer, as for a file replace; the safe answer is the default for a risky action; say "permanently"; one answer for a bulk operation | https://learn.microsoft.com/en-us/windows/win32/uxguide/mess-confirm |

Sources considered and skipped: joshuto (its README names trash and bulk rename with no design detail), Total Commander (the search returned forum threads, not documentation), Far Manager and Double Commander (Surveys 1 and 2), the older GNOME and Apple mirrors the search returned (they disagree with the current pages).

**Feedback and error recovery**

193. **More answers to "the file exists"** - mc offers overwrite when the sizes differ or the target is smaller, append, resume of a partial file, and never replacing with an empty file. **Partly present**: Overwrite, Skip, Rename, Keep newer and Keep larger with "apply to all" ([ConflictPromptModel.cs](../../iTerminal.Presentation.Xaml/Models/ConflictPromptModel.cs)); the missing facts in the question are finding 47. Not found: `SizeDiffers`, `IfSmaller`, `Reget`, `ResumeCopy`, `AppendToTarget`, `zero-length`. Low, except resume for large transfers over a network. Seen in: Midnight Commander.
194. **Ignore, ignore all, retry or abort in a running operation** - **Partly present**: `IErrorPromptService` exists and the task classes of `iTerminal.Presentation/Tasks` take it, but the XAML file commands do not use it (finding 188). Seen in: Midnight Commander.
195. **Skip, pause or background a running copy** - **Partly present**: the Task Manager pauses and reorders `TaskManager` tasks, but XAML transfers are not such tasks and their window has Esc only (findings 185 and 186). Not found: `SkipCurrent`, `SkipFile`, `PauseTransfer`, `RunInBackground`, `ToBackground`. Seen in: Midnight Commander.

**Error prevention**

196. **The safe answer is the default for what cannot be undone** - **Partly present**: the overwrite question has no default button; Enter confirms a permanent delete from anywhere in `DeleteDialog` ([FormXamlDialog.cs:65](../../iTerminal.Presentation.Xaml/Dialogs/FormXamlDialog.cs)). The smallest form: when the delete is for good, put the focus on Cancel or ask for a second key. Not found: `SafeDelete`, `SafeOverwrite`, `ConfirmDefault`, `DefaultNo`. Seen in: Midnight Commander, GNOME HIG, Apple HIG, Windows confirmations.
197. **The user chooses which actions confirm** - mc has a page for delete, overwrite, execute, quit and history. **Not found**: every delete asks. Searched: `SkipDeleteConfirm`, `ConfirmDeleteSetting`, `AskBeforeDelete`, `ConfirmOverwriteSetting`, `Settings.Confirm`. Not recommended for permanent deletes, which `CLAUDE.md` makes ask; for a delete to the Recycle Bin the guidelines would allow it. Seen in: Midnight Commander.
198. **Undo before confirmation** - **Partly present**: a delete to the bin can be restored from the recycle drive, and Ctrl+Z undoes one rename (finding 190). Not found: `UndoDelete`, `UndoMove`, `UndoCopy`, `UndoTransfer`. An undo of the last bin delete and move would cover most mistakes without another question. Seen in: GNOME HIG, Apple HIG, Windows confirmations.

**Navigation and keys**

200. **The key list shows the user's own bindings** - **Partly present**: F1 takes each command's `KeyDisplayText` ([HelpModel.cs](../../iTerminal.Presentation.Xaml/Models/HelpModel.cs)), but the key bar's titles are literals such as "F5-Copy" ([KeyBar.cs:22](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs)), so finding 12 holds for the XAML screen too. Seen in: elio.

**Suggested order**

1. Items 194 and 195 as part of findings 188 and 185: they are the same work.
2. Item 196 (S), then item 198 (M, with finding 190).
3. Item 193 when resume is wanted; item 197 only after a decision on the confirmation rule.

**Candidates already covered**

- Both files' dates and sizes in the replace question: finding 47.
- Failed and skipped files stay marked: finding 53.
- A specific verb on the button and the word for "permanently": present ("Delete for good", "Overwrite", "Skip").
- One answer for a bulk operation: present ("Apply to all remaining conflicts").
- Trash and permanent delete on separate keys, restore from trash: Survey 5 item 181; the recycle drive restores.
- Dimmed entries in menus: finding 79.

### Survey 7: fzf, Helix, Zellij, gitui, WCAG 2.2 timing and status messages, and the Windows progress guidance

Surveyed on 2026-12-24 from each source's README, documentation or guideline page, not from run-time behaviour. Seven sources: four terminal applications and three guidelines. "Not found" means a case-insensitive grep of `iConsole/`, `iConsole.Xaml/`, `iTerminal.Application/`, `iTerminal.Domain/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/`, `iTerminal.Presentation.Xaml/`, `iTerminal.Composition/` and `iTerminal/` (`*.cs` and `*.xaml`, build output left out) at commit `ecd1c8c3` returned nothing for the terms listed.

| Source | Kind | Link | Version or date | Design pattern | Source URL |
| --- | --- | --- | --- | --- | --- |
| fzf | terminal application | https://github.com/junegunn/fzf | 0.73.0, May 2026 (from a search result) | a preview window whose position, size and visibility change by a key binding while the list stays | https://raw.githubusercontent.com/junegunn/fzf/master/README.md |
| Helix | terminal editor | https://helix-editor.com | version not read | `auto-info` key popups; `true-color` and `undercurl` settings that force a capability on when detection is wrong | https://docs.helix-editor.com/editor.html |
| Zellij | terminal multiplexer | https://zellij.dev | page not dated | two built-in key presets, one for users whose programs collide with the application's chords, chosen at first run or in the settings | https://zellij.dev/documentation/keybinding-presets |
| gitui | terminal application | https://github.com/gitui-org/gitui | version not on the page read | context help, asynchronous git calls, automatic light and dark themes, a key configuration file | https://raw.githubusercontent.com/gitui-org/gitui/master/README.md |
| WCAG 2.2, 2.2.1 Timing Adjustable | guideline | https://www.w3.org/WAI/WCAG22/Understanding/timing-adjustable.html | WCAG 2.2 | a time limit can be turned off or extended, unless the information can also be had without the timer | https://www.w3.org/WAI/WCAG22/Understanding/timing-adjustable.html |
| WCAG 2.2, 4.1.3 Status Messages | guideline | https://w3c.github.io/wcag/understanding/status-messages.html | WCAG 2.2 | results, waiting states, progress and errors can be announced without moving focus | https://w3c.github.io/wcag/understanding/status-messages.html |
| Windows progress controls | guideline | https://learn.microsoft.com/en-us/windows/apps/design/controls/progress-controls | updated 2026-07-09 | a determinate bar when the duration is known, an indeterminate one when not; one indicator at the top of a list that is loading, not one per item | https://learn.microsoft.com/en-us/windows/apps/design/controls/progress-controls |

Sources considered and skipped: helix's keymap page and gitui's releases (the version could not be read from an official page), lazydocker and tmux (their patterns are already covered by the lazygit and Zellij rows), Total Commander (documentation not reachable in an earlier run), and third-party cheat sheets that the searches returned.

**Layout**

216. **A preview whose size and place change by a key** - fzf rebinds the preview window while the list stays: larger, smaller, other side, hidden. **Partly present**: Ctrl+F3 turns the other panel into a preview and back; its width is the panel's. Not found: a size or ratio key (searched: `PreviewSize`, `PreviewRatio`, `SplitRatio`, `PanelRatio`; `PreviewWidth` finds only the Documents dialog's computed width). Seen in: fzf. Low.

**Navigation and keys**

217. **Key presets for people whose other programs take the same chords** - Zellij ships a second preset and asks at first run. **Not found**: only `keymap.json`, written by hand (searched: `KeyMapPreset`, `KeyPreset`, `BindingPreset`, `KeymapProfile`). `mc-parity.md` also asks for presets, and finding 14's template writer is the first step. Seen in: Zellij.

**Feedback**

218. **A busy mark on a list while it loads** - the Windows guidance puts one indicator at the top of a list being filled. **Not found** for the XAML file panels (searched: `IsLoading`, `IsListing`, `Loading`, `Reading` in `ShellViewModel.cs`, `PanelModel.cs`, `EntryList.cs`, `FilePanel.cs`); the dialogs use "Reading..." texts. It is the visible half of finding 203. Seen in: Windows progress controls.

**Accessibility**

219. **A toast stays as long as the reader needs, or can be read again** - WCAG 2.2.1 accepts a timed message only when the information is available without the timer. **Partly present**: errors stay 10 seconds ([NotificationService.cs](../../iConsole/Services/NotificationService.cs), `DefaultDuration`), with no setting (searched: `ToastDuration`, `NotificationDuration`, `ToastTimeout`, `NotificationTimeout`) and no history screen (finding 30). Seen in: WCAG 2.2 (2.2.1).
220. **A setting to force a terminal feature on or off** - Helix lets the user override capability detection in its settings. **Partly present**: environment variables such as `ITERMINAL_PROGRESS`, `ITERMINAL_KITTY_KEYBOARD`, `ITERMINAL_SIXEL` and `ITERMINAL_SYNC_OUTPUT` do it; no Settings page shows or changes them. Finding 28 is one case. Seen in: Helix.

**Suggested order**

1. Item 218 with finding 203, then item 219 with finding 30.
2. Item 220 (a settings page over the existing switches), then item 217.
3. Item 216.

**Candidates already covered**

- Context help and automatic light or dark themes (gitui): F1 help, Survey 1 item 107 and Survey 3 item 153.
- Key popups after a prefix (Helix `auto-info`): no prefix chords exist here; the modifier layers are Survey 1 item 99.
- Status messages announced without focus (WCAG 4.1.3): Survey 4 item 161.
- Determinate and indeterminate progress (Windows): the transfer window has a percentage; a delete has none (finding 186).

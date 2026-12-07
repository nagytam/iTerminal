# Design features and review

Design and usability work for iTerminal, in one document. It has two parts that share one number space:

- **Review**: findings on the iConsole controls and the iTerminal dialogs and panels, one section per scope, every finding numbered once across the document. A finding that is fixed is removed from its section and from the table below, and its number stays retired. Earlier references (for example "R2 finding 5") map to the numbers used now in the table under "Earlier finding numbers".
- **Surveys**: how other terminal file managers, terminal applications and design guidelines handle layout, navigation, feedback, accessibility and usability, checked against iTerminal. Survey items continue after the highest finding number and are never reused.

Numbers are never reused. Each run leaves this one document in place: it adds a survey, or replaces the section of a review scope reviewed before. Every scope below was re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`, by reading the source only (no build, no tests, no run). The Settings dialog scope and Survey 3 were added on 2026-12-02 at commit 4af5bc13 on branch `docs/design-settings-dialog`, also by reading only; the older scopes were not re-read in that run, and their line numbers are those of 2026-11-30.

## Scopes

| Scope | Open findings |
| --- | --- |
| [iConsole list and text-input controls](#iconsole-list-and-text-input-controls) | 1, 2, 4 to 10 |
| [Recent UI changes: key map, grid queries, evidence notebook, tab progress, folder selector](#recent-ui-changes-key-map-grid-queries-evidence-notebook-tab-progress-folder-selector) | 12 to 14, 16 to 20, 23 to 28 |
| [Feedback controls, dialog shell, and the Git, remote, palette and file panel screens](#feedback-controls-dialog-shell-and-the-git-remote-palette-and-file-panel-screens) | 29 to 35, 37 to 43 |
| [File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe](#file-operation-dialogs-copy-and-move-delete-rename-multi-rename-conflict-prompt-secure-wipe) | 46 to 50, 53, 54 |
| [Music player: F3 music viewer, playlist and catalog panels, audio output](#music-player-f3-music-viewer-playlist-and-catalog-panels-audio-output) | 62 to 64, 71, 72 |
| [Dialog set: tables, live data and labels across the dialogs](#dialog-set-tables-live-data-and-labels-across-the-dialogs) | 68 to 70 |
| [Menus: menu bar, drop-downs, context menu and the file panel's right-click menu](#menus-menu-bar-drop-downs-context-menu-and-the-file-panels-right-click-menu) | 74 to 83, 109 |
| [F3 viewer log history](#f3-viewer-log-history) | 84, 85 |
| [List-and-form dialogs: contact manager, environment variables editor, workspace manager](#list-and-form-dialogs-contact-manager-environment-variables-editor-workspace-manager) | 86 to 98 |
| [Monitoring dialogs: Task Manager, Disk usage and Process manager](#monitoring-dialogs-task-manager-disk-usage-and-process-manager) | 110 to 120 |
| [Settings dialog: the eight pages, their text fields and their small-terminal layout](#settings-dialog-the-eight-pages-their-text-fields-and-their-small-terminal-layout) | 139 to 146 |
| [Settings theme and language pickers: the theme manager and the language dialog](#settings-theme-and-language-pickers-the-theme-manager-and-the-language-dialog) | 155 to 157 |

Totals: 100 open findings (numbers 1, 2, 4 to 10, 12 to 14, 16 to 20, 23 to 35, 37 to 43, 46 to 50, 53, 54, 62 to 64, 68 to 72, 74 to 98, 109 to 120 and 139 to 146, 155 to 157). 21 findings are fixed and removed; their numbers stay retired: 3, 11, 15, 21, 22, 36, 44, 45, 51, 52, 55 to 61, 65 to 67 and 73. Numbers 99 to 108, 121 to 138, 147 to 154 and 158 to 161 are survey items.

## Earlier finding numbers

Each finding from an earlier pass, with its number in this document. "Open (partly fixed)" means a status check found part of the finding fixed; the finding stays open.

| Earlier reference | Number now | State |
| --- | --- | --- |
| R1 finding 1 | 1 | open |
| R1 finding 2 | 2 | open |
| R1 finding 4 | 4 | open |
| R1 finding 5 | 5 | open |
| R1 finding 6 | 6 | open |
| R1 finding 7 | 7 | open (partly fixed) |
| R1 finding 8 | 8 | open (partly fixed) |
| R1 finding 9 | 9 | open |
| R1 finding 10 | 10 | open |
| R2 finding 2 | 12 | open |
| R2 finding 3 | 13 | open |
| R2 finding 4 | 14 | open |
| R2 finding 6 | 16 | open (partly fixed) |
| R2 finding 7 | 17 | open |
| R2 finding 8 | 18 | open |
| R2 finding 9 | 19 | open |
| R2 finding 10 | 20 | open (partly fixed) |
| R2 finding 13 | 23 | open |
| R2 finding 14 | 24 | open |
| R2 finding 15 | 25 | open |
| R2 finding 16 | 26 | open |
| R2 finding 17 | 27 | open |
| R2 finding 18 | 28 | open |
| R3 finding 1 | 29 | open |
| R3 finding 2 | 30 | open |
| R3 finding 3 | 31 | open |
| R3 finding 4 | 32 | open |
| R3 finding 5 | 33 | open |
| R3 finding 6 | 34 | open |
| R3 finding 7 | 35 | open |
| R3 finding 9 | 37 | open |
| R3 finding 10 | 38 | open |
| R3 finding 11 | 39 | open |
| R3 finding 12 | 40 | open |
| R3 finding 13 | 41 | open |
| R3 finding 14 | 42 | open |
| R3 finding 15 | 43 | open |
| R4 finding 3 | 46 | open |
| R4 finding 4 | 47 | open |
| R4 finding 5 | 48 | open |
| R4 finding 6 | 49 | open |
| R4 finding 7 | 50 | open |
| R4 finding 10 | 53 | open |
| R4 finding 11 | 54 | open |
| R5 finding 26 | 62 | open |
| R5 finding 27 | 63 | open |
| R5 finding 28 | 64 | open |

## iConsole list and text-input controls

Scope: the controls that show a list of rows or take a line of text, and that most dialogs are built from: `ListBox<T>`, `PopupListView`, `AutoCompletion` with `CompletionModel`, `TextBox` and `SearchBox`. They were picked as one area because every dialog that has "a list and a text input" is made of them, so a fix here reaches all of those dialogs. Dialog-level reviews (git, folder selector, file panel) are separate scopes. Reviewed on 2026-11-20 at commit 5531f167. Read: `CLAUDE.md`, `Documentation/architecture/ui-framework.md`, `key-patterns.md`, `ui-framework/input-and-navigation-controls.md`, the three research overviews (only the console one touches this scope), and the source of the five controls plus `ListBoxModel`, `CompletionModel`, `TextWidth`, `ConxelString.Reset`, `Dialog.HandleKeyEventAsync` and `Table.HandleMouseEventAsync`. Re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every finding was checked against the source and its line numbers updated; finding 3 is fixed and removed. Not done: no run-time check, no app launch, no tests run, no render dump. `tui-library-comparison.md` was not read in full; the console overview's item numbers (132 and up) and the item numbers of its "Suggested improvements" list (1 to 12, which sit in `ui-framework.md`) were used. Findings that rest on reading alone are marked **unverified**.

### Summary

- The list and text controls already follow the project's hard rules in the places the bug history points to: whole-rectangle painting, atomic list refresh in `ListBoxModel`, `EmptyText`, `IsFocused` checks, Esc handled one layer at a time. The weak spots are second-order: per-frame cost of `ListBox.Draw` and column-width handling that stops at the renderer.
- Biggest problems: the text well uses fixed `Green` on `Yellow` and `Gray` placeholder colours (finding 1), `ListBox.Draw` copies the whole list once per visible row (finding 2), and the text and popup controls count characters, not columns (finding 4).
- Wide characters are handled in `ConxelString` and the renderer, but `TextBox` and `PopupListView` still count UTF-16 chars (finding 4). The console research overview says wide-character width is "not found"; that is out of date (see Research cross-reference).
- Biggest win: `AutoCompletion`, `Popup` and `Dialog` Esc handling are well documented and consistent with `ITransientOverlayHost`.

### Findings

1. **Text well uses fixed ANSI colours, not the theme** - Severity: **Medium**. Kind: accessibility.
   - Where: [iConsole/Controls/TextBox.cs:774](../../iConsole/Controls/TextBox.cs) to `:776` (value `Color.Green` on `Color.Yellow`, read-only `Color.DarkYellow`), `:799` (placeholder and completion in `Color.Gray`).
   - Problem: every text field in every dialog is green text on a yellow well, and the placeholder and the grey completion ghost are grey on yellow. Contrast depends on the terminal's own palette, and at 16 colours green on yellow is hard to read; the same colours are used on light and dark themes, so a theme cannot fix it. Heuristic: Accessibility, Consistency (every sibling control, `ListBox` included, takes its colours from `ColorScheme`).
   - Improvement: take the well colours from `ColorScheme` (add `InputForeground`, `InputBackground`, `InputReadOnlyBackground` and use `PlaceholderForeground` or `DisabledForeground` for the ghost text), as `ListBox.GetColor` does. Keep `colorScheme.Error` for invalid. Add a `ScreenBuffer` assertion per theme that the value and placeholder colours differ from the well.
   - Effort: M. **Unverified**: the actual contrast needs a render dump (`ITERMINAL_RENDER_DUMPS=1`) on a 16-colour terminal.
   - Status: open. The grid, the query lines and the folder selector rows (finding 25) inherit the same colours.

2. **`ListBox.Draw` copies the whole list once per visible row** - Severity: **Medium**. Kind: performance.
   - Where: [iConsole/Controls/ListBox.cs:285](../../iConsole/Controls/ListBox.cs) (`ListModel.ListItems.ToList()`), `:57` (`Count` reads `ListItems`), `:328` and `:379` (`GetVisualState` reads `ListModel.ListItems[index]` for each row), [iConsole/Model/ListBoxModel.cs:46](../../iConsole/Model/ListBoxModel.cs) and [iConsole/Data/ConcurrentList.cs:43](../../iConsole/Data/ConcurrentList.cs) (`ListItems` is `AsSnapshot()`, a full copy under a lock).
   - Problem: one frame takes about `visible rows + 2` copies of the full list. With 20 000 rows and 30 visible rows that is 32 arrays of 160 KB, which are large-object-heap allocations, at up to 20 repaints a second while a dialog is open. `ui-framework.md` says the list is "copied on each draw" and to keep it to a few thousand rows, but the real cost grows with the visible height too, and `Count` and the mouse handler (`:232`) copy as well. Heuristic: Performance, Resilience to content.
   - Improvement: in `Draw`, take one snapshot and pass it to an overload `GetVisualState(index, item)`; keep the public `GetVisualState(int)` for subclasses. Add `Count` to `IListBoxModel<T>` so `ListBox.Count` and the mouse path stop copying. Assert with a model that counts `ListItems` reads that one draw reads it once.
   - Effort: S to M. **Unverified**: no timing was taken; confirm with a `RecordingStopwatchFactory` test over 20 000 items.

4. **Wide characters are column-aware in the renderer but not in the controls** - Severity: **Medium**. Kind: usability (resilience to content).
   - Where: [iConsole/Controls/TextBox.cs:735](../../iConsole/Controls/TextBox.cs) (`EditableWidth` in chars), `:786` to `:800` (`displayText.Length`, `Cut(visibleWidth)`), [iConsole/Helper/StringHelper.cs:37](../../iConsole/Helper/StringHelper.cs) (`Cut` counts chars), [iConsole/Controls/PopupListView.cs:201](../../iConsole/Controls/PopupListView.cs) (`Fit` counts chars). Console survey item 1.
   - Problem: `TextWidth` and `ConxelString` already store a CJK character as two cells, but the text box cuts the visible slice by chars. A name with CJK or emoji in a rename or path box draws wider than the well, and the cursor sits one column left of the real position for each wide character before it, so editing in the middle lands on the wrong character. A drop-down row with a wide name is cut mid-glyph or runs past the popup edge. Heuristic: Resilience to size and content.
   - Improvement: reuse `TextWidth.Fit` in `PopupListView.Fit` (one-line change, S). In `TextBox`, compute the cursor column with `TextWidth.Of(displayText[scrollX..cursor])` and the visible slice by columns; the scroll position stays in chars. Add a `ScreenBuffer` test with `"漢字abc"` in a box and in a combo list.
   - Effort: M (S for the popup list alone). **Unverified**: not run; the `TextBox.Draw` path was read, not drawn. Whether `ConxelString.Append` pads or clips the overflow was not traced.
   - Status: open. The grid is fixed (`CsvGrid` uses `TextWidth`); the folder selector rows (finding 25) still count characters.

5. **Pasting several lines from the terminal presses Enter for each line** - Severity: **Medium**. Kind: usability.
   - Where: no bracketed paste anywhere (`grep 2004` over `iConsole`, `iConsole.Inputs.Windows`, `iConsole.Inputs.Posix` finds nothing). [iConsole/Controls/TextBox.cs:396](../../iConsole/Controls/TextBox.cs) (`InsertText`) already turns line breaks into blanks. Console survey item 2.
   - Problem: Ctrl+V works (clipboard service), but a terminal paste (Ctrl+Shift+V, right-click, middle-click) arrives as keys. Newlines in the pasted text are Enter, which in a dialog is the default button. Pasting two lines of paths can confirm a dialog after the first one. Heuristic: Error prevention, Efficiency. This adds a usability case to the research item, which only lists correctness.
   - Improvement: enable `ESC[?2004h` in the input source, deliver the paste as one event, and route it to the focused control's `InsertText` (or ignore it if the control takes no text). `IInputInjector` should have a paste method so a `ConsoleAppDriver` test can cover it. The existing `TextBox.InsertText` is the sink; no new text logic is needed.
   - Effort: M. **Unverified**: confirm with `ITERMINAL_KEY_TRACE=1` while pasting two lines into a dialog box.
   - Status: open. The query boxes are also affected: their length cap is fixed (`GridQueryCompletionModel.Attach`, 8192), the paste is not.

6. **`SearchBox` advertises "Esc: Clear the search", and a `Dialog` never lets it run** - Severity: **Low**. Kind: consistency, keyboard.
   - Where: [iConsole/Controls/SearchBox.cs:74](../../iConsole/Controls/SearchBox.cs), [iConsole/Commands/ClearSearchCommand.cs:9](../../iConsole/Commands/ClearSearchCommand.cs), [iConsole/Dialogs/Dialog.cs:70](../../iConsole/Dialogs/Dialog.cs) to `:78`. The app's document manager uses a plain `TextBox` and its own hint `DialogHint.ClearSearchThenClose` ([DocumentManagerDialog.cs:682](../../iTerminal.Core/Dialogs/Documents/DocumentManagerDialog.cs)); no dialog in `iTerminal.Core` uses `SearchBox`.
   - Problem: `Dialog` takes Esc before its children, so inside a dialog `ClearSearchCommand` is never reached and the footer hint is wrong. The control is only usable outside a dialog. The "clear first, then close" behaviour the document manager wants is the documented `ITransientOverlayHost` pattern. Heuristic: Consistency, Keyboard and focus (Esc closes one layer at a time).
   - Improvement: implement `ITransientOverlayHost` on `SearchBox` (`IsOverlayOpen` = the box has text and focus, `CloseOverlay` = `Clear()`), then switch the document manager to it and drop its special hint. Make `Hint.ClearSearch` accurate in both places.
   - Effort: S.

7. **`AutoCompletion` changes the control tree from a worker thread and waits on a task during initialisation** - Severity: **Medium**. Kind: performance, threading.
   - Where: [iConsole/Controls/AutoCompletion.cs:126](../../iConsole/Controls/AutoCompletion.cs) and `:219` (`Task.Run` -> `UpdateMatches`), `:306` to `:317` (`ApplyVisibility` sets `IsVisible` and calls `ShowPopupAsync`, which attaches the popup), `:274` (`UpdateTask.Wait()` for an in-memory model, reached from `OnInitializeAsync`).
   - Problem: `CLAUDE.md` says not to mutate the control tree from a worker thread; here `IsVisible` and `AddControl` run on a pool thread, and the generation counter plus the lock, `Popup` claim and re-check (`key-patterns.md`) exist to contain the races that follows. The inline `Wait()` in `OnInitializeAsync` blocks a dialog's opening for as long as matching takes (the list is the full history when the text is empty). Heuristic: Performance, Keyboard and focus.
   - Improvement: let the worker compute and set a "visible wanted" flag with the generation; apply it in `OnIdle`, the way `ListBox` applies `HasPendingUpdate`. Run the first match in the background, not in `OnInitializeAsync`. This should let some of the generation/lock code go; keep `Hide` idempotent.
   - Effort: M. **Unverified**: the existing tests pass on this design, so a race may be rare; a stress test that types and presses Esc quickly, with `MainLoopWatchDog` events, would show it.
   - Status: partly fixed, still open. The visibility is parked for `OnIdle` (`a022af8d`, `66dc1787`), and a model that does I/O starts its first update on a background task ([AutoCompletion.cs:113](../../iConsole/Controls/AutoCompletion.cs) to `:126`). The inline `UpdateTask.Wait()` ([AutoCompletion.cs:274](../../iConsole/Controls/AutoCompletion.cs), called from `OnInitializeAsync`) remains for in-memory models; the status check rates that remaining part Low.

8. **`ListBox` type-ahead is on in one dialog out of about thirty-four users** - Severity: **Low**. Kind: usability (efficiency).
   - Where: [iConsole/Controls/ListBox.cs:130](../../iConsole/Controls/ListBox.cs) (`EnableTypeAhead`, off by default), [iTerminal.Core/Dialogs/ThemeManagerDialog.cs:48](../../iTerminal.Core/Dialogs/ThemeManagerDialog.cs) (the only user). 34 files in `iConsole` and `iTerminal.Core` mention `ListBox<`.
   - Problem: the default is off because dialogs share letters with hot keys, which is right, but then a long list of branches, packages, recent folders or encodings has no jump-by-letter at all, while the file panel does. Heuristic: Efficiency, Consistency with the file panel and `ComboBox` (which has type-ahead with the list closed).
   - Improvement: review the long lists (git branches and stashes, package manager, encoding choice, favourites) and set `EnableTypeAhead = true` on those where the dialog has no letter hot keys; the hint row already lists "Letters". One `/incremental-improvement` per dialog family.
   - Effort: S per dialog. **Unverified**: which dialogs have letter hot keys was not checked.
   - Status: partly fixed, still open. `EnableTypeAhead` is on for the folder selector's Drives, Recent and Places pages (`FolderSelectorDrivesTabPage.cs:69`, `FolderSelectorHistoryTabPage.cs:45`, `FolderSelectorSpecialFolderTabPage.cs:76`). Favourites, the Git client and the package lists are still off.

9. **`ListBox` acts on a single click and on a right-click; `Table` needs a second click** - Severity: **Low**. Kind: consistency.
   - Where: [iConsole/Controls/ListBox.cs:246](../../iConsole/Controls/ListBox.cs) to `:262` (any left or right click runs `SelectListItemCommand`), [iConsole/Controls/Table.cs:208](../../iConsole/Controls/Table.cs) to `:214` (second click on the cursor row activates). `input-and-navigation-controls.md` says the table behaves "the same as `ListBox`"; it does not.
   - Problem: a click on a list row selects it (as Enter does) at once, and a right-click does too, where `Control.ContextMenu` opens a menu on right-click. A stray click on a row that has a default action runs it. Heuristic: Consistency, Error prevention.
   - Improvement: make a first click move the cursor only and a second click on the cursor row raise the command, as `Table` and `VirtualRowsControl` do; leave right-click to `ContextMenu`. Keep a switch (`ActivateOnClick`) for the lists that rely on the old behaviour; correct the documentation line.
   - Effort: S. **Unverified**: dialogs that depend on single-click selection were not searched.

10. **`PopupListView` builds a new `ConxelString` for every row on every draw** - Severity: **Low**. Kind: performance.
    - Where: [iConsole/Controls/PopupListView.cs:156](../../iConsole/Controls/PopupListView.cs); `ListBox` avoids this with `_rowScratch` ([ListBox.cs:45](../../iConsole/Controls/ListBox.cs)).
    - Problem: a combo-box drop-down allocates a list of cells per row per repaint while open. It is small (six rows by default) and below the 200 ms budget by a wide margin, so this is polish only. Heuristic: Performance.
    - Improvement: keep one scratch `ConxelString` and `Reset` it, as `ListBox.Draw` does; do it together with finding 4.
    - Effort: S.

### What works well

- Every row of a `ListBox` is painted every frame, including the blank ones below the items, and `EmptyText` is wrapped with its indent so the end of the message is not cut ([ListBox.cs:287](../../iConsole/Controls/ListBox.cs), `:343`).
- `ListBox.GetColor` shows the cursor row in the "focused" highlight only while the list has focus, so with several lists in a dialog the active one can be seen without colour alone being needed for state (`:395`).
- `ListBoxModel.Update` and `CompletionModel.UpdateMatchingValues` swap the rows in one `ReplaceAll`, and `UpdateListItems` is guarded by a lock and a pending flag ([ListBoxModel.cs:76](../../iConsole/Model/ListBoxModel.cs)).
- `ListBox.GetKeyHints` is localised in all six `.resx` files (`Hint.MoveCursor`, `Hint.JumpToLetter`, `Hint.MarkItemUnderCursor`, `Hint.ClearSearch` checked) and hides itself when the list is empty or disabled.
- `AutoCompletion` follows the documented rules: it needs the owner to have focus, it implements `ITransientOverlayHost`, `Hide` closes the popup unconditionally, and a generation counter beats an update already in flight.
- `SearchBox` only consumes Enter while someone listens, so a dialog's default button still gets it ([SearchBox.cs:92](../../iConsole/Controls/SearchBox.cs)).
- `TextBox` has a text clipboard, selection, a placeholder and `MaxLength`; the dialogs that need long inputs raise `MaxLength` themselves (`FolderSelectorPathTabPage.cs:70`).
- `TextWidth.Of` and `Fit` have an ASCII fast path with no allocation ([TextWidth.cs:76](../../iConsole/Display/TextWidth.cs)).

### Research cross-reference

- **Console survey item 1 (wide-character width):** the console overview says "no width handling was found". That is out of date: `iConsole/Display/TextWidth.cs` exists and `ConxelString`, `BufferLayer`, `AnsiRenderer` and the console drivers use it. The remaining gap is in the controls (finding 4), and `TextWidth` covers only the East Asian Wide and common emoji ranges, not the full Unicode table, by its own comment. The research document was not edited; whoever owns it should reconcile it.
- **Console survey item 2 (bracketed paste):** confirmed not built; ranked higher on usability grounds because a pasted newline acts as Enter in a dialog (finding 5).
- **Item 141 (undo in `TextBox`):** confirmed, `TextBox.cs` has no undo. Not a finding here; it ranks below findings 1 to 5, since a rename box is short. It needs no layout decision.
- **Item 132 (reorderable list):** needs a layout decision first (a move key and a visible grab state in `ListBox`'s row colours); it is not touched by the findings above, but finding 2 (one snapshot per draw) should land before a mutable list is added.
- **Item 12 (trace scopes) and `MainLoopWatchDog`:** the proof for findings 2 and 7 should use these, not wall-clock tests.
- **AI and security overviews:** no item in them needs a layout change in these five controls.

### Suggested order

1. Quick wins: finding 10 together with the popup part of finding 4 (S), finding 6 (S).
2. Medium severity that touches every dialog: finding 1 (theme colours), then finding 2 (one snapshot per draw), then finding 5 (bracketed paste).
3. Then finding 4 for `TextBox`, finding 7, and the polish items 9 and 8.

Nothing in this review is High: no finding loses data or breaks the 200 ms budget in a way that was shown; findings 2 and 7 could, at scale, and should be measured first.

## Recent UI changes: key map, grid queries, evidence notebook, tab progress, folder selector

Scope: the UI-facing features that landed on `main` after the first design review, taken as one area because each of them adds a new way to reach or change something the user already does with the keyboard. They are: the user key map `keymap.json` (#673), the shared grid query language and AI draft in the CSV, Parquet, HDF5 and SQLite viewers (#675), the evidence notebook panel (#674), tab progress with OSC 9;4 (#684), and the folder selector changes (#668, #672, #677, #679, #681, #682, #683). Reviewed on 2026-11-20 at commit 28715f26 on branch `feature/pdf-signature-verification` (one commit ahead of `main` at `fcc5640e`; the extra commit is the PDF signature viewer and is out of scope). The working tree held uncommitted edits to `AutoCompletion.cs`, three folder selector tab pages and their tests, which were noted where they touch a finding. Read: `CLAUDE.md`, `ui-framework.md`, `key-patterns.md` (including the key map section), `panels-and-drives.md` (evidence section), `dialogs.md` (grid query section), the three research overviews, `tui-library-comparison.md` (items 1, 25, 112 and 129 only), the diffs of the commits above, and the source of `KeyMapFile`, `KeyMapStartupHostedService`, `KeyMap`, `KeyBindingRules`, `HotKeys`, `HelpDialog`, `EvidenceCommands`, `ContentModelEvidenceNotebook`, the four viewers, `GridQuery*`, `GridArray`, `CsvGrid`, `TerminalProgress*`, `TaskbarProgress*`, `SplashDialog` and the folder selector tab pages. Re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every open finding was checked against the source and its line numbers updated; findings 11, 15, 21 and 22 were already fixed and are removed. Not done: no app launch, no tests run, no render dump, no key trace. Findings that rest on reading alone are marked **unverified**.

### Summary

- The biggest open problem is the key map's edges: footer buttons and the F1 start list keep the compiled-in key text after a remap, a binding onto another command's default key is accepted silently, and the reason a binding was refused is only in the log (findings 12 to 14).
- The shared query line is a good, honest design (queries run in the background, a draft never runs without Enter). The 256-character limit is fixed; the query language is still hard to learn from inside the dialog (finding 16).
- The evidence notebook adds files and voice recordings with little feedback while work runs, and it is reachable only by two chords and the palette (findings 17 to 19).
- Wins: OSC 9;4 is small, off by default outside Windows Terminal, and survives terminal hand-over; the folder selector's new empty states and the y/n question on Favourites follow the project rules.

### Findings

12. **After a remap, the footer buttons and the F1 start list still show the old key** - Severity: **Medium**. Kind: consistency.
    - Where: [iTerminal.Core/Controls/StatusBar/HotKeys.cs:209](../../iTerminal.Core/Controls/StatusBar/HotKeys.cs) (the title is a literal, `"F5-Copy"`; `LocalizeButtons` at `:495` only swaps the label after the last dash), `:558` (the layer a button shows on is now chosen from `ActiveKey`), [iConsole/Dialogs/HelpDialog.cs:134](../../iConsole/Dialogs/HelpDialog.cs) to `:140` (F1, Shift+F1, Tab, Enter, Esc are typed text). The commit message says the footer reads `ActiveKey`; only the choice of layer does.
    - Problem: `CopyCommand` mapped to `Ctrl+F5` appears on the Ctrl layer of the footer as `F5-Copy`, so the footer names a key that now does nothing. A command mapped to `none` disappears from the footer, which is right. The F1 start list states keys that may have been moved. Heuristic: Consistency, Feedback.
    - Improvement: build the footer title from `ActiveKey` (`Command.FormatKey` plus the localised label) when the button is laid out, keeping the literal as the fallback; build the F1 start lines from the commands' `KeyDisplayText` for F1 and Shift+F1. Add a `ScreenBuffer` test next to `iTerminal.Test/KeyMapTest.cs` that reads the footer after a remap.
    - Effort: M. **Unverified**: no render was taken; the title literal and the layer test were read.

13. **A binding onto another command's default key is accepted without a word** - Severity: **Medium**. Kind: usability (error prevention).
    - Where: [iTerminal.Core/Services/KeyBindings/KeyMapFile.cs:105](../../iTerminal.Core/Services/KeyBindings/KeyMapFile.cs) to `:113` (only the file's own keys are checked), `key-patterns.md` ("Known limitation", line 119). Tui comparison item 25 asks for "a keymap file with a conflict report".
    - Problem: `"CopyCommand": "F8"` is accepted, and Delete then competes with Copy for F8; the router picks one and the other becomes unreachable, with no message at start-up or later. This is the same failure as the Ctrl+Shift+X clash fixed in #695, created on purpose by the user. Heuristic: Error prevention and recovery.
    - Improvement: after the first layout, walk the tree with the logic of `CommandCatalog.Walk` (it already tracks `keysTaken` per control) and report each `ActiveKey` shared by two commands that can run in the same control chain, through the same notification the start-up service uses. No registry of defaults is needed if the check runs on the built tree.
    - Effort: M.

14. **Writing `keymap.json` needs C# type names the app never shows, and the reasons for a refusal are only in the log** - Severity: **Medium**. Kind: usability (discoverability, error recovery).
    - Where: [KeyMapFile.cs:72](../../iTerminal.Core/Services/KeyBindings/KeyMapFile.cs) (a command is named by its type name), [KeyMapStartupHostedService.cs:65](../../iTerminal.Core/Services/KeyBindings/KeyMapStartupHostedService.cs) to `:71` (`KeyBindingProblem.Reason` goes to `_logger.Warning`; the toast carries only the names and "The log says why"). The help and palette screens list titles and keys, not type names. No menu entry or palette command opens or creates the file.
    - Problem: a user who wants F5 on another key must find `CopyCommand` in the source tree, guess the file's folder, restart to try it, and read the log (whose location is not stated in the toast) to learn why Ctrl+M was refused. Heuristic: Discoverability, Error recovery ("errors say what to do next").
    - Improvement: add a palette command "Write key map template" that writes `keymap.json` with every current binding (use `CommandCatalog.Collect` for command, `FullName`, `ActiveKey`), and put the first refusal's reason in the toast text (the strings already exist in `KeyBindingRules`; localise them with `UiText.Get`). Name the log folder in the toast.
    - Effort: M.

16. **The query language cannot be learned from inside the viewers** - Severity: **Medium**. Kind: usability (discoverability, efficiency).
    - Where: [CsvViewerDialog.cs:80](../../iConsole/Dialogs/CsvViewerDialog.cs) (placeholder) and `:161` (the box is filled with `SELECT * FROM file` at once, so the placeholder is never seen), [ParquetViewerDialog.cs:408](../../iConsole/Dialogs/ParquetViewerDialog.cs) and [HdfViewerDialog.cs:718](../../iConsole/Dialogs/HdfViewerDialog.cs) (`GetKeyHints` lists Enter and `?`, not the operators), [GridQuery.cs:13](../../iConsole/Tabular/GridQuery.cs) (the only place `LIKE`, `CONTAINS`, `IS EMPTY`, quoting rules and "no parentheses" are written down), [CompletionModel.cs:21](../../iConsole/Model/CompletionModel.cs). Tui comparison item 112 (fuzzy and highlighted completion) is related.
    - Problem: the CSV and SQLite boxes open with text, so the example query is hidden; Parquet and HDF5 open empty and show one. Nobody is told that text goes in single quotes, that a name with spaces needs double quotes or brackets, or that there are no parentheses, until a parse error says so. The column names are known to the dialog but are not offered while typing. Heuristic: Discoverability, Consistency (CSV and Parquet differ), Efficiency.
    - Improvement: add one shared `GetKeyHints` block in a small helper (`GridQueryHints`) used by all four viewers: operators, quoting, `?` and the `FROM cells` / `AT` clauses where they apply. Make the first run show the example in the status line instead of the placeholder. Then add a token-aware `ICompletionModel` (column names and keywords for the word before the cursor) to `WithAutoCompletion`; `AutoCompletion` currently replaces the whole line, so it needs a "replace the last word" option first.
    - Effort: S for the hints, M for completion.
    - Status: partly fixed, still open. `GridQueryCompletionModel.Hints()` supplies an operator hint and a Tab hint to the viewers' F1 help, and Tab now completes a column name or keyword. The CSV and SQLite boxes still open filled with `SELECT * FROM file`, so the placeholder example is still not seen, and quoting rules are not in the hints (**unverified**: the hint text at `GridQueryCompletionModel.cs:79` was read).

17. **"Add evidence" copies and hashes whole files with no progress and no way to stop** - Severity: **Medium**. Kind: usability (feedback), performance.
    - Where: [EvidenceCommands.cs:303](../../iTerminal.Core/Commands/Evidence/EvidenceCommands.cs) to `:352` (a bare `Task.Run`, one toast when all files are done), `panels-and-drives.md` ("A file is read once... hashed as written"). OSC 9;4 and the taskbar read only `TaskManager` tasks (`TaskbarProgressCalculator`).
    - Problem: video or disk-image evidence can take minutes. The panel stays unchanged, the tab shows no progress, nothing says which file is being read, Esc does nothing, and a second Ctrl+Shift+X can start a second copy at the same time. Heuristic: Feedback and visibility of status, Efficiency, Keyboard (cancel).
    - Improvement: run the copy as a `BackgroundTask` through `TaskManager` (as `CopyDialogCommand` does), report bytes read as progress and honour a cancellation token in `AddFileAsync`. The tab indicator from #684 then works for free.
    - Effort: M.

18. **Voice recording: the prompt does not move, and the 60 second limit is silent** - Severity: **Medium**. Kind: usability (feedback).
    - Where: [EvidenceCommands.cs:471](../../iTerminal.Core/Commands/Evidence/EvidenceCommands.cs) to `:482` (static text "Recording since HH:mm:ss"), [iConsole.Media.Speech/PcmBuffer.cs:13](../../iConsole.Media.Speech/PcmBuffer.cs) (bytes past `Pcm.MaxBytes` are dropped), [Pcm.cs:10](../../iConsole.Media.Speech/Pcm.cs) (`MaxSeconds = 60`).
    - Problem: the microphone is live behind a text prompt that shows a start time, not an elapsed time or a level. After 60 seconds the buffer stops growing, but the prompt still says "recording", so a speaker keeps talking into nothing. Heuristic: Feedback and visibility of status, Error prevention.
    - Improvement: show elapsed seconds and "of 60" in the prompt text (the voice input in the AI bar already shows a live state; reuse its label), and end the prompt with a message when the cap is reached.
    - Effort: S to M. **Unverified**: how often the prompt text is redrawn was not traced.

19. **The evidence notebook is reachable only by two chords and the palette; Ctrl+Shift+Q may be a terminal host's close key** - Severity: **Medium**. Kind: usability (discoverability).
    - Where: [EvidenceCommands.cs:112](../../iTerminal.Core/Commands/Evidence/EvidenceCommands.cs), `panels-and-drives.md` ("Not yet done: a Places entry and menu items"; Verify is "palette only"), [ToolsMenuItem.cs:84](../../iTerminal.Core/Controls/MenuBar/ToolsMenuItem.cs) to `:166` (the submenu groups, for comparison).
    - Problem: the feature has no menu entry or Places row, so a new user does not find it. The panel itself shows only the cursor row's origin in the footer. Ctrl+Shift+Q is, in some Linux terminal emulators, the default "close window" key (**unverified**: external; confirm in GNOME Terminal and Konsole), and `key-patterns.md` already asks for chords the host leaves alone.
    - Improvement: add Tools menu entries for Open, Add and Verify (`MenuShortcutTest` then checks the labels against the keys), and a Places row for `evidence://`. Check the chord with a host that reserves it; pick another if it does.
    - Effort: S for menu entries.

20. **CSV and Parquet queries copy every cell through the array layer, and cannot be cancelled** - Severity: **Medium**. Kind: performance.
    - Where: [GridQueryRun.cs:47](../../iConsole/Tabular/GridQueryRun.cs) (the comment says the source "must be in memory": a read is not cancellable), [GridArray.cs:295](../../iConsole/Tabular/GridArray.cs) to `:339` (`QueryRowsAsync` builds a flat cell list per block, then a new `string[]` per row, then filters), `:526` to `:540` (`InMemoryGridArray.ReadBlockAsync` adds each cell to a `List<string>` with no capacity), [CsvViewerDialog.cs:225](../../iConsole/Dialogs/CsvViewerDialog.cs) (`StartQuery`), [CsvDocument.cs:17](../../iConsole/Csv/CsvDocument.cs) (500 000 rows).
    - Problem: before #675 the CSV query filtered the existing rows; now each Enter on a 500 000-row, 20-column file builds roughly ten million cell references and 500 000 new row arrays before filtering, and a second Enter starts another full pass while the first still runs. It is off the key handler, so it stays inside the 200 ms budget, but memory and CPU rise with every press and the older pass cannot be stopped. Heuristic: Performance, Efficiency.
    - Improvement: for `InMemoryGridArray`, let `GridArrayView.QueryAsync` take the rows directly (the old `GridQuery.Run(headers, rows, text)` path still exists in `GridQueryRun.Start`), or pass a token from the dialog (`Close`, new query) and check it per block. At least size the list in `ReadBlockAsync`.
    - Effort: S to M. **Unverified**: no timing; confirm with a `RecordingStopwatchFactory` test over 500 000 rows.
    - Status: partly fixed, still open. `GridQueryRun.RunOverAsync` takes a `CancellationToken` ([GridQueryRun.cs:57](../../iConsole/Tabular/GridQueryRun.cs)), and the CSV dialog cancels the previous query on a new Enter and on an encoding switch, so an older pass no longer keeps running. The per-cell copy is still there: `InMemoryGridArray.ReadBlockAsync` still builds an unsized `List<string>` ([GridArray.cs:528](../../iConsole/Tabular/GridArray.cs)), so the cost part stays open.

23. **The CSV file is decoded inside `OnInitializeAsync`, before the background parse** - Severity: **Low**. Kind: performance.
    - Where: [CsvViewerDialog.cs:133](../../iConsole/Dialogs/CsvViewerDialog.cs) to `:149` (`ReadFileAsync`, then `TextEncodings.Decode(content, ...)` outside `Task.Run`; the dialog keeps `_bytes`, the string and the rows).
    - Problem: for a file near the 500 000-row cap the decode allocates a string of twice the file size on the calling thread, and three copies stay in memory. Not changed by #675, but the dialog is now the entry to four more features. Heuristic: Performance (content load under 3 000 ms).
    - Improvement: move `Decode` into the `Task.Run` that parses, and keep only the bytes (the string is rebuilt for F8 anyway).
    - Effort: S. **Unverified**: which thread `OnInitializeAsync` runs on, and the timing, were not checked.

24. **AI messages are English literals and name a config key** - Severity: **Low**. Kind: localization, usability.
    - Where: [iTerminal.Core/AI/GridQueryAssistant.cs:17](../../iTerminal.Core/AI/GridQueryAssistant.cs) (`"AI is off (AI:Provider)"`), [iConsole/Tabular/GridSchema.cs:36](../../iConsole/Tabular/GridSchema.cs) (`"AI is not set up"`). The other `Grid.Ai.*` messages use `UiText.Get`.
    - Problem: in German or Hungarian the status line mixes languages, and "AI:Provider" tells the user a setting name without saying where to change it. "Asking the AI model…" has no cancel other than closing the dialog. Heuristic: Consistency, Error recovery.
    - Improvement: move both strings to `UiText.Get` in all six `.resx` files, and say "turn it on in Settings" with the page name used by the settings dialog.
    - Effort: S.

25. **Folder selector rows are shortened by characters, once, at the width known when the row was built** - Severity: **Low**. Kind: usability (resilience to size).
    - Where: [FolderSelectorHistoryTabPage.cs:70](../../iTerminal.Core/Dialogs/FolderSelectorHistoryTabPage.cs), [FolderSelectorSpecialFolderTabPage.cs:188](../../iTerminal.Core/Dialogs/FolderSelectorSpecialFolderTabPage.cs), [FolderSelectorFavouritesTabPage.cs:264](../../iTerminal.Core/Dialogs/FolderSelectorFavouritesTabPage.cs), [StringHelper.cs:176](../../iConsole/Helper/StringHelper.cs) (`Shrink` keeps the first and last chars and drops the middle).
    - Problem: the new "Name  Path" label (#679, #681) is good, but `Shrink` runs inside `TransformItem` with `_listBox.ViewSize.Width` at that moment, so a terminal resize leaves old cuts, and a CJK folder name is counted as one cell per glyph. Heuristic: Resilience to size and content.
    - Improvement: shorten at draw time (a `ListBox` that takes a `Func<T, int, string>`), or rebuild the rows from `OnInitializeLayout` when the width changes; use `TextWidth.Fit`.
    - Effort: S to M. **Unverified**: a resize was not simulated.

26. **The Drives page changes its empty text without asking for a repaint** - Severity: **Low**. Kind: usability (feedback).
    - Where: [FolderSelectorDrivesTabPage.cs:91](../../iTerminal.Core/Dialogs/FolderSelectorDrivesTabPage.cs) to `:95` (`OnIdle` sets `EmptyText` every pass), [ListBox.cs:70](../../iConsole/Controls/ListBox.cs) (a plain auto-property, no `StateHasChanged`).
    - Problem: when the first drive pass ends with no drives, the page can keep saying "Reading the drives…" until something else repaints it. With drives present the list fills and repaints, so this shows only on a machine with none. Heuristic: Feedback.
    - Improvement: call `StateHasChanged()` in `OnIdle` only when the chosen text changes.
    - Effort: S. **Unverified**.

27. **Two small wording and layout inconsistencies on the folder selector** - Severity: **Low**. Kind: consistency.
    - Where: [FolderSelectorFolderTreeTabPage.cs:44](../../iTerminal.Core/Dialogs/FolderSelectorFolderTreeTabPage.cs) (`Indexing... {0} folders so far`, three dots) against `FolderSelector.Drives.Reading` (`…`, one glyph; about 124 strings use `…` and 27 use `...`), [FolderSelectorPathTabPage.cs:213](../../iTerminal.Core/Dialogs/FolderSelectorPathTabPage.cs) to `:217` (when the schemes hint does not fit, the last visible row is replaced by `...`, so a whole row of schemes disappears).
    - Problem: mixed ellipsis styles, and a hint that hides schemes rather than the tail of the last row. Heuristic: Consistency, Accessibility (a basic terminal may lack `…`).
    - Improvement: choose one ellipsis for new strings; end the last visible scheme row with `…` after its words, not instead of them.
    - Effort: S.

28. **Tab progress is invisible to anyone who does not know the environment variable** - Severity: **Low**. Kind: usability (discoverability).
    - Where: [iConsole/Services/TerminalProgress.cs:52](../../iConsole/Services/TerminalProgress.cs) to `:56` (`WT_SESSION` or `ITERMINAL_PROGRESS=on`), [TerminalProtocols.cs:28](../../iConsole/Services/TerminalProtocols.cs) (shown on the splash for three seconds).
    - Problem: users of WezTerm, Ghostty or ConEmu that take OSC 9;4 get nothing unless they know the variable, and the only place the state is shown is the splash. Heuristic: Discoverability.
    - Improvement: add a `Progress.Mode` setting (auto, on, off) read by `TerminalProgressSequences.SupportsProgress` through `ISettingsService`, and show the line in System Information. Keep the environment variable as the override.
    - Effort: S. **Unverified**: which terminals take the sequence is from the survey, not tested.

### What works well

- The grid query runs on a background task and only the newest result lands on the idle pass ([CsvViewerDialog.cs:240](../../iConsole/Dialogs/CsvViewerDialog.cs), [GridQueryRun.cs](../../iConsole/Tabular/GridQueryRun.cs)); a refused query keeps the old rows and says why on the status line. The status line states "x of y rows" and says when a cap cut the result.
- The AI draft is checked against the real column names before it is shown, it lands in the query line, and it runs only on Enter; no cell value is sent (`GridQueryAssistant.UserMessage`).
- `KeyBindingRules` refuses exactly the chords `CLAUDE.md` forbids (Alt+printable, Ctrl+Alt, Ctrl+M, Esc, Tab), `Parse` skips a bad binding and applies the rest, and the map is an immutable snapshot swapped once, so key handling stays cheap ([KeyMap.cs](../../iConsole/Commands/KeyMap.cs)).
- `TerminalProgressService` writes nothing where the terminal does not take the sequence, remembers the last state across `ConsoleOwnership` hand-over, and `TaskbarProgressJob` clears it on stop.
- The Favourites page asks before removing, defaults to "no", and drops the question on Esc as the first of two presses through `ITransientOverlayHost` ([FolderSelectorFavouritesTabPage.cs:123](../../iTerminal.Core/Dialogs/FolderSelectorFavouritesTabPage.cs)); the delete runs only if the cursor still rests on the favourite the question named.
- The Drives page now tells "still reading" from "none", and the folder tree says "Indexing... N folders so far" while the walk has folders queued.
- `FolderListCodec` keeps a folder name with `;` whole and reads old values unchanged.
- The evidence drive is read-only and its writes throw, every outcome of an add is a toast with a severity, and the commands guard against a second prompt (`_asking`).
- All new strings checked have keys in the six resource files (`KeyMap.*`, `Evidence.*`, `Grid.*`, `FolderSelector.Favourites.*`).

### Research cross-reference

- **Tui comparison item 25 (pluggable key bindings):** now built (`KeyMap`, `KeyMapFile`), but the document and `ui-framework.md` item 5 still say `Command.Key` is fixed. The "conflict report" half is not built (finding 13). `mc-parity.md` item 11 asks for presets; a template writer (finding 14) is the first step. The research document was not edited; whoever owns it should reconcile it.
- **Tui comparison item 129 (OSC 9;4):** says "not found"; it is built (`TerminalProgressService`). Finding 17 adds the usability angle that long file copies must be `TaskManager` tasks to use it.
- **Console survey item 2 (bracketed paste):** raised in priority by finding 5 (a multi-line paste presses Enter); the query length cap is now 8192, so a pasted query is no longer cut at 256 characters.
- **Tui comparison item 112 (fuzzy and highlighted completion) and the `CompletionModel` limits:** finding 16 needs a token-aware completion model first; `CompletionModel` matches the whole line.
- **Console overview item 137 (export of table data):** `dialogs.md` lists "saving a result" as not built for the grid viewers; the query line is now the place that gains most from it. Needs a key decision (which dialog key) before building.
- **Console overview item 140 (data profile of a table):** not built; the shared `GridArrayView` would be the natural source. No layout decision is needed until grouping exists in the language.
- **Console survey item 1 (wide characters):** finding 25 extends finding 4 to the selector rows (the grid is fixed, the selector rows are open).
- **Security overview, RFC 3161 timestamp for evidence:** needs a layout decision first (where a time-stamp token and its check result appear on an evidence row); the footer line is already long (see finding 19 and `ContentModelEvidenceNotebook.GetFooter`).
- **AI overview, prior record S (natural-language query):** partly built through `GridQueryAssistant`; structured output (item 1 there) would remove the text cleaning in `GridQueryDrafter.Clean`.

### Suggested order

1. Quick wins: finding 24 (S, AI message strings), finding 16 hints (S), finding 19 menu entries (S).
2. Medium: findings 12, 13 and 14 as one key-map follow-up (footer labels, conflict check, template and reasons), then 17 (evidence progress through `TaskManager`), 20 (finish the query cost part), 18 (voice prompt), 16 (completion).
3. Low: 23, 25, 26, 27, 28.

## Feedback controls, dialog shell, and the Git, remote, palette and file panel screens

Scope: the controls that report or confirm something (`Toast`, `ToastHost`, `ProgressWindow`, `Button`, `CheckBox`, `Table<T>`, the `Dialog` shell), and four heavily used iTerminal screens (the Git client, the remote connection manager, the command palette with the language dialog, and the file panel's footer and marks). It also covers the UI-facing commits after the second pass: folder completion from disk (#697, `DirectoryCompletionModel`) and the query viewer fixes (#696). Reviewed on 2026-11-20 at commit 74a41e86 on branch `feat/directory-completion`. `main` had moved on to `df3d2ad1` (#697, the same work as the two branch commits plus #696); the working tree's edits to the query viewers match #696 and were read as shipped code. Read: `CLAUDE.md`, `key-patterns.md`, `ui-framework/notifications.md`, `ui-framework/input-and-navigation-controls.md`, the first two reviews in full, the commit stats of every commit since `fcc5640e` (`a022af8d`, `6e8fc104`, `66dc1787`, `53321020`, `df3d2ad1`, `dc157228`, `74a41e86`), the console, AI and security research overviews (tables and suggested orders; `tui-library-comparison.md` by grep for the items cited below), and the source of `Dialog`, `Toast`, `ToastHost`, `NotificationService`, `Table`, `Button`, `CheckBox`, `ColorScheme`, `ProgressWindow`, `GitClientDialog` (the key handling, the actions and `RunAction`), `RemoteConnectionManagerDialog` (keys, edit form, drawing), `CommandPaletteDialog`, `CommandCatalog`, `LanguageDialog`, `SettingsDialog`, `ContentBrowser.Draw`, the marks and footer code of `ContentModelBase`, `DirectoryCompletionModel` and `AutoCompleteCommand`. Re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every open finding was checked against the source and its line numbers updated; finding 36 was already fixed and is removed. Not done: no app launch, no tests run, no render dump, no key trace, no timing. Everything that rests on reading alone is marked **unverified**.

### Summary

- Biggest problems are about what happens when something goes wrong or is pressed by mistake. Esc on the progress window cancels a running copy, move or delete with no question (finding 29). A failed operation's toast can be neither read in full nor dismissed from the keyboard, and the notification history that exists has no screen (finding 30). In the Git client, Caps Lock turns pull into push and stage into stash, and push and abort-merge never ask (finding 31).
- The file panel does a full scan of the listing in every `Draw` as soon as one entry is marked (finding 33), and the mark itself is shown by colour only (finding 34).
- The remote connection manager's hint says D and Delete confirm a delete; the code asks again instead (finding 35).
- Wins: the new `DirectoryCompletionModel` is a model of how to do background I/O in a text box (generation order, cache, timeout, `ReplaceAll`); the progress window, palette and Git client all keep their list areas fully painted and say why a list is empty; destructive Git keys that exist ask first.
- Earlier findings: finding 20 is only partly fixed (cancellation works; the per-cell copy is still there) and stays open.

### Findings

29. **Esc on the progress window cancels the running operation without asking, and the keyboard has no key that only dismisses it** - Severity: **Medium**. Kind: usability (error prevention, keyboard).
    - Where: [iTerminal.Core/Controls/PopUpWindows/ProgressWindow.cs:30](../../iTerminal.Core/Controls/PopUpWindows/ProgressWindow.cs) to `:46` (`CancelOrCloseCommand`, `Key` = Esc at `:36`, calls `CancellationTokenSource.Cancel()` while `Started`), `:89` to `:92` (the `[X]` action button is the "dismiss and let it run" path), [iConsole/Commands/CloseParentCommand.cs:7](../../iConsole/Commands/CloseParentCommand.cs) (the `[X]` command is bound to Enter). `key-patterns.md` ("The copy/move/delete dialogs close on Enter") says the operation is "not awaited, and the panel is usable while it runs"; `notifications.md` speaks of a user who "closed it to get on with something else".
    - Problem: the window is modal. Esc is the key every other dialog uses for "close this", and here it stops a move or delete part way, leaving files split between source and target. The documented way to get on with other work is the `[X]` button, which is a mouse target; whether Enter reaches `CloseParentCommand` while the Cancel button holds focus was not traced. The window's footer lists no keys, so nothing says which of the two Esc and Enter does. Heuristic: Error prevention, Consistency (Esc closes one layer in `Dialog`), Keyboard and focus.
    - Improvement: keep Esc as "dismiss, task keeps running" (what `Dialog` users expect) and make Cancel a button, a hot key (`HotKeyChar = 'c'` already exists on it) or an Esc-then-y/n question on the button row, in the project's footer style. Show `Esc: run in background  C: cancel` in the window. The task manager already lists a dismissed task. Add a `ConsoleAppDriver` test that Esc on a long copy leaves the task running.
    - Effort: S to M. **Unverified**: the Enter path and the effect of a cancelled move on the source were read, not run.
    - Status: open (spot-checked at 3ba7401f).

30. **A failure toast is cut at three lines, lasts ten seconds, cannot be dismissed from the keyboard, and the history that keeps it has no screen** - Severity: **Medium**. Kind: usability (feedback, error recovery).
    - Where: [iConsole/Controls/Toast.cs:20](../../iConsole/Controls/Toast.cs) and `:71` to `:75` (`MaxMessageLines` = 3, the rest becomes `…`), `:132` to `:147` (only a click dismisses), [ToastHost.cs:180](../../iConsole/Controls/ToastHost.cs), [iConsole/Services/NotificationService.cs:37](../../iConsole/Services/NotificationService.cs) (`History`, capped at 100) and `:137` (`DismissAll`); a search of `iConsole`, `iTerminal.Core` and `iTerminal` finds no reader of `History` and no caller of `DismissAll` outside tests. `notifications.md`: "It never takes focus or a key"; errors stay 10 s. Console survey item 108 (toast actions) is the related research.
    - Problem: the finished-operation toast is "the only place" a failed copy that the user closed the window on is reported (`TaskNotificationHelper`). A long error such as a path plus an exception text is cut mid-sentence, disappears in ten seconds, and the user who was looking at the other panel cannot call it back. A keyboard-only user cannot clear a stack of four toasts that covers the top-right of the panel. Heuristic: Feedback and visibility, Error recovery, Keyboard.
    - Improvement: add a "Notifications" list (palette command and Tools menu entry) that shows `INotificationService.History` in a `ListBox` with the full text, severity mark and time, plus a "Dismiss all toasts" command calling `DismissAll`. Reuse the severity marks from `Toast.SeverityMark`. Keep the toast itself non-modal.
    - Effort: M.
    - Status: open (spot-checked at 3ba7401f: `History` still has no reader outside the service and tests).

31. **In the Git client Caps Lock turns pull into push, stage into stash and commit into amend; push and abort-merge never ask** - Severity: **Medium**. Kind: usability (error prevention).
    - Where: [iTerminal.Core/Dialogs/Git/GitClientDialog.cs:1056](../../iTerminal.Core/Dialogs/Git/GitClientDialog.cs) to `:1085` (`switch (keyEvent.KeyChar)` is case-sensitive: `'p'` pull, `'P'` push, `'S'` stash, `'C'` amend, `'A'` abort merge), `:901` (`Push`), `:891` (`AbortMerge`), against `:887` (`BeginDeleteBranch` asks y/n) and `:1251` (commit shows a prompt first).
    - Problem: the dialog tells letters apart only by `KeyChar` case. With Caps Lock on, `p` arrives as `P` and publishes the branch to the remote with no question; `a` during a merge becomes `A` and drops the merge state. Shift+D already asks, so the dialog's own rule ("destructive keys ask first") is applied to some capital letters and not the others. Heuristic: Error prevention, Consistency.
    - Improvement: ask a y/n in the footer for Push (`BeginConfirm`, text "Push {branch} to {upstream}? (y/n)") and for Abort merge, as Delete branch does; or require `keyEvent.Shift` for the capital actions, so Caps Lock alone cannot reach them. Add a key-handler test with `KeyChar = 'P'` and `Shift = false`.
    - Effort: S. **Unverified**: whether the Windows and Posix input plug-ins report `Shift = false` with an upper-case `KeyChar` under Caps Lock was not checked (`ITERMINAL_KEY_TRACE=1` would show it).
    - Status: open (re-checked 2026-11-30: `GitClientDialog.cs:1064` still switches on `'P'`).

32. **Git client keys pressed while an action runs are dropped without a word** - Severity: **Medium**. Kind: usability (feedback).
    - Where: [GitClientDialog.cs:785](../../iTerminal.Core/Dialogs/Git/GitClientDialog.cs) to `:791` (`RunAction` returns silently when `_busy`), `:717` (`ToggleStage` the same), `:807` (`_busy` is cleared before `RefreshAllAsync`, so the window is the `git add` itself).
    - Problem: staging is "the key pressed most often in the dialog" (the comment at `:733`). Pressing Space, Down, Space quickly stages the first file and silently ignores the second press, which looks like a successful stage until the file is still in the Unstaged list. There is no beep, no "busy" text. Heuristic: Feedback and visibility, Efficiency.
    - Improvement: queue one pending action (keep the latest key press and run it when `_busy` clears), or at least call `IBeepService` / `SetMessage("Working…")` for a dropped key. Staging several files in a row should work at typing speed.
    - Effort: S to M. **Unverified**: the time one stage takes on a real repository was not measured.

33. **Once one entry is marked, every file panel `Draw` scans the whole listing** - Severity: **Medium**. Kind: performance.
    - Where: [iTerminal.Core/Controls/Contents/ContentBrowser.cs:548](../../iTerminal.Core/Controls/Contents/ContentBrowser.cs) (`GetFooter()` in `Draw`), [iTerminal.Core/Model/ContentModels/ContentModelBase.cs:250](../../iTerminal.Core/Model/ContentModels/ContentModelBase.cs) to `:256` (`EntryCountFooter` calls `GetMarkedEntries()`, then sums sizes) and `:387` (`FilteredEntries.Where(IsMarked)`), `IsMarked` at `:303` to `:315` (a `TrimEnd` string and a lock per entry). `MarkedCount` (`:281`) does the same and is read by `ClearMarksCommand.CanExecute` ([ClearMarksCommand.cs:12](../../iTerminal.Core/Commands/Marks/ClearMarksCommand.cs)), which the command palette and F1 help call for every command.
    - Problem: with no marks the footer is cheap (`_marks.Count == 0` returns early). With one mark in a folder of 100 000 entries, every repaint of either panel (each cursor move) allocates a trimmed string and takes a lock per entry, before drawing 30 rows. This is a frame-budget risk exactly when a user is doing the heavy task (marking many files). Heuristic: Performance, Resilience to content.
    - Improvement: cache `(markedCount, markedBytes)` in the model and invalidate it where the marks or the entries version change (`SetMark`, `ClearMarks`, the listing swap that already moves the entries version), and have `EntryCountFooter` and `MarkedCount` read the cache. Assert with a model whose `FilteredEntries` counts reads that two draws read the listing once.
    - Effort: S to M. **Unverified**: no timing taken; confirm with `RecordingStopwatchFactory` over 100 000 entries.

34. **A marked row differs from an unmarked one only by colour** - Severity: **Medium**. Kind: accessibility.
    - Where: [ContentBrowser.cs:964](../../iTerminal.Core/Controls/Contents/ContentBrowser.cs) to `:974` (`PaintMarked`: yellow bold, dark red under the cursor), [ContentModelBase.cs:253](../../iTerminal.Core/Model/ContentModels/ContentModelBase.cs) (the footer count "N marked" is the only text cue).
    - Problem: the marks are what F5, F6 and F8 act on. On a terminal where bold yellow is close to the normal text colour (a monochrome or high-contrast palette, a light terminal background), the user cannot see which rows will be deleted. mc and Far give marked rows an extra glyph or a different background. Heuristic: Accessibility (no colour-only meaning), Error prevention.
    - Improvement: prefix marked rows with a glyph in the row's first cell (`*`, as mc does; `FormatItemName` already owns the prefix) or add an underline; keep the colour. Add a `ScreenBuffer` assertion that a marked and an unmarked row differ in text, not only colour.
    - Effort: S to M (column alignment of the name).

35. **The remote manager's delete hint lies: D and Delete re-ask, only y deletes** - Severity: **Medium**. Kind: consistency, usability.
    - Where: [iTerminal.Core/Dialogs/Remote/RemoteConnectionManagerDialog.cs:183](../../iTerminal.Core/Dialogs/Remote/RemoteConnectionManagerDialog.cs) to `:186` (the F1 hint while the question is up: "Y / D / Delete: Delete the connection"), `:258` to `:261` and `:276` to `:278` (d and Delete call `AskDelete()` again), `:280` (`'y' when _confirmDelete` is the only delete). The footer text at `:749` says only "y delete  any other key cancels". The tests cover `d` then `y` and `d` then Down ([RemoteConnectionManagerDialogTest.cs:230](../../iTerminal.Core.Test/Dialogs/Remote/RemoteConnectionManagerDialogTest.cs) to `:255`), not `d` then `d`.
    - Problem: the F1 help promises a second D or Delete confirms, as the Git client's and package manager's prompts do not; the user presses D twice and sees the same question again. Not data loss, but a confirmation that does not answer to the key it names is a trap in the one dialog that stores credentials. Heuristic: Consistency, Error prevention (the hint must match the key).
    - Improvement: change the hint to "Y: delete" (and keep "any other key keeps it"); or make a second D/Delete confirm and say so in the footer. Pick one, and add the `d`, `d` test.
    - Effort: S.

37. **Focus on a `Button` or `CheckBox` is shown by a foreground colour change only, and the default scheme makes it low contrast** - Severity: **Medium**. Kind: accessibility.
    - Where: [iConsole/Controls/Buttons/Button.cs:210](../../iConsole/Controls/Buttons/Button.cs) (`GetColor`: Focused is `SelectedFocusedForeground` on the unchanged `ButtonBackground`), [iConsole/Controls/CheckBox.cs:125](../../iConsole/Controls/CheckBox.cs) to `:127` (the same on the plain background), [iConsole/Display/ColorScheme.cs:24](../../iConsole/Display/ColorScheme.cs) to `:39` (Default scheme: `SelectedFocusedForeground = DarkGreen` on `Blue` and `DarkBlue`; `DisabledForeground = White`, equal to `Foreground`; `DisabledBackground = Gray`). The scheme list has `Default`, `Dark` and `Mainframe` ([iConsole/Data/Theme.cs:3](../../iConsole/Data/Theme.cs)); the earlier reviews' phrase "light and dark themes" does not apply, there is no light theme and no high-contrast one. Tui comparison items 26 and 78 ask for a high-contrast theme.
    - Problem: the only cue for "the Tab key is here" is dark green text on blue. Under many 16-colour palettes that is hard to see, and a disabled control in the Default scheme keeps white text (on grey). The button border `[ ]` and the check mark do not change with focus. Heuristic: Accessibility (readable at 16 colours, no colour-only meaning).
    - Improvement: add a non-colour focus cue: draw the focused button as `>Title<` or reverse video, and a leading `>` before the check mark; set `DisabledForeground` to `DarkGray` in the Default scheme. Add a third `HighContrast` scheme later (the theme manager lists schemes from `ColorSchemes`).
    - Effort: S for the cue, M for a scheme. **Unverified**: contrast depends on the terminal palette; confirm with a render dump on Windows Terminal's Campbell and a Linux xterm palette.

38. **Closing the Git client while a push or pull runs loses its result** - Severity: **Low**. Kind: usability (feedback).
    - Where: [GitClientDialog.cs:1050](../../iTerminal.Core/Dialogs/Git/GitClientDialog.cs) to `:1052` (Esc closes at once, also while `_busy`), `:788` to `:820` (the result goes to `SetMessage` on a closed dialog), no `INotificationService` in the file, while [GitSyncDialog.cs:395](../../iTerminal.Core/Dialogs/Git/GitSyncDialog.cs) notifies on completion.
    - Problem: a slow push over a bad link, Esc to get on, and the user never learns whether it worked or why it failed. Heuristic: Feedback, consistency with the sync dialog.
    - Improvement: inject `INotificationService` (optional, as `GitSyncDialog` does) and notify from `RunAction` when the dialog is no longer open; or refuse to close while `_busy` and say so.
    - Effort: S.

39. **The palette omits commands that cannot run now without saying so, and Enter ignores a command that then refuses** - Severity: **Low**. Kind: usability (feedback).
    - Where: [iTerminal.Core/Services/CommandPalette/CommandCatalog.cs:73](../../iTerminal.Core/Services/CommandPalette/CommandCatalog.cs) (`!canExecute` skips the entry), [CommandPaletteDialog.cs:196](../../iTerminal.Core/Dialogs/CommandPaletteDialog.cs) to `:207` (`Close()` first, then `return await entry.Command.RunAsync(null)`; the result is dropped and the key handler returns true), `:328` ("No command matches.").
    - Problem: typing "extract" with a file panel on a folder shows "No command matches.", which reads as "this app cannot do it". The command exists; it needs a different cursor row. Heuristic: Discoverability, Feedback. The palette also shows no matched letters for a fuzzy hit (research item 22 says `FuzzyMatcher` returns positions), so "cfld" finding "Compare folders" looks arbitrary.
    - Improvement: collect unavailable commands too, flagged `IsAvailable = false`, drawn in `DisabledForeground` with the reason in the description line (`Description` already has a row); Enter on one keeps the palette open and says why. Highlight the matched positions in `PaletteList.Draw`.
    - Effort: M. **Unverified**: how many commands expose a reason for `CanExecute` false is not known; most would show only "not available here".

40. **Folder completion goes quiet when the listing is slow, and offers case-insensitive matches on case-sensitive file systems** - Severity: **Low**. Kind: usability.
    - Where: [iTerminal.Core/Model/DirectoryCompletionModel.cs:262](../../iTerminal.Core/Model/DirectoryCompletionModel.cs) (`ListCached` waits up to `DefaultListTimeout`, 750 ms, then offers no children), `:139` (`StartsWith(prefix, OrdinalIgnoreCase)`), `:230` to `:255` (`TryParse` needs a `/` or `\`, so `~/` and `%USERPROFILE%\` list nothing), [AutoCompleteCommand.cs:25](../../iConsole/Commands/AutoCompleteCommand.cs).
    - Problem: on a dead share the list stays empty with nothing to say it timed out, which looks like "no subfolders". On Linux, typing `docs/` offers `Docs/` and Tab rewrites the typed case into a name that may not be the one wanted. A typed `~` is not expanded. Heuristic: Feedback, Resilience.
    - Improvement: let a timed-out update publish one placeholder row ("Still reading…", not selectable) through `MatchingValues`, or set the owner's status; compare with `Ordinal` where the file system is case-sensitive (`OperatingSystem.IsLinux()`); expand a leading `~` and environment variables before `TryParse`.
    - Effort: S to M. **Unverified**: the dialogs' target boxes may expand `~` elsewhere; not checked.
    - Status: partly fixed, still open. A listing that outlasts the wait is no longer dropped: `late.ContinueWith` publishes it when it lands (`DirectoryCompletionModel.cs:106` to `:125`), so a slow share fills in later; a share that never answers still shows an empty list with no word. The case and `~` parts are unchanged.

41. **`Table<T>`: the header looks like the unfocused cursor row, sorting needs the mouse, and cells are cut by characters** - Severity: **Low**. Kind: consistency, accessibility, localization.
    - Where: [iConsole/Controls/Table.cs:238](../../iConsole/Controls/Table.cs) to `:240` (header in `SelectedForeground`/`SelectedBackground`) against `:268` to `:290` (an unfocused cursor row uses the same pair), `:189` and `:82` (`SortRequested` is raised only by a header click), `:138` (`GetKeyHints`, no hint for sort), `:305` to `:322` (`BuildRow` and `Fit`: `Cut(w)`, a LINQ `Select` per row per frame). About ten dialogs use `Table<T>` now (the network, Bluetooth, print, torrent, streams, to-do, password, stock and process dialogs). Console survey item 104 and tui comparison item 17 (table upgrades) are the related research.
    - Problem: in a table that has lost focus the cursor row and the header are the same colours. There is no key to sort. A CJK column misaligns as the grid did before `CsvGrid` was fixed. Heuristic: Consistency, Keyboard, Resilience.
    - Improvement: draw the header in `DisabledForeground` plus bold, or reuse the `Separator` rule colours; raise `SortRequested` from a key (`s` or Ctrl+left/right on the column strip) and list it in `GetKeyHints`; use `TextWidth.Fit` as `CsvGrid` now does. Each dialog that adopted `Table<T>` has the same gap, so one fix reaches all of them.
    - Effort: S to M.

42. **Two check-mark styles, and the checked glyph is a near twin of the unchecked one** - Severity: **Low**. Kind: consistency, accessibility.
    - Where: [CheckBox.cs:45](../../iConsole/Controls/CheckBox.cs) to `:46` (`"▣ "` and `"□ "`) against [CheckList.cs:258](../../iConsole/Controls/CheckList.cs) (`"[x] "` and `"[ ] "`). Neither has an ASCII fallback.
    - Problem: `▣` and `□` differ by a small inner square, which many fonts draw nearly alike; the same dialog can show `▣ Move to Recycle Bin` and `[x] item` for the same idea. Heuristic: Consistency, Accessibility (glyphs a basic terminal lacks).
    - Improvement: draw `[x]`/`[ ]` in `CheckBox` too (or `☑`/`☐` with an ASCII fallback chosen once in `TextWidth`/a glyph table); keep the strings in one constants class shared with `CheckList` and `RadioButton`.
    - Effort: S.

43. **Small controls keep fixed colours and char-counted widths: toasts and the language dialog** - Severity: **Low**. Kind: consistency, accessibility.
    - Where: [Toast.cs:52](../../iConsole/Controls/Toast.cs) to `:57` (`Color.Green`, `Color.Yellow`, `Color.Cyan` per severity; the mark `✓ ! ✗ i` does carry the meaning, which is right) and `:79` to `:86` (`Ellipsize` by `Length`); [LanguageDialog.cs:68](../../iTerminal.Core/Dialogs/LanguageDialog.cs) to `:69` (cursor row `Color.Yellow` text, the row has no background bar, the dialog rebuilds a list from `InfoLines` and has no PageUp), `:53` (height `Languages.Count + 4` is not clamped to the terminal). Extends finding 1. The remote manager's status line no longer uses a fixed colour.
    - Problem: yellow text on a light terminal background, or a toast message with a CJK folder name, is cut off-grid; the language list cannot be used on a very short terminal. Heuristic: Consistency, Resilience to size and content.
    - Improvement: take the colours from `ColorScheme` (add `Success`, `Warning`, `Info` next to `Error`), use `TextWidth.Fit` in `Toast.Ellipsize`, and build the language list from `ListBox<LanguageInfo>` (it already has the cursor bar, wheel, type-ahead and a scroll bar).
    - Effort: S to M.

### What works well

- `DirectoryCompletionModel` is a good template for I/O behind a text box: one listing at a time per folder, a two-second cache, a 750 ms wait that is never cached as "empty", a `ReplaceAll` publish ordered by sequence, a 200-match cap, and Tab left to the dialog while the list is down (`AutoCompleteCommand.CanExecute`, 74a41e86). It also publishes with `ReplaceAll`, the atomic shape.
- `Dialog` keeps the focus rule right: the first control that can be acted on gets the focus (`Dialog.cs:47`), Esc closes one overlay layer per press, and the idle repaint is throttled to 50 ms.
- `ToastHost` touches the control tree only when the notification `Version` moved, takes its layer from what is on screen, and `Toast` pairs colour with a severity mark, so meaning is not colour-only.
- The Git client keeps its status and key hints together in the footer, shows a whole failed command's output in the detail pane (`ShowErrorDetail`), asks before dropping a stash, deleting a branch or discarding changes, and explains the empty states ("Nothing staged — stage a file with Space, or everything with a.").
- The remote manager says what Enter will run ("Runs: ssh …") before it runs it, says "Connecting to {0}…" and reports the exit code afterwards, and takes passwords only for FTP and WebDAV (the vault), never for shells.
- The command palette finds a command by its English or its translated name, ranks recent commands first with an empty query, shows the key next to the title, and every row of its list is painted each frame.
- `ProgressWindow` starts with an indeterminate bar until the first progress arrives, keeps a failed run on screen with its error, and removes itself from `OnIdle` rather than from the worker thread.

### Research cross-reference

- **Tui comparison items 26 and 78 (accessibility, high-contrast theme):** confirmed and made concrete by finding 37 (focus is colour only, the Default scheme's disabled colour equals its normal colour, none of the three schemes is high-contrast) and finding 34 (marks). They need a layout decision first only for the focus cue (a glyph in the button border changes its width by two cells).
- **Console survey item 108 (toast actions) and the missing notification history:** finding 30 argues for the history screen before actions; an Undo button on a toast cannot be reached from the keyboard until toasts can be focused or invoked by a chord.
- **Tui comparison item 72 (form bound to a model) and item 94 (quick modal dialogs):** the Git client's inline prompt (`ShowInput`, `BeginConfirm`) is one more hand-built copy of what those items would share; the remote manager's form was the other, and now uses `FormPanel`.
- **Tui comparison items 17 and 104 (table upgrades, formatted columns):** finding 41 lists what `Table<T>` needs before a dialog adopts it; no dialog uses it today, so the research gap is not yet felt.
- **Tui comparison item 22 (fuzzy matching):** built and wired into the palette, but the matched positions are not drawn (finding 39).
- **Console survey item 1 (wide characters):** `CsvGrid` now uses `TextWidth`; `Toast`, `Table`, the palette list, the remote manager and the folder selector rows still count chars (findings 41, 43). The research table still says "no width handling found"; it was not edited.
- **AI overview, "Approval for writes":** the Git client has no equivalent preview for push (finding 31); `AiActionApprovalService` shows how an action can state what it will do before it does it.
- **Security overview, evidence and RFC 3161:** nothing in this scope needs a layout change; the file panel's footer (findings 33, 34) is already full, so a timestamp state needs its own row first (see finding 19).

### Suggested order

1. Quick wins (S): finding 35 (hint or key), finding 31 (confirm push and abort, or require Shift), finding 42 (check-mark glyphs), finding 38 (notify on close).
2. Medium, high leverage: finding 29 (progress window Esc), finding 30 (notifications list and dismiss-all), finding 33 (cache the marks summary; a frame-budget risk), finding 34 (mark glyph), finding 37 (focus cue), finding 32 (queue or signal the dropped key).
3. Low: findings 39, 40, 41, 43, in that order; 41 before any dialog uses `Table<T>`.

Nothing here is High: no finding shows a loss of data or a measured miss of the 200 ms budget. Findings 29, 31 and 33 could reach that on a real system and should be confirmed first with a key trace, a `ConsoleAppDriver` test and `RecordingStopwatchFactory`.

## File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe

Scope: the dialogs a user opens most often to change files, taken as one area because they share `FormDialog`, the Enter-runs-the-command rule and the progress window: `TransferDialog` (Copy, Move), `DeleteDialog`, `RenameDialog`, `MultiRenameDialog`, `ConflictPromptDialog` with `FileConflictResolver`, and `SecureWipeDialog`. Reviewed on 2026-11-20 at commit 3ba7401f on branch `docs/research-security-survey-3`. The working tree held only the three uncommitted research-document edits (survey 3); no source file differs from the commit. Read: `CLAUDE.md`, `key-patterns.md` (destructive keys and the Delete dialog), `file-operations.md` (wipe and the transfer sections, by grep and the wipe section in full), the three research overviews as they are on disk (the survey 3 text and the items on hot keys, quick dialogs, forms and sanitisation), the feedback-controls and Git client section above, and the source of `FormDialog`, `TransferDialog`, `CopyDialog`, `MoveDialog`, `DeleteDialog`, `DeleteCommand`, `TransferCommand` (`ExecuteAsync`, `ConsumeMarks`), `RenameDialog`, `CreateEntryDialog`, `MultiRenameDialog`, `MultiRenameCommand`, `MultiRenamePlanner` (header and statuses), `ConflictPromptDialog`, `ConflictPromptService`, `FileConflictResolver`, `SecureWipeDialog`, `Dialog` (focus, Esc, idle), `PopUpWindow.CenterInParent`, `HotKeys.VisibleIn`, `Control.HandleHotKeyEventAsync`, `Button` (destructive colour) and the German, French, Spanish, Italian and Hungarian strings that the findings quote. Re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every open finding was checked against the source and its line numbers updated. Findings 44, 45, 51 and 52 are fixed in `SecureWipeDialog` (a footer per phase, a 400 ms Enter guard and a counted total on the armed screen, the heading built once, the texts through `UiText`) and are removed. Not done: no app launch, no tests run, no render dump, no key trace, no timing. Everything that rests on reading alone is marked **unverified**.

### Summary

- The destructive paths are mostly well guarded: Delete starts on the Recycle Bin or Trash where one exists, copy checks free space, wipe asks twice, rename can be undone. The problems are in what the screens say while they guard.
- The secure wipe dialog is now phase-aware: the footer changes with the phase, an Enter that follows the arming at once is ignored, and the armed screen shows the total to be written (its four earlier findings are fixed and removed).
- Multi-rename cannot be reviewed by keyboard: the preview list cannot take focus, so a keyboard user sees the first ten or so rows and cannot scroll to the rows that are blocked or duplicated (finding 46).
- The copy and move "Overwrite" box takes its hot key from the word "Target", so the key is wrong in English and invisible in four translations; it also means "overwrite everything without asking", which the label does not say (finding 48). The conflict prompt gives no sizes or dates for the choices "Keep newer" and "Keep larger" (finding 47).
- Delete looks the same whether the files go to the bin or are gone for good, and the German warning that says so is cut off (findings 49 and 50).

### Findings

46. **The multi-rename preview cannot be scrolled from the keyboard, and the reason a row is skipped is at the far end of the row** - Severity: **Medium**. Kind: usability (keyboard, error prevention), accessibility.
    - Where: [iTerminal.Core/Dialogs/MultiRenameDialog.cs:89](../../iTerminal.Core/Dialogs/MultiRenameDialog.cs) (`_previewList.CanFocus = false`, so that Enter reaches the Rename command), `:31` (`PreviewLimit` = 500, no "more" row), `:205` to `:217` (`"{old} -> {new}  status"`, plain text, one colour), `:254` (list height = dialog height minus 9, so 11 rows on an 80x24 terminal), `:209` (the count line "{0} to rename, {1} not renamed").
    - Problem: the preview is the safety net for the batch, but only the first rows can be read with the keyboard. A blocked, duplicate or "already exists" row at position 40 is counted in the line above but cannot be found. With long names the status words ("blocked by another entry") fall past the right edge, and rows that will not be renamed look like rows that will. Heuristic: Keyboard, Error prevention, Accessibility (a status carried only by trailing text).
    - Improvement: let the dialog forward Up, Down, PageUp, PageDown and Ctrl+Home/End to the list model while a text box has the focus (a single-line box does not use them), as the folder selector forwards keys to its list; start a not-renamed row with a glyph (`!`) and colour it with `ColorScheme.Error`; end the list with a row "… and N more rows" when the cap cuts it; add a key to jump to the next problem row. A `ListBox<string>` with a `RowColor` callback is enough; no new control.
    - Effort: M.

47. **The conflict prompt names the file but not what differs, and the first key lands on the "Apply to all" tick box** - Severity: **Medium**. Kind: usability.
    - Where: [iTerminal.Core/Services/FileConflictResolver.cs:53](../../iTerminal.Core/Services/FileConflictResolver.cs) (message: "{0} is already in the target folder."), [iConsole/Dialogs/ConflictPromptDialog.cs:43](../../iConsole/Dialogs/ConflictPromptDialog.cs) (the tick box is added before the six buttons) with the rule in `Dialog.OnInitializeLayout` (first focusable control gets the focus, [Dialog.cs:47](../../iConsole/Dialogs/Dialog.cs)), `:115` to `:127` (`Draw` splits the message and builds a `ConxelString` per frame, fixed `White` on `DarkRed`).
    - Problem: the choices include Keep newer and Keep larger, but the prompt shows neither side's date or size, so the user must cancel and look. Opening on the tick box means that Enter, the key every other dialog uses to confirm, does not choose Overwrite, Skip or anything else (what Enter does on a `CheckBox` was not traced; if it toggles, the tick changes silently). Heuristic: Efficiency, Error prevention, Consistency with the other prompts.
    - Improvement: make the message two lines, "Source: 12.3 MB, 2026-11-14 10:02" and "Target: 11.8 MB, 2026-11-19 08:40", from the two entries the resolver already has (`sourceUrl`, `targetUrl`); add the tick box last or give the safest button (Skip) the first focus; draw the message from a cached `ConxelString` array and use the theme's error colours.
    - Effort: S to M. **Unverified**: the Enter behaviour on the tick box; a `ConsoleAppDriver` test (open a conflict, press Enter, read the outcome) would settle it.

48. **The "Overwrite" box in Copy and Move takes its hot key from the wrong word and means more than it says** - Severity: **Medium**. Kind: usability (error prevention), consistency, localization.
    - Where: [iTerminal.Core/Dialogs/TransferDialog.cs:131](../../iTerminal.Core/Dialogs/TransferDialog.cs) to `:135` (`HotKeys.VisibleIn(UiText.Get("Label.Target", ...), 'O')`: the caption passed is "Target", not "Overwrite"), `:83` (`ConflictMode`: ticked is `OverwriteAll`, unticked is `Ask`), [iConsole/Localization/HotKeys.cs:15](../../iConsole/Localization/HotKeys.cs) to `:35`, [Control.cs:947](../../iConsole/Controls/Control.cs) (hot keys fire on Ctrl+letter).
    - Problem: `VisibleIn("Target", 'O')` finds no `O` and returns the first letter of "Target", so the box answers Ctrl+T, not Ctrl+O. The underline lands on the last `t` of "Overwrite" in English. In German ("Ziel" gives `Z`), Spanish and Italian ("Destino", "Destinazione" give `D`) and Hungarian ("Cél" gives `C`) the letter is not in "Überschreiben", "Sobrescribir", "Sovrascrivi" or "Felülírás", so a hot key works that nothing on screen shows. Separately, the word "Overwrite" reads as a setting for the one file; ticking it silently replaces every existing target of a batch and skips the prompt of finding 47. Heuristic: Consistency, Error prevention, Discoverability.
    - Improvement: pass the box's own caption (`Label.Overwrite`) to `VisibleIn`; rename the label to "Overwrite existing files without asking" (all six `.resx` files); add a test that every translated caption of the dialog draws its hot key (the same shape as the existing `CreateButtonHotKey` test, if one exists). The fixed letters in `RenameDialog.cs:95` (`'N'`; its Overwrite box at `:102` already passes its own caption), `MultiRenameDialog.cs:68` to `:82` (`'P'`, `'F'`, `'E'`) and `CreateEntryDialog.cs:59` have the same flaw: "Muster", "Suchen", "Modèle" and "Rechercher" contain no `P` or `F`. Console survey item 147 (an `&` marker in a caption) would remove the whole class; until then use `VisibleIn` everywhere.
    - Effort: S.

49. **A permanent delete looks the same as a delete to the bin, and it can take a whole folder tree in one Enter** - Severity: **Medium**. Kind: usability (error prevention).
    - Where: [iTerminal.Core/Dialogs/DeleteDialog.cs:108](../../iTerminal.Core/Dialogs/DeleteDialog.cs) (button "Delete", always `IsDestructive`, so always red), `:132` to `:133` and `:141` to `:142` (Recursive is ticked for any folder), `:212` to `:217` (the bin box is the only place that says which kind of delete it is), `:148` to `:157` (title "Delete folder" or "Delete N items" in both cases), [DeleteCommand.cs:20](../../iTerminal.Core/Commands/DeleteCommand.cs) (Enter anywhere runs it). `key-patterns.md` says destructive actions ask first and that Delete defaults to the bin only where one exists; this is met, but the asking dialog does not say what it is asking.
    - Problem: with the bin box unticked by hand on Windows, or on SSH, SMB, FTP and the memory drive, the dialog, title and button are the same as for a recoverable delete. A folder is deleted with everything in it after one Enter, and no count or size is shown until the progress window. The red button also marks a recoverable delete as dangerous, so the colour stops carrying information. Heuristic: Error prevention and recovery.
    - Improvement: when the bin is not used, change the title ("Delete for good"), the button caption ("Delete for good") and draw one line in `ColorScheme.Error` ("This cannot be undone"); keep the red button only in that state. For a folder, show "N items, X in total" once the existing `FolderDeleteDiscoveryTask` has counted (it already walks the tree), on the `_errorLabel` row or a new row.
    - Effort: S for the wording and colour, M for the count.

50. **The German "not available here" line is cut at the point that says the delete is permanent** - Severity: **Low**. Kind: localization, resilience to size.
    - Where: [DeleteDialog.cs:200](../../iTerminal.Core/Dialogs/DeleteDialog.cs) (`NoRecycleBinLabel`), `:169` (dialog 80 wide, so the box is 74 cells), [AppStrings.de.resx](../../iTerminal.Core/Localization/Resources/AppStrings.de.resx) key `Field.MoveToRecycleBinNotHere`. The German text is 77 characters; with the two-cell check mark it needs 79. The other languages are 67 to 69 characters. On a terminal narrower than 80 columns `CenterInParent` shrinks the dialog and every language is cut.
    - Problem: the half of the sentence that is lost is "wird endgültig gelöscht", the warning. Heuristic: Resilience to size and content, Localization.
    - Improvement: shorten the text ("hier nicht verfügbar — endgültig") or move the explanation to its own `Label` row under the box, wrapped by `InfoLines.Wrap`. Add a test that every translation of the line fits in 74 cells.
    - Effort: S.

53. **The marks are cleared before a delete or rename has run, so a cancelled or failed batch cannot be repeated** - Severity: **Low**. Kind: usability (error recovery).
    - Where: [DeleteCommand.cs:110](../../iTerminal.Core/Commands/DeleteCommand.cs) (batch: `ConsumeMarks` before `taskManager.Add`), `:79` (single: after the progress window opens), [MultiRenameCommand.cs:73](../../iTerminal.Core/Commands/MultiRenameCommand.cs), [TransferCommand.cs:124](../../iTerminal.Core/Commands/TransferCommand.cs) and `:180`; [TransferCommand.cs:294](../../iTerminal.Core/Commands/TransferCommand.cs) to `:300` (`ClearMarks`, `Update`). The reason in the comments is right (stale marks would repeat the batch).
    - Problem: with finding 29 (Esc on the progress window cancels at once) a user who stops a 200-file delete halfway has lost the selection and must mark the rest again from memory. Heuristic: Error recovery.
    - Improvement: clear the marks of the entries that finished, not all of them: `BatchOperationTask` knows each step's status; on a cancelled or failed run re-mark the steps that did not complete (`SetMark`) from the `RefreshWhenFinished` callback. Only for the cancelled and failed cases.
    - Effort: M. **Unverified**: that `BatchOperationTask` exposes the per-step status to the callback was not read.

54. **The rename dialog's key hints replace the form's, and the box accepts a path without saying so** - Severity: **Low**. Kind: consistency, discoverability.
    - Where: [iTerminal.Core/Dialogs/RenameDialog.cs:170](../../iTerminal.Core/Dialogs/RenameDialog.cs) to `:175` (hints Enter, Tab, Esc only; `FormDialog.GetKeyHints` also lists Shift+Tab), `:43` to `:62` (`ResolveTarget`: text with a separator is the full target, so a rename can move the entry), `:92` (label "Name"). Copy and Move label their box "To" and show the resolved target under it ([TransferDialog.cs:256](../../iTerminal.Core/Dialogs/TransferDialog.cs)).
    - Problem: typing `sub/x` into a box called "Name" moves the file; nothing in the dialog says that, and the Overwrite box has no hint either. Heuristic: Discoverability, Consistency.
    - Improvement: call `base.GetKeyHints()` first and add the Overwrite line; show the same resolved-target line as the transfer dialog when the text contains a separator. The three selection details (name without extension) are good and stay.
    - Effort: S.

### What works well

- `TransferSpaceGuard` checks free space before a copy and prompts, and `TransferDialog` shows the resolved destination live under the box (`UpdateTargetPreview`), so a bare name typed into "To" is never a surprise.
- `DeleteDialog` starts on the Recycle Bin (Trash on Linux) only where one exists, disables the box elsewhere and says why (`ApplyRecycleBinAvailability`), and scrolls the read-only path to its end so the name being deleted stays visible.
- `RenameDialog` selects the name without its extension (`NameSelection`), so typing keeps `.docx`; the batch rename is undoable with Ctrl+Z (`RenameUndoService`).
- `MultiRenamePlanner` works on names only, so the preview can recompute on every key without touching a disk; `MultiRenameCommand.CanExecute` is false when no row would be renamed, and non-`Ok` rows are never submitted.
- `FormDialog` clears an error when the user starts typing again, and `CenterInParent` clamps a dialog to the screen, so 80x24 shows every dialog here whole.
- The wipe dialog says plainly what an overwrite cannot reach (SSD remapping, snapshots, copy-on-write), asks twice, and states that Esc keeps what was already wiped.
- The conflict resolver serialises prompts, keeps "apply to all" for the run, and Esc means Cancel of the whole run, as the dialog's comment says.

### Research cross-reference

- **Console survey item 147 (hot-key marker in a caption):** confirmed and given a cost by finding 48. Five dialogs here pass fixed letters, and one passes the wrong caption; an `&` marker in the caption would make the key and its underline come from one string and survive translation.
- **Console survey item 94 (quick modal dialogs):** the conflict prompt and the wipe's four-phase machine are two more hand-built confirmations (the Git client's inline prompt is in the Feedback controls section); the wipe's per-phase footer (`Wipe.FooterArmed`, `Wipe.FooterRunning`) shows what a shared "prompt with phases" helper would give the others.
- **Tui comparison item 72 (form bound to a model):** `DeleteDialog`, `RenameDialog` and `TransferDialog` each repeat the same Url, label and button wiring on top of `FormDialog`; no change needed before the research item is built.
- **Security survey item 23 (sanitisation category and record for a wipe):** needs a layout decision first. The Choosing screen already uses most of its rows and the armed screen now carries the total line (`Wipe.Total`); a category line and a "record saved" line would need a taller dialog or a second page. The research text about what the dialog states matches the source.
- **AI survey item 16 (shared approval shape):** these dialogs hold the preview a human sees before a delete, move or wipe; if the AI approval dialog and these dialogs are to say the same thing ("N items, X in total, permanent"), finding 49 should be built first so the summary exists as data (the wipe's armed screen already shows a total). Not checked in `AiActionApprovalService`.
- **Console survey item 1 (wide characters):** `TransferDialog`, `DeleteDialog` and `MultiRenameDialog` still count characters in `ScrollableSize`, `Shrink` and `PadRight`; covered by finding 4, not repeated here.

### Suggested order

1. Quick wins (S): finding 48 (caption for the hot key, label wording), finding 50 (German line), finding 54 (rename hints).
2. Medium, high leverage: finding 49 (permanent delete wording), finding 46 (preview keyboard and status), finding 47 (conflict details and focus).
3. Low: finding 53 (re-mark after a cancelled batch), after finding 29 (Esc on the progress window) is decided, because they interact.

Nothing here is High: no finding shows data loss or a measured miss of the 200 ms budget. Finding 47 should be confirmed first with a `ConsoleAppDriver` test (what Enter does on the "Apply to all" box).

## Music player: F3 music viewer, playlist and catalog panels, audio output

Scope: the music player. It was picked as one area because it is the feature with run-time state outside the UI (a pump thread, an audio device, a library index) and it is operated through three screens that must agree: `MusicFileViewerDialog` (F3 on an audio file), `ContentModelMusicPlaylist` (`musicplaylist://`, the queue) and `ContentModelMusicCatalog` (`musiccatalog://`, the library), with the commands in `iTerminal.Core/Commands/Music/` and the device service behind them. The other F3 viewers (CSV, HDF5, Parquet) are covered for their query line by the Recent UI changes section and are left for a later pass. Reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`. Read: `CLAUDE.md`, `media-and-documents.md` (audio playback, F3 music viewer, the two panel drives, tag editing), the research overviews and `tui-library-comparison.md` (searched for music, audio, player and playlist), the heading and finding conventions of the earlier sections, and the source of `MusicFileViewerDialog`, `ContentModelMusicBase`, `ContentModelMusicPlaylist`, `ContentModelMusicCatalog`, the music commands, `AudioDeviceService`, the `GetDevices` and `RunLines` code of `PulseAudioSink` and `AplayAudioSink`, `Playlist.Move`, `IPlaylistService`, `MusicLibraryService` (`Entries`, `ExpandResult`, `CompareEntries`), `Dialog.OnIdle`, `ContentBrowser` (command list and footer) and the key hint strings in the six `.resx` files. Every open finding was checked against the source and its line numbers updated. Findings 56 to 61 (direct transport keys, the viewer key line, queue reorder, save and load, the "Unknown artist" rows, album order, the catalog rebuild cost) are fixed on this branch and removed, together with the earlier finding 55; their numbers stay retired. Not done: no app launch, no tests run, no render dump, no key trace, no timing. Findings that rest on reading alone are marked **unverified**.

### Summary

- Nothing High is open: the earlier High finding (the audio device list built on the UI thread) and the Medium findings about the missing transport keys, the cut viewer key line, the queue that could not be reordered, saved or loaded, the "Unknown artist" rows, the album order and the catalog rebuild cost are all fixed and removed. What is left is two small faults left by the device fix (findings 71 and 72) and polish (findings 62 to 64).
- Strengths to keep: the shared player singleton, the stale-read guard on tag reads, rows rebuilt only when the queue, the cursor or the state moved, and a status line that puts the engine's errors before the viewer's own.

### Findings

62. **Several viewer texts are English strings in code, and two colours are fixed** - Severity: **Low**. Kind: localization, accessibility.
    - Where: [MusicFileViewerDialog.cs:192](../../iTerminal.Core/Dialogs/Music/MusicFileViewerDialog.cs) ("This file carries no tags."), `:465` ("(needs ffmpeg)"; the `MusicView.NeedsFfmpeg` key is used at `:239`), `:469` ("Tags"), `:476` ("Player"), `:500` ("Volume" and "Output:"), `:590` ("Default output"; the "Looking for outputs…" beside it is localized), `:455` (`Color.Cyan`), `:497` (`Color.Green`); [MusicLibraryEntry.cs:19](../../iTerminal.Core/Data/Music/MusicLibraryEntry.cs) (`UnknownArtist` and `UnknownAlbum` are English words that the catalog uses as the names of the untagged folders). The panel models use `UiText` throughout.
    - Problem: in a German or Hungarian session the viewer's labels stay English, and the path line and the playing state use colours that ignore the theme (Cyan and Green on a light scheme). The state is also carried by a glyph (`▶ ‖ ■`), so the meaning is not colour-only; that part is fine. Heuristic: Consistency, Localization, Accessibility.
    - Improvement: add keys (for example `MusicViewer.NoTags`, `MusicViewer.NeedsFfmpeg`, `MusicViewer.TagsBand`, `MusicViewer.PlayerBand`, `MusicViewer.Output`, `Music.UnknownArtist`, `Music.UnknownAlbum`) to all six `.resx` files and map the two constants to them at display time (the constants stay as keys for the match); take the colours from the scheme (a success colour is proposed in finding 43).
    - Effort: S.
    - Status: partly fixed, still open. The catalog's search rows no longer carry the "A  " and "L  " letter prefixes; the viewer's labels and the two colours are unchanged.

63. **The viewer repaints 20 times a second for as long as it is open and allocates on every frame** - Severity: **Low**. Kind: performance.
    - Where: [Dialog.cs:95](../../iConsole/Dialogs/Dialog.cs) to `:120` (`OnIdle` calls `StateHasChanged` every 50 ms), [MusicFileViewerDialog.cs:449](../../iTerminal.Core/Dialogs/Music/MusicFileViewerDialog.cs) to `:516` (ten interpolated strings and one `ConxelString` each, a `FirstOrDefault` closure in `CurrentDeviceName`), `:660` (`string[] units` allocated in `FormatSize` on every call).
    - Problem: a paused or stopped file, or a file that is not the cued track, has nothing that moves, yet the whole dialog including the tag list is drawn 20 times a second. The elapsed time changes once a second. The cost per frame is small; it is paid by every viewer left open and, on a slow terminal, by the diff writer. Heuristic: Performance.
    - Improvement: let `Dialog` ask a virtual `NeedsIdleRepaint` (default true) that the viewer answers true only while loading or while its file is playing; cache the text of the static rows (path, artist, title, album, format) when `_metadata` or the width changes; make `units` a static readonly array.
    - Effort: S. **Unverified**: no frame timing.

64. **Wide characters, a short terminal and a half-width footer are not handled** - Severity: **Low**. Kind: accessibility, resilience to content.
    - Where: [MusicFileViewerDialog.cs:199](../../iTerminal.Core/Dialogs/Music/MusicFileViewerDialog.cs) (`Name.Length`), `:611` (`{label,-8}`), `:628` (`text[..w]` and `PadRight` by char count), `:443` (nothing drawn when the inner height is 10 rows or fewer, a terminal of 13 rows or less), [ContentModelMusicPlaylist.cs:537](../../iTerminal.Core/Model/ContentModels/ContentModelMusicPlaylist.cs) (`header.Length`) and `:563` (`GetFooter`, a footer of about 80 characters), [ContentBrowser.cs:548](../../iTerminal.Core/Controls/Contents/ContentBrowser.cs) (`Shrink` to the panel width elides the middle).
    - Problem: music libraries are where CJK and emoji titles are most common; the viewer's rows and the panel header count characters, so a wide title overflows or splits a pair (finding 4 covers the control level). On a short terminal the viewer shows an empty frame with no message. In a 40 column panel the footer's middle (volume, repeat, shuffle) is what `Shrink` removes, while the hint text at the end stays. Heuristic: Resilience to size and content.
    - Improvement: use `TextWidth.Of` and `TextWidth.Fit` in `WriteLine` and the header (as `CsvGrid` now does); draw a "Terminal too small" line when the dialog cannot fit its rows; move the hint to the front of the footer so that the state items, not the hint, are the part elided only when needed.
    - Effort: S to M. **Unverified**: all three by reading only; a `ScreenBuffer` test with a CJK title and an 80x12 buffer would show them.

71. **A rescan no longer reports its result, and "Looking for outputs…" stays in the footer afterwards** - Severity: **Low**. Kind: usability (feedback). Found while checking the audio device fix (finding 55, removed).
    - Where: [ContentModelMusicPlaylist.cs:394](../../iTerminal.Core/Model/ContentModels/ContentModelMusicPlaylist.cs) to `:398` (`RescanDevices` calls `Refresh()` and sets the status to `Music.Probing`), `:131` (`OnDevicesChanged` only calls `Refresh()`), [ContentModelMusicBase.cs:133](../../iTerminal.Core/Model/ContentModels/ContentModelMusicBase.cs) to `:135` and `:149` (`StatusMessage` is cleared only by `SetUrl`), `Music.Rescanned` in `AppStrings.resx:8754` (no caller in `iTerminal.Core`).
    - Problem: before the change the status read "Devices rescanned (PulseAudio)" and was true when it showed. Now it reads "Looking for outputs…" at once and keeps reading it after the probe has landed, until the user leaves the folder, so a finished probe looks like one that never ends. The new list rows and the output row do change, but the footer says otherwise. Heuristic: Feedback and visibility of status.
    - Improvement: remember in the model that a rescan was asked for; in `OnDevicesChanged`, when that flag is set, clear it and call `SetStatus` with the existing `Music.Rescanned` text (backend name and device count); otherwise clear a leftover `Music.Probing` status. Test: a `FakeAudio` backend with `AudioDeviceServiceTest`'s held-open probe, then assert `StatusMessage` after the release.
    - Effort: S. **Unverified**: read from source; a model test over the fake device service would confirm.

72. **The viewer builds the device name on every idle pass to decide whether to repaint, which the dialog already does every 50 ms** - Severity: **Low**. Kind: performance. Found while checking the audio device fix (finding 55, removed).
    - Where: [MusicFileViewerDialog.cs:597](../../iTerminal.Core/Dialogs/Music/MusicFileViewerDialog.cs) to `:607` (`OnIdle` calls `CurrentDeviceName()` before `base.OnIdle()`), `:578` to `:591` (`GetDevices()` under a lock, a `FirstOrDefault` closure, a string compare, `UiText.Get` while probing), [Dialog.cs:107](../../iConsole/Dialogs/Dialog.cs) to `:119` (the base repaints at most every 50 ms).
    - Problem: `Dialog.OnIdle` is throttled to 20 repaints a second, but the new override runs the lookup on every idle pass, which is more often. Its `StateHasChanged` is also not needed, because the base class repaints the open viewer 20 times a second anyway (finding 63), so the override adds allocation without adding a repaint. Heuristic: Performance (allocation per idle pass).
    - Improvement: drop the name comparison. If finding 63 later stops the idle repaint for a paused file, subscribe the viewer to `IAudioDeviceService.DevicesChanged`, set a volatile flag on the probe thread, and call `StateHasChanged` from `OnIdle` when the flag is set. Do not read the cache in `OnIdle`.
    - Effort: S. **Unverified**: the idle pass rate was not measured; a stopwatch around 1 000 `OnIdle` calls would show the cost.

### What works well

- One shared `IMusicPlayerService`: the viewer, the panels and the queue always agree, and the viewer's transport applies only when its own file is cued (`IsThisFileCued`), so seeking in a viewer cannot move another track.
- The tag read runs on a background task with a stale check against `FilePath` (`StartLoading`), shows "Reading tags…", and refuses to queue a track before the read has landed.
- `ContentModelMusicPlaylist` rebuilds rows only when the queue version, the cursor or the state moved (`HasRowStateMoved`), so a progressing track repaints the header and not the list; the header drops the progress bar before the title.
- The status line puts the engine's own trouble (a missing codec, a stopped device) before the viewer's chatter and draws it in the error colour; the footer says how to filter and how to clear.
- Filtering by words in any order, Esc to clear, marks that are per listing and consumed by F5, and a status word for every action (Added N tracks, already in the playlist) make the two panels easy to learn.
- Glyphs carry the playing state in addition to colour (`▶ ‖ ■`), and the volume has both a number and a bar.
- The device service reads from a cache while a probe runs on the thread pool, numbers each probe so a late result cannot overwrite a newer one, and keeps the old list until the new one lands ([AudioDeviceService.cs](../../iTerminal.Core/Services/Music/AudioDeviceService.cs)). Panels and viewer show "Looking for outputs…" meanwhile.

### Research cross-reference

- **Tui comparison item 110 (scrolling text):** confirmed by this scope. The playlist header shows state, title, times and bar and cuts the title with `Shrink` when the panel is narrow; a scrolling title is the stated use for a music status line. Not built; no layout decision is needed first.
- **Console survey item 1 (wide characters):** finding 64 adds the music screens to the screens that still count characters; no new item.
- The AI and security overviews have no item about audio, playlists or tags, so no AI or security feature in them needs room in these screens. Voice input in the AI bar does not use the music device service.
- Research against source: no disagreement found in the three overviews. `media-and-documents.md` said saved playlists can be "opened in the panels"; with queue save and load built (`[Playlists]` folder, finding 58 removed) the page and the source now agree.

### Suggested order

1. Quick wins (S): finding 71 (rescan status), finding 72 (idle lookup), finding 62 (strings and colours), finding 63 (idle repaint and static rows).
2. Low: finding 64.

## Dialog set: tables, live data and labels across the dialogs

Scope: all 128 dialog classes under `iTerminal.Core/Dialogs` and `iConsole/Dialogs`, read for how their tables are built, whether they refresh, and whether their text is localized. Reviewed on 2026-11-21 at commit 7a0b4b3a and re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every open finding was checked against the source and its line numbers updated; findings 65, 66 and 67 are fixed and removed. Method: a signal pass over all 128 (hand-padded columns with `PadRight`/`PadLeft`, `OnIdle` refresh, own `GetKeyHints`, `UiText` use, hard-coded English), then a close read of the dialogs the signals flagged. Form dialogs get their key hints from their fields (`FormDialog`), so "no hints" alone is not a finding. Not done: no run-time check, no render dump, and not every dialog was read in full. The status of each finding is from reading code, not from a run, except where a test is named.

### Summary

- Most of the set follows the rules: `ListBox`, `Table<T>` and `VirtualTable<T>` are bound to collections, and the live dialogs refresh from `OnIdle`. The weak spot is a family of dialogs that paint a table by hand: a `Put` per row, a `PadRight` per column and a fixed width, with no header that sorts and no binding.
- The worst cases are fixed: the Network manager and the Bluetooth devices are bound tables now, and so are the print queue, the torrent list, the streams list, the to-do list, the password list and the stock lists. Two dialogs still paint a table by hand (finding 68).
- Open: the mail and benchmark tables (finding 68), the Torrent manager's width and key lists (finding 69) and the System information text (finding 70).

### Findings

68. **Two dialogs still paint their tables by hand: the mail inbox and message headers, and the benchmark results** - Severity: **Low**. Kind: consistency, maintainability.
   - Where: [MailDialog.cs:1061](../../iTerminal.Core/Dialogs/Mail/MailDialog.cs) to `:1064` (the message header lines, a `PadRight(9)` label per line) and `:1150` (`Put` cuts by `text[..width]` and pads by char count), [PerformanceBenchmarkDialog.cs:241](../../iTerminal.Core/Dialogs/Benchmark/PerformanceBenchmarkDialog.cs) (`CategoryName(category).PadRight(24) + ScoreText(...)`).
   - Problem: each dialog measures its own columns and pads text to them. A column cannot be sorted by a header click, a value that is longer than its column is cut by hand, and a wide character misaligns the row. Heuristic: Consistency, Data binding. The same job is done by `Table<T>`, which binds to a `ConcurrentObservableCollection`, redraws on `CollectionChanged`, and already has `SortColumn`/`SortRequested`, which `ProcessManagerDialog` uses.
   - Improvement: convert the mail inbox to `Table<MailListing>` with the listings applied on the UI thread in `OnIdle` (the inbox is written from a worker thread and needs that hand-off first), and the message headers to a `KeyValueList` (recommended); keep the benchmark's prompt, overall score and notes as text and make only the probe rows a table, which changes the 22-row test (recommended), or record the report as not a table. Each conversion needs its localized column headers in all six `.resx` files, inserted in sorted order, and its own tests.
   - Effort: M per dialog. **Unverified**: neither conversion has a test that reads a row back from the table yet.
   - Open points (decisions still needed): (1) the mail inbox and headers as above, or a follow-up; (2) the benchmark results are a grouped report whose blank separators keep the Network group on a 22-row screen, so a table needs a layout decision first.
   - Status: open, mostly fixed. Converted since the first pass: the network manager and the Bluetooth devices, the print queue, the torrent list, the streams list, the ToDo list, the password list (`Table<PasswordEntry>`, secrets stay out of the columns), the stock watchlist and search hits (`Table<StockRow>`, `Table<StockSearchHit>`) and the Market terminal monitor. `Table` gained an optional `RowForeground` and wraps its empty text over as many rows as it needs.

69. **The Torrent manager still sizes its name column with a magic width, has no sort, and keeps two key lists** - Severity: **Low**. Kind: maintainability, usability.
   - Where: [TorrentManagerDialog.cs:379](../../iTerminal.Core/Dialogs/Torrents/TorrentManagerDialog.cs) (`int nameWidth = Math.Max(10, (int)_table.ViewSize.Width - 53);`), `:32` (`ListRows = 14`), and the footer: `Hints()` draws the list keys inside `Draw` (`:649`), while `GetKeyHints` (`:132`) lists the same keys for the shared footer.
   - Problem: the 53 is the sum of the other columns and the gaps, so changing a column means changing this number. The list cannot be sorted (no `SortRequested` handler), which matters once a dozen torrents are in it (the list is fixed at 14 rows and scrolls). The two key lists can drift, and nothing checks that they agree. Heuristic: Consistency, Maintainability.
   - Improvement: derive the name width from the other columns' widths (or let the last column take the rest), wire a sort on Name, State and Done through `Table.SortRequested`, and keep one key source (`GetKeyHints`) instead of `Hints()`. Test: the footer names the same keys `Hints()` names, until `Hints()` is removed.
   - Effort: S. **Unverified**: whether `Draw` and the base footer both paint the key line today; a render dump of the Torrent dialog would settle it.
   - Status: open, partly fixed. The hand-painted rows are gone (the list is a `Table<TorrentItem>`); the magic width, the sort and the second key source remain.

70. **The System information dialog is a key/value list written as text, with no key hints of its own** - Severity: **Low**. Kind: consistency, accessibility.
   - Where: [SystemInfoDialog.cs:191](../../iTerminal.Core/Dialogs/SystemInfoDialog.cs) (`Label` pads to a width that grows with the longest label), `:198` (`Header`), `:243` to `:273` (each row is one `AppendLine`), and the class has no `GetKeyHints` override.
   - Problem: the rows are key/value pairs, which `KeyValueList` already draws in its own key column (`KeyWidth`), so the dialog could leave the alignment to the control. The text version guesses a label width instead, and a German label longer than the guess moves the values out of line (the comment at `:189` records one such case). The dialog lists no keys at all, so a user does not learn that Esc closes it or that the text scrolls. Heuristic: Consistency, Discoverability.
   - Improvement: build the rows as `KeyValueList` items with `KeyWidth` set to the widest label, and add the Esc and scroll hints through `GetKeyHints`. The gauge and the trend stay as they are.
   - Effort: S to M. **Unverified**: the scroll keys' hint text needs a check against the text viewer's own hints.
   - Status: open.

### What works well

- The Network manager and the Bluetooth dialog keep their state through a refresh: Bluetooth puts the cursor back on the same device by address after a re-read (`ApplyPendingDevices`), and both use the collection's `ReplaceAll`, which raises one change.
- The dialogs that refresh do so from `OnIdle`, and the workers only write a field that the UI thread takes in. No dialog in the set mutates the control tree from a worker, as far as the signal pass and the reads show.
- Hard-coded labels are rare. The only ones found in the set are the brand titles ("BitTorrent", "Git") and the placeholder examples, which are meant to be literal.

### Research cross-reference

No research overview covers dialog tables. The console overview's table entries (the sortable grid and the virtual table) are the reference for finding 68: the `Table<T>` binding is what those entries describe, and the remaining dialogs are the ones that do not use it.

### Suggested order

1. Quick wins (S): finding 70 (key hints and `KeyValueList`), and finding 69 (a derived width, a sort, one key list).
2. Then finding 68: the mail inbox first (it is live and the most used), after its UI-thread hand-off.

## Menus: menu bar, drop-downs, context menu and the file panel's right-click menu

Scope: the menu stack: `MenuBar`, `MenuItem` (the drop-downs), `ContextMenu` and `ContextMenuItem` in `iConsole`, `TerminalMenuBar` and the File, Edit, Navigate, Tools and Help menus in `iTerminal.Core/Controls/MenuBar`, and the right-click menu of a file panel (`FileContextMenu`, `ContentBrowser.ShowContextMenuAsync`). Chosen again because Survey 1 bears on it most: its patterns on key hints, searchable help and colour-independent cues are about how a person finds a command, and the menus are where every feature must be findable. Reviewed on 2026-11-30 (first pass 2026-11-22) on branch `fix/filesystem-async-and-music-player` at commit 4066eee1; finding 73 (no keyboard path for the panel menu) is fixed and removed. Read: the source above, `ColorScheme.cs`, `ThemeService.cs`, `AnsiRenderer.cs` (the colour table), `TerminalInputUtf8Decoder.cs`, `HotKeys.cs`, `CLAUDE.md`, `ui-framework.md`, `key-patterns.md`, the research overviews and `tui-library-comparison.md`. Every open finding of the first pass was checked against the source; all ten are still open, and the line numbers below are the current ones. Not done: no run-time check, no render dump, no key trace, no tests run. Findings that rest on reading alone are marked **unverified**.

### Summary

- New (finding 109): the cursor row of every menu is `SelectedFocusedForeground` on `SelectedFocusedBackground`, which is dark green on dark yellow in the Default and Dark themes, a pair with very little contrast on common 16-colour palettes. The `<…>` marks keep the row findable in a menu, but the same pair is the cursor row of tables and other lists.
- The menu bar still shows its Ctrl+letter by colour alone, and that colour is again a low-contrast pair (finding 78). A command that cannot run still closes a drop-down and says nothing (finding 79).
- The panel menu is now a framework `ContextMenu` and is clamped to the screen, but it cannot scroll, so a long list is cut and the cursor can leave the screen (finding 76). It also has no groups or letter keys (finding 74).
- Wins: the lifted drop-down, the `▲`/`▼` scroll marks in the drop-down, key text taken from the command, and the `ContextMenu` contract (hot keys, check marks, submenus, disabled entries).

### Findings

109. **The cursor row of every menu is dark green on dark yellow, a pair with very little contrast** - Severity: **Medium**. Kind: accessibility.
   - Where: [ColorScheme.cs:30](../../iConsole/Display/ColorScheme.cs) and `:31` (`SelectedFocusedForeground = Color.DarkGreen`, `SelectedFocusedBackground = Color.DarkYellow`), [ThemeService.cs:40](../../iConsole/Services/ThemeService.cs) to `:45` (the Dark theme overrides only `Background` and `Foreground`, so it keeps the pair), [MenuItem.cs:746](../../iConsole/Controls/MenuBar/MenuItem.cs), [ContextMenu.cs:285](../../iConsole/Controls/ContextMenu.cs), [Table.cs:287](../../iConsole/Controls/Table.cs); 41 files in `iConsole` and `iTerminal.Core` read `SelectedFocusedBackground`. The Mainframe theme uses black on bright green and is not affected. Survey item 106 (WCAG 1.4.11).
   - Problem: the colours are the terminal's own palette entries (`AnsiRenderer.cs:71` maps `DarkGreen` to code 32 and `DarkYellow` to 33). With the Windows Terminal Campbell palette as I recall it (19,161,14 on 193,156,0) the contrast ratio is about 1.3:1, and about 1.3:1 with the classic xterm palette (0,205,0 on 205,205,0), against the 3:1 that WCAG asks of a state indicator. A person with low vision, or anyone on a washed-out display, cannot see which entry Enter will run. In a menu the `<…>` marks help; in tables and lists nothing else marks the row. Heuristic: Accessibility, Visibility of status.
   - Improvement: choose a default `SelectedFocused` pair that the 16-colour palettes keep apart (for example black on cyan or white on dark blue; the decision is a visual one), and add a unit test in `iConsole.Test` that computes the ratio of every theme's selection pairs from the xterm and Campbell palettes and fails below 3:1. Give the Dark theme its own pair, since it inherits this one.
   - Effort: S. **Unverified**: the ratios are my arithmetic from palette values I recall; a render dump or a screenshot in the two palettes would confirm them. Terminal palettes are user-defined, so the test can only guard the common ones.

79. **A menu entry cannot be disabled, and a command that cannot run closes the menu and says nothing** - Severity: **Medium**. Kind: usability, feedback.
   - Where: [MenuItem.cs:439](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:441` (`command.RunAsync(null)` and then `CloseWholeMenu()`; the result is ignored), [Command.cs:54](../../iConsole/Commands/Command.cs) to `:80` (`RunAsync` returns false when `CanExecute` is false, and swallows an exception into the command log), [ContextMenuItem.cs:49](../../iConsole/Controls/ContextMenuItem.cs) (`IsEnabled`, which `MenuItem` lacks), [FileContextMenu.cs:129](../../iTerminal.Core/Controls/Contents/FileContextMenu.cs) to `:141` (the panel menu already hides what cannot run).
   - Problem: Edit and File entries that need a file (Copy, Delete, Compress) or a drive that is not there are drawn as if they could run. The file keys say "Nothing selected" (`NothingToActOnTest`), but an entry that runs the same command from the menu may close the menu with no message, and a command that throws leaves no sign on screen. Heuristic: Feedback and visibility of status, Error prevention and recovery (Nielsen heuristics 1 and 9, Survey 1).
   - Improvement: when the drop-down opens, mark entries whose `CanExecute()` is false as disabled (drawn faint, skipped by Up and Down, as `ContextMenu` does); and when `RunAsync` returns false or throws, raise a toast through `INotificationService`. Measure the cost of 60 `CanExecute` calls on open first.
   - Effort: M. **Unverified**: which menu commands refuse without their own message; a `ConsoleAppDriver` test that chooses Copy from the Edit menu on the `..` row would show it.

78. **The menu bar shows its Ctrl+letter only by colour, and a translated title often has no such letter** - Severity: **Medium**. Kind: accessibility, localization.
   - Where: [MenuItem.cs:677](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:692` (the hint cell is `SelectedFocusedForeground` on `Background`, `:683` to `:685`), [ConxelString.cs:196](../../iConsole/Display/ConxelString.cs) to `:217` (sets foreground and background of one cell; no underline), [ContextMenu.cs:304](../../iConsole/Controls/ContextMenu.cs) to `:312` (the context menu underlines), [ToolsMenuItem.cs:70](../../iTerminal.Core/Controls/MenuBar/ToolsMenuItem.cs) (`HotKeyChar = 'T'`), `FileMenuItem.cs:65`, `EditMenuItem.cs:33`, `NavigateMenuItem.cs:36`, `AboutMenuItem.cs:22`; `Menu.Tools` is "Werkzeuge" in German and "Eszközök" in Hungarian, `Menu.File` is "Datei", Hungarian `Menu.Help` is "Súgó". Console survey item 147; Survey 1 item 105 (WCAG 1.4.1).
   - Problem: the only sign that Ctrl+F, Ctrl+E, Ctrl+N, Ctrl+T and Ctrl+H open the menus is one letter in a different foreground colour, and the colour is dark green on bright blue in the Default theme, which is hard to see (finding 109). On a 16-colour or monochrome terminal it can look the same as its neighbours. When the translated title has no such letter (Datei, Werkzeuge, Eszközök, Súgó) `IndexOf` finds nothing and nothing is highlighted, while the key stays fixed. Heuristic: Accessibility (no colour-only meaning), Discoverability.
   - Improvement: let `HighlightHotKey` also set `IsUnderline` (as `ContextMenu` does), and when the title lacks the letter draw a suffix such as `Werkzeuge(T)` in the bar. The width code in `TerminalMenuBar.OnInitializeLayout` and the click code in `MenuBar` read `Text.Length`, so keep the suffix inside the title text, not in the draw only.
   - Effort: S to M. Related: the `&` marker for menu titles (console survey item 147) would give each language its own visible letter, but the keys would then differ by language, which `key-patterns.md` argues against; keep the key fixed and show it.

76. **`ContextMenu` cannot scroll, so a menu taller than the screen is cut and the cursor can leave the screen** - Severity: **Medium** (the long panel menu is on it). Kind: resilience to size.
   - Where: [ContextMenu.cs:345](../../iConsole/Controls/ContextMenu.cs) to `:356` (`PrepareToOpen` clamps the height to the screen), `:281` (the draw loop stops at `ContentSize.Height`), `:360` to `:370` (`Move` steps over all items, not only the drawn ones). `MenuItem` already solves this for its drop-down (`VisibleRowCount` at `MenuItem.cs:170`, `KeepSelectionVisible` at `:187`, the `▲`/`▼` marks at `:754` to `:757`).
   - Problem: the width and height are limited to the screen, but the list is not windowed. Entries past the last row are not drawn, and Down still selects them, so Enter can run a command nobody can see. Heuristic: Resilience to size, Visibility of status.
   - Improvement: add a first-visible index to `ContextMenu`, keep the selection inside it, draw the `▲`/`▼` marks as `MenuItem` does, and scroll on the mouse wheel. Test: 30 entries in a 10-row screen, Down to the last, the last row is drawn.
   - Effort: S to M. **Unverified** at run time: read from the draw loop and `Move`.

74. **The panel menu is one long unsorted run of text rows, with no groups or letter keys** - Severity: **Medium**. Kind: usability.
   - Where: [FileContextMenu.cs:52](../../iTerminal.Core/Controls/Contents/FileContextMenu.cs) to `:94` (no `ContextMenuItem.Separator()` and no `&` hot keys; the key hint is padded into the label text). The earlier clipping part is now handled by the height clamp in `ContextMenu.PrepareToOpen` (finding 76 keeps what is left).
   - Problem: on a local file with three open-with and three edit-with programs the list can reach about 27 rows (Open, six programs, and up to 20 commands from View to Properties). There is no gap between "look at it", "change it", "pack it" and "dangerous" (Delete, Secure wipe sit between Move and Properties with no break), and no letter picks an entry although `ContextMenu` supports both. Heuristic: Error prevention (a destructive entry beside harmless ones), Efficiency.
   - Improvement: use `ContextMenuItem.Separator()` between the groups the source comment already names, and give the common entries `&` hot keys (V, E, C, M, D). Test at 80x24 with a file that has six associations.
   - Effort: M.

77. **The drop-down menus have no letter jump, page keys or mouse wheel** - Severity: **Low**. Kind: usability, efficiency.
   - Where: [ToolsMenuItem.cs:84](../../iTerminal.Core/Controls/MenuBar/ToolsMenuItem.cs) to `:187` (about 15 top-level rows, then six submenus: Files, Media, Network, Office, Games, System), [MenuItem.cs:623](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:647` (Up, Down, Enter, Space, Home, End, Left, Right, Esc; no PageUp or PageDown, no letter jump), [MenuBar.cs:47](../../iConsole/Controls/MenuBar/MenuBar.cs) to `:97` (clicks only: no wheel, no hover), [ContextMenu.cs:207](../../iConsole/Controls/ContextMenu.cs) and `:406` (the context menu does have letter jump and hot keys). Console survey item 147; Survey 1 item 101.
   - Problem: on 80x24 the top level of Tools still shows about 20 rows with the six submenus at the bottom, and a mouse user cannot scroll a drop-down at all. Reaching "Tetris" is Tools, Down to Games, Right, then Down presses. The key hint line of an open menu (`MenuItem.cs:595` to `:603`) does not name the command palette (Shift+F1), which is the real fast path; the Help menu lists it. Heuristic: Efficiency, Discoverability, Consistency (the context menu jumps by letter, the menu does not).
   - Improvement: in `MenuItem.HandleKeyEventAsync` add PageUp, PageDown and a first-letter jump (the code of `ContextMenu.JumpToLetter`, moved to a shared helper in `iConsole`), handle `WheelDelta` and hover next to `HandleDropDownClickAsync`, and add "Shift+F1 Command palette" to the open-menu hints. Test: Tools menu at 80x24, press "G" on the top level, the cursor is on Games.
   - Effort: M.

83. **`MenuItem` and `ContextMenu` differ on Esc and on wrap-around** - Severity: **Low**. Kind: consistency.
   - Where: [MenuItem.cs:645](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:647` (Esc calls `CloseWholeMenu`; the key goes to the deepest open submenu first), `:393` and `:419` (Up and Down wrap), [ContextMenu.cs:360](../../iConsole/Controls/ContextMenu.cs) to `:370` (no wrap) and the class remark that Left or Esc closes a submenu (`ContextMenu.cs:16`); `CLAUDE.md` asks for Esc to close one layer at a time.
   - Problem: the Tools menu has six submenus, so Esc in a submenu closes the submenu, the Tools menu and the bar at once, while Left closes one level and the same key in a context menu closes one level. The wrap-around differs too, and the Tools menu test relies on it. Heuristic: Consistency, Keyboard and focus (Nielsen heuristic 3, user control). **Unverified** at run time: read from the key handler; a `ConsoleAppDriver` test that opens Tools, Games and presses Esc would show it.
   - Improvement: make `MenuItem` Esc close the open submenu first (as Left does, `CloseOrRetreat` at `:493`) and the bar next; pick one wrap rule for both menus and note it in `ui-framework.md`.
   - Effort: S.

75. **Two words in the panel menu are not translated: "Open" and the English command titles** - Severity: **Low**. Kind: localization.
   - Where: [FileContextMenu.cs:52](../../iTerminal.Core/Controls/Contents/FileContextMenu.cs) (`("Open", "Enter", open)`; there is no `Ctx.Open` key in the `.resx` files), `:75`, `:92` and `:93` (`null` title, so the command's English `Title` is used for Open with, Git pull and Git sync).
   - Problem: the menu is otherwise localized (`Ctx.*` keys), so a German user sees "Open" first and untranslated entries after. Heuristic: Consistency.
   - Improvement: add `Ctx.Open`, `Ctx.GitPullRebase` and `Ctx.GitSync` to all six `.resx` files in sorted position and pass them as titles; reuse the `Menu.*` key for Open with if one exists.
   - Effort: S.

82. **Menu widths and click positions count characters, not cells** - Severity: **Low**. Kind: resilience to content.
   - Where: [MenuBar.cs:71](../../iConsole/Controls/MenuBar/MenuBar.cs) and `:83`, [MenuItem.cs:69](../../iConsole/Controls/MenuBar/MenuItem.cs), `:86`, `:147`, [TerminalMenuBar.cs:454](../../iTerminal.Core/Controls/MenuBar/TerminalMenuBar.cs), [ContextMenu.cs:326](../../iConsole/Controls/ContextMenu.cs) and `:338`, [FileContextMenu.cs:102](../../iTerminal.Core/Controls/Contents/FileContextMenu.cs). `TextWidth.Of` and `TextWidth.Fit` exist in `iConsole/Display/TextWidth.cs` and `CsvGrid` already uses them.
   - Problem: a title or an entry with a wide character (a CJK or emoji name from a plugin or a program name in "Open with") is counted as one cell, so the drop-down is too narrow and a click lands on the wrong title. The six shipped languages are all narrow, so nothing is wrong today. Heuristic: Resilience to content.
   - Improvement: replace `.Length` with `TextWidth.Of` in the width and hit-test code, and pad with the same helper. Test: a title with two wide characters, the drop-down has the right width and a click on its last cell opens it.
   - Effort: S.

81. **Draw of an open drop-down and of a context menu allocates on every frame** - Severity: **Low**. Kind: performance.
   - Where: [MenuItem.cs:81](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:86` (`GetEntryColumns`: a LINQ filter, a `ToList` and two `Max` calls over `HotKeyText`, called at `:144` and again in `Draw`), `:42` (`HotKeyText` substrings the label or formats the command's chord with a new list), [ContextMenu.cs:322](../../iConsole/Controls/ContextMenu.cs) to `:329` (`Measure`: LINQ and a list on every draw, called at `:280`), and `ContextMenuItem.cs` (`Text`, `HotKey` and `HotKeyIndex` each parse the title again).
   - Problem: with the Tools menu open the pass does about 120 small allocations per frame for text that does not change while the menu is open. The cost is small against the 200 ms budget, but the menu is redrawn on every frame the layer is repainted. Heuristic: Performance.
   - Improvement: compute the column widths and the formatted entries once in `OpenMenu` (and again in `Localize`), and cache the parsed title in `ContextMenuItem`. Measure before and after with the profiler agent before spending time on it.
   - Effort: S. **Unverified**: no timing was taken.

80. **Ctrl+H opens the Help menu, and some terminals send that byte for Backspace** - Severity: **Low**. Kind: usability, consistency with the key rules.
   - Where: [AboutMenuItem.cs:22](../../iTerminal.Core/Controls/MenuBar/AboutMenuItem.cs) (`HotKeyChar = 'H'`), [TerminalInputUtf8Decoder.cs:793](../../iConsole/Inputs/TerminalInputUtf8Decoder.cs) (0x7F is Backspace) and `:805` (every other byte below 0x20 becomes Ctrl plus letter, so 0x08 is Ctrl+H; the CSI-u path at `:322` does decode 8 as Backspace), the key rule for Ctrl+M in `CLAUDE.md`.
   - Problem: the project already avoids Ctrl+M because a TTY sends the same byte as Enter. Ctrl+H is the same case for Backspace on terminals whose Backspace sends 0x08 (some serial and older SSH set-ups). There Backspace in a place that does not consume it would open the Help menu. Heuristic: Keyboard and focus.
   - Improvement: record it in `key-patterns.md` and check on such a terminal with a key trace. If confirmed, decode 0x08 as Backspace when no Ctrl was reported another way, and leave the Help menu on F1 and Ctrl+Shift letters.
   - Effort: S. **Unverified**: no terminal with a 0x08 Backspace was available; a key trace would confirm what arrives.

### What works well

- The drop-down is lifted one layer above the screen on open and put back on close (`LiftAboveTheScreen`), so a panel repaint cannot paint over a menu that holds the keyboard; the bug behind it is documented in `key-patterns.md`.
- On a short screen the drop-down shows a window of its entries with `▲` and `▼` in the right border, keeps the selection in view, and ends on its bottom border; `ToolsAndMenusTest` checks it at 80x24.
- Entries show the key after a tab, taken from the command (`KeyDisplayText`), so a label cannot drift from the real key; the selected row keeps its `<…>` marks for a monochrome terminal.
- A menu mnemonic gives way to a command bound to the same chord only when that command can run (`MenuItem.cs:555`, #871), and Ctrl+E is tested not to open the Edit menu while the unit converter owns it.
- `FileContextMenu` offers only what `CanExecute` allows and nothing on the `..` row, on a container row or on the music drives, and builds its list from the commands so it cannot disagree with the keys.
- The Help menu lists the command palette with its key (`AboutMenuItem.cs:26`), and the palette finds a command by name, which is the searchable-help pattern for commands (Survey 1 item 101).
- The top bar drops the optional indicators in a fixed order when the screen is narrow (`TerminalMenuBar.OnInitializeLayout`), and picks up language and indicator changes from `OnIdle` without a restart.
- `ContextMenu` has a complete contract: hot keys, check marks, submenus, disabled entries, the entry runs after the menu has closed and focus is back; its disabled rows are dimmed as well as recoloured (`ContextMenu.cs:294`), so the state is not carried by colour alone.

### Research cross-reference

- Console survey item 147 (hot-key marker in a caption): confirmed as a gap for the menu bar. This review adds an accessibility angle (finding 78: colour-only hint, translated titles without the letter), and ranks the visible Ctrl+letter hint above the `&` marker, because the Ctrl+letter keys are fixed by design.
- Library comparison items 3 and 26 (colour capability, `NO_COLOR`, a high-contrast theme) and console overview item 3: confirmed still missing (no `NO_COLOR` or `COLORTERM` in `iConsole/`, the renderer writes the 16 ANSI colours only). Finding 109 ranks a contrast check of the default selection pair above a new high-contrast theme, because the default theme is what every user starts with.
- Library comparison item 19 (sub-menus and checked entries, "documented as not built") and the source disagree: `ContextMenu` has submenus, check marks and hot keys (`ContextMenuItem.cs:57`, `:62`), and `MenuItem` supports nested entries but has no check marks or hot keys inside a drop-down. The research document was not edited.
- Survey 1 items 99, 101 and 105 to 107 bear on this scope; item 101 (a searchable key list) is the palette plus F1 and needs no new menu.
- No AI or security research item needs a menu screen. Plug-ins that add commands (the Plugin manager) land in the Tools menu; the group submenus (`IToolsMenuContribution.Group`) absorb them.
- Needs a layout decision first: the pair for finding 109 (a visual choice that touches every list), and where the palette hint goes in the open-menu key line (finding 77).

### Suggested order

1. Quick wins (S): finding 109 (two colour values and a ratio test), finding 75 (three `.resx` keys), finding 83 (Esc and wrap rule), finding 82 (`TextWidth`), finding 80 (check on a 0x08 terminal), finding 81 (cache the columns).
2. Medium: finding 78 (underline and suffix), finding 79 (disabled entries and a toast), then findings 76 and 74 as one sequence (the scroll window in `ContextMenu`, then groups and hot keys on the panel menu), then finding 77 (page keys, letter jump, wheel).

## F3 viewer log history

Scope: the log history added to the F3 viewer in #833: `ViewerOlderLogCommand` and `ViewerNewerLogCommand` (Ctrl+PageUp and Ctrl+PageDown), `FileViewerDialog.ShowLogAsync`, `LogFileHistoryService`. Picked because it is the one UI change since the menus pass that adds keys to an existing dialog. Reviewed on 2026-11-23 on branch `remote-form-formpanel` at commit 8058bc30 and re-reviewed on 2026-11-30 at commit 4066eee1: both findings are still open and their lines are current. Read: the five files above, the viewer's `GetKeyHints` and title hints, `media-and-documents.md` (log history), the Calendar's use of the same chords. Not done: no run-time check, no app launch, no tests run. The same pass also checked the Tools menu grouping (#819) and the Tools | Media submenu (#834) against findings 77 and 83, and found nothing new to report on them; see the menus section.

### Summary

- The feature is small and sound: only local `.log` files enter the history, a stepped-to file that no longer exists is skipped, the switch is not recorded (the order stays), the command is disabled when there is no neighbour, and the titles are localized in all six files.
- The weak spot is discoverability: the keys appear nowhere on screen (finding 84). Ctrl+PageUp is also a tab-switch key in some terminal emulators (finding 85).

### Findings

84. **The log history keys are not shown in the viewer's key hints or title, and a step with no neighbour does nothing visible** - Severity: **Low**. Kind: usability (discoverability).
   - Where: [FileViewerDialog.cs:383](../../iConsole/Dialogs/FileViewerDialog.cs) to `:396` (`GetKeyHints` lists Esc, F4, F8, F3, Ctrl+F3 and F6, not Ctrl+PageUp or Ctrl+PageDown), `:358` (the title hint string `Viewer.TitleHints`), [ViewerOlderLogCommand.cs:14](../../iConsole/Commands/ViewerOlderLogCommand.cs) (`CanExecute` is false when there is no older log), [LogFileHistoryService.cs:54](../../iTerminal.Core/Services/LogFileHistoryService.cs).
   - Problem: a user who opens `app.log` has no sign that a history of the last logs exists, or which key steps through it. Once there, the title does not say "2 of 5", and a key press at the end of the list does nothing and says nothing. Heuristic: Discoverability, Feedback and visibility of status.
   - Improvement: in `GetKeyHints` yield "Ctrl+PageUp/PageDown" with a new `Hint.OlderNewerLog` text (six `.resx` files) while `IsShowingLog` and the history has a neighbour, as `CalendarDialog` does for its year keys (`CalendarDialog.cs:153`). Optionally add the position to `ComposeTitle`. Test: a viewer on a `.log` with two logs in the history lists the hint; on a `.txt` it does not.
   - Effort: S.

85. **Ctrl+PageUp and Ctrl+PageDown are tab-switch keys in some terminal emulators** - Severity: **Low**. Kind: usability, consistency with the key rules.
   - Where: [ViewerOlderLogCommand.cs:12](../../iConsole/Commands/ViewerOlderLogCommand.cs), [ViewerNewerLogCommand.cs](../../iConsole/Commands/ViewerNewerLogCommand.cs), `key-patterns.md` (chords the host leaves alone).
   - Problem: GNOME Terminal and some other emulators use Ctrl+PageUp and Ctrl+PageDown to switch their own tabs, so the app may never see the key there. The user can rebind the command in `keymap.json`, but no hint says so. Heuristic: Keyboard and focus, Consistency. **Unverified**: external; confirm with `ITERMINAL_KEY_TRACE=1` in GNOME Terminal and Konsole.
   - Improvement: if the trace shows the keys do not arrive, add a second default chord (a Ctrl+Shift letter pair, not Alt+letter) or put "Older log" and "Newer log" in the viewer's key hints with the rebind note. Otherwise only document the hint of finding 84.
   - Effort: S.

### What works well

- The history is bounded, per run, local-only and skips files that were deleted, so the keys never open a failing path.
- `ShowLogAsync` resets follow mode and the scroll position as a fresh open does, and does not reorder the history, so repeated Older and Newer presses are predictable.
- The viewer reads the panel model with `GetFocusedModel() ?? GetLastContentModel()`, the dialog rule in `CLAUDE.md`.

### Research cross-reference

- No research item covers a log viewer history. Console survey items on viewer controls are unaffected.

### Suggested order

1. Finding 84 (hints), then finding 85 after a key trace.

## List-and-form dialogs: contact manager, environment variables editor, workspace manager

Scope: three dialogs that share one shape, a list with single-letter keys (N, E, D, S, R, U, `/`) and a one-line form or question under it: `ContactManagerDialog` (Ctrl+Shift+K), `EnvironmentVariablesDialog` (Ctrl+Shift+H) and `WorkspaceManagerDialog` (Ctrl+Shift+F2). They were picked because none of the earlier scopes covers them (the dialog-set pass named the table family but not these three), because they are a copy of each other's pattern, so one fix pattern reaches all three, and because the remote connection form (fixed earlier, now a `FormPanel`) already shows the target design. Reviewed on 2026-11-24 on branch `fix/build-warnings-3` at commit c5c693b3 and re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every finding was checked against the source and its line numbers updated; finding 87 is mostly fixed and cut down to what is left. Read: `CLAUDE.md`, `ui-framework.md` and `key-patterns.md` (Esc and overlay rules), `dialogs.md` (the three sections), the source of the three dialogs, `Contact.cs` (store and validation), `WorkspaceService.cs`, `WorkspaceLayoutService.cs`, `SessionEnvironment.cs`, `SystemSettingsValidator.cs`, `TextWidth.cs`, `PopUpWindow.CenterInParent`, and the research overviews (the console overview touches the scope: items 141 and 144, the `FormPanel` and `PasswordBox` entries; the security and AI overviews have no item on these dialogs). The resource keys the three dialogs read all exist in the six `.resx` files (a script check). Not done: no run-time check, no app launch, no tests run, no render dump; the tests under `iTerminal.Core.Test/Dialogs/Contacts`, `EnvVars` and `Workspaces` were not read. Findings that rest on reading alone are marked **unverified**.

### Summary

- The three dialogs follow the project's hard rules well: whole-rectangle painting, the environment editor never touches the registry or a file on the UI thread, destructive actions ask first, a dialog is clamped to the terminal, and the highlight follows the item by id or name.
- Biggest problems: the contact list re-reads, filters and sorts the whole store once per compared row (finding 86), the environment editor has no list editor for a long value such as `Path` (finding 87), and all three forms are append-only text with no cursor, where the remote connection form already uses `FormPanel` (finding 88).
- The y/n question behaves differently in each dialog: in the workspace manager "n" opens the save form (finding 89), in the other two Esc closes the whole dialog (finding 94).
- Text that is not localized or not width-aware sits in the same few places (findings 91 and 92).

### Findings

86. **The contact list sorts the whole store once per row on every draw and every cursor key** - Severity: **High**. Kind: performance. **Unverified** (cost not measured).
   - Where: [ContactManagerDialog.cs:105](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) (`Visible` calls `_store.Find` on each read), `:107` to `:114` (`Selected` reads `Visible`), `:391` (`visible.ToList().FindIndex(c => c.Id == Selected?.Id)` in `FirstVisibleIndex`, called from every `Draw`), `:486` (the same lambda in `MoveSelection`, called from every Up, Down, PageUp, PageDown and wheel step), [Contact.cs:84](../../iTerminal.Core/Model/Contacts/Contact.cs) to `:92` (`Find` filters, sorts by name and email, and copies to a new list on every call).
   - Problem: `Selected?.Id` sits inside the predicate, so it is evaluated for every contact the search walks past, and each evaluation runs `Find`, a filter plus a two-key sort. For a highlight at row k of n contacts the cost is about k sorts of n items, per frame and per key. A few hundred contacts are fine; a few thousand (an imported address book) put the key handler and `Draw` past the 200 ms budget, and holding Down repeats it. Heuristic: Performance.
   - Improvement: read `Selected?.Id` once into a local before the lambda (an S change that removes the factor k). Then keep the sorted, filtered list the way `EnvironmentVariablesDialog.VisibleList` does (`:249`: rebuilt only when the rows or the filter changed), keyed on a change counter in `ContactStore` that `Add`, `Update` and `Remove` move. Test: a store of 3 000 contacts, highlight on the last, one `HandleKeyEventAsync(Down)` and one `Draw` each under 200 ms (assert on `PhaseDurations`), plus a test that the list refreshes after an add.
   - Effort: S for the local, M with the cache.

87. **A path-list variable such as `Path` is edited as one long string** - Severity: **Medium**. Kind: usability.
   - Where: [EnvironmentVariablesDialog.cs:920](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:1010` (the form shows the end of the value; the detail shows the start, both wrapped, with "…" where cut), `:1080` (`Wrap`), `:41` and `:65` (the field limit, `SystemSettingsValidator.MaxWindowsValueLength` on Windows), `:491` to `:498` (the form appends and removes only at the end, finding 88).
   - Problem: since #894 the highlighted value wraps over several rows and ends with "…" when cut, list rows that are cut end with "…", the form shows the end of the value and takes up to 32 766 characters. What is left is that `Path`, `LD_LIBRARY_PATH`, `PSModulePath` and the like are lists of folders joined by `;` or `:`: changing one entry in the middle means deleting everything after it and typing it again (finding 88), and nothing shows the entries one by one. Heuristic: Efficiency, Error prevention.
   - Improvement: for a path-list variable (a name ending in `PATH`), a second step lists its entries with the separator of the system, so one entry can be added, moved or removed; it needs a layout decision first (inline rows or a second dialog; console survey item 144). Check the sentence in `dialogs.md` ("the highlighted one shown in full under the list") against the wrapped detail, which still cuts a very long value with "…".
   - Effort: L.
   - Status: partly fixed (#894); the path-list editor is open.

88. **The three forms are append-only text: no cursor, no selection, no copy, and Esc throws the typed text away** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [ContactManagerDialog.cs:231](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) to `:303` (`_values[_field] += keyEvent.KeyChar` at `:294`, Backspace removes the last character at `:287`, Esc at `:262` discards, the cursor is a drawn `_` at `:604`), [EnvironmentVariablesDialog.cs:435](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:498` (the same, `:498`, `:491`, `:467`), [WorkspaceManagerDialog.cs:288](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:365` (Left, Right, Home and End only clear the "selected" flag and move nothing, `:336` to `:340`). Reference: [RemoteConnectionManagerDialog.cs:71](../../iTerminal.Core/Dialogs/Remote/RemoteConnectionManagerDialog.cs) (`FormPanel` of `TextBox` fields). Console survey items 141 (undo in `TextBox`) and 144 (editable list).
   - Problem: a typo in the middle of an email, a `Path` entry or a name means deleting everything after it and typing it again. Left and Right do nothing (the workspace form says "End/arrows keep it to edit" in `dialogs.md`, but no key moves a cursor). There is no selection, no Ctrl+C, and Ctrl+A is ignored. Esc drops a long edit with no question, although the remote form asks "Discard the changes? (y/n)" when something changed. Heuristic: Consistency, Efficiency, Error prevention.
   - Improvement: build each form from a `FormPanel` with `TextBox` fields, attached with `AddControl` only while the form is open, as the remote dialog does: five fields for a contact, name and value for a variable (name disabled while changing), one field for a workspace name (`SelectAll()` on open replaces the hand-made "selected" flag). Keep the field-by-field Enter flow through the form's own key handling. Ask "Discard the changes? (y/n)" on Esc when a field differs from its start value, reusing the snapshot comparison from the remote dialog. Test: a character typed in the middle of a field; copy and paste between fields; Esc on an unchanged form goes straight back, on a changed one asks.
   - Effort: M per dialog.

89. **In the workspace manager, answering "n" to a delete or update question opens the save form** - Severity: **Medium**. Kind: usability, error prevention.
   - Where: [WorkspaceManagerDialog.cs:197](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:213` (a non-y key clears the question and then falls through to the key switch), `:262` to `:265` (`n` is a save key), `:247` to `:258` (a digit switches workspace), `:603` (the question says "any other key keeps it"), [ContactManagerDialog.cs:153](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) to `:165` (the sibling consumes the key).
   - Problem: the prompt is a y/n question. A user who types "n" to keep the workspace gets the save-as form, one who types "d" is asked again, and a digit key switches to another workspace and closes the dialog. The prompt text says any other key keeps it; the source also runs that key. Heuristic: Error prevention, Consistency with the contact and environment dialogs, which only withdraw the question.
   - Improvement: when `_pending` is set, treat every key except y as "withdraw and stop": set `_pending = Pending.None`, call `StateHasChanged` and return true, as the contact dialog does. Keep Esc as it is (`:173`). Test: with the delete question up, "n", "d", "5" and Down each leave the list and the dialog unchanged and the workspace in place.
   - Effort: S.

90. **Restoring a workspace checks the folders with blocking calls on the key path and shows no busy state** - Severity: **Medium**. Kind: performance, feedback. **Unverified**.
   - Where: [WorkspaceLayoutService.cs:83](../../iTerminal.Core/Services/Workspaces/WorkspaceLayoutService.cs) to `:86` (`Directory.Exists` and `File.Exists` before the first `await`), [WorkspaceService.cs:156](../../iTerminal.Core/Services/Workspaces/WorkspaceService.cs) to `:175` (`RestoreAsync`), [WorkspaceManagerDialog.cs:182](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:186` and `:513` to `:534` (the handler awaits the restore after closing the dialog; the toast comes only at the end).
   - Problem: a workspace that holds a mapped network drive, a UNC path or an NFS mount that is gone makes `Directory.Exists` wait for the system timeout (many seconds on Windows) inside the key handler's synchronous part. The dialog has already closed, so the screen shows the old panels and nothing says a restore is running. A slow remote panel does the same through `SetUrlAsync`. Heuristic: Performance (key handler 200 ms), Feedback and visibility of status.
   - Improvement: run the existence check as `await Task.Run(...)` with a short timeout (a timeout adds the "no longer exists" problem to the list that the toast already reports), and notify "Restoring 'X'…" when the restore starts through the existing `INotificationService`. Confirm with a `ConsoleAppDriver` test whose layout service blocks, asserting that the key handler returns within 200 ms.
   - Effort: S to M.

91. **Messages built in the services and a few labels are English literals, and the form picks its field by matching English words** - Severity: **Medium**. Kind: localization.
   - Where: [Contact.cs:34](../../iTerminal.Core/Model/Contacts/Contact.cs), `:43`, `:50` (the three `Validate` messages), [ContactManagerDialog.cs:431](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) to `:433` (`error.Contains("email")`, `Contains("phone")`), [WorkspaceManagerDialog.cs:711](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:716` (`DescribeBar`: "command line", "full-screen terminal", "AI bar"), [WorkspaceLayoutService.cs:85](../../iTerminal.Core/Services/Workspaces/WorkspaceLayoutService.cs) and `:95` ("Left panel", "no longer exists", "could not open"), [SessionEnvironment.cs:24](../../iTerminal.Core/Services/SystemSettings/SessionEnvironment.cs), `:44`, `:57` ("X was set. Only iTerminal and the programs it starts see it…"), and the key label "Any other key" at [ContactManagerDialog.cs:132](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs), [EnvironmentVariablesDialog.cs:318](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and [WorkspaceManagerDialog.cs:143](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs).
   - Problem: a German user sees the English validation text, the English words in the workspace detail line and in the "back, except:" toast, and the English success message after changing a session variable. Once the contact messages are translated, the `Contains("email")` test stops working, and the cursor no longer jumps to the field at fault. Heuristic: Consistency (text), Localization.
   - Improvement: give `Contact.Validate` a result that names the field (an `out` field index or a small enum next to the message), so the dialog never reads the text; take every message from `UiText.Get` with a key in all six `.resx` files in sorted position (the `SysVal.*` messages are the model). Use `DescribeBar` keys, translate the three layout-service problems, and use one localized "Any other key" label shared by the three dialogs. Test: switch the language to `de` and assert the contact error and the bar name differ from English.
   - Effort: S to M.

92. **Names, emails and values are cut and padded by UTF-16 length, so CJK, emoji and accented text misalign** - Severity: **Medium**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [ContactManagerDialog.cs:644](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) (`Fit`) and `:647` (`Put`), [EnvironmentVariablesDialog.cs:1102](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and `:1105`, [WorkspaceManagerDialog.cs:743](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`Clip`) and `:750` (`Put`), [TextWidth.cs:95](../../iConsole/Display/TextWidth.cs) (`Fit` counts wide characters as two columns). Related findings: 4 (controls) and 25 (folder selector).
   - Problem: a contact named in Chinese or Japanese takes two columns a character, so its row is wider than its column, the email column moves right, and the right edge of the row is cut by the renderer. A workspace or variable name with an emoji does the same. Contacts are the most likely place in the app for non-Latin text. Heuristic: Resilience to content.
   - Improvement: replace each local `Fit`, `Clip` and the clipping half of `Put` with `TextWidth.Fit` (and `TextWidth.Of` for the width of the count at `ContactManagerDialog.cs:554`), the change `CsvGrid` already had. A table conversion (finding 93) gives the same result through `Table<T>`. Test: a row with `日本語` in the name column keeps the email at the same column as an ASCII row.
   - Effort: S per dialog.

93. **The three lists are hand-painted tables, and the workspace header is already out of line with its rows** - Severity: **Medium**. Kind: consistency, maintainability. Same family as finding 68. The header offset is **unverified** (counted by hand, not rendered).
   - Where: [ContactManagerDialog.cs:539](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) to `:593`, [EnvironmentVariablesDialog.cs:764](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:870`, [WorkspaceManagerDialog.cs:632](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (a translated header string with its spaces baked in) against `:649` and `:666` (column widths computed: `folderWidth` is 19 at the dialog's 80 columns).
   - Problem: the workspace header places its arrow at column 45 of the row and the rows place theirs at column 53, and a translated header (one resource string) breaks the alignment again. None of the three lists has a scroll bar, a sort by header, or a mouse path beyond a click and the wheel; each dialog re-implements scrolling, mouse hit-testing (`ContactAt`, `VariableAt`, the click maths at `:380`) and highlight-by-id. Heuristic: Consistency, Maintainability.
   - Improvement: convert in this order, each with its own tests and localized column headers in six `.resx` files: the environment variables (`Table<SystemEnvironmentVariable>`, a `SortRequested` on Name; `_loaded` becomes `EmptyText`), the contacts (`Table<Contact>`, the highlight by id stays through `ReplaceAll`), the workspaces (`Table<Workspace>` with the mark, number, name and two location columns). The filter, forms and status lines stay. The `1-9` keys of the workspace list stay as they are.
   - Effort: M per dialog.

94. **Esc during a y/n question closes the whole dialog in the contact and environment dialogs** - Severity: **Low**. Kind: consistency, keyboard and focus.
   - Where: [ContactManagerDialog.cs:154](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) to `:168` and [EnvironmentVariablesDialog.cs:340](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:352` (Esc sets `Browse` and `break`s into the dialog's own close), [WorkspaceManagerDialog.cs:173](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:179` (Esc withdraws the question only), `CLAUDE.md` ("Esc closes one layer at a time").
   - Problem: the question is a layer, and Esc is the key people use to say "no, back out". In the contact and environment dialogs it withdraws the question and also closes the dialog behind it, so a user who started a delete and thought better loses the list position and any filter. The comment says this is on purpose; the workspace manager does the opposite, and the hint in each dialog ("Any other key: Keep") does not mention it. Heuristic: Keyboard and focus, Consistency.
   - Improvement: return true after withdrawing the question on Esc, in both dialogs, so the next Esc closes. Test: delete question, Esc, the dialog is still open and the contact is still listed; a second Esc closes it.
   - Effort: S.

95. **The workspace list reads and parses the saved JSON on every draw** - Severity: **Low**. Kind: performance.
   - Where: [WorkspaceManagerDialog.cs:626](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`_workspaces.ActiveName` inside `DrawList`), [WorkspaceService.cs:28](../../iTerminal.Core/Services/Workspaces/WorkspaceService.cs) to `:37` (takes a lock, reads the setting and calls `Read()`, which deserializes the whole list at `:190`), [WorkspaceManagerDialog.cs:117](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`_activeName` already holds the same value from `Reload`), `:572` (`Draw` holds `_sync`).
   - Problem: each frame deserializes every saved layout to learn a name the dialog already has, under the dialog's lock. With nine workspaces the cost is small, so this does not reach the budget, but it repeats on every key and every repaint, and it holds the lock that the key handler needs. Heuristic: Performance.
   - Improvement: use `_activeName` in `DrawList` (the condition at `:626` already checks it), and cache the `SameScreenAs(_now)` result per `Reload` for the rows instead of per row per frame.
   - Effort: S.

96. **Fixed colours, and the active scope is told apart by colour alone** - Severity: **Low**. Kind: accessibility. Related to finding 1.
   - Where: [EnvironmentVariablesDialog.cs:869](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) (`Color.Cyan` header), `:839` (`DrawScopes`, the scope strip: active and inactive differ only in foreground and background), [WorkspaceManagerDialog.cs:693](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`Color.DarkGreen`, `Color.DarkYellow`), `:700` (`Color.Cyan`), [ColorScheme.cs:7](../../iConsole/Display/ColorScheme.cs) (no success or warning colour).
   - Problem: cyan, dark green and dark yellow on a light theme background have low contrast and ignore the theme. On a 16-colour or monochrome terminal the scope strip shows " Session  User  Machine " with no sign of which one is active. The workspace state does carry its meaning in text and in `●` and `○`, which is the right pattern. Heuristic: Accessibility, Consistency.
   - Improvement: use `colorScheme.Foreground` bold or `SelectedForeground` for the header, and the existing `Error` and `DisabledForeground` for the two workspace notes (the text and glyph already say which is which). Show the active scope as `[User]` and the others as ` Machine `, or use `SegmentedControl` (as the remote form does). If a success colour is wanted it is a `ColorScheme` change, one place for every dialog.
   - Effort: S.

97. **Each dialog keeps two key lists, and they differ** - Severity: **Low**. Kind: consistency. **Unverified** (whether the shared footer and the dialog's own last row both appear is not confirmed).
   - Where: [ContactManagerDialog.cs:116](../../iTerminal.Core/Dialogs/Contacts/ContactManagerDialog.cs) and `:532` (`FooterText`), [EnvironmentVariablesDialog.cs:303](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and `:822`, [WorkspaceManagerDialog.cs:131](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs) and `:594`. Same pattern as finding 69 (Torrent manager).
   - Problem: `GetKeyHints` and the hand-drawn last row are written separately and already differ: the contact form footer leaves out Up/Down, the workspace question hint says "Any other key: Cancel" while its footer says "Esc keep", and the environment footer drops keys by hand with `Split("  ")` (`:830`) instead of `FitHints`. Heuristic: Consistency, Discoverability.
   - Improvement: draw the last row from `GetKeyHints()` through `StringHelper.FitHints` (it keeps the last hint, so put Esc last), as `key-patterns.md` describes for dialogs, and delete the three footer strings. A render dump of each dialog (`ITERMINAL_RENDER_DUMPS=1`) settles whether the shared footer shows as well.
   - Effort: S per dialog.

98. **Environment values are shown in clear, including tokens and keys** - Severity: **Low**. Kind: usability, privacy.
   - Where: [EnvironmentVariablesDialog.cs:871](../../iTerminal.Core/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) (`DrawRows`: every row prints its value), `:931` (the detail), [PasswordBox.cs](../../iConsole/Controls/PasswordBox.cs) and [TextBox.Masking.cs](../../iConsole/Controls/TextBox.Masking.cs) (the existing masking), console overview item 130 (secret entry, built).
   - Problem: the Session and User scopes list `GITHUB_TOKEN`, `AWS_SECRET_ACCESS_KEY`, `OPENAI_API_KEY` and the like beside `Path`, in full, on a screen that may be shared or recorded, and the values also reach a render dump. Heuristic: Error prevention, Accessibility (screen sharing).
   - Improvement: draw the value as dots when the name contains `TOKEN`, `SECRET`, `PASSWORD`, `KEY` or `PWD` (case-insensitive), and show it for the highlighted row only on a key (Space or V) that toggles a reveal, which resets when the highlight moves. The edit form uses `PasswordBox` for such a name. The filter keeps matching on the real value only for the revealed row, so a value cannot be probed one character at a time through the filter count (a decision to confirm).
   - Effort: M.

### What works well

- Nothing blocks the UI thread in the environment editor: reads and changes run on tasks, park an `Outcome` that `OnIdle` applies, a generation counter drops an overtaken read, and one change runs at a time (`EnvironmentVariablesDialog.cs:134` to `:246`). `VisibleList` is cached against the rows and the filter, the pattern finding 86 asks the contact dialog to copy.
- The highlight follows the item by id or name through a re-sort, a filter and a delete (`_selectedId`, `_selectedName`), and a saved contact that a filter would hide clears the filter.
- Every destructive action asks, and the workspace manager asks twice where a typed name would replace a saved layout (`WorkspaceManagerDialog.cs:446`). Restore failures are reported per panel and never stop the whole workspace.
- Empty and filtered-empty lists have their own text ("No contacts. Press N to add one.", "No variable matches …"), and the environment scope note says how far a change reaches on each system, which is the part users get wrong.
- The dialogs are clamped to the terminal by `CenterInParent` (`PopUpWindow.cs:212`) and their list rows shrink on a short screen (`ListRows` in the contact and environment dialogs).
- Resource keys for all three dialogs exist in all six `.resx` files; the workspace status messages go through one `Say` helper.

### Research cross-reference

- Console survey item 141 (undo and redo in `TextBox`): the three forms would gain it for free once they use `TextBox` (finding 88); ranked above its place in the "Suggested improvements" list on usability grounds, because here it is also the cursor, selection and copy that are missing.
- Console survey item 144 (editable list): the path-list editor of finding 87 is the first concrete use in the app; it needs a layout decision (inline rows or a second dialog) before it is built.
- Item 130 (secret text entry) is built as `PasswordBox`; finding 98 reuses it rather than adding a control.
- The console overview marks `FormPanel` as built; the source agrees (`iConsole/Controls/FormPanel.cs`), and the remote connection dialog uses it. No disagreement found.
- The security and AI overviews have no item for these dialogs. Finding 98 could be proposed to the security research as a screen-sharing item.

### Suggested order

1. Quick wins (S): finding 89 (consume the key), finding 94 (Esc), finding 95 (use `_activeName`), the `Selected` local of finding 86, finding 96 (colours), finding 92 (`TextWidth.Fit`).
2. High severity: finding 86 (cache the sorted list). Then finding 87 (the path-list editor), which needs a layout decision first.
3. Medium: finding 91 (messages and the field index), finding 90 (restore check), finding 88 (forms on `FormPanel`), then finding 93 (tables), finding 97 (one key list), finding 98 (masking).

## Monitoring dialogs: Task Manager, Disk usage and Process manager

Scope: the three dialogs that show something changing while the user watches: `TaskManagerDialog` (F9, Tools | Task Manager), `DiskUsageDialog` (Ctrl+Shift+F12) and `ProcessManagerDialog`. They were picked because Survey 2 (ncdu, btop, lf, yazi, Double Commander) bears on them most: each of those tools has a view of running work or of where space went, and each of the three dialogs is a hand-built list on a live data source, which the dialog-set pass named as a family (finding 68) but did not read. Reviewed on 2026-11-29 at commit 6e467c64 and re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every finding was checked against the source, all eleven are still open, and the line numbers are current. Read: `CLAUDE.md`, `ui-framework.md`, `key-patterns.md`, the Task Manager line in `file-operations.md` and the disk-usage line in `panels-and-drives.md` (there is no architecture text for the Process manager), the research overviews and `mc-parity.md` (no item covers these dialogs; the dev overview's item 8 touches the process list), the source of the three dialogs, `TaskManager`, `BackgroundTask`, `BatchOperationTask`, the task classes' `Name` and `DisplayName`, `DiskUsageService`, `ProcessService`, `Table.Draw`, `BreakdownChart`, `ColorScheme`, `ThemeService`, and the Task Manager and Disk usage tests by name. Not done: no run-time check, no app launch, no tests run, no render dump, and no timing; findings that rest on reading alone are marked **unverified**.

### Summary

- The three dialogs follow the project's hard rules where the bug history points: the scan and the process sample run off the UI thread and land through `OnIdle`, the cursor follows an item by identity, destructive keys ask first, and a narrow terminal drops columns instead of cutting names.
- The Task Manager shows what the code calls a task, not what the user asked for: a compress is `iTerminal.Core.Tasks.CompressTask`, a panel refresh is `FilePanelRefreshTask file:///…`, and no row has progress or a queued or running mark (finding 110).
- Disk usage is a read-only picture. `r` rescans from the folder the view was opened on and drops the user's place, `g` closes the dialog, and nothing deletes, so the clean-up loop is "look, close, delete, reopen, wait for a full rescan" (finding 111). The size model counts file lengths and has no guard for pseudo-filesystems (finding 112), and its bar chart can draw a slice in the background colour and has no legend (finding 113).
- The Process manager is solid but opens on a wrong message for the first sample (finding 114) and cannot act on a row (finding 116).
- No finding is High: nothing here loses data or was shown to break the 200 ms budget.

### Findings

110. **The Task Manager lists type names and English counts, with no progress and no queued or running mark** - Severity: **Medium**. Kind: usability, localization. **Unverified** at run time (read from source; the tests use a task that overrides `Name`).
   - Where: [TaskManagerDialog.cs:47](../../iTerminal.Core/Dialogs/TaskManagerDialog.cs) to `:54` (a row is `DisplayName`, with a literal `"[paused] "` prefix at `:51`), [BackgroundTask.cs:125](../../iConsole/Tasks/BackgroundTask.cs) (`Name = GetType().FullName`), `:12` (`Description`), `:49` (`Error`), `:77` (`ProgressPercentage`), `:99` (`RemainingTime`), [BatchOperationTask.cs:42](../../iTerminal.Core/Tasks/BatchOperationTask.cs) (`"{verb} {n} item(s)"`), [CompressTask.cs:28](../../iTerminal.Core/Tasks/CompressTask.cs), [ExtractTask.cs:27](../../iTerminal.Core/Tasks/ExtractTask.cs) and [FolderSyncTask.cs:30](../../iTerminal.Core/Tasks/FolderSyncTask.cs) (none sets `Name`), [FilePanelRefreshTask.cs:38](../../iTerminal.Core/Tasks/FilePanelRefreshTask.cs) (`DisplayName` is the class name and the URL), [TaskManager.cs:69](../../iConsole/Tasks/TaskManager.cs) (`Add` lists every task, refreshes included). Survey 1 item 104; Survey 2 item 128.
   - Problem: a copy from the panel reads "Copy 3 items" (in English, with an English plural), a compress reads `iTerminal.Core.Tasks.CompressTask`, and the panel's own refreshes read `FilePanelRefreshTask file:///…`. No row shows how far a task is, although `BackgroundTask` holds the percentage, the remaining time and the current step in `Description`, and no row says whether it is queued, running or paused, although Ctrl+↑/↓ works only on a queued one. The cancel question quotes the same text, so with two copies running the user cannot tell which one Del will cancel. Heuristic: Visibility of status, Error prevention (cancel the right task), Recognition rather than recall.
   - Improvement: draw each row as a state mark (queued, running, paused; words or glyphs with a text fallback), a localized name from `Subject` or the first line of `Description`, and the percentage and remaining time when `ProgressPercentage` is above zero. `BackgroundTask` already has a `Subject` ([BackgroundTask.cs:20](../../iConsole/Tasks/BackgroundTask.cs), "what the task is being done to, in a few words") that the dialog does not read; the dialog can read it and the percentage from `BackgroundTask` (the one family that implements `IBackgroundTask`) or the interface can gain both. Give `CompressTask`, `ExtractTask`, `FolderSyncTask` and the discovery tasks a localized `Name`, turn the plural in `BatchOperationTask` into a `UiText` key with its count, and fold the panel's `Priority.Background` refresh tasks into one "n background refreshes" row, or hide them. Replace the `"[paused] "` literal with a key. Add a `ScreenBuffer` test with a real `BatchOperationTask` and a `CompressTask`, not the test's `NamedTask`.
   - Effort: M.

111. **Disk usage cannot be acted on: `r` rescans the root and drops the user's place, `g` closes the dialog, and nothing deletes** - Severity: **Medium**. Kind: usability (efficiency, feedback).
   - Where: [DiskUsageDialog.cs:91](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs) to `:101` (`StartScan` sets `_current` to null, the cursor to 0 and clears `_cursorOf`), `:361` to `:363` (`R` calls `StartScan(_scan.Path)`, the folder the view was opened on), `:444` to `:462` (`GoToPanelAsync` closes the dialog), `:464` (`Close` cancels the scan). The pattern to reuse is in [DuplicateFinderDialog.cs:19](../../iTerminal.Core/Dialogs/DuplicateFinderDialog.cs) (Delete asks y/n, then moves the files to the recycle bin on a background task). Survey 2 items 123, 130 and 131.
   - Problem: a person who reads the picture wants to free the space it shows. They go three levels down to a cache folder, see that it is the problem, and then have to close the view (`g`), delete in the panel, open Ctrl+Shift+F12 again and wait for a full scan of the whole tree, landing on the top level. `r` after a deletion does the same walk and the same jump back to the top, so the dialog's own "measure again" loses the place it was meant to refresh. The footer has no word for deleting. Heuristic: Efficiency, Visibility of status, Consistency with the duplicate finder.
   - Improvement: three steps, each one `/incremental-improvement`. (1) After a rescan lands, go back down to the folder and the cursor row the user was on (keep the path list of `_current`, apply it in the `OnIdle` branch that sets `_current`); S. (2) Let `r` re-measure only `_current` with `_service.Start(_current.Path)` and replace that subtree, then correct the sizes and counts of its ancestors; M. (3) Add Delete on the row under the cursor with a y/n in the footer, moving to the recycle bin where there is one (`IFileSystemService.DeleteFolder(moveToRecycleBin: true)`, as the duplicate finder does), then re-measure the parent; M to L. The end-to-end suite needs the `SandboxServices` recycle bin, as the duplicate finder's tests do.
   - Effort: S for (1), M each for (2) and (3).

112. **The size model counts file lengths, and a scan of a whole system drive has no guard for pseudo-filesystems or other mounts** - Severity: **Medium**. Kind: usability (accuracy), performance. **Unverified** (no scan was run).
   - Where: [DiskUsageService.cs:139](../../iTerminal.Core/Services/DiskUsage/DiskUsageService.cs) (the comment: "Sizes are file lengths, not the allocated clusters"), `:144` (`EnumerationOptions`: `IgnoreInaccessible`, `AttributesToSkip = None`), `:179` (only a reparse point is skipped), `:199` (`file.Length`). Survey 2 items 129 and 130.
   - Problem: on Linux, `/proc`, `/sys` and `/dev` are plain directories, not links, so a scan started on `/` walks them. `/proc/kcore` reports a length of about 128 TiB (from memory of Linux behaviour, not measured here), which would put one row above the real contents and turn every percentage into a lie; a network mount under the tree is walked at network speed with a progress line that only counts files. A sparse disk image or database file shows its logical length, not the space it takes. The user is told neither that a mount was crossed nor that a size is logical. ncdu marks such entries and has a switch for the allocated size. Heuristic: Visibility of status, Error prevention.
   - Improvement: on Unix skip a folder whose mount is a pseudo type (`DriveInfo.DriveFormat` of the mounts `DriveInfo.GetDrives()` returns, the list `DriveInfoJob` already reads) and count it as an unreadable row with the PARTIAL badge; add a "stay on one drive" switch (a key in the footer) that skips any other mount; and say in the totals line that sizes are file lengths, with a key (`a`) that switches to allocated size where the platform gives it. Test with a fake `IDiskUsageService` tree for the badge and a unit test of the mount filter.
   - Effort: M.

113. **The disk usage bar uses fixed colours, one of which is the Default theme's background, and has no legend** - Severity: **Medium**. Kind: accessibility.
   - Where: [DiskUsageDialog.cs:65](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs) (`SliceColors` includes `Color.Blue`), `:59` (the chart is created with `ViewSize = new Size(1, 1)`), `:121` to `:127` (`PlaceChart` keeps it one row high), `:150` to `:155` (the colours go to the biggest slices in order), [BreakdownChart.cs:84](../../iConsole/Controls/Charts/BreakdownChart.cs) (a slice is `█` in the slice colour on `colorScheme.Background`; the legend is drawn only when the control is taller than one row), [ColorScheme.cs:26](../../iConsole/Display/ColorScheme.cs) (`Background = Color.Blue` in the Default theme), [ThemeService.cs:51](../../iConsole/Services/ThemeService.cs) (the Mainframe theme is one hue by design). The text lines use `Color.Yellow`, `Color.Cyan` and `Color.Gray` directly (`:228` to `:296`). Related: findings 1 and 96; Survey 1 item 105 (WCAG 1.4.1).
   - Problem: in the Default theme the fifth biggest entry is blue on a blue background and cannot be seen. The one-row bar has no legend, so no colour is tied to a name, and the rows below do not carry the slice colour, so the bar says "five parts" and nothing more. In the Mainframe theme the bar and the cyan folder rows break the one-hue design. Meaning is carried by colour alone. Heuristic: Accessibility (no colour-only meaning), Consistency (every sibling control takes its colours from `ColorScheme`).
   - Improvement: pick the slice colours from a list that leaves out the scheme's `Background` and `Foreground`, and tie them to the rows by writing a coloured `■` swatch in front of each of the first six rows (the same glyph the legend uses), so the bar maps to the list. Take the cursor row colours from `ColorScheme.SelectedFocusedForeground` and `SelectedFocusedBackground`, the folder rows from `Foreground` (the trailing `/` already marks a folder without colour) and the "other" row from `DisabledForeground`; the `▶` already carries the cursor without colour. Add a `ScreenBuffer` test per theme that no slice colour equals the background.
   - Effort: S to M.

114. **The Process manager opens on "No process matches the filter." and has no state for a failed sample** - Severity: **Low**. Kind: usability (feedback).
   - Where: [ProcessManagerDialog.cs:72](../../iTerminal.Core/Dialogs/ProcessManagerDialog.cs) (`EmptyText` is "No process matches the filter."), `:151` to `:157` (nothing is rebuilt until the first sample lands), [Table.cs:248](../../iConsole/Controls/Table.cs) (an empty table draws its `EmptyText`), `:160` to `:180` (`StartSample`: an exception ends in `finally`, and the task's exception is never observed), [ProcessService.cs:34](../../iConsole/Services/ProcessService.cs) (reads every process, two or three system calls each). The comment at `:151` says the list "does not flash 'no process'"; the table does, because the control draws its own empty text.
   - Problem: for the time one sample takes (not measured; on Windows a few hundred milliseconds is likely) the dialog states the filter matched nothing, before the user has typed one. The CPU column shows "-" for the first second too, and the default sort is by CPU, so the order changes once when the second sample lands. If `Sample` throws, the list stays as it was, or stays on the wrong message, with no sign. Heuristic: Visibility of status.
   - Improvement: set `EmptyText` to a "Reading processes…" key until `_shownVersion > 0`, then to the filter text; show "-" with a dimmed foreground, or note "CPU after the first second" in the summary; catch the failure in `StartSample` and put a message in `_summary`. Add a `ScreenBuffer` test that draws the dialog before the first sample.
   - Effort: S. **Unverified**: the length of the first sample was not measured.

115. **Finished and failed tasks leave the Task Manager at once** - Severity: **Low**. Kind: usability (error recovery). **Unverified** (what the progress window and the error prompt keep was not traced).
   - Where: [TaskManager.cs:191](../../iConsole/Tasks/TaskManager.cs) (`Tasks.Remove(task)` when the task ends), [BackgroundTask.cs:49](../../iConsole/Tasks/BackgroundTask.cs) (`Error`) and `:70` (`Failure`, kept whole), [TaskManagerDialog.cs:36](../../iTerminal.Core/Dialogs/TaskManagerDialog.cs) ("No background tasks are running."). Survey 1 item 104 marked the task list present; yazi's list also keeps failed tasks. Survey 2 item 128.
   - Problem: a copy that failed while the user was in another dialog is gone from the only screen that lists tasks, and with it the reason. Heuristic: Error recovery, Visibility of status.
   - Improvement: keep the last ten ended tasks in a second group under the running ones, with "done", "cancelled" or the `Error` text, cleared by a key; the dialog already has the Delete question pattern for the running ones.
   - Effort: M.

116. **The Process manager can only look: no end-process key, no detail** - Severity: **Low**. Kind: usability (efficiency). Feature gap, ranked low because Ctrl+O gives the user a shell.
   - Where: [ProcessManagerDialog.cs:246](../../iTerminal.Core/Dialogs/ProcessManagerDialog.cs) to `:254` (the hints: filter, move, sort; nothing acts on a row), no `Kill` call in the dialog or in [ProcessService.cs](../../iConsole/Services/ProcessService.cs); the Task Manager's cancel question (`TaskManagerDialog.cs:58` to `:71`) is the pattern. Survey 2 item 133 (btop sends signals); dev overview item 8 (attach to a process) would need the same list as a picker.
   - Problem: a person who finds the process that is eating the disk or the memory has to close the dialog and open a shell to end it. Heuristic: Efficiency, Consistency with the Task Manager.
   - Improvement: Delete on a row asks "End 'name' (pid)? y/n" in the footer, and on y calls `Process.Kill()` on a background task and reports the result in the summary line; refuse the app's own process and pid 1 or a system process, and say so. A new service that acts on the real machine needs a `SandboxServices` replacement before an end-to-end test can use it (`CLAUDE.md`). Nothing is added to the key list unless a row is under the cursor, as in the Task Manager.
   - Effort: M.

117. **Text in the three dialogs that is not localized, and Disk usage keeps two key lists** - Severity: **Low**. Kind: localization, consistency.
   - Where: [DiskUsageDialog.cs:257](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs) to `:259` (" in ", " files, ", " folders", "(some of it could not be read)", " of "), `:282` ("(empty)", written as a line, not `EmptyText`), [TaskManagerDialog.cs:51](../../iTerminal.Core/Dialogs/TaskManagerDialog.cs) ("[paused] "), [BatchOperationTask.cs:42](../../iTerminal.Core/Tasks/BatchOperationTask.cs) (the plural). The `DiskUsage.*` resource keys are only `ByName`, `BySize`, `Hints`, `Measuring`, `Partial` and `SoFar`. The footer at [DiskUsageDialog.cs:476](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs) (`DiskUsage.Hints`) and `GetKeyHints` at `:304` are separate lists (same family as findings 69 and 97).
   - Problem: the totals line under a folder's name, the most read line of the dialog, stays English in the five other languages, and the footer and the F1 list name different keys (the footer leaves out paging and Home/End). Heuristic: Consistency (text), Localization.
   - Improvement: one `DiskUsage.Totals` key with the size, file and folder counts as arguments (and `DiskUsage.PartialNote`, `DiskUsage.Percent`), in all six `.resx` files in sorted position; use `EmptyText` semantics for the empty folder; draw the footer from `GetKeyHints()` through `FitHints`, as `key-patterns.md` describes.
   - Effort: S.

118. **Esc in the Process manager's filter closes the dialog instead of clearing the text first** - Severity: **Low**. Kind: consistency, keyboard and focus.
   - Where: [ProcessManagerDialog.cs:67](../../iTerminal.Core/Dialogs/ProcessManagerDialog.cs) (a `TextBox` filter, no `ITransientOverlayHost`), [Dialog.cs:70](../../iConsole/Dialogs/Dialog.cs) (a dialog takes Esc before its children); the document manager does clear first (`DialogHint.ClearSearchThenClose`). Related: finding 6.
   - Problem: a user who typed a filter and presses Esc to start again closes the dialog and the sample, as in no other filter box in the app. Heuristic: Keyboard and focus (Esc closes one layer at a time), Consistency.
   - Improvement: do the same as finding 6 proposes for `SearchBox`: when the box has text and focus, Esc clears it and the next Esc closes. Put the hint in `GetKeyHints`.
   - Effort: S.

119. **Disk usage cuts and pads names by UTF-16 length** - Severity: **Low**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [DiskUsageDialog.cs:290](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs) (`name.Cut(nameWidth).ExpandRight(nameWidth)`), [StringHelper.cs:37](../../iConsole/Helper/StringHelper.cs) (`Cut` counts chars), [TextWidth.cs:95](../../iConsole/Display/TextWidth.cs) (`Fit`). Related: findings 4 and 92.
   - Problem: file and folder names are user data and are the most likely place for CJK and emoji; a wide name pushes the bar, size and percentage columns right and the renderer cuts the row. Heuristic: Resilience to content.
   - Improvement: use `TextWidth.Fit` for the name cell, as `CsvGrid` does; the `FitPath` helper shortens a path by chars too (`Shrink`).
   - Effort: S.

120. **Disk usage rebuilds every line on each idle pass while it scans, and sorts the children several times per key** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
   - Where: [DiskUsageDialog.cs:167](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs) to `:178` (`UpdateLines` on every `OnIdle` while the scan runs, which also calls `StateHasChanged`), `:191` to `:208` (`Rows()` copies and, by name, sorts the children), `:74` to `:81` (`Selected` calls it), `:316` to `:371` (a key calls `Rows()`, then `UpdateLines` calls it again, and `UpdateChart` sorts the rows once more at `:150`).
   - Problem: while a scan of a big tree runs, the dialog builds a line list and repaints at the idle rate although the counters change a few times a second; and a folder with thousands of sub-folders is sorted two or three times for each arrow key. Neither reaches the 200 ms budget with normal trees, but both are repeated work. Heuristic: Performance.
   - Improvement: during the scan call `UpdateLines` only when `FilesScanned` or `CurrentFolder` changed; cache `Rows()` per (folder, sort mode) and clear it in `StartScan`, `Enter`, `GoUp` and `S`. Confirm with a `PhaseDurations` test on a fake tree with 20 000 children.
   - Effort: S.

### What works well

- Disk usage: the walk and the progress run on a background task and land through `OnIdle`; the dialog shows the files and bytes counted so far and the folder being read, says that Esc stops, and cancels the scan when it closes (`DiskUsageDialog.cs:234` to `:244`, `:464`). The cursor goes back to the folder just left (`GoUp`, `:430`), the wheel and a second click work, and a folder that could not be read carries the `PARTIAL` badge in words.
- Disk usage degrades by width: the file-count column goes first, then the bar shrinks, and the name keeps at least eight columns (`:275` to `:279`); the dialog has a 60-column floor. The cursor row is marked with `▶` as well as by colour.
- Process manager: sampling is on a worker, the result is handed over under a lock and read in `OnIdle`, one sample runs at a time, `ReplaceAll` swaps the rows, and the cursor stays on the same process through a re-sort (`ProcessManagerDialog.cs:135` to `:208`). Up and Down work from the filter box, a new column starts in the order that suits it (CPU and memory descending), numbers are right-aligned, the summary says "n of m processes", and a value the system would not give shows "-".
- Task Manager: cancel asks first, and the question names the task it was asked about even if the list moves; any key but y or Del keeps it. The footer names the task keys only when a task is under the cursor, the title carries the count, and the empty list says how to leave. Pause and reorder are in (`P`, Ctrl+↑/↓).
- The three dialogs are clamped to the terminal with `CenterInParent`, and their key lists exist in `GetKeyHints`.

### Research cross-reference

- Survey 1 item 104 (a list of background work) said "present". The list is present; with findings 110 and 115 it is partly present, because a row has no progress and a failed task leaves at once. Survey 1's text is left as written, since older survey text is not edited.
- Dev overview item 8 (attach to a running process) is not built (`DebugSession` only launches). When it is, `ProcessManagerDialog` and `ProcessService` are the picker; that needs a layout decision (a pick mode, a column for the user name) before the end-process key of finding 116 is added.
- The profiling overview lists `ProcessManagerDialogTest` among the slowest classes (13 tests, 18.8 s). The dialog's one-second `RefreshInterval` is an `internal static readonly` field, which is also where Survey 2 item 127 would put a setting.
- No console, AI or security item concerns these dialogs. The console overview's item 144 (editable list) and item 141 (undo) are not relevant here. Findings 4, 92 and 119 are one family (wide characters); finding 113 belongs with 1, 96 and 109 (fixed colours and contrast).
- The architecture text has no Process manager section: `dialogs.md` and `panels-and-drives.md` name only the Task Manager and Disk usage. The page that should list its keys is `dialogs.md`.

### Suggested order

1. Quick wins (S): finding 114 (a "Reading processes…" text), finding 117 (keys and one key list), finding 118 (Esc clears the filter), finding 119 (`TextWidth.Fit`), finding 120 (cache the rows), the first step of finding 111 (rescan back to the same place).
2. Medium: finding 110 (readable Task Manager rows), finding 113 (chart colours and swatches), finding 112 (mounts and size model), then the rest of finding 111 (re-measure one folder, Delete with y/n).
3. Then finding 115 (ended tasks) and finding 116 (end process), which are new features more than repairs.

## Settings dialog: the eight pages, their text fields and their small-terminal layout

Scope: `SettingsDialog` (Tools > Settings, Shift+F8) and its eight tab pages: Global, Network, Indicators (`SettingsQuotesTabPage`), Music, Documents, Panels, Background and Screen saver. Taken as one area because every page is a short form built from the same few controls (`CheckBox`, `ComboBox`, `TextBox`, `NumericUpDown`, `Slider`, `Label`) inside the vertical `Tab`, so a layout or text rule that fails on one page usually fails on its neighbours, and because Survey 3 (items 147 to 154) bears on it (small-terminal reflow, settings that apply at once, grouping by topic). Reviewed on 2026-12-02 at commit 4af5bc13 on branch `docs/design-settings-dialog` (cut from `main`). Read: `CLAUDE.md`, `ui-framework.md`, `key-patterns.md`, `dialogs.md` (screen saver and language sections), `mc-parity.md` (the settings lines), the research overviews (only `tui-library-comparison.md` items 3, 26, 60 and 124 and the console overview's item 144 touch this scope), the source of `SettingsDialog`, the eight pages, `Tab` (vertical layout, hot keys, key hints), `Label`, `SettingsService`, `MusicLibraryService.ResolveMusicFolder`, `DocumentLibraryService.ResolveDocumentsFolder`, `BackgroundServices`, and the names of the tests in `iTerminal.Core.Test/Dialogs/Settings*`. Not done: no app launch, no render dump, no tests run. Widths at 80 columns are worked out from the layout code (dialog = 0.8 of the screen, tab strip = longest page name + 6), not drawn, so the findings that depend on them are marked **unverified**.

### Summary

- The pages follow the project's rules well: each change is saved as it is made, the Panels page drops its spacer rows on a short terminal, the Global page wraps its text, and the screen saver and background pages say when a change takes effect.
- Biggest problem: on Linux the default music folder is a developer's home path written into the source, so the hint on the Music page tells every user that "the system Music folder" is `/home/tamas/nata/music` (finding 139).
- The folder boxes on the Music and Documents pages save and test the disk on every keystroke, on the key handler (finding 140).
- At 80 columns the page area is about 42 cells wide. The Background page then gives its drop-downs one cell, and most hint lines on the other pages are cut at the edge (findings 141 and 142, **unverified** until drawn).
- Wins: nothing is lost by Esc, there is no OK or Apply to find, and the Panels page is the model of how a page should shrink.

### Findings

139. **The default music folder on Linux is one developer's home path** - Severity: **Medium**. Kind: usability (consistency).
    - Where: [iTerminal.Core/Services/Music/MusicLibraryService.cs:131](../../iTerminal.Core/Services/Music/MusicLibraryService.cs) (`return "/home/tamas/nata/music"` for `OperatingSystem.IsLinux()`), shown by [SettingsMusicTabPage.cs:121](../../iTerminal.Core/Dialogs/SettingsMusicTabPage.cs) ("Empty uses the system Music folder: {0}"). The same path has been there since the first public commit. `ResolveDocumentsFolder` ([DocumentLibraryService.cs:212](../../iTerminal.Core/Services/Documents/DocumentLibraryService.cs)) does it properly with `Environment.GetFolderPath`.
    - Problem: on any Linux machine but the author's, an empty box means a folder that does not exist, and the page says it is the system Music folder. The library indexes nothing and the music catalog stays empty until the user finds the setting and types a path. Heuristic: Consistency (the Documents page resolves its default), Error recovery (the page's own hint promises a working default).
    - Improvement: delete the Linux branch so `Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)` is used on every platform (.NET returns the XDG music folder on Linux); if it comes back empty, fall back to `Path.Combine(UserProfile, "Music")`. Add a test next to `SettingsMusicTabPageTest` that an empty setting resolves to a path containing no `tamas`, and one that mirrors the Documents resolver's test.
    - Effort: S.

140. **The folder boxes save on every keystroke and call `Directory.Exists` on the key handler** - Severity: **Medium**. Kind: performance, usability (error prevention).
    - Where: [SettingsMusicTabPage.cs:46](../../iTerminal.Core/Dialogs/SettingsMusicTabPage.cs) and `:91` to `:116` (`TextBox.PropertyChanged` -> `Set` -> `UpdateHint` -> `Directory.Exists` at `:122`), [SettingsDocumentsTabPage.cs:47](../../iTerminal.Core/Dialogs/SettingsDocumentsTabPage.cs), `:81` to `:93` and `:114`. `TextBox` has a `Submitted` event on Enter ([TextBox.cs:25](../../iConsole/Controls/TextBox.cs)). Survey item 151.
    - Problem: each character typed or pasted runs a disk probe inside the key handler, which on a mapped drive or a UNC path that is asleep can stall past the 200 ms budget, once per keystroke. The same keystroke writes the half-typed path into the setting, and the page's own comment says the indexing job polls that setting: `/` or `C:\` is a real folder, so a path typed from the root can point the indexer at a whole drive for a moment. Heuristic: Performance (blocking I/O in a handler), Error prevention. The GNOME guidance the survey read says to validate a text field when focus leaves it, not while it is typed in.
    - Improvement: write the setting on Enter (`Submitted`) and when the box loses focus, not on each change; keep the typed text as it is until then. Run the `Directory.Exists` check on a background task and park the result for `OnIdle`, with an "Checking…" text meanwhile (the pattern of `EnvironmentVariablesDialog`'s `Outcome`). Esc should still leave the saved value alone.
    - Effort: M. **Unverified**: how often and how soon the indexer reads the setting was not traced; a `ConsoleAppDriver` test that types a path and counts reads would show it.

141. **The Background page gives its drop-downs one cell on an 80-column screen** - Severity: **Medium**. Kind: usability (resilience to size).
    - Where: [SettingsBackgroundTabPage.cs:21](../../iTerminal.Core/Dialogs/SettingsBackgroundTabPage.cs) (`LabelWidth = 46`) and `:91` to `:94` (`mode.ViewSize = Math.Max(1, ViewSize.Width - LabelWidth)`), [SettingsDialog.cs:53](../../iTerminal.Core/Dialogs/SettingsDialog.cs) (dialog is 0.8 of the screen), [Tab.cs:146](../../iConsole/Controls/Tabs/Tab.cs) and `:151` (strip width = longest page name + 6; page = the rest). The English label "Runtime dependency check (Runtime dependencies)" is 47 characters, longer than the 46 reserved. Survey item 147.
    - Problem: on 80 columns the dialog is 64 wide, the tab is 62, the strip is 20 (`8-Screen saver`), so the page is 42 cells. The labels take 46, the mode box gets `Math.Max(1, -4)` = 1 cell, and the choice (Immediately, Delayed, On demand) cannot be read on the page where the choice is the whole point. German and Hungarian labels are longer. No test draws the page at a small size. Heuristic: Resilience to size, Accessibility (reflow at the smallest supported size).
    - Improvement: size the label as `Math.Min(46, ViewSize.Width / 2)` and cut it with `TextWidth.Fit`, or put the drop-down on the row under its label below a width threshold, as the Panels page does with its spacer rows. Add a `ScreenBuffer` test at 80x24 that the page shows "On demand" for every row.
    - Effort: S to M. **Unverified**: computed from the layout code, not drawn; `ITERMINAL_RENDER_DUMPS=1` at 80x24 would confirm the widths.

142. **Hint and label text on seven of the eight pages is cut at the page edge; only the Global page wraps** - Severity: **Medium**. Kind: usability (resilience to size), localization.
    - Where: [Label.cs:39](../../iConsole/Controls/Label.cs) (pads to the width and writes; no wrapping), cut lines at [SettingsBackgroundTabPage.cs:49](../../iTerminal.Core/Dialogs/SettingsBackgroundTabPage.cs) (about 105 characters), [SettingsScreenSaverTabPage.cs:55](../../iTerminal.Core/Dialogs/SettingsScreenSaverTabPage.cs) (about 85), [SettingsMusicTabPage.cs:121](../../iTerminal.Core/Dialogs/SettingsMusicTabPage.cs) to `:123` and [SettingsDocumentsTabPage.cs:113](../../iTerminal.Core/Dialogs/SettingsDocumentsTabPage.cs) to `:119` (the hint holds a full path), [SettingsPanelsTabPage.cs:57](../../iTerminal.Core/Dialogs/SettingsPanelsTabPage.cs) (the natural-order check box label is 53 characters). The Global page's own comment records the same cut on 80 columns ("…remote hosts: Folde") and fixes it with `WrapWords` ([SettingsGlobalTabPage.cs:93](../../iTerminal.Core/Dialogs/SettingsGlobalTabPage.cs), [StringHelper.cs:49](../../iConsole/Helper/StringHelper.cs)). Survey item 147.
    - Problem: the sentence that says when a change takes effect ("Applies the next time iTerminal starts…") is the one that must be read, and on a 42-cell page it ends in the middle of a word. The Music hint with a long default path loses the path. Heuristic: Resilience to size, Feedback (the note is the feedback).
    - Improvement: add one `WrappedLabel` to `iConsole` (a `Label` that wraps with `WrapWords` and sets its own height at layout, the way the Global page does by hand) and use it for the hints and the long check box labels; or let each page lay out its hint under a rule at `ViewSize.Height`. Test each page at 80x24 with `ScreenBuffer` for the last word of its hint.
    - Effort: M. **Unverified**: not drawn; widths worked out as in finding 141.

143. **The folder boxes have no completion and no browse key** - Severity: **Low**. Kind: usability (efficiency).
    - Where: [SettingsMusicTabPage.cs:43](../../iTerminal.Core/Dialogs/SettingsMusicTabPage.cs) to `:47`, [SettingsDocumentsTabPage.cs:43](../../iTerminal.Core/Dialogs/SettingsDocumentsTabPage.cs) to `:48` (a bare `TextBox`). `FolderPathCompletionModel` and `AutoCompletion` already serve the folder selector's path page ([FolderSelectorPathTabPage.cs:63](../../iTerminal.Core/Dialogs/FolderSelectorPathTabPage.cs)).
    - Problem: a path of forty characters has to be typed in full; the hint tells only whether it exists afterwards. Heuristic: Efficiency, Consistency with the folder selector.
    - Improvement: attach the same completion with `WithAutoCompletion`, and let Ctrl+F1 or a "Browse" key choose a folder through the folder selector. Do it after finding 140, since both change the same handler.
    - Effort: S to M.

144. **"Immediately" is not translated, and the pages read their text once at construction** - Severity: **Low**. Kind: localization.
    - Where: [SettingsBackgroundTabPage.cs:56](../../iTerminal.Core/Dialogs/SettingsBackgroundTabPage.cs) (`"Immediately"` is a literal; the other two modes use `UiText.Get`; no `Immediately` key exists in any `AppStrings*.resx`), and every page builds its labels and tab names in its constructor with `UiText.Get`. `SettingsDialog` is registered transient ([iTerminalApplicationBuilderExtension.cs:340](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs)); the language notice (`LanguageChanged`) is read only by the menu bar, the footer and `SystemInfoDialog`.
    - Problem: in Hungarian, one of three choices on a page is English, and a person who changes the language with Ctrl+Shift+F3 may still see the old language on the pages until the dialog is built again. Heuristic: Consistency.
    - Improvement: add `SettingsPage.Immediately` to all six `.resx` files at its sorted place and use it; re-read the page texts on `LanguageChanged` in `OnIdle` as `HotKeys` does, or build the dialog on each open.
    - Effort: S for the string, M for the re-read. **Unverified**: whether the command keeps one dialog instance across opens was not traced; a test that switches language and reads the page title would show it.

145. **Two of eight pages only point elsewhere, and the pointers cannot be used** - Severity: **Low**. Kind: usability (discoverability, efficiency).
    - Where: [SettingsGlobalTabPage.cs:20](../../iTerminal.Core/Dialogs/SettingsGlobalTabPage.cs) to `:22`, [SettingsNetworkTabPage.cs:16](../../iTerminal.Core/Dialogs/SettingsNetworkTabPage.cs) to `:17` (plain `Label` lines such as "Colour theme: Theme manager (Alt+F6)."), the page names `1-Global ` and `2-Network`. The Network page is two lines with no setting on it. `LinkLabel` exists in `iConsole`. Survey items 148 and 152; library comparison item 124.
    - Problem: the first page the dialog opens on is a list of places where settings are, with one check box; the user must close the dialog and press the key shown. "Global" tells nothing, and the second pointer line ("Network manager.") gives no key although the command has one (Ctrl+F5, [NetworkManagerDialogCommand.cs:12](../../iTerminal.Core/Commands/NetworkManagerDialogCommand.cs)). Heuristic: Discoverability, Efficiency, Consistency (the other six pages edit what they name).
    - Improvement: make each pointer line a `LinkLabel`-style row whose Enter closes the dialog and runs the named command through its `Command.RunAsync`; add the missing key text; rename page 1 for what it holds (for example "Display and themes") and fold page 2 into it, which also frees a number. Keep the numbers stable for anyone who learned them, or accept the shift and update `Settings.Hint` and the documentation.
    - Effort: M.

146. **The key hint does not mention the page numbers** - Severity: **Low**. Kind: usability (discoverability).
    - Where: [SettingsDialog.cs:29](../../iTerminal.Core/Dialogs/SettingsDialog.cs) ("Ctrl+Up/Down:page  Tab:next field  Esc:close"), [Tab.cs:637](../../iConsole/Controls/Tabs/Tab.cs) to `:648` (the F1 hint lists "Ctrl+<number>"), `Tab` draws the digit in the page name with `HighlightHotKey` ([Tab.cs:330](../../iConsole/Controls/Tabs/Tab.cs)).
    - Problem: the numbers are in the page names but the line meant to say how to move between eight pages leaves out the quickest way; F1 has it. Heuristic: Discoverability, Consistency (hint and F1 disagree).
    - Improvement: "Ctrl+1..8:page  Ctrl+Up/Down:page  Tab:field  Esc:close", in all six `.resx` files (`Settings.Hint`); build the digit range from the page count so a ninth page needs no edit.
    - Effort: S.

### What works well

- Every page applies a change as it is made and says so in its class comment; Esc cannot lose anything, and no page needs an OK or Apply ([SettingsPanelsTabPage.cs](../../iTerminal.Core/Dialogs/SettingsPanelsTabPage.cs), `_loading` flag so filling the controls is not read as a change).
- The Panels page is the model of how to shrink: spacer rows drop below `RoomyHeight`, and a control with no row gets no height instead of painting over the frame.
- The Global page wraps its text to the width and ends with an ellipsis when it does not fit; its comment records the bug that led to it.
- Pages that need a restart or a later event say so in the page (`Settings.BgHint`, the OCR hint "Applies to images indexed from now on", `ScreenSaver.Hint`), so the cause of "nothing happened" is on screen.
- Choosing an unchanged value does not rewrite the setting (`OnModeChanged`, `OnEffectChanged`); the combo boxes keep their mode order as the stored value.
- The Music and Documents hints name the folder an empty box falls back to, so an empty box never reads as "nothing is indexed" (the Linux value of finding 139 aside).
- Tab pages carry a digit hot key, shown highlighted in the page name, and `Tab.GetKeyHints` documents it in F1.

### Research cross-reference

- **Library comparison item 124 (property grid for settings):** confirmed as the larger fix. Findings 141, 142 and 143 repeat across pages because each page lays out its rows by hand; a grid with a label column that shrinks and a wrapped hint row would remove the cause. Not a finding of its own, since it needs a layout decision first (one column or label above field below a width).
- **Console overview item 144 (editable list):** unaffected; no page here edits a list.
- **Library comparison items 3 and 26 (colour depth, plain mode) and 60 (colour-scheme notice):** the Settings dialog has no colour-depth, plain-mode or follow-the-terminal choice; Survey 3 item 153 and Survey 1 item 107 would add one. They need the Global page to become a real page first (finding 145).
- **Survey 2 item 125 (a filter box in the settings):** with eight pages and about two dozen controls it stays Low; finding 145's idea of a page of links is a smaller step. Survey 3 item 148 (settings as palette entries) is the cheaper way to reach the same goal.
- **Finding 109 (cursor colours):** unrelated to the dialog, but the check boxes and combo boxes here inherit the same pairs.
- **AI, security and development overviews:** no item changes this dialog; the studio and AI settings live in their own dialogs (`dialogs.md`, "Settings. Ctrl+," in the studio).

### Suggested order

1. Quick wins (S): finding 139 (the Linux path), finding 146 (the hint), the string part of finding 144.
2. Medium: finding 140 (commit on Enter or blur, background check), then findings 141 and 142 together (one wrapped label and one width rule, with an 80x24 `ScreenBuffer` test per page).
3. Then finding 143 (completion), finding 145 (actionable pointers) and the re-read of finding 144.

Nothing in this review is High: no finding loses data or blocks a task that has no other route, and the 200 ms risk in finding 140 depends on a slow drive.

## Settings theme and language pickers: the theme manager and the language dialog

Scope: `ThemeManagerDialog` (Alt+F6) and `LanguageDialog` (Ctrl+Shift+F3), and the Global page's pointers to them. Reviewed on 2026-12-07 at commit `839b5bf3` (a detached checkout of `main`), by reading the source only. Findings 139 to 146 already cover the settings pages' layout, text and hot keys, so only the picker behaviour that they do not cover is listed here.

### Findings

155. **The theme manager keeps what the user tried: Esc does not go back, and nothing previews** - Severity: **Low**. Kind: usability (error recovery).
    - Where: [ThemeManagerDialog.cs:131](../../iTerminal.Core/Dialogs/ThemeManagerDialog.cs) to `:140` (`TrySetTheme`, then `ThemePersistence.Save`, at Enter or Space), `:162` to `:168` (Enter and Space apply), [ThemeService.cs:39](../../iConsole/Services/ThemeService.cs) to `:51` (three themes: blue, black, green on black; no light theme and no high-contrast one).
    - Problem: to see a theme the user must apply it, and applying saves it for the next start. Esc closes the dialog but leaves the last theme tried in force and saved, so "I only wanted to look" costs a second visit to put the old theme back. This is the usability angle of Survey 1 items 106 and 107 and finding 109: a theme that is hard to read cannot be undone with Esc either. Heuristic: User control and error recovery.
    - Improvement: remember the theme at open; apply on Up and Down as a preview without saving (one `GetRootControl()?.Refresh()` per move, as `ApplySelected` already does), save on Enter, and restore the old theme on Esc. If previewing is too costly on a slow terminal, keep Enter and change the footer to say "Esc: close (the theme stays)".
    - Effort: S.

156. **The language dialog and the theme manager disagree about Enter, Space and clicks** - Severity: **Low**. Kind: consistency. Extends finding 43.
    - Where: [LanguageDialog.cs:83](../../iTerminal.Core/Dialogs/LanguageDialog.cs) to `:112` (Enter applies and closes, Space does nothing, no type-ahead), `:123` to `:133` (a single click applies and closes), `:140` to `:151`; [ThemeManagerDialog.cs:162](../../iTerminal.Core/Dialogs/ThemeManagerDialog.cs) (Enter and Space apply and the dialog stays open), `:48` (`EnableTypeAhead = true`).
    - Problem: two pickers opened from neighbouring menu entries behave differently: one stays open, accepts Space and a letter, the other closes at once, ignores both, and one stray click changes the language of the whole interface (and shows a toast about dialogs that change only after a restart). Heuristic: Consistency; Error prevention.
    - Improvement: when finding 43's `ListBox<LanguageInfo>` replaces `InfoLines`, take Space and type-ahead from it, make a click move the cursor and a double click (or Enter) apply, and keep the close-on-apply because the language is a one-off choice. Document in `key-patterns.md` which picker stays open and why.
    - Effort: S.

157. **Zero-height controls on a short page may still take focus** - Severity: **Low**. Kind: accessibility (keyboard and focus). **unverified**.
    - Where: [SettingsPanelsTabPage.cs:195](../../iTerminal.Core/Dialogs/SettingsPanelsTabPage.cs) to `:215` (`control.ViewSize = new Size(width, y < height ? 1 : 0)`: a control without a row stays in the tree with no height), [SettingsGlobalTabPage.cs:105](../../iTerminal.Core/Dialogs/SettingsGlobalTabPage.cs) to `:113` (the same for spare labels, which cannot focus).
    - Problem: on a terminal of about 14 rows or fewer the lower check boxes of the Panels page get no height. If Tab still offers them, the focus goes to a control that is not drawn, and Space toggles a setting the user cannot see (WCAG 2.4.11 is the written form of this rule: the focused item must not be hidden). Heuristic: Keyboard and focus; Accessibility.
    - Improvement: set `IsEnabled = false` on a control that gets no row (an input control acts only when it has focus and is enabled, per `CLAUDE.md`) and enable it again when it gets one, and add a `ScreenBuffer` test of the Panels page at a height of 8 that Tab never rests on a hidden box. Confirm first with a `ConsoleAppDriver` test, since the focus walk may already skip zero-height controls.
    - Effort: S.

## Surveys

Survey items continue after the highest finding number; the numbers are shared with the review findings and never reused. Item numbers 99 to 108 are Survey 1 and finding 109 was written in the same run; item numbers 121 to 138 are Survey 2 and findings 110 to 120 were written in the same run; item numbers 147 to 154 are Survey 3 and findings 139 to 146 were written in the same run.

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

99. **A key line that follows the modifier keys** - The line of hints at the bottom shows the actions of the keys held down: Far's key bar changes with Shift, Ctrl and Alt, and lazygit shows the options of the current context. **Partly present**: `HotKeys` swaps its button layer with the modifier state ([HotKeys.cs:559](../../iTerminal.Core/Controls/StatusBar/HotKeys.cs)), but it learns the state only on Windows, from `WindowsPhysicalKeyboard` in `OnIdle` ([HotKeys.cs:810](../../iTerminal.Core/Controls/StatusBar/HotKeys.cs) to `:822`); on Linux and macOS the layers never switch by themselves. Missing: a way to show the Shift, Ctrl and Alt layers where a terminal reports no modifier-only keys (a key that flips the layer, or the kitty keyboard protocol). Seen in: Far Manager (secondary source), lazygit.
100. **A one-panel layout chosen by width** - nnn has a one-column mode for a small terminal, and lazygit chooses a portrait layout and a half or full screen mode from the terminal's size. **Partly present**: Ctrl+Shift+Z zooms the focused panel to the whole width ([TogglePanelZoomCommand.cs](../../iTerminal.Core/Commands/TogglePanelZoomCommand.cs), `Content.ToggleZoomedPanel`), but only by hand. Missing: switching on its own below a width at which two panels cannot show a name and a size. Searched: `PortraitMode`, `OnePanel`, `SinglePanel`, `Narrow` (the hits in `iConsole/` are unrelated search and help dialogs). Seen in: nnn, lazygit.

**Navigation and keys**

101. **A key list that can be searched** - A help view opened by one key, in which the list can be filtered: lazygit's `?` menu takes `/`, yazi has F1 or `~`, and k9s lists custom keys in `?`. **Partly present**: F1 opens `HelpDialog`, a context-aware list of the keys the focused control answers to ([HelpDialog.cs:11](../../iConsole/Dialogs/HelpDialog.cs); `key-patterns.md`, "F1 help lists what a key would do"), and Shift+F1 searches every command by name in the command palette. Missing: a filter box in the F1 list itself, which is a `TextViewerControl` with no input. The palette covers the need for commands, so this is Low. Searched: `Filter`, `TextBox`, `Search` in `HelpDialog.cs` (nothing). Seen in: lazygit, yazi, k9s. Heuristic: Nielsen 6 and 10.
102. **A choice of filter mode** - lazygit's `gui.filterMode` picks substring or fuzzy matching, and nnn offers string, fuzzy and regex filters. **Partly present**: the panel takes Alt+printable for a type-to-search `Filter` ([ContentBrowser.cs:1379](../../iTerminal.Core/Controls/Contents/ContentBrowser.cs) to `:1410`), and `FuzzyMatcher` serves the palette and the completion lists ([FuzzyMatcher.cs](../../iConsole/Helper/FuzzyMatcher.cs)). Not found: a way to choose the mode of the panel filter (searched: `RegexFilter`, `FilterMode`, `QuickFilter`). How the panel filter matches was not read, so the gap is **unverified**. Seen in: lazygit, nnn.
103. **Key bindings that reload without a restart** - k9s reloads its hot key file when it changes and lists the hot keys in `?`. **Partly present**: `keymap.json` rebinds commands and the help screen prints them, but it is read once at start-up and "edits take effect at the next start" (`key-patterns.md`, "User key map"; [KeyMapStartupHostedService](../../iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs) at `:166`). Searched for a watcher on the file: `FileSystemWatcher` near `keymap` (nothing). Seen in: k9s.

**Feedback**

104. **A list of background work** - yazi's `w` shows running and failed tasks. **Present**: `TaskManagerDialog` ([TaskManagerDialog.cs:13](../../iTerminal.Core/Dialogs/TaskManagerDialog.cs)) lists the background tasks and asks y or Delete before it cancels one; `TaskManagerDialogCommand` puts it in the Tools menu and the hot key bar. Seen in: yazi.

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

- Item 99: the "kitty keyboard protocol" option is partly built. `KittyKeyboardProtocol` ([KittyKeyboardProtocol.cs](../../iConsole/Inputs/KittyKeyboardProtocol.cs), registered in [TerminalProtocols.cs:32](../../iConsole/Services/TerminalProtocols.cs)) asks for flag 1 (disambiguate escape codes) and can be switched off with `ITERMINAL_KITTY_KEYBOARD=0`, but a lone Shift, Ctrl or Alt is still not reported, so `HotKeys` still learns the modifier state only on Windows ([HotKeys.cs:820](../../iTerminal.Core/Controls/StatusBar/HotKeys.cs)). See Survey 3 item 149. Items 100 to 108 were searched again (`PortraitMode`, `PrefersDark`, `OsTheme`, `TabAccent`, `RegexFilter`) and none changed.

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

121. **A preview of the item under the cursor beside the listing** - ranger's third column and lf's `preview` show the current file next to the list. **Present**: Ctrl+F3 turns the other panel into a preview of the file under the cursor and back ([TogglePreviewCommand.cs](../../iTerminal.Core/Commands/Drives/TogglePreviewCommand.cs), `ContentModelPreview`, `FilePreviewService`). Missing: nothing for a file manager with two panels. Seen in: ranger, lf.
122. **A layout chosen by one key** - btop's presets 0 to 9 switch the set of boxes with one key. **Partly present**: `WorkspaceManagerDialog` (Ctrl+Shift+F2) saves and restores whole layouts, with the digits 1 to 9 inside the dialog ([WorkspaceManagerDialog.cs:247](../../iTerminal.Core/Dialogs/Workspaces/WorkspaceManagerDialog.cs)), and Ctrl+Shift+Z zooms a panel (Survey 1 item 100). Not found: a chord outside the dialog that jumps to workspace N. Searched: `SwitchWorkspace`, `WorkspaceNumber`, `ApplyPreset`. Seen in: btop. Low value; two panels need few layouts.

**Navigation and keys**

123. **A sort key pressed again reverses the order, and a sort by count or date** - ncdu reverses on the second press and sorts by name, size, item count and modified time; Double Commander does it by header click. **Partly present**: the Process manager and `Table` reverse on the same column ([ProcessManagerDialog.cs:231](../../iTerminal.Core/Dialogs/ProcessManagerDialog.cs)); Disk usage only toggles name and size with `S` ([DiskUsageDialog.cs:355](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs)). Missing there: reverse, sort by file count. Seen in: ncdu. Related: finding 111.
124. **Vi-style movement keys in lists** - ranger, lf, ncdu and btop (`vim_keys`) take h, j, k and l. **Not adopted, and not a gap for the panel**: plain letters in the panel type into the command line, so h, j, k and l cannot move the cursor there. A dialog with no text input could accept j and k, but the dialogs' own letter keys (`s`, `r`, `g`, `n`, `e`, `d`) would then need a map per dialog. Searched: `VimKeys`, `ViMode`, `vim_keys`, `hjkl` (nothing). Seen in: ranger, lf, ncdu, btop. Skip unless a user asks.
125. **A filter box in the settings** - Double Commander's configuration window has a filter by parameter name (**unverified**, from a search snippet). **Not found**: `SettingsDialog` is a set of tab pages (global, panels, music, documents, network, background, quotes, screen saver) with no filter, and the command palette finds commands, not settings. Searched: `SettingsFilter`, `SettingSearch`, `FilterSettings`, `SearchSettings`, and `Filter` or `Search` in the `Settings*TabPage` files (only comments about the document and music folders). Seen in: Double Commander. Heuristic: Nielsen 6 (recognition) and 7 (efficiency). A setting that is easy to find is also easier to put under the NO_COLOR, theme and key-map items of Survey 1.
126. **The context menu key** - the WAI-ARIA guidance names Shift+F10 as the conventional key for the context menu. **Partly present**: the Menu key and Edit | Context Menu open the panel's menu ([PanelContextMenuCommand.cs](../../iTerminal.Core/Commands/PanelContextMenuCommand.cs), Resolved 73), but Shift+F10 is the user menu (mc's F2, [UserMenuDialogCommand.cs](../../iTerminal.Core/Commands/UserMenuDialogCommand.cs)) by decision, so a person who expects the common key gets a different dialog. Not changed; worth a line in the Help menu or in the user menu's title, so the choice is findable. Seen in: WAI-ARIA keyboard guidance.

**Feedback**

127. **A refresh interval the user can change** - btop has `update_ms` and `background_update`. **Not found** for the live dialogs: the Process manager's `RefreshInterval` is an `internal static readonly` one second ([ProcessManagerDialog.cs:22](../../iTerminal.Core/Dialogs/ProcessManagerDialog.cs)). Searched: `UpdateMs`, `SampleInterval`, `RefreshRate`, `RefreshSeconds` (nothing); `RefreshInterval` finds only constants of the clock, the music session and the document indexer. Seen in: btop. Low; the test suite would also gain from a constructor argument (the profiling overview lists `ProcessManagerDialogTest` among the slow classes).
128. **A list of work that shows progress and what failed** - lf's status line shows file-operation progress, and Double Commander's Operations Viewer lists operations and lets the user reorder, pause and stop them. **Partly present**: `TaskManagerDialog` pauses (`P`), reorders (Ctrl+↑/↓) and cancels (Del, then y), but a row has no progress or state and an ended task leaves at once (findings 110 and 115). Seen in: lf, Double Commander (and yazi, Survey 1 item 104).
129. **Flags on rows for what could not be counted** - ncdu marks a row with one character for a read error, another filesystem, a Linux pseudo filesystem, a link, a hard link already counted and an empty folder. **Partly present**: a folder that could not be read is flagged `Inaccessible` and the view shows the `PARTIAL` badge and "some of it could not be read" ([DiskUsageDialog.cs:257](../../iTerminal.Core/Dialogs/DiskUsageDialog.cs)); links are skipped without a row ([DiskUsageService.cs:179](../../iTerminal.Core/Services/DiskUsage/DiskUsageService.cs)). Missing: a flag per row. Searched: `OtherFilesystem`, `OneFileSystem`, `CrossDevice`, `SameDevice` (the hits are the URL scheme code and the iPhone drive), `HardLink` (the link dialogs and `LinkService`, not the size view). Seen in: ncdu. See finding 112.
130. **Disk usage against apparent size** - ncdu's `a` switches between the space on disk and the file lengths. **Not found**: `DiskUsageService` counts `FileInfo.Length` only ([DiskUsageService.cs:199](../../iTerminal.Core/Services/DiskUsage/DiskUsageService.cs)). Searched: `SizeOnDisk`, `AllocationSize`, `BlocksUsed`, `StatBlocks`, `ApparentSize`. Seen in: ncdu. See finding 112.
131. **Delete from the size view, with a confirmation** - ncdu's `d` deletes the row under the cursor and asks first. **Not found in `DiskUsageDialog`**; the pattern exists in `DuplicateFinderDialog` (Delete, then y/n, recycle bin) and in `TaskManagerDialog`. Searched: `Delete`, `Recycle`, `DeleteFolder` in `DiskUsageDialog.cs` (nothing). Seen in: ncdu. See finding 111.
132. **Save a scan and open it again** - ncdu exports a scan to JSON or a binary file (`-o`) and imports it (`-f`), and disables refresh, delete and shell for an imported scan. **Not found**. Searched: `SaveScan`, `LoadScan`, `ExportScan`, `ScanToJson`. Seen in: ncdu. Low; useful for a scan of a network or a remote machine that takes a long time.
133. **End a process from the process list, with a confirmation** - btop sends a signal to the selected process. **Not found**: the Process manager only lists (finding 116). Searched: `Kill` (the hits are the OCR engine, the Ollama server, the shell sessions and the external process runner, never a row of the Process manager). Seen in: btop. The confirmation follows item 135.
134. **Errors stay visible when a hidden task fails** - the Command Line Interface Guidelines say the logs hidden behind a progress bar must come back when something fails. **Present**: `BackgroundTask.Error` is kept so that a window that closes itself stays on screen long enough to read why ([BackgroundTask.cs:36](../../iConsole/Tasks/BackgroundTask.cs) to `:49`, and `file-operations.md`, "Error keeps the window up"). Open: the Task Manager does not keep it (finding 115). Seen in: Command Line Interface Guidelines.
135. **Confirmation scaled to the risk** - the guidelines ask for no prompt on a mild action, a prompt and a dry run on a moderate one, and a typed name on a severe one. **Present**: Delete asks y/n in the footer, the secure wipe and strip metadata ask twice, `FormatDriveDialog` needs the drive letter typed back ([FormatDriveDialog.cs:59](../../iTerminal.Core/Dialogs/FormatDriveDialog.cs)), and folder synchronisation shows its plan before it runs. `CLAUDE.md` makes a destructive key ask. Missing: nothing found; a dry run for Delete would be a plan list, and the recycle bin already does the job where there is one. Seen in: Command Line Interface Guidelines.

**Accessibility**

136. **Selection looks different from focus** - the WAI-ARIA guidance says focus is the one place keys act and selection can stay on other items. **Present**: the file panel keeps marks (Insert, Space, Shift+arrows) apart from the cursor row, and `ListBox.GetColor` draws the cursor row in the focused highlight only while the list has focus ([ListBox.cs:351](../../iConsole/Controls/ListBox.cs)). Seen in: WAI-ARIA keyboard guidance.
137. **Focus lands in a logical place after a dialog closes or a row goes** - the guidance warns that focus otherwise falls back to the page. **Present**: `key-patterns.md` records it (focus restore after a dialog, `ReplaceEntriesAndRestoreFocus` after a listing), and the Process manager and Disk usage keep the cursor on the same item through a refresh and a `GoUp`. Seen in: WAI-ARIA keyboard guidance.
138. **A control that cannot act stays findable** - the guidance keeps a disabled control focusable when its presence cannot be guessed from its neighbours. **Partly present**: `ContextMenuItem.IsEnabled` dims an entry and keeps it ([ContextMenu.cs:294](../../iConsole/Controls/ContextMenu.cs)); `MenuItem` has no disabled state, and a command that cannot run closes the menu in silence (finding 79). The Task Manager takes the other route and hides the task keys when no task is under the cursor (the guidance allows this when the keys can be inferred). Seen in: WAI-ARIA keyboard guidance.

**Suggested order**

1. Item 128 with findings 110 and 115, and item 131 with finding 111: the two screens a person opens to see what is going on, and the one step each from "look" to "do something".
2. Items 129 and 130 with finding 112 (a scan of a whole drive that can report a wrong number).
3. Item 125 (a filter in the settings), then item 123 (reverse and count sort in Disk usage), then item 127 (a refresh interval, also a test seam).
4. Item 126 (say where Shift+F10 went), item 133 (end a process), item 132 (save a scan).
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
150. **A listing of only the files a version-control tool reports as changed** - broot's `:gs` shows just the files `git status` lists. **Partly present**: the Git client dialog lists the working tree's status (`GitFileStatus`, [GitFileStatus.cs](../../iTerminal.Core/Model/Git/GitFileStatus.cs)). Not found as a filter of a file panel. Searched: `GitStatusFilter`, `OnlyChanged`, `GitChangedOnly`, `ChangedFiles`, `GitStatus`, `GitBadge` (`GitFileStatus` only). Low value for a twin-panel manager, where the Git client is one key away; useful as a panel filter of the existing type-to-search. Seen in: broot. Heuristic: Efficiency.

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

159. **Esc clears the marks** - vifm's Escape clears the selection, and its commands reset it. **Partly present**: `ClearMarksCommand` ("Unmark all") is in the Edit menu and the command palette and has no key ([ClearMarksCommand.cs:6](../../iTerminal.Core/Commands/Marks/ClearMarksCommand.cs), [EditMenuItem.cs:80](../../iTerminal.Core/Controls/MenuBar/EditMenuItem.cs)); Esc in the file panel clears a filter and nothing else ([ContentBrowser.cs:1415](../../iTerminal.Core/Controls/Contents/ContentBrowser.cs)). The rule to keep is `CLAUDE.md`'s "Esc closes one layer at a time": the filter first, then the marks. Searched for a key: `ClearMarks` with `Key` or `Escape` in `iTerminal.Core/Commands/Marks` (none). Seen in: vifm. Efficiency: after a copy the marks are consumed by the operation (finding 53), but a person who marked by mistake must open a menu.

160. **Query prefixes for a regular expression, content and a logical operator** - broot's `/`, `c/` and `!`, `&`, `|`. **Partly present**: the Find files dialog has separate boxes for the name (a `*.log` pattern), "Containing" text, folder, size and age ([FindFilesDialog.cs:89](../../iTerminal.Core/Dialogs/Search/FindFilesDialog.cs) to `:93`), which is easier to discover than prefixes. Not found: a regular expression, and "not containing". Searched: `Regex` in `FindFilesDialog.cs` and `FileSearch.cs` (nothing). Seen in: broot. Low; a check box "Regular expression" beside "Containing" would serve.

161. **The application tells the screen reader what to read** - the Windows Terminal specification proposes OSC 200, 201 and 202 so that a list that moves its cursor is announced once, not re-read whole; the page does not say it shipped, so this is a **proposal**. **Not found**: no screen-reader support in iConsole. Searched: `ScreenReader`, `Narrator`, `Announce` (only text-viewer and dialog comments about announcing a change), the sequence `]200` and `OSC 200` (nothing). A related and checkable pattern is to keep the terminal's cursor on the focused row so the terminal's UI Automation events point at it: `Control.OnFocusChanged` sets `IsCursorVisible` for a focused control ([Control.cs:571](../../iConsole/Controls/Control.cs)) and `TextBox` shows it ([TextBox.cs:819](../../iConsole/Controls/TextBox.cs)); `ListBox.cs`, `ComboBox.cs` and `ContentBrowser.cs` have no cursor call, so whether a list row has the terminal cursor on it is **unverified** (a `ITERMINAL_RENDER_DUMPS=1` dump or a `ConsoleAppDriver` test of the cursor position would show). Extends library comparison items 26 and 78 (roles and a plain mode). Seen in: Windows Terminal specification #13666.

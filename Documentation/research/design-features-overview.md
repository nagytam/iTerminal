# Design features and review

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

Design and usability work for iTerminal, in one document. It has two parts that share one number space:

- **Review**: findings on the iConsole controls and the iTerminal dialogs and panels, one section per scope, every finding numbered once across the document. A finding that is fixed is removed from its section and from the table below, and its number stays retired. Earlier references (for example "R2 finding 5") map to the numbers used now in the table under "Earlier finding numbers".
- **Surveys**: how other terminal file managers, terminal applications and design guidelines handle layout, navigation, feedback, accessibility and usability, checked against iTerminal. Survey items continue after the highest finding number and are never reused.

Numbers are never reused. Each run leaves this one document in place: it adds a survey, or replaces the section of a review scope reviewed before. Every scope below was re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`, by reading the source only (no build, no tests, no run). The Settings dialog scope and Survey 3 were added on 2026-12-02 at commit 4af5bc13 on branch `docs/design-settings-dialog`, also by reading only; the older scopes were not re-read in that run, and their line numbers are those of 2026-11-30.

The run of 2026-12-11 (commit `11af4df9`, branch `chore/upgrade-nuget-packages`, source read only) added the scope "System dialogs: Disk manager, Network manager and System information" (findings 162 to 172), finding 173, and Survey 5 (items 174 to 183). It also re-checked the open findings that the commits since 2026-12-02 touch: 116 is fixed and moved to Resolved, 156 is partly fixed and rewritten, 114, 118, 155 and 157 are unchanged. **File moves:** the split of `iTerminal.Core` into layers (#996) emptied `iTerminal.Core/`, so every source link in this document now points at the file's place in `iTerminal.Presentation/`, `iTerminal.Application/`, `iTerminal.Domain/`, `iTerminal.Infrastructure/` or `iTerminal.Composition/`; only the paths were corrected, and the line numbers of the older scopes are still those of the commits named in each scope.

The run of 2026-12-24 (commit `dc1afac0`, source read only; no build, no tests, no run) re-reviewed the file-operation dialogs on the XAML pages that replaced them (findings 46, 47, 49, 50, 53 and 54 carried over, findings 184 to 192 new), added Survey 6 (items 193 to 200), and recorded what the two usability pull requests #1099 and #1100 fixed. Six findings moved to [Resolved](#resolved) on this pass (32, 71, 75, 94, 114 and 118), and the sections no longer repeat the findings that Resolved already listed. The other scopes were not re-read.

> **Status, 2026-12-20.** The console dialogs that most findings describe were retired in commit `3e8376ad` ("the XAML application is the application"): `iTerminal.Presentation/Dialogs/*.cs` no longer exist. The findings below were checked against the XAML pages that replaced them, in `iTerminal.Presentation.Xaml/Dialogs/` and `Models/`. On this pass four were fixed and removed (31 was already fixed by the rewrite: the Git client asks before Push and Abort merge; 35, 89 and 109 were fixed), and 1 is partly fixed. The file links in the other findings still point at the retired code and are kept as the record of the review; a review of the XAML screens themselves is still to be done.

## Scopes

| Scope | Open findings |
| --- | --- |
| [iConsole list and text-input controls](#iconsole-list-and-text-input-controls) | 1, 2, 4, 5, 7 to 10 |
| [Recent UI changes: key map, grid queries, evidence notebook, tab progress, folder selector](#recent-ui-changes-key-map-grid-queries-evidence-notebook-tab-progress-folder-selector) | 12 to 14, 16 to 20, 23 to 28 |
| [Feedback controls, dialog shell, and the Git, remote, palette and file panel screens](#feedback-controls-dialog-shell-and-the-git-remote-palette-and-file-panel-screens) | 30, 33, 34, 37 to 43 |
| [File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe](#file-operation-dialogs-copy-and-move-delete-rename-multi-rename-conflict-prompt-secure-wipe) | 46, 47, 49, 50, 53, 54, 184 to 192 |
| [Music player: F3 music viewer, playlist and catalog panels, audio output](#music-player-f3-music-viewer-playlist-and-catalog-panels-audio-output) | 62 to 64, 72 |
| [Dialog set: tables, live data and labels across the dialogs](#dialog-set-tables-live-data-and-labels-across-the-dialogs) | 68 to 70 |
| [Menus: menu bar, drop-downs, context menu and the file panel's right-click menu](#menus-menu-bar-drop-downs-context-menu-and-the-file-panels-right-click-menu) | 74, 76 to 83 |
| [F3 viewer log history](#f3-viewer-log-history) | 84, 85 |
| [List-and-form dialogs: contact manager, environment variables editor, workspace manager](#list-and-form-dialogs-contact-manager-environment-variables-editor-workspace-manager) | 86 to 88, 90 to 93, 95 to 98 |
| [Monitoring dialogs: Task Manager, Disk usage and Process manager](#monitoring-dialogs-task-manager-disk-usage-and-process-manager) | 110 to 113, 115, 117, 119, 120 |
| [Settings dialog: the eight pages, their text fields and their small-terminal layout](#settings-dialog-the-eight-pages-their-text-fields-and-their-small-terminal-layout) | 140 to 143, 145 |
| [Settings theme and language pickers: the theme manager and the language dialog](#settings-theme-and-language-pickers-the-theme-manager-and-the-language-dialog) | 155 to 157 |
| [System dialogs: Disk manager, Network manager and System information](#system-dialogs-disk-manager-network-manager-and-system-information) | 166, 169, 172 |

Totals: 95 open findings (numbers 1, 2, 4, 5, 7 to 10, 12 to 14, 16 to 20, 23 to 28, 30, 33, 34, 37 to 43, 46, 47, 49, 50, 53, 54, 62 to 64, 68 to 70, 72, 74, 76 to 88, 90 to 93, 95 to 98, 110 to 113, 115, 117, 119, 120, 140 to 143, 145, 155 to 157, 166, 169, 172 and 184 to 192). 47 findings are fixed and removed; their numbers stay retired: 3, 6, 11, 15, 21, 22, 29, 31, 32, 35, 36, 44, 45, 48, 51, 52, 55 to 61, 65 to 67, 71, 73, 75, 89, 94, 109, 114, 116, 118, 139, 144, 146, 162 to 165, 167, 168, 170, 171 and 173 (see [Resolved](#resolved)). Numbers 99 to 108, 121 to 138, 147 to 154, 158 to 161, 174 to 183 and 193 to 200 are survey items.

## Earlier finding numbers

Each finding from an earlier pass, with its number in this document. "Open (partly fixed)" means a status check found part of the finding fixed; the finding stays open.

| Earlier reference | Number now | State |
| --- | --- | --- |
| R1 finding 1 | 1 | open (partly fixed) |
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
| R3 finding 3 | 31 | fixed (see Resolved) |
| R3 finding 4 | 32 | open |
| R3 finding 5 | 33 | open |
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
| R4 finding 5 | 48 | open |
| R4 finding 6 | 49 | open (partly fixed) |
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
   - Status: open, partly fixed on 2026-12-20. The typed value and the read-only well are black on yellow now (`TextBox`, `ComboBox`, `NumericUpDown` and `TimePicker`; `TextInputRenderTest` checks the contrast). The placeholder and the completion ghost are dark blue on yellow now (about 8.7:1; grey was about 3.7:1), checked by `TextBox_PlaceholderReadsAtFourPointFiveToOneOrMoreOnTheWell`. Still open: the well colours do not come from the theme. The grid, the query lines and the folder selector rows (finding 25) inherit the well.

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
   - Status: partly fixed on 2026-12-20. The drop-down (`PopupListView`) cuts and pads its rows with `TextWidth.Fit`, so a wide name no longer runs past the popup edge. The grid is fixed (`CsvGrid` uses `TextWidth`). Still open: the `TextBox` cursor and visible slice count characters, and the folder selector rows (finding 25) still count characters.

5. **Pasting several lines from the terminal presses Enter for each line** - Severity: **Medium**. Kind: usability.
   - Where: no bracketed paste anywhere (`grep 2004` over `iConsole`, `iConsole.Inputs.Windows`, `iConsole.Inputs.Posix` finds nothing). [iConsole/Controls/TextBox.cs:396](../../iConsole/Controls/TextBox.cs) (`InsertText`) already turns line breaks into blanks. Console survey item 2.
   - Problem: Ctrl+V works (clipboard service), but a terminal paste (Ctrl+Shift+V, right-click, middle-click) arrives as keys. Newlines in the pasted text are Enter, which in a dialog is the default button. Pasting two lines of paths can confirm a dialog after the first one. Heuristic: Error prevention, Efficiency. This adds a usability case to the research item, which only lists correctness.
   - Improvement: enable `ESC[?2004h` in the input source, deliver the paste as one event, and route it to the focused control's `InsertText` (or ignore it if the control takes no text). `IInputInjector` should have a paste method so a `ConsoleAppDriver` test can cover it. The existing `TextBox.InsertText` is the sink; no new text logic is needed.
   - Effort: M. **Unverified**: confirm with `ITERMINAL_KEY_TRACE=1` while pasting two lines into a dialog box.
   - Status: open. The query boxes are also affected: their length cap is fixed (`GridQueryCompletionModel.Attach`, 8192), the paste is not.

7. **`AutoCompletion` changes the control tree from a worker thread and waits on a task during initialisation** - Severity: **Medium**. Kind: performance, threading.
   - Where: [iConsole/Controls/AutoCompletion.cs:126](../../iConsole/Controls/AutoCompletion.cs) and `:219` (`Task.Run` -> `UpdateMatches`), `:306` to `:317` (`ApplyVisibility` sets `IsVisible` and calls `ShowPopupAsync`, which attaches the popup), `:274` (`UpdateTask.Wait()` for an in-memory model, reached from `OnInitializeAsync`).
   - Problem: `CLAUDE.md` says not to mutate the control tree from a worker thread; here `IsVisible` and `AddControl` run on a pool thread, and the generation counter plus the lock, `Popup` claim and re-check (`key-patterns.md`) exist to contain the races that follows. The inline `Wait()` in `OnInitializeAsync` blocks a dialog's opening for as long as matching takes (the list is the full history when the text is empty). Heuristic: Performance, Keyboard and focus.
   - Improvement: let the worker compute and set a "visible wanted" flag with the generation; apply it in `OnIdle`, the way `ListBox` applies `HasPendingUpdate`. Run the first match in the background, not in `OnInitializeAsync`. This should let some of the generation/lock code go; keep `Hide` idempotent.
   - Effort: M. **Unverified**: the existing tests pass on this design, so a race may be rare; a stress test that types and presses Esc quickly, with `MainLoopWatchDog` events, would show it.
   - Status: partly fixed, still open. The visibility is parked for `OnIdle` (`a022af8d`, `66dc1787`), and a model that does I/O starts its first update on a background task ([AutoCompletion.cs:113](../../iConsole/Controls/AutoCompletion.cs) to `:126`). The inline `UpdateTask.Wait()` ([AutoCompletion.cs:274](../../iConsole/Controls/AutoCompletion.cs), called from `OnInitializeAsync`) remains for in-memory models; the status check rates that remaining part Low.

8. **`ListBox` type-ahead is on in one dialog out of about thirty-four users** - Severity: **Low**. Kind: usability (efficiency).
   - Where: [iConsole/Controls/ListBox.cs:130](../../iConsole/Controls/ListBox.cs) (`EnableTypeAhead`, off by default), [iTerminal.Presentation/Dialogs/ThemeManagerDialog.cs:48](../../iTerminal.Presentation/Dialogs/ThemeManagerDialog.cs) (the only user). 34 files in `iConsole` and `iTerminal.Core` mention `ListBox<`.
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
    - Where: [iTerminal.Presentation/Controls/StatusBar/HotKeys.cs:209](../../iTerminal.Presentation/Controls/StatusBar/HotKeys.cs) (the title is a literal, `"F5-Copy"`; `LocalizeButtons` at `:495` only swaps the label after the last dash), `:558` (the layer a button shows on is now chosen from `ActiveKey`), [iConsole/Dialogs/HelpDialog.cs:134](../../iConsole/Dialogs/HelpDialog.cs) to `:140` (F1, Shift+F1, Tab, Enter, Esc are typed text). The commit message says the footer reads `ActiveKey`; only the choice of layer does.
    - Problem: `CopyCommand` mapped to `Ctrl+F5` appears on the Ctrl layer of the footer as `F5-Copy`, so the footer names a key that now does nothing. A command mapped to `none` disappears from the footer, which is right. The F1 start list states keys that may have been moved. Heuristic: Consistency, Feedback.
    - Improvement: build the footer title from `ActiveKey` (`Command.FormatKey` plus the localised label) when the button is laid out, keeping the literal as the fallback; build the F1 start lines from the commands' `KeyDisplayText` for F1 and Shift+F1. Add a `ScreenBuffer` test next to `iTerminal.Test/KeyMapTest.cs` that reads the footer after a remap.
    - Effort: M. **Unverified**: no render was taken; the title literal and the layer test were read.

13. **A binding onto another command's default key is accepted without a word** - Severity: **Medium**. Kind: usability (error prevention).
    - Where: [iTerminal.Application/Services/KeyBindings/KeyMapFile.cs:105](../../iTerminal.Application/Services/KeyBindings/KeyMapFile.cs) to `:113` (only the file's own keys are checked), `key-patterns.md` ("Known limitation", line 119). Tui comparison item 25 asks for "a keymap file with a conflict report".
    - Problem: `"CopyCommand": "F8"` is accepted, and Delete then competes with Copy for F8; the router picks one and the other becomes unreachable, with no message at start-up or later. This is the same failure as the Ctrl+Shift+X clash fixed in #695, created on purpose by the user. Heuristic: Error prevention and recovery.
    - Improvement: after the first layout, walk the tree with the logic of `CommandCatalog.Walk` (it already tracks `keysTaken` per control) and report each `ActiveKey` shared by two commands that can run in the same control chain, through the same notification the start-up service uses. No registry of defaults is needed if the check runs on the built tree.
    - Effort: M.

14. **Writing `keymap.json` needs C# type names the app never shows, and the reasons for a refusal are only in the log** - Severity: **Medium**. Kind: usability (discoverability, error recovery).
    - Where: [KeyMapFile.cs:72](../../iTerminal.Application/Services/KeyBindings/KeyMapFile.cs) (a command is named by its type name), [KeyMapStartupHostedService.cs:65](../../iTerminal.Infrastructure/Services/KeyBindings/KeyMapStartupHostedService.cs) to `:71` (`KeyBindingProblem.Reason` goes to `_logger.Warning`; the toast carries only the names and "The log says why"). The help and palette screens list titles and keys, not type names. No menu entry or palette command opens or creates the file.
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
    - Where: [EvidenceCommands.cs:303](../../iTerminal.Presentation/Commands/Evidence/EvidenceCommands.cs) to `:352` (a bare `Task.Run`, one toast when all files are done), `panels-and-drives.md` ("A file is read once... hashed as written"). OSC 9;4 and the taskbar read only `TaskManager` tasks (`TaskbarProgressCalculator`).
    - Problem: video or disk-image evidence can take minutes. The panel stays unchanged, the tab shows no progress, nothing says which file is being read, Esc does nothing, and a second Ctrl+Shift+X can start a second copy at the same time. Heuristic: Feedback and visibility of status, Efficiency, Keyboard (cancel).
    - Improvement: run the copy as a `BackgroundTask` through `TaskManager` (as `CopyDialogCommand` does), report bytes read as progress and honour a cancellation token in `AddFileAsync`. The tab indicator from #684 then works for free.
    - Effort: M.

18. **Voice recording: the prompt does not move, and the 60 second limit is silent** - Severity: **Medium**. Kind: usability (feedback).
    - Where: [EvidenceCommands.cs:471](../../iTerminal.Presentation/Commands/Evidence/EvidenceCommands.cs) to `:482` (static text "Recording since HH:mm:ss"), [iTerminal.Application.Media.Speech/PcmBuffer.cs:13](../../iTerminal.Application.Media.Speech/PcmBuffer.cs) (bytes past `Pcm.MaxBytes` are dropped), [Pcm.cs:10](../../iTerminal.Application.Media.Speech/Pcm.cs) (`MaxSeconds = 60`).
    - Problem: the microphone is live behind a text prompt that shows a start time, not an elapsed time or a level. After 60 seconds the buffer stops growing, but the prompt still says "recording", so a speaker keeps talking into nothing. Heuristic: Feedback and visibility of status, Error prevention.
    - Improvement: show elapsed seconds and "of 60" in the prompt text (the voice input in the AI bar already shows a live state; reuse its label), and end the prompt with a message when the cap is reached.
    - Effort: S to M. **Unverified**: how often the prompt text is redrawn was not traced.

19. **The evidence notebook is reachable only by two chords and the palette; Ctrl+Shift+Q may be a terminal host's close key** - Severity: **Medium**. Kind: usability (discoverability).
    - Where: [EvidenceCommands.cs:112](../../iTerminal.Presentation/Commands/Evidence/EvidenceCommands.cs), `panels-and-drives.md` ("Not yet done: a Places entry and menu items"; Verify is "palette only"), [ToolsMenuItem.cs:84](../../iTerminal.Presentation/Controls/MenuBar/ToolsMenuItem.cs) to `:166` (the submenu groups, for comparison).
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
    - Where: [iTerminal.Presentation/AI/GridQueryAssistant.cs:17](../../iTerminal.Presentation/AI/GridQueryAssistant.cs) (`"AI is off (AI:Provider)"`), [iConsole/Tabular/GridSchema.cs:36](../../iConsole/Tabular/GridSchema.cs) (`"AI is not set up"`). The other `Grid.Ai.*` messages use `UiText.Get`.
    - Problem: in German or Hungarian the status line mixes languages, and "AI:Provider" tells the user a setting name without saying where to change it. "Asking the AI model…" has no cancel other than closing the dialog. Heuristic: Consistency, Error recovery.
    - Improvement: move both strings to `UiText.Get` in all six `.resx` files, and say "turn it on in Settings" with the page name used by the settings dialog.
    - Effort: S.

25. **Folder selector rows are shortened by characters, once, at the width known when the row was built** - Severity: **Low**. Kind: usability (resilience to size).
    - Where: [FolderSelectorHistoryTabPage.cs:70](../../iTerminal.Presentation/Dialogs/FolderSelectorHistoryTabPage.cs), [FolderSelectorSpecialFolderTabPage.cs:188](../../iTerminal.Presentation/Dialogs/FolderSelectorSpecialFolderTabPage.cs), [FolderSelectorFavouritesTabPage.cs:264](../../iTerminal.Presentation/Dialogs/FolderSelectorFavouritesTabPage.cs), [StringHelper.cs:176](../../iConsole/Helper/StringHelper.cs) (`Shrink` keeps the first and last chars and drops the middle).
    - Problem: the new "Name  Path" label (#679, #681) is good, but `Shrink` runs inside `TransformItem` with `_listBox.ViewSize.Width` at that moment, so a terminal resize leaves old cuts, and a CJK folder name is counted as one cell per glyph. Heuristic: Resilience to size and content.
    - Improvement: shorten at draw time (a `ListBox` that takes a `Func<T, int, string>`), or rebuild the rows from `OnInitializeLayout` when the width changes; use `TextWidth.Fit`.
    - Effort: S to M. **Unverified**: a resize was not simulated.

26. **The Drives page changes its empty text without asking for a repaint** - Severity: **Low**. Kind: usability (feedback).
    - Where: [FolderSelectorDrivesTabPage.cs:91](../../iTerminal.Presentation/Dialogs/FolderSelectorDrivesTabPage.cs) to `:95` (`OnIdle` sets `EmptyText` every pass), [ListBox.cs:70](../../iConsole/Controls/ListBox.cs) (a plain auto-property, no `StateHasChanged`).
    - Problem: when the first drive pass ends with no drives, the page can keep saying "Reading the drives…" until something else repaints it. With drives present the list fills and repaints, so this shows only on a machine with none. Heuristic: Feedback.
    - Improvement: call `StateHasChanged()` in `OnIdle` only when the chosen text changes.
    - Effort: S. **Unverified**.

27. **Two small wording and layout inconsistencies on the folder selector** - Severity: **Low**. Kind: consistency.
    - Where: [FolderSelectorFolderTreeTabPage.cs:44](../../iTerminal.Presentation/Dialogs/FolderSelectorFolderTreeTabPage.cs) (`Indexing... {0} folders so far`, three dots) against `FolderSelector.Drives.Reading` (`…`, one glyph; about 124 strings use `…` and 27 use `...`), [FolderSelectorPathTabPage.cs:213](../../iTerminal.Presentation/Dialogs/FolderSelectorPathTabPage.cs) to `:217` (when the schemes hint does not fit, the last visible row is replaced by `...`, so a whole row of schemes disappears).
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
- The Favourites page asks before removing, defaults to "no", and drops the question on Esc as the first of two presses through `ITransientOverlayHost` ([FolderSelectorFavouritesTabPage.cs:123](../../iTerminal.Presentation/Dialogs/FolderSelectorFavouritesTabPage.cs)); the delete runs only if the cursor still rests on the favourite the question named.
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

30. **A failure toast is cut at three lines, lasts ten seconds, cannot be dismissed from the keyboard, and the history that keeps it has no screen** - Severity: **Medium**. Kind: usability (feedback, error recovery).
    - Where: [iConsole/Controls/Toast.cs:20](../../iConsole/Controls/Toast.cs) and `:71` to `:75` (`MaxMessageLines` = 3, the rest becomes `…`), `:132` to `:147` (only a click dismisses), [ToastHost.cs:180](../../iConsole/Controls/ToastHost.cs), [iConsole/Services/NotificationService.cs:37](../../iConsole/Services/NotificationService.cs) (`History`, capped at 100) and `:137` (`DismissAll`); a search of `iConsole`, `iTerminal.Core` and `iTerminal` finds no reader of `History` and no caller of `DismissAll` outside tests. `notifications.md`: "It never takes focus or a key"; errors stay 10 s. Console survey item 108 (toast actions) is the related research.
    - Problem: the finished-operation toast is "the only place" a failed copy that the user closed the window on is reported (`TaskNotificationHelper`). A long error such as a path plus an exception text is cut mid-sentence, disappears in ten seconds, and the user who was looking at the other panel cannot call it back. A keyboard-only user cannot clear a stack of four toasts that covers the top-right of the panel. Heuristic: Feedback and visibility, Error recovery, Keyboard.
    - Improvement: add a "Notifications" list (palette command and Tools menu entry) that shows `INotificationService.History` in a `ListBox` with the full text, severity mark and time, plus a "Dismiss all toasts" command calling `DismissAll`. Reuse the severity marks from `Toast.SeverityMark`. Keep the toast itself non-modal.
    - Effort: M.
    - Status: open (spot-checked at 3ba7401f: `History` still has no reader outside the service and tests).

33. **Once one entry is marked, every file panel `Draw` scans the whole listing** - Severity: **Medium**. Kind: performance.
    - Where: [iTerminal.Presentation/Controls/Contents/ContentBrowser.cs:548](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs) (`GetFooter()` in `Draw`), [iTerminal.Presentation/Model/ContentModels/ContentModelBase.cs:250](../../iTerminal.Presentation/Model/ContentModels/ContentModelBase.cs) to `:256` (`EntryCountFooter` calls `GetMarkedEntries()`, then sums sizes) and `:387` (`FilteredEntries.Where(IsMarked)`), `IsMarked` at `:303` to `:315` (a `TrimEnd` string and a lock per entry). `MarkedCount` (`:281`) does the same and is read by `ClearMarksCommand.CanExecute` ([ClearMarksCommand.cs:12](../../iTerminal.Presentation/Commands/Marks/ClearMarksCommand.cs)), which the command palette and F1 help call for every command.
    - Problem: with no marks the footer is cheap (`_marks.Count == 0` returns early). With one mark in a folder of 100 000 entries, every repaint of either panel (each cursor move) allocates a trimmed string and takes a lock per entry, before drawing 30 rows. This is a frame-budget risk exactly when a user is doing the heavy task (marking many files). Heuristic: Performance, Resilience to content.
    - Improvement: cache `(markedCount, markedBytes)` in the model and invalidate it where the marks or the entries version change (`SetMark`, `ClearMarks`, the listing swap that already moves the entries version), and have `EntryCountFooter` and `MarkedCount` read the cache. Assert with a model whose `FilteredEntries` counts reads that two draws read the listing once.
    - Effort: S to M. **Unverified**: no timing taken; confirm with `RecordingStopwatchFactory` over 100 000 entries.

34. **A marked row differs from an unmarked one only by colour** - Severity: **Medium**. Kind: accessibility.
    - Where: [ContentBrowser.cs:964](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs) to `:974` (`PaintMarked`: yellow bold, dark red under the cursor), [ContentModelBase.cs:253](../../iTerminal.Presentation/Model/ContentModels/ContentModelBase.cs) (the footer count "N marked" is the only text cue).
    - Problem: the marks are what F5, F6 and F8 act on. On a terminal where bold yellow is close to the normal text colour (a monochrome or high-contrast palette, a light terminal background), the user cannot see which rows will be deleted. mc and Far give marked rows an extra glyph or a different background. Heuristic: Accessibility (no colour-only meaning), Error prevention.
    - Improvement: prefix marked rows with a glyph in the row's first cell (`*`, as mc does; `FormatItemName` already owns the prefix) or add an underline; keep the colour. Add a `ScreenBuffer` assertion that a marked and an unmarked row differ in text, not only colour.
    - Effort: S to M (column alignment of the name).

37. **Focus on a `Button` or `CheckBox` is shown by a foreground colour change only, and the default scheme makes it low contrast** - Severity: **Medium**. Kind: accessibility.
    - Where: [iConsole/Controls/Buttons/Button.cs:210](../../iConsole/Controls/Buttons/Button.cs) (`GetColor`: Focused is `SelectedFocusedForeground` on the unchanged `ButtonBackground`), [iConsole/Controls/CheckBox.cs:125](../../iConsole/Controls/CheckBox.cs) to `:127` (the same on the plain background), [iConsole/Display/ColorScheme.cs:24](../../iConsole/Display/ColorScheme.cs) to `:39` (Default scheme: `SelectedFocusedForeground = DarkGreen` on `Blue` and `DarkBlue`; `DisabledForeground = White`, equal to `Foreground`; `DisabledBackground = Gray`). The scheme list has `Default`, `Dark` and `Mainframe` ([iConsole/Data/Theme.cs:3](../../iConsole/Data/Theme.cs)); the earlier reviews' phrase "light and dark themes" does not apply, there is no light theme and no high-contrast one. Tui comparison items 26 and 78 ask for a high-contrast theme.
    - Problem: the only cue for "the Tab key is here" is dark green text on blue. Under many 16-colour palettes that is hard to see, and a disabled control in the Default scheme keeps white text (on grey). The button border `[ ]` and the check mark do not change with focus. Heuristic: Accessibility (readable at 16 colours, no colour-only meaning).
    - Improvement: add a non-colour focus cue: draw the focused button as `>Title<` or reverse video, and a leading `>` before the check mark; set `DisabledForeground` to `DarkGray` in the Default scheme. Add a third `HighContrast` scheme later (the theme manager lists schemes from `ColorSchemes`).
    - Effort: S for the cue, M for a scheme. **Unverified**: contrast depends on the terminal palette; confirm with a render dump on Windows Terminal's Campbell and a Linux xterm palette.

38. **Closing the Git client while a push or pull runs loses its result** - Severity: **Low**. Kind: usability (feedback).
    - Where: [GitClientDialog.cs:1050](../../iTerminal.Presentation/Dialogs/Git/GitClientDialog.cs) to `:1052` (Esc closes at once, also while `_busy`), `:788` to `:820` (the result goes to `SetMessage` on a closed dialog), no `INotificationService` in the file, while [GitSyncDialog.cs:395](../../iTerminal.Presentation/Dialogs/Git/GitSyncDialog.cs) notifies on completion.
    - Problem: a slow push over a bad link, Esc to get on, and the user never learns whether it worked or why it failed. Heuristic: Feedback, consistency with the sync dialog.
    - Improvement: inject `INotificationService` (optional, as `GitSyncDialog` does) and notify from `RunAction` when the dialog is no longer open; or refuse to close while `_busy` and say so.
    - Effort: S.

39. **The palette omits commands that cannot run now without saying so, and Enter ignores a command that then refuses** - Severity: **Low**. Kind: usability (feedback).
    - Where: [iTerminal.Application/Services/CommandPalette/CommandCatalog.cs:73](../../iTerminal.Application/Services/CommandPalette/CommandCatalog.cs) (`!canExecute` skips the entry), [CommandPaletteDialog.cs:196](../../iTerminal.Presentation/Dialogs/CommandPaletteDialog.cs) to `:207` (`Close()` first, then `return await entry.Command.RunAsync(null)`; the result is dropped and the key handler returns true), `:328` ("No command matches.").
    - Problem: typing "extract" with a file panel on a folder shows "No command matches.", which reads as "this app cannot do it". The command exists; it needs a different cursor row. Heuristic: Discoverability, Feedback. The palette also shows no matched letters for a fuzzy hit (research item 22 says `FuzzyMatcher` returns positions), so "cfld" finding "Compare folders" looks arbitrary.
    - Improvement: collect unavailable commands too, flagged `IsAvailable = false`, drawn in `DisabledForeground` with the reason in the description line (`Description` already has a row); Enter on one keeps the palette open and says why. Highlight the matched positions in `PaletteList.Draw`.
    - Effort: M. **Unverified**: how many commands expose a reason for `CanExecute` false is not known; most would show only "not available here".

40. **Folder completion goes quiet when the listing is slow, and offers case-insensitive matches on case-sensitive file systems** - Severity: **Low**. Kind: usability.
    - Where: [iTerminal.Presentation/Model/DirectoryCompletionModel.cs:262](../../iTerminal.Presentation/Model/DirectoryCompletionModel.cs) (`ListCached` waits up to `DefaultListTimeout`, 750 ms, then offers no children), `:139` (`StartsWith(prefix, OrdinalIgnoreCase)`), `:230` to `:255` (`TryParse` needs a `/` or `\`, so `~/` and `%USERPROFILE%\` list nothing), [AutoCompleteCommand.cs:25](../../iConsole/Commands/AutoCompleteCommand.cs).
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
    - Where: [Toast.cs:52](../../iConsole/Controls/Toast.cs) to `:57` (`Color.Green`, `Color.Yellow`, `Color.Cyan` per severity; the mark `✓ ! ✗ i` does carry the meaning, which is right) and `:79` to `:86` (`Ellipsize` by `Length`); [LanguageDialog.cs:68](../../iTerminal.Presentation/Dialogs/LanguageDialog.cs) to `:69` (cursor row `Color.Yellow` text, the row has no background bar, the dialog rebuilds a list from `InfoLines` and has no PageUp), `:53` (height `Languages.Count + 4` is not clamped to the terminal). Extends finding 1. The remote manager's status line no longer uses a fixed colour.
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
2. Medium, high leverage: finding 29 (progress window Esc), finding 30 (notifications list and dismiss-all), finding 33 (cache the marks summary; a frame-budget risk), finding 34 (mark glyph), finding 37 (focus cue).
3. Low: findings 39, 40, 41, 43, in that order; 41 before any dialog uses `Table<T>`.

Nothing here is High: no finding shows a loss of data or a measured miss of the 200 ms budget. Findings 29, 31 and 33 could reach that on a real system and should be confirmed first with a key trace, a `ConsoleAppDriver` test and `RecordingStopwatchFactory`.

## File-operation dialogs: copy and move, delete, rename, multi-rename, conflict prompt, secure wipe

Scope: the dialogs a user opens most often to change files, with what runs after Enter: `TransferDialog`, `DeleteDialog`, `RenameDialog`, `MultiRenameDialog`, `ConflictPromptDialog`, `TransferProgressDialog` and `WipeDialog`, all now in `iTerminal.Presentation.Xaml`. Re-reviewed on 2026-12-24 at commit `dc1afac0`, because Survey 6 bears on it most and because the XAML pages and the operations behind them had not been reviewed. Read: `CLAUDE.md`, `FileOperationDialogs.cs`, `FileOperationModels.cs`, `FormXamlDialog.cs`, `FormButtons.cs`, the XAML pages, `ConflictPromptDialog.cs`, `ConflictPromptModel.cs`, `MultiRenameModel.cs`, `TransferProgressModel.cs`, `WipeModel`, the file commands, the transfer, delete and rename code of `ShellViewModel`, `PanelModel.Relist`, `FileSystemService`, `IFileSystem`, `FileConflictResolver` and `FileConflictPolicy`. Not done: no app launch, no tests run, no render dump, no key trace, no timing. Everything that rests on reading alone is marked **unverified**.

### Summary

- Two High findings: replacing a folder on a move or rename deletes the folder that was there, for good, while every word on screen speaks of files (finding 184); and Esc on the progress window does not stop a local copy or move of the item in hand, which then reports success (finding 185).
- Several safeguards of the console dialogs did not survive the move to XAML: the free-space check, undo of multi-rename and of moves, the progress of a delete, and the guard against a second Enter on the wipe (findings 186, 187, 190 and 191).
- Every operation that succeeds clears the marks in both panels (finding 53), and the first error ends a batch (finding 188).
- Wins: operations run off the key handler, the delete dialog names a permanent delete in words and colour, the multi-rename preview costs no disk access, and the overwrite question has no default answer.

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

Scope: the music player. It was picked as one area because it is the feature with run-time state outside the UI (a pump thread, an audio device, a library index) and it is operated through three screens that must agree: `MusicFileViewerDialog` (F3 on an audio file), `ContentModelMusicPlaylist` (`musicplaylist://`, the queue) and `ContentModelMusicCatalog` (`musiccatalog://`, the library), with the commands in `iTerminal.Core/Commands/Music/` and the device service behind them. The other F3 viewers (CSV, HDF5, Parquet) are covered for their query line by the Recent UI changes section and are left for a later pass. Reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`. Read: `CLAUDE.md`, `media-and-documents.md` (audio playback, F3 music viewer, the two panel drives, tag editing), the research overviews and `tui-library-comparison.md` (searched for music, audio, player and playlist), the heading and finding conventions of the earlier sections, and the source of `MusicFileViewerDialog`, `ContentModelMusicBase`, `ContentModelMusicPlaylist`, `ContentModelMusicCatalog`, the music commands, `AudioDeviceService`, the `GetDevices` and `RunLines` code of `PulseAudioSink` and `AplayAudioSink`, `Playlist.Move`, `IPlaylistService`, `MusicLibraryService` (`Entries`, `ExpandResult`, `CompareEntries`), `Dialog.OnIdle`, `ContentBrowser` (command list and footer) and the key hint strings in the six `.resx` files. Every open finding was checked against the source and its line numbers updated. Findings 56 to 61 (direct transport keys, the viewer key line, queue reorder, save and load, the "Unknown artist" rows, album order, the catalog rebuild cost) are fixed on this branch and removed, together with the earlier finding 55; their numbers stay retired. Not done: no app launch, no tests run, no render dump, no key trace, no timing. Findings that rest on reading alone are marked **unverified**.

### Summary

- Nothing High is open: the earlier High finding (the audio device list built on the UI thread) and the Medium findings about the missing transport keys, the cut viewer key line, the queue that could not be reordered, saved or loaded, the "Unknown artist" rows, the album order and the catalog rebuild cost are all fixed and removed. What is left is one small fault left by the device fix (finding 72) and polish (findings 62 to 64).
- Strengths to keep: the shared player singleton, the stale-read guard on tag reads, rows rebuilt only when the queue, the cursor or the state moved, and a status line that puts the engine's errors before the viewer's own.

### Findings

62. **Several viewer texts are English strings in code, and two colours are fixed** - Severity: **Low**. Kind: localization, accessibility.
    - Where: [MusicFileViewerDialog.cs:192](../../iTerminal.Presentation/Dialogs/Music/MusicFileViewerDialog.cs) ("This file carries no tags."), `:465` ("(needs ffmpeg)"; the `MusicView.NeedsFfmpeg` key is used at `:239`), `:469` ("Tags"), `:476` ("Player"), `:500` ("Volume" and "Output:"), `:590` ("Default output"; the "Looking for outputs…" beside it is localized), `:455` (`Color.Cyan`), `:497` (`Color.Green`); [MusicLibraryEntry.cs:19](../../iTerminal.Domain/Data/Music/MusicLibraryEntry.cs) (`UnknownArtist` and `UnknownAlbum` are English words that the catalog uses as the names of the untagged folders). The panel models use `UiText` throughout.
    - Problem: in a German or Hungarian session the viewer's labels stay English, and the path line and the playing state use colours that ignore the theme (Cyan and Green on a light scheme). The state is also carried by a glyph (`▶ ‖ ■`), so the meaning is not colour-only; that part is fine. Heuristic: Consistency, Localization, Accessibility.
    - Improvement: add keys (for example `MusicViewer.NoTags`, `MusicViewer.NeedsFfmpeg`, `MusicViewer.TagsBand`, `MusicViewer.PlayerBand`, `MusicViewer.Output`, `Music.UnknownArtist`, `Music.UnknownAlbum`) to all six `.resx` files and map the two constants to them at display time (the constants stay as keys for the match); take the colours from the scheme (a success colour is proposed in finding 43).
    - Effort: S.
    - Status: partly fixed, still open. The catalog's search rows no longer carry the "A  " and "L  " letter prefixes; the viewer's labels and the two colours are unchanged.

63. **The viewer repaints 20 times a second for as long as it is open and allocates on every frame** - Severity: **Low**. Kind: performance.
    - Where: [Dialog.cs:95](../../iConsole/Dialogs/Dialog.cs) to `:120` (`OnIdle` calls `StateHasChanged` every 50 ms), [MusicFileViewerDialog.cs:449](../../iTerminal.Presentation/Dialogs/Music/MusicFileViewerDialog.cs) to `:516` (ten interpolated strings and one `ConxelString` each, a `FirstOrDefault` closure in `CurrentDeviceName`), `:660` (`string[] units` allocated in `FormatSize` on every call).
    - Problem: a paused or stopped file, or a file that is not the cued track, has nothing that moves, yet the whole dialog including the tag list is drawn 20 times a second. The elapsed time changes once a second. The cost per frame is small; it is paid by every viewer left open and, on a slow terminal, by the diff writer. Heuristic: Performance.
    - Improvement: let `Dialog` ask a virtual `NeedsIdleRepaint` (default true) that the viewer answers true only while loading or while its file is playing; cache the text of the static rows (path, artist, title, album, format) when `_metadata` or the width changes; make `units` a static readonly array.
    - Effort: S. **Unverified**: no frame timing.

64. **Wide characters, a short terminal and a half-width footer are not handled** - Severity: **Low**. Kind: accessibility, resilience to content.
    - Where: [MusicFileViewerDialog.cs:199](../../iTerminal.Presentation/Dialogs/Music/MusicFileViewerDialog.cs) (`Name.Length`), `:611` (`{label,-8}`), `:628` (`text[..w]` and `PadRight` by char count), `:443` (nothing drawn when the inner height is 10 rows or fewer, a terminal of 13 rows or less), [ContentModelMusicPlaylist.cs:537](../../iTerminal.Presentation/Model/ContentModels/ContentModelMusicPlaylist.cs) (`header.Length`) and `:563` (`GetFooter`, a footer of about 80 characters), [ContentBrowser.cs:548](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs) (`Shrink` to the panel width elides the middle).
    - Problem: music libraries are where CJK and emoji titles are most common; the viewer's rows and the panel header count characters, so a wide title overflows or splits a pair (finding 4 covers the control level). On a short terminal the viewer shows an empty frame with no message. In a 40 column panel the footer's middle (volume, repeat, shuffle) is what `Shrink` removes, while the hint text at the end stays. Heuristic: Resilience to size and content.
    - Improvement: use `TextWidth.Of` and `TextWidth.Fit` in `WriteLine` and the header (as `CsvGrid` now does); draw a "Terminal too small" line when the dialog cannot fit its rows; move the hint to the front of the footer so that the state items, not the hint, are the part elided only when needed.
    - Effort: S to M. **Unverified**: all three by reading only; a `ScreenBuffer` test with a CJK title and an 80x12 buffer would show them.

72. **The viewer builds the device name on every idle pass to decide whether to repaint, which the dialog already does every 50 ms** - Severity: **Low**. Kind: performance. Found while checking the audio device fix (finding 55, removed).
    - Where: [MusicFileViewerDialog.cs:597](../../iTerminal.Presentation/Dialogs/Music/MusicFileViewerDialog.cs) to `:607` (`OnIdle` calls `CurrentDeviceName()` before `base.OnIdle()`), `:578` to `:591` (`GetDevices()` under a lock, a `FirstOrDefault` closure, a string compare, `UiText.Get` while probing), [Dialog.cs:107](../../iConsole/Dialogs/Dialog.cs) to `:119` (the base repaints at most every 50 ms).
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
- The device service reads from a cache while a probe runs on the thread pool, numbers each probe so a late result cannot overwrite a newer one, and keeps the old list until the new one lands ([AudioDeviceService.cs](../../iTerminal.Infrastructure/Services/Music/AudioDeviceService.cs)). Panels and viewer show "Looking for outputs…" meanwhile.

### Research cross-reference

- **Tui comparison item 110 (scrolling text):** confirmed by this scope. The playlist header shows state, title, times and bar and cuts the title with `Shrink` when the panel is narrow; a scrolling title is the stated use for a music status line. Not built; no layout decision is needed first.
- **Console survey item 1 (wide characters):** finding 64 adds the music screens to the screens that still count characters; no new item.
- The AI and security overviews have no item about audio, playlists or tags, so no AI or security feature in them needs room in these screens. Voice input in the AI bar does not use the music device service.
- Research against source: no disagreement found in the three overviews. `media-and-documents.md` said saved playlists can be "opened in the panels"; with queue save and load built (`[Playlists]` folder, finding 58 removed) the page and the source now agree.

### Suggested order

1. Quick wins (S): finding 72 (idle lookup), finding 62 (strings and colours), finding 63 (idle repaint and static rows).
2. Low: finding 64.

## Dialog set: tables, live data and labels across the dialogs

Scope: all 128 dialog classes under `iTerminal.Core/Dialogs` and `iConsole/Dialogs`, read for how their tables are built, whether they refresh, and whether their text is localized. Reviewed on 2026-11-21 at commit 7a0b4b3a and re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every open finding was checked against the source and its line numbers updated; findings 65, 66 and 67 are fixed and removed. Method: a signal pass over all 128 (hand-padded columns with `PadRight`/`PadLeft`, `OnIdle` refresh, own `GetKeyHints`, `UiText` use, hard-coded English), then a close read of the dialogs the signals flagged. Form dialogs get their key hints from their fields (`FormDialog`), so "no hints" alone is not a finding. Not done: no run-time check, no render dump, and not every dialog was read in full. The status of each finding is from reading code, not from a run, except where a test is named.

### Summary

- Most of the set follows the rules: `ListBox`, `Table<T>` and `VirtualTable<T>` are bound to collections, and the live dialogs refresh from `OnIdle`. The weak spot is a family of dialogs that paint a table by hand: a `Put` per row, a `PadRight` per column and a fixed width, with no header that sorts and no binding.
- The worst cases are fixed: the Network manager and the Bluetooth devices are bound tables now, and so are the print queue, the torrent list, the streams list, the to-do list, the password list and the stock lists. Two dialogs still paint a table by hand (finding 68).
- Open: the mail and benchmark tables (finding 68), the Torrent manager's width and key lists (finding 69) and the System information text (finding 70).

### Findings

68. **Two dialogs still paint their tables by hand: the mail inbox and message headers, and the benchmark results** - Severity: **Low**. Kind: consistency, maintainability.
   - Where: [MailDialog.cs:1061](../../iTerminal.Presentation/Dialogs/Mail/MailDialog.cs) to `:1064` (the message header lines, a `PadRight(9)` label per line) and `:1150` (`Put` cuts by `text[..width]` and pads by char count), [PerformanceBenchmarkDialog.cs:241](../../iTerminal.Presentation/Dialogs/Benchmark/PerformanceBenchmarkDialog.cs) (`CategoryName(category).PadRight(24) + ScoreText(...)`).
   - Problem: each dialog measures its own columns and pads text to them. A column cannot be sorted by a header click, a value that is longer than its column is cut by hand, and a wide character misaligns the row. Heuristic: Consistency, Data binding. The same job is done by `Table<T>`, which binds to a `ConcurrentObservableCollection`, redraws on `CollectionChanged`, and already has `SortColumn`/`SortRequested`, which `ProcessManagerDialog` uses.
   - Improvement: convert the mail inbox to `Table<MailListing>` with the listings applied on the UI thread in `OnIdle` (the inbox is written from a worker thread and needs that hand-off first), and the message headers to a `KeyValueList` (recommended); keep the benchmark's prompt, overall score and notes as text and make only the probe rows a table, which changes the 22-row test (recommended), or record the report as not a table. Each conversion needs its localized column headers in all six `.resx` files, inserted in sorted order, and its own tests.
   - Effort: M per dialog. **Unverified**: neither conversion has a test that reads a row back from the table yet.
   - Open points (decisions still needed): (1) the mail inbox and headers as above, or a follow-up; (2) the benchmark results are a grouped report whose blank separators keep the Network group on a 22-row screen, so a table needs a layout decision first.
   - Status: open, mostly fixed. Converted since the first pass: the network manager and the Bluetooth devices, the print queue, the torrent list, the streams list, the ToDo list, the password list (`Table<PasswordEntry>`, secrets stay out of the columns), the stock watchlist and search hits (`Table<StockRow>`, `Table<StockSearchHit>`) and the Market terminal monitor. `Table` gained an optional `RowForeground` and wraps its empty text over as many rows as it needs.

69. **The Torrent manager still sizes its name column with a magic width, has no sort, and keeps two key lists** - Severity: **Low**. Kind: maintainability, usability.
   - Where: [TorrentManagerDialog.cs:379](../../iTerminal.Presentation/Dialogs/Torrents/TorrentManagerDialog.cs) (`int nameWidth = Math.Max(10, (int)_table.ViewSize.Width - 53);`), `:32` (`ListRows = 14`), and the footer: `Hints()` draws the list keys inside `Draw` (`:649`), while `GetKeyHints` (`:132`) lists the same keys for the shared footer.
   - Problem: the 53 is the sum of the other columns and the gaps, so changing a column means changing this number. The list cannot be sorted (no `SortRequested` handler), which matters once a dozen torrents are in it (the list is fixed at 14 rows and scrolls). The two key lists can drift, and nothing checks that they agree. Heuristic: Consistency, Maintainability.
   - Improvement: derive the name width from the other columns' widths (or let the last column take the rest), wire a sort on Name, State and Done through `Table.SortRequested`, and keep one key source (`GetKeyHints`) instead of `Hints()`. Test: the footer names the same keys `Hints()` names, until `Hints()` is removed.
   - Effort: S. **Unverified**: whether `Draw` and the base footer both paint the key line today; a render dump of the Torrent dialog would settle it.
   - Status: open, partly fixed. The hand-painted rows are gone (the list is a `Table<TorrentItem>`); the magic width, the sort and the second key source remain.

70. **The System information dialog is a key/value list written as text, with no key hints of its own** - Severity: **Low**. Kind: consistency, accessibility.
   - Where: [SystemInfoDialog.cs:191](../../iTerminal.Presentation/Dialogs/SystemInfoDialog.cs) (`Label` pads to a width that grows with the longest label), `:198` (`Header`), `:243` to `:273` (each row is one `AppendLine`), and the class has no `GetKeyHints` override.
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

79. **A menu entry cannot be disabled, and a command that cannot run closes the menu and says nothing** - Severity: **Medium**. Kind: usability, feedback.
   - Where: [MenuItem.cs:439](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:441` (`command.RunAsync(null)` and then `CloseWholeMenu()`; the result is ignored), [Command.cs:54](../../iConsole/Commands/Command.cs) to `:80` (`RunAsync` returns false when `CanExecute` is false, and swallows an exception into the command log), [ContextMenuItem.cs:49](../../iConsole/Controls/ContextMenuItem.cs) (`IsEnabled`, which `MenuItem` lacks), [FileContextMenu.cs:129](../../iTerminal.Presentation/Controls/Contents/FileContextMenu.cs) to `:141` (the panel menu already hides what cannot run).
   - Problem: Edit and File entries that need a file (Copy, Delete, Compress) or a drive that is not there are drawn as if they could run. The file keys say "Nothing selected" (`NothingToActOnTest`), but an entry that runs the same command from the menu may close the menu with no message, and a command that throws leaves no sign on screen. Heuristic: Feedback and visibility of status, Error prevention and recovery (Nielsen heuristics 1 and 9, Survey 1).
   - Improvement: when the drop-down opens, mark entries whose `CanExecute()` is false as disabled (drawn faint, skipped by Up and Down, as `ContextMenu` does); and when `RunAsync` returns false or throws, raise a toast through `INotificationService`. Measure the cost of 60 `CanExecute` calls on open first.
   - Effort: M. **Unverified**: which menu commands refuse without their own message; a `ConsoleAppDriver` test that chooses Copy from the Edit menu on the `..` row would show it.

78. **The menu bar shows its Ctrl+letter only by colour, and a translated title often has no such letter** - Severity: **Medium**. Kind: accessibility, localization.
   - Where: [MenuItem.cs:677](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:692` (the hint cell is `SelectedFocusedForeground` on `Background`, `:683` to `:685`), [ConxelString.cs:196](../../iConsole/Display/ConxelString.cs) to `:217` (sets foreground and background of one cell; no underline), [ContextMenu.cs:304](../../iConsole/Controls/ContextMenu.cs) to `:312` (the context menu underlines), [ToolsMenuItem.cs:70](../../iTerminal.Presentation/Controls/MenuBar/ToolsMenuItem.cs) (`HotKeyChar = 'T'`), `FileMenuItem.cs:65`, `EditMenuItem.cs:33`, `NavigateMenuItem.cs:36`, `AboutMenuItem.cs:22`; `Menu.Tools` is "Werkzeuge" in German and "Eszközök" in Hungarian, `Menu.File` is "Datei", Hungarian `Menu.Help` is "Súgó". Console survey item 147; Survey 1 item 105 (WCAG 1.4.1).
   - Problem: the only sign that Ctrl+F, Ctrl+E, Ctrl+N, Ctrl+T and Ctrl+H open the menus is one letter in a different foreground colour, and the colour is dark green on bright blue in the Default theme, which is hard to see (finding 109). On a 16-colour or monochrome terminal it can look the same as its neighbours. When the translated title has no such letter (Datei, Werkzeuge, Eszközök, Súgó) `IndexOf` finds nothing and nothing is highlighted, while the key stays fixed. Heuristic: Accessibility (no colour-only meaning), Discoverability.
   - Improvement: let `HighlightHotKey` also set `IsUnderline` (as `ContextMenu` does), and when the title lacks the letter draw a suffix such as `Werkzeuge(T)` in the bar. The width code in `TerminalMenuBar.OnInitializeLayout` and the click code in `MenuBar` read `Text.Length`, so keep the suffix inside the title text, not in the draw only.
   - Effort: S to M. Related: the `&` marker for menu titles (console survey item 147) would give each language its own visible letter, but the keys would then differ by language, which `key-patterns.md` argues against; keep the key fixed and show it.

76. **`ContextMenu` cannot scroll, so a menu taller than the screen is cut and the cursor can leave the screen** - Severity: **Medium** (the long panel menu is on it). Kind: resilience to size.
   - Where: [ContextMenu.cs:345](../../iConsole/Controls/ContextMenu.cs) to `:356` (`PrepareToOpen` clamps the height to the screen), `:281` (the draw loop stops at `ContentSize.Height`), `:360` to `:370` (`Move` steps over all items, not only the drawn ones). `MenuItem` already solves this for its drop-down (`VisibleRowCount` at `MenuItem.cs:170`, `KeepSelectionVisible` at `:187`, the `▲`/`▼` marks at `:754` to `:757`).
   - Problem: the width and height are limited to the screen, but the list is not windowed. Entries past the last row are not drawn, and Down still selects them, so Enter can run a command nobody can see. Heuristic: Resilience to size, Visibility of status.
   - Improvement: add a first-visible index to `ContextMenu`, keep the selection inside it, draw the `▲`/`▼` marks as `MenuItem` does, and scroll on the mouse wheel. Test: 30 entries in a 10-row screen, Down to the last, the last row is drawn.
   - Effort: S to M. **Unverified** at run time: read from the draw loop and `Move`.

74. **The panel menu is one long unsorted run of text rows, with no groups or letter keys** - Severity: **Medium**. Kind: usability.
   - Where: [FileContextMenu.cs:52](../../iTerminal.Presentation/Controls/Contents/FileContextMenu.cs) to `:94` (no `ContextMenuItem.Separator()` and no `&` hot keys; the key hint is padded into the label text). The earlier clipping part is now handled by the height clamp in `ContextMenu.PrepareToOpen` (finding 76 keeps what is left).
   - Problem: on a local file with three open-with and three edit-with programs the list can reach about 27 rows (Open, six programs, and up to 20 commands from View to Properties). There is no gap between "look at it", "change it", "pack it" and "dangerous" (Delete, Secure wipe sit between Move and Properties with no break), and no letter picks an entry although `ContextMenu` supports both. Heuristic: Error prevention (a destructive entry beside harmless ones), Efficiency.
   - Improvement: use `ContextMenuItem.Separator()` between the groups the source comment already names, and give the common entries `&` hot keys (V, E, C, M, D). Test at 80x24 with a file that has six associations.
   - Effort: M.

77. **The drop-down menus have no letter jump, page keys or mouse wheel** - Severity: **Low**. Kind: usability, efficiency.
   - Where: [ToolsMenuItem.cs:84](../../iTerminal.Presentation/Controls/MenuBar/ToolsMenuItem.cs) to `:187` (about 15 top-level rows, then six submenus: Files, Media, Network, Office, Games, System), [MenuItem.cs:623](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:647` (Up, Down, Enter, Space, Home, End, Left, Right, Esc; no PageUp or PageDown, no letter jump), [MenuBar.cs:47](../../iConsole/Controls/MenuBar/MenuBar.cs) to `:97` (clicks only: no wheel, no hover), [ContextMenu.cs:207](../../iConsole/Controls/ContextMenu.cs) and `:406` (the context menu does have letter jump and hot keys). Console survey item 147; Survey 1 item 101.
   - Problem: on 80x24 the top level of Tools still shows about 20 rows with the six submenus at the bottom, and a mouse user cannot scroll a drop-down at all. Reaching "Tetris" is Tools, Down to Games, Right, then Down presses. The key hint line of an open menu (`MenuItem.cs:595` to `:603`) does not name the command palette (Shift+F1), which is the real fast path; the Help menu lists it. Heuristic: Efficiency, Discoverability, Consistency (the context menu jumps by letter, the menu does not).
   - Improvement: in `MenuItem.HandleKeyEventAsync` add PageUp, PageDown and a first-letter jump (the code of `ContextMenu.JumpToLetter`, moved to a shared helper in `iConsole`), handle `WheelDelta` and hover next to `HandleDropDownClickAsync`, and add "Shift+F1 Command palette" to the open-menu hints. Test: Tools menu at 80x24, press "G" on the top level, the cursor is on Games.
   - Effort: M.

83. **`MenuItem` and `ContextMenu` differ on Esc and on wrap-around** - Severity: **Low**. Kind: consistency.
   - Where: [MenuItem.cs:645](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:647` (Esc calls `CloseWholeMenu`; the key goes to the deepest open submenu first), `:393` and `:419` (Up and Down wrap), [ContextMenu.cs:360](../../iConsole/Controls/ContextMenu.cs) to `:370` (no wrap) and the class remark that Left or Esc closes a submenu (`ContextMenu.cs:16`); `CLAUDE.md` asks for Esc to close one layer at a time.
   - Problem: the Tools menu has six submenus, so Esc in a submenu closes the submenu, the Tools menu and the bar at once, while Left closes one level and the same key in a context menu closes one level. The wrap-around differs too, and the Tools menu test relies on it. Heuristic: Consistency, Keyboard and focus (Nielsen heuristic 3, user control). **Unverified** at run time: read from the key handler; a `ConsoleAppDriver` test that opens Tools, Games and presses Esc would show it.
   - Improvement: make `MenuItem` Esc close the open submenu first (as Left does, `CloseOrRetreat` at `:493`) and the bar next; pick one wrap rule for both menus and note it in `ui-framework.md`.
   - Effort: S.

82. **Menu widths and click positions count characters, not cells** - Severity: **Low**. Kind: resilience to content.
   - Where: [MenuBar.cs:71](../../iConsole/Controls/MenuBar/MenuBar.cs) and `:83`, [MenuItem.cs:69](../../iConsole/Controls/MenuBar/MenuItem.cs), `:86`, `:147`, [TerminalMenuBar.cs:454](../../iTerminal.Presentation/Controls/MenuBar/TerminalMenuBar.cs), [ContextMenu.cs:326](../../iConsole/Controls/ContextMenu.cs) and `:338`, [FileContextMenu.cs:102](../../iTerminal.Presentation/Controls/Contents/FileContextMenu.cs). `TextWidth.Of` and `TextWidth.Fit` exist in `iConsole/Display/TextWidth.cs` and `CsvGrid` already uses them.
   - Problem: a title or an entry with a wide character (a CJK or emoji name from a plugin or a program name in "Open with") is counted as one cell, so the drop-down is too narrow and a click lands on the wrong title. The six shipped languages are all narrow, so nothing is wrong today. Heuristic: Resilience to content.
   - Improvement: replace `.Length` with `TextWidth.Of` in the width and hit-test code, and pad with the same helper. Test: a title with two wide characters, the drop-down has the right width and a click on its last cell opens it.
   - Effort: S.

81. **Draw of an open drop-down and of a context menu allocates on every frame** - Severity: **Low**. Kind: performance.
   - Where: [MenuItem.cs:81](../../iConsole/Controls/MenuBar/MenuItem.cs) to `:86` (`GetEntryColumns`: a LINQ filter, a `ToList` and two `Max` calls over `HotKeyText`, called at `:144` and again in `Draw`), `:42` (`HotKeyText` substrings the label or formats the command's chord with a new list), [ContextMenu.cs:322](../../iConsole/Controls/ContextMenu.cs) to `:329` (`Measure`: LINQ and a list on every draw, called at `:280`), and `ContextMenuItem.cs` (`Text`, `HotKey` and `HotKeyIndex` each parse the title again).
   - Problem: with the Tools menu open the pass does about 120 small allocations per frame for text that does not change while the menu is open. The cost is small against the 200 ms budget, but the menu is redrawn on every frame the layer is repainted. Heuristic: Performance.
   - Improvement: compute the column widths and the formatted entries once in `OpenMenu` (and again in `Localize`), and cache the parsed title in `ContextMenuItem`. Measure before and after with the profiler agent before spending time on it.
   - Effort: S. **Unverified**: no timing was taken.

80. **Ctrl+H opens the Help menu, and some terminals send that byte for Backspace** - Severity: **Low**. Kind: usability, consistency with the key rules.
   - Where: [AboutMenuItem.cs:22](../../iTerminal.Presentation/Controls/MenuBar/AboutMenuItem.cs) (`HotKeyChar = 'H'`), [TerminalInputUtf8Decoder.cs:793](../../iConsole/Inputs/TerminalInputUtf8Decoder.cs) (0x7F is Backspace) and `:805` (every other byte below 0x20 becomes Ctrl plus letter, so 0x08 is Ctrl+H; the CSI-u path at `:322` does decode 8 as Backspace), the key rule for Ctrl+M in `CLAUDE.md`.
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

1. Quick wins (S): finding 109 (two colour values and a ratio test), finding 83 (Esc and wrap rule), finding 82 (`TextWidth`), finding 80 (check on a 0x08 terminal), finding 81 (cache the columns).
2. Medium: finding 78 (underline and suffix), finding 79 (disabled entries and a toast), then findings 76 and 74 as one sequence (the scroll window in `ContextMenu`, then groups and hot keys on the panel menu), then finding 77 (page keys, letter jump, wheel).

## F3 viewer log history

Scope: the log history added to the F3 viewer in #833: `ViewerOlderLogCommand` and `ViewerNewerLogCommand` (Ctrl+PageUp and Ctrl+PageDown), `FileViewerDialog.ShowLogAsync`, `LogFileHistoryService`. Picked because it is the one UI change since the menus pass that adds keys to an existing dialog. Reviewed on 2026-11-23 on branch `remote-form-formpanel` at commit 8058bc30 and re-reviewed on 2026-11-30 at commit 4066eee1: both findings are still open and their lines are current. Read: the five files above, the viewer's `GetKeyHints` and title hints, `media-and-documents.md` (log history), the Calendar's use of the same chords. Not done: no run-time check, no app launch, no tests run. The same pass also checked the Tools menu grouping (#819) and the Tools | Media submenu (#834) against findings 77 and 83, and found nothing new to report on them; see the menus section.

### Summary

- The feature is small and sound: only local `.log` files enter the history, a stepped-to file that no longer exists is skipped, the switch is not recorded (the order stays), the command is disabled when there is no neighbour, and the titles are localized in all six files.
- The weak spot is discoverability: the keys appear nowhere on screen (finding 84). Ctrl+PageUp is also a tab-switch key in some terminal emulators (finding 85).

### Findings

84. **The log history keys are not shown in the viewer's key hints or title, and a step with no neighbour does nothing visible** - Severity: **Low**. Kind: usability (discoverability).
   - Where: [FileViewerDialog.cs:383](../../iConsole/Dialogs/FileViewerDialog.cs) to `:396` (`GetKeyHints` lists Esc, F4, F8, F3, Ctrl+F3 and F6, not Ctrl+PageUp or Ctrl+PageDown), `:358` (the title hint string `Viewer.TitleHints`), [ViewerOlderLogCommand.cs:14](../../iConsole/Commands/ViewerOlderLogCommand.cs) (`CanExecute` is false when there is no older log), [LogFileHistoryService.cs:54](../../iTerminal.Application/Services/LogFileHistoryService.cs).
   - Problem: a user who opens `app.log` has no sign that a history of the last logs exists, or which key steps through it. Once there, the title does not say "2 of 5", and a key press at the end of the list does nothing and says nothing. Heuristic: Discoverability, Feedback and visibility of status.
   - Improvement: in `GetKeyHints` yield "Ctrl+PageUp/PageDown" with a new `Hint.OlderNewerLog` text (six `.resx` files) while `IsShowingLog` and the history has a neighbour, as `CalendarDialog` does for its year keys (`CalendarDialog.cs:153`). Optionally add the position to `ComposeTitle`. Test: a viewer on a `.log` with two logs in the history lists the hint; on a `.txt` it does not.
   - Effort: S.
   - Status: partly fixed by #1100, still open. The viewer lists Ctrl+PageUp and Ctrl+PageDown ([FileViewerDialog.cs:390](../../iConsole/Dialogs/FileViewerDialog.cs)), but whenever a history service exists, so a text file that is no log lists them too; the position and the end-of-history feedback are not added.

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
- The y/n question behaves differently in each dialog: in the workspace manager "n" opens the save form (finding 89, fixed), and Esc closed the whole dialog in the other two (finding 94, fixed).
- Text that is not localized or not width-aware sits in the same few places (findings 91 and 92).

### Findings

86. **The contact list sorts the whole store once per row on every draw and every cursor key** - Severity: **High**. Kind: performance. **Unverified** (cost not measured).
   - Where: [ContactManagerDialog.cs:105](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs) (`Visible` calls `_store.Find` on each read), `:107` to `:114` (`Selected` reads `Visible`), `:391` (`visible.ToList().FindIndex(c => c.Id == Selected?.Id)` in `FirstVisibleIndex`, called from every `Draw`), `:486` (the same lambda in `MoveSelection`, called from every Up, Down, PageUp, PageDown and wheel step), [Contact.cs:84](../../iTerminal.Presentation/Model/Contacts/Contact.cs) to `:92` (`Find` filters, sorts by name and email, and copies to a new list on every call).
   - Problem: `Selected?.Id` sits inside the predicate, so it is evaluated for every contact the search walks past, and each evaluation runs `Find`, a filter plus a two-key sort. For a highlight at row k of n contacts the cost is about k sorts of n items, per frame and per key. A few hundred contacts are fine; a few thousand (an imported address book) put the key handler and `Draw` past the 200 ms budget, and holding Down repeats it. Heuristic: Performance.
   - Improvement: read `Selected?.Id` once into a local before the lambda (an S change that removes the factor k). Then keep the sorted, filtered list the way `EnvironmentVariablesDialog.VisibleList` does (`:249`: rebuilt only when the rows or the filter changed), keyed on a change counter in `ContactStore` that `Add`, `Update` and `Remove` move. Test: a store of 3 000 contacts, highlight on the last, one `HandleKeyEventAsync(Down)` and one `Draw` each under 200 ms (assert on `PhaseDurations`), plus a test that the list refreshes after an add.
   - Effort: S for the local, M with the cache.

87. **A path-list variable such as `Path` is edited as one long string** - Severity: **Medium**. Kind: usability.
   - Where: [EnvironmentVariablesDialog.cs:920](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:1010` (the form shows the end of the value; the detail shows the start, both wrapped, with "…" where cut), `:1080` (`Wrap`), `:41` and `:65` (the field limit, `SystemSettingsValidator.MaxWindowsValueLength` on Windows), `:491` to `:498` (the form appends and removes only at the end, finding 88).
   - Problem: since #894 the highlighted value wraps over several rows and ends with "…" when cut, list rows that are cut end with "…", the form shows the end of the value and takes up to 32 766 characters. What is left is that `Path`, `LD_LIBRARY_PATH`, `PSModulePath` and the like are lists of folders joined by `;` or `:`: changing one entry in the middle means deleting everything after it and typing it again (finding 88), and nothing shows the entries one by one. Heuristic: Efficiency, Error prevention.
   - Improvement: for a path-list variable (a name ending in `PATH`), a second step lists its entries with the separator of the system, so one entry can be added, moved or removed; it needs a layout decision first (inline rows or a second dialog; console survey item 144). Check the sentence in `dialogs.md` ("the highlighted one shown in full under the list") against the wrapped detail, which still cuts a very long value with "…".
   - Effort: L.
   - Status: partly fixed (#894); the path-list editor is open.

88. **The three forms are append-only text: no cursor, no selection, no copy, and Esc throws the typed text away** - Severity: **Medium**. Kind: usability, consistency.
   - Where: [ContactManagerDialog.cs:231](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs) to `:303` (`_values[_field] += keyEvent.KeyChar` at `:294`, Backspace removes the last character at `:287`, Esc at `:262` discards, the cursor is a drawn `_` at `:604`), [EnvironmentVariablesDialog.cs:435](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:498` (the same, `:498`, `:491`, `:467`), [WorkspaceManagerDialog.cs:288](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:365` (Left, Right, Home and End only clear the "selected" flag and move nothing, `:336` to `:340`). Reference: [RemoteConnectionManagerDialog.cs:71](../../iTerminal.Presentation/Dialogs/Remote/RemoteConnectionManagerDialog.cs) (`FormPanel` of `TextBox` fields). Console survey items 141 (undo in `TextBox`) and 144 (editable list).
   - Problem: a typo in the middle of an email, a `Path` entry or a name means deleting everything after it and typing it again. Left and Right do nothing (the workspace form says "End/arrows keep it to edit" in `dialogs.md`, but no key moves a cursor). There is no selection, no Ctrl+C, and Ctrl+A is ignored. Esc drops a long edit with no question, although the remote form asks "Discard the changes? (y/n)" when something changed. Heuristic: Consistency, Efficiency, Error prevention.
   - Improvement: build each form from a `FormPanel` with `TextBox` fields, attached with `AddControl` only while the form is open, as the remote dialog does: five fields for a contact, name and value for a variable (name disabled while changing), one field for a workspace name (`SelectAll()` on open replaces the hand-made "selected" flag). Keep the field-by-field Enter flow through the form's own key handling. Ask "Discard the changes? (y/n)" on Esc when a field differs from its start value, reusing the snapshot comparison from the remote dialog. Test: a character typed in the middle of a field; copy and paste between fields; Esc on an unchanged form goes straight back, on a changed one asks.
   - Effort: M per dialog.

90. **Restoring a workspace checks the folders with blocking calls on the key path and shows no busy state** - Severity: **Medium**. Kind: performance, feedback. **Unverified**.
   - Where: [WorkspaceLayoutService.cs:83](../../iTerminal.Presentation/Services/Workspaces/WorkspaceLayoutService.cs) to `:86` (`Directory.Exists` and `File.Exists` before the first `await`), [WorkspaceService.cs:156](../../iTerminal.Infrastructure/Services/Workspaces/WorkspaceService.cs) to `:175` (`RestoreAsync`), [WorkspaceManagerDialog.cs:182](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:186` and `:513` to `:534` (the handler awaits the restore after closing the dialog; the toast comes only at the end).
   - Problem: a workspace that holds a mapped network drive, a UNC path or an NFS mount that is gone makes `Directory.Exists` wait for the system timeout (many seconds on Windows) inside the key handler's synchronous part. The dialog has already closed, so the screen shows the old panels and nothing says a restore is running. A slow remote panel does the same through `SetUrlAsync`. Heuristic: Performance (key handler 200 ms), Feedback and visibility of status.
   - Improvement: run the existence check as `await Task.Run(...)` with a short timeout (a timeout adds the "no longer exists" problem to the list that the toast already reports), and notify "Restoring 'X'…" when the restore starts through the existing `INotificationService`. Confirm with a `ConsoleAppDriver` test whose layout service blocks, asserting that the key handler returns within 200 ms.
   - Effort: S to M.

91. **Messages built in the services and a few labels are English literals, and the form picks its field by matching English words** - Severity: **Medium**. Kind: localization.
   - Where: [Contact.cs:34](../../iTerminal.Presentation/Model/Contacts/Contact.cs), `:43`, `:50` (the three `Validate` messages), [ContactManagerDialog.cs:431](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs) to `:433` (`error.Contains("email")`, `Contains("phone")`), [WorkspaceManagerDialog.cs:711](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) to `:716` (`DescribeBar`: "command line", "full-screen terminal", "AI bar"), [WorkspaceLayoutService.cs:85](../../iTerminal.Presentation/Services/Workspaces/WorkspaceLayoutService.cs) and `:95` ("Left panel", "no longer exists", "could not open"), [SessionEnvironment.cs:24](../../iTerminal.Application/Services/SystemSettings/SessionEnvironment.cs), `:44`, `:57` ("X was set. Only iTerminal and the programs it starts see it…"), and the key label "Any other key" at [ContactManagerDialog.cs:132](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs), [EnvironmentVariablesDialog.cs:318](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and [WorkspaceManagerDialog.cs:143](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs).
   - Problem: a German user sees the English validation text, the English words in the workspace detail line and in the "back, except:" toast, and the English success message after changing a session variable. Once the contact messages are translated, the `Contains("email")` test stops working, and the cursor no longer jumps to the field at fault. Heuristic: Consistency (text), Localization.
   - Improvement: give `Contact.Validate` a result that names the field (an `out` field index or a small enum next to the message), so the dialog never reads the text; take every message from `UiText.Get` with a key in all six `.resx` files in sorted position (the `SysVal.*` messages are the model). Use `DescribeBar` keys, translate the three layout-service problems, and use one localized "Any other key" label shared by the three dialogs. Test: switch the language to `de` and assert the contact error and the bar name differ from English.
   - Effort: S to M.

92. **Names, emails and values are cut and padded by UTF-16 length, so CJK, emoji and accented text misalign** - Severity: **Medium**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [ContactManagerDialog.cs:644](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs) (`Fit`) and `:647` (`Put`), [EnvironmentVariablesDialog.cs:1102](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and `:1105`, [WorkspaceManagerDialog.cs:743](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`Clip`) and `:750` (`Put`), [TextWidth.cs:95](../../iConsole/Display/TextWidth.cs) (`Fit` counts wide characters as two columns). Related findings: 4 (controls) and 25 (folder selector).
   - Problem: a contact named in Chinese or Japanese takes two columns a character, so its row is wider than its column, the email column moves right, and the right edge of the row is cut by the renderer. A workspace or variable name with an emoji does the same. Contacts are the most likely place in the app for non-Latin text. Heuristic: Resilience to content.
   - Improvement: replace each local `Fit`, `Clip` and the clipping half of `Put` with `TextWidth.Fit` (and `TextWidth.Of` for the width of the count at `ContactManagerDialog.cs:554`), the change `CsvGrid` already had. A table conversion (finding 93) gives the same result through `Table<T>`. Test: a row with `日本語` in the name column keeps the email at the same column as an ASCII row.
   - Effort: S per dialog.

93. **The three lists are hand-painted tables, and the workspace header is already out of line with its rows** - Severity: **Medium**. Kind: consistency, maintainability. Same family as finding 68. The header offset is **unverified** (counted by hand, not rendered).
   - Where: [ContactManagerDialog.cs:539](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs) to `:593`, [EnvironmentVariablesDialog.cs:764](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) to `:870`, [WorkspaceManagerDialog.cs:632](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (a translated header string with its spaces baked in) against `:649` and `:666` (column widths computed: `folderWidth` is 19 at the dialog's 80 columns).
   - Problem: the workspace header places its arrow at column 45 of the row and the rows place theirs at column 53, and a translated header (one resource string) breaks the alignment again. None of the three lists has a scroll bar, a sort by header, or a mouse path beyond a click and the wheel; each dialog re-implements scrolling, mouse hit-testing (`ContactAt`, `VariableAt`, the click maths at `:380`) and highlight-by-id. Heuristic: Consistency, Maintainability.
   - Improvement: convert in this order, each with its own tests and localized column headers in six `.resx` files: the environment variables (`Table<SystemEnvironmentVariable>`, a `SortRequested` on Name; `_loaded` becomes `EmptyText`), the contacts (`Table<Contact>`, the highlight by id stays through `ReplaceAll`), the workspaces (`Table<Workspace>` with the mark, number, name and two location columns). The filter, forms and status lines stay. The `1-9` keys of the workspace list stay as they are.
   - Effort: M per dialog.

95. **The workspace list reads and parses the saved JSON on every draw** - Severity: **Low**. Kind: performance.
   - Where: [WorkspaceManagerDialog.cs:626](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`_workspaces.ActiveName` inside `DrawList`), [WorkspaceService.cs:28](../../iTerminal.Infrastructure/Services/Workspaces/WorkspaceService.cs) to `:37` (takes a lock, reads the setting and calls `Read()`, which deserializes the whole list at `:190`), [WorkspaceManagerDialog.cs:117](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`_activeName` already holds the same value from `Reload`), `:572` (`Draw` holds `_sync`).
   - Problem: each frame deserializes every saved layout to learn a name the dialog already has, under the dialog's lock. With nine workspaces the cost is small, so this does not reach the budget, but it repeats on every key and every repaint, and it holds the lock that the key handler needs. Heuristic: Performance.
   - Improvement: use `_activeName` in `DrawList` (the condition at `:626` already checks it), and cache the `SameScreenAs(_now)` result per `Reload` for the rows instead of per row per frame.
   - Effort: S.

96. **Fixed colours, and the active scope is told apart by colour alone** - Severity: **Low**. Kind: accessibility. Related to finding 1.
   - Where: [EnvironmentVariablesDialog.cs:869](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) (`Color.Cyan` header), `:839` (`DrawScopes`, the scope strip: active and inactive differ only in foreground and background), [WorkspaceManagerDialog.cs:693](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) (`Color.DarkGreen`, `Color.DarkYellow`), `:700` (`Color.Cyan`), [ColorScheme.cs:7](../../iConsole/Display/ColorScheme.cs) (no success or warning colour).
   - Problem: cyan, dark green and dark yellow on a light theme background have low contrast and ignore the theme. On a 16-colour or monochrome terminal the scope strip shows " Session  User  Machine " with no sign of which one is active. The workspace state does carry its meaning in text and in `●` and `○`, which is the right pattern. Heuristic: Accessibility, Consistency.
   - Improvement: use `colorScheme.Foreground` bold or `SelectedForeground` for the header, and the existing `Error` and `DisabledForeground` for the two workspace notes (the text and glyph already say which is which). Show the active scope as `[User]` and the others as ` Machine `, or use `SegmentedControl` (as the remote form does). If a success colour is wanted it is a `ColorScheme` change, one place for every dialog.
   - Effort: S.

97. **Each dialog keeps two key lists, and they differ** - Severity: **Low**. Kind: consistency. **Unverified** (whether the shared footer and the dialog's own last row both appear is not confirmed).
   - Where: [ContactManagerDialog.cs:116](../../iTerminal.Presentation/Dialogs/Contacts/ContactManagerDialog.cs) and `:532` (`FooterText`), [EnvironmentVariablesDialog.cs:303](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) and `:822`, [WorkspaceManagerDialog.cs:131](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs) and `:594`. Same pattern as finding 69 (Torrent manager).
   - Problem: `GetKeyHints` and the hand-drawn last row are written separately and already differ: the contact form footer leaves out Up/Down, the workspace question hint says "Any other key: Cancel" while its footer says "Esc keep", and the environment footer drops keys by hand with `Split("  ")` (`:830`) instead of `FitHints`. Heuristic: Consistency, Discoverability.
   - Improvement: draw the last row from `GetKeyHints()` through `StringHelper.FitHints` (it keeps the last hint, so put Esc last), as `key-patterns.md` describes for dialogs, and delete the three footer strings. A render dump of each dialog (`ITERMINAL_RENDER_DUMPS=1`) settles whether the shared footer shows as well.
   - Effort: S per dialog.

98. **Environment values are shown in clear, including tokens and keys** - Severity: **Low**. Kind: usability, privacy.
   - Where: [EnvironmentVariablesDialog.cs:871](../../iTerminal.Presentation/Dialogs/EnvVars/EnvironmentVariablesDialog.cs) (`DrawRows`: every row prints its value), `:931` (the detail), [PasswordBox.cs](../../iConsole/Controls/PasswordBox.cs) and [TextBox.Masking.cs](../../iConsole/Controls/TextBox.Masking.cs) (the existing masking), console overview item 130 (secret entry, built).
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

1. Quick wins (S): finding 95 (use `_activeName`), the `Selected` local of finding 86, finding 96 (colours), finding 92 (`TextWidth.Fit`).
2. High severity: finding 86 (cache the sorted list). Then finding 87 (the path-list editor), which needs a layout decision first.
3. Medium: finding 91 (messages and the field index), finding 90 (restore check), finding 88 (forms on `FormPanel`), then finding 93 (tables), finding 97 (one key list), finding 98 (masking).

## Monitoring dialogs: Task Manager, Disk usage and Process manager

Scope: the three dialogs that show something changing while the user watches: `TaskManagerDialog` (F9, Tools | Task Manager), `DiskUsageDialog` (Ctrl+Shift+F12) and `ProcessManagerDialog`. They were picked because Survey 2 (ncdu, btop, lf, yazi, Double Commander) bears on them most: each of those tools has a view of running work or of where space went, and each of the three dialogs is a hand-built list on a live data source, which the dialog-set pass named as a family (finding 68) but did not read. Reviewed on 2026-11-29 at commit 6e467c64 and re-reviewed on 2026-11-30 at commit 4066eee1 on branch `fix/filesystem-async-and-music-player`: every finding was checked against the source, all eleven are still open, and the line numbers are current. Read: `CLAUDE.md`, `ui-framework.md`, `key-patterns.md`, the Task Manager line in `file-operations.md` and the disk-usage line in `panels-and-drives.md` (there is no architecture text for the Process manager), the research overviews and `mc-parity.md` (no item covers these dialogs; the dev overview's item 8 touches the process list), the source of the three dialogs, `TaskManager`, `BackgroundTask`, `BatchOperationTask`, the task classes' `Name` and `DisplayName`, `DiskUsageService`, `ProcessService`, `Table.Draw`, `BreakdownChart`, `ColorScheme`, `ThemeService`, and the Task Manager and Disk usage tests by name. Not done: no run-time check, no app launch, no tests run, no render dump, and no timing; findings that rest on reading alone are marked **unverified**.

### Summary

- The three dialogs follow the project's hard rules where the bug history points: the scan and the process sample run off the UI thread and land through `OnIdle`, the cursor follows an item by identity, destructive keys ask first, and a narrow terminal drops columns instead of cutting names.
- The Task Manager shows what the code calls a task, not what the user asked for: a compress is `iTerminal.Core.Tasks.CompressTask`, a panel refresh is `FilePanelRefreshTask file:///…`, and no row has progress or a queued or running mark (finding 110).
- Disk usage is a read-only picture. `r` rescans from the folder the view was opened on and drops the user's place, `g` closes the dialog, and nothing deletes, so the clean-up loop is "look, close, delete, reopen, wait for a full rescan" (finding 111). The size model counts file lengths and has no guard for pseudo-filesystems (finding 112), and its bar chart can draw a slice in the background colour and has no legend (finding 113).
- The Process manager is solid and, since #984, ends a process after a y/n question; and it now says that it is reading, that a sample failed and why an end was refused.
- No finding is High: nothing here loses data or was shown to break the 200 ms budget.

### Findings

110. **The Task Manager lists type names and English counts, with no progress and no queued or running mark** - Severity: **Medium**. Kind: usability, localization. **Unverified** at run time (read from source; the tests use a task that overrides `Name`).
   - Where: [TaskManagerDialog.cs:47](../../iTerminal.Presentation/Dialogs/TaskManagerDialog.cs) to `:54` (a row is `DisplayName`, with a literal `"[paused] "` prefix at `:51`), [BackgroundTask.cs:125](../../iConsole/Tasks/BackgroundTask.cs) (`Name = GetType().FullName`), `:12` (`Description`), `:49` (`Error`), `:77` (`ProgressPercentage`), `:99` (`RemainingTime`), [BatchOperationTask.cs:42](../../iTerminal.Presentation/Tasks/BatchOperationTask.cs) (`"{verb} {n} item(s)"`), [CompressTask.cs:28](../../iTerminal.Presentation/Tasks/CompressTask.cs), [ExtractTask.cs:27](../../iTerminal.Presentation/Tasks/ExtractTask.cs) and [FolderSyncTask.cs:30](../../iTerminal.Presentation/Tasks/FolderSyncTask.cs) (none sets `Name`), [FilePanelRefreshTask.cs:38](../../iTerminal.Presentation/Tasks/FilePanelRefreshTask.cs) (`DisplayName` is the class name and the URL), [TaskManager.cs:69](../../iConsole/Tasks/TaskManager.cs) (`Add` lists every task, refreshes included). Survey 1 item 104; Survey 2 item 128.
   - Problem: a copy from the panel reads "Copy 3 items" (in English, with an English plural), a compress reads `iTerminal.Core.Tasks.CompressTask`, and the panel's own refreshes read `FilePanelRefreshTask file:///…`. No row shows how far a task is, although `BackgroundTask` holds the percentage, the remaining time and the current step in `Description`, and no row says whether it is queued, running or paused, although Ctrl+↑/↓ works only on a queued one. The cancel question quotes the same text, so with two copies running the user cannot tell which one Del will cancel. Heuristic: Visibility of status, Error prevention (cancel the right task), Recognition rather than recall.
   - Improvement: draw each row as a state mark (queued, running, paused; words or glyphs with a text fallback), a localized name from `Subject` or the first line of `Description`, and the percentage and remaining time when `ProgressPercentage` is above zero. `BackgroundTask` already has a `Subject` ([BackgroundTask.cs:20](../../iConsole/Tasks/BackgroundTask.cs), "what the task is being done to, in a few words") that the dialog does not read; the dialog can read it and the percentage from `BackgroundTask` (the one family that implements `IBackgroundTask`) or the interface can gain both. Give `CompressTask`, `ExtractTask`, `FolderSyncTask` and the discovery tasks a localized `Name`, turn the plural in `BatchOperationTask` into a `UiText` key with its count, and fold the panel's `Priority.Background` refresh tasks into one "n background refreshes" row, or hide them. Replace the `"[paused] "` literal with a key. Add a `ScreenBuffer` test with a real `BatchOperationTask` and a `CompressTask`, not the test's `NamedTask`.
   - Effort: M.
   - Status: partly fixed by #1100. The paused mark is localized; the rows, progress and state are unchanged.

111. **Disk usage cannot be acted on: `r` rescans the root and drops the user's place, `g` closes the dialog, and nothing deletes** - Severity: **Medium**. Kind: usability (efficiency, feedback).
   - Where: [DiskUsageDialog.cs:91](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs) to `:101` (`StartScan` sets `_current` to null, the cursor to 0 and clears `_cursorOf`), `:361` to `:363` (`R` calls `StartScan(_scan.Path)`, the folder the view was opened on), `:444` to `:462` (`GoToPanelAsync` closes the dialog), `:464` (`Close` cancels the scan). The pattern to reuse is in [DuplicateFinderDialog.cs:19](../../iTerminal.Presentation/Dialogs/DuplicateFinderDialog.cs) (Delete asks y/n, then moves the files to the recycle bin on a background task). Survey 2 items 123, 130 and 131.
   - Problem: a person who reads the picture wants to free the space it shows. They go three levels down to a cache folder, see that it is the problem, and then have to close the view (`g`), delete in the panel, open Ctrl+Shift+F12 again and wait for a full scan of the whole tree, landing on the top level. `r` after a deletion does the same walk and the same jump back to the top, so the dialog's own "measure again" loses the place it was meant to refresh. The footer has no word for deleting. Heuristic: Efficiency, Visibility of status, Consistency with the duplicate finder.
   - Improvement: three steps, each one `/incremental-improvement`. (1) After a rescan lands, go back down to the folder and the cursor row the user was on (keep the path list of `_current`, apply it in the `OnIdle` branch that sets `_current`); S. (2) Let `r` re-measure only `_current` with `_service.Start(_current.Path)` and replace that subtree, then correct the sizes and counts of its ancestors; M. (3) Add Delete on the row under the cursor with a y/n in the footer, moving to the recycle bin where there is one (`IFileSystemService.DeleteFolder(moveToRecycleBin: true)`, as the duplicate finder does), then re-measure the parent; M to L. The end-to-end suite needs the `SandboxServices` recycle bin, as the duplicate finder's tests do.
   - Effort: S for (1), M each for (2) and (3).
   - Status: partly fixed by #1100. A rescan returns to the folder the view was on ([DiskUsageDialog.cs](../../iTerminal.Presentation.Xaml/Dialogs/DiskUsageDialog.cs), `Rescan`), though the cursor goes to its first row; re-measuring one folder and Delete are open.

112. **The size model counts file lengths, and a scan of a whole system drive has no guard for pseudo-filesystems or other mounts** - Severity: **Medium**. Kind: usability (accuracy), performance. **Unverified** (no scan was run).
   - Where: [DiskUsageService.cs:139](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs) (the comment: "Sizes are file lengths, not the allocated clusters"), `:144` (`EnumerationOptions`: `IgnoreInaccessible`, `AttributesToSkip = None`), `:179` (only a reparse point is skipped), `:199` (`file.Length`). Survey 2 items 129 and 130.
   - Problem: on Linux, `/proc`, `/sys` and `/dev` are plain directories, not links, so a scan started on `/` walks them. `/proc/kcore` reports a length of about 128 TiB (from memory of Linux behaviour, not measured here), which would put one row above the real contents and turn every percentage into a lie; a network mount under the tree is walked at network speed with a progress line that only counts files. A sparse disk image or database file shows its logical length, not the space it takes. The user is told neither that a mount was crossed nor that a size is logical. ncdu marks such entries and has a switch for the allocated size. Heuristic: Visibility of status, Error prevention.
   - Improvement: on Unix skip a folder whose mount is a pseudo type (`DriveInfo.DriveFormat` of the mounts `DriveInfo.GetDrives()` returns, the list `DriveInfoJob` already reads) and count it as an unreadable row with the PARTIAL badge; add a "stay on one drive" switch (a key in the footer) that skips any other mount; and say in the totals line that sizes are file lengths, with a key (`a`) that switches to allocated size where the platform gives it. Test with a fake `IDiskUsageService` tree for the badge and a unit test of the mount filter.
   - Effort: M.

113. **The disk usage bar uses fixed colours, one of which is the Default theme's background, and has no legend** - Severity: **Medium**. Kind: accessibility.
   - Where: [DiskUsageDialog.cs:65](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs) (`SliceColors` includes `Color.Blue`), `:59` (the chart is created with `ViewSize = new Size(1, 1)`), `:121` to `:127` (`PlaceChart` keeps it one row high), `:150` to `:155` (the colours go to the biggest slices in order), [BreakdownChart.cs:84](../../iConsole/Controls/Charts/BreakdownChart.cs) (a slice is `█` in the slice colour on `colorScheme.Background`; the legend is drawn only when the control is taller than one row), [ColorScheme.cs:26](../../iConsole/Display/ColorScheme.cs) (`Background = Color.Blue` in the Default theme), [ThemeService.cs:51](../../iConsole/Services/ThemeService.cs) (the Mainframe theme is one hue by design). The text lines use `Color.Yellow`, `Color.Cyan` and `Color.Gray` directly (`:228` to `:296`). Related: findings 1 and 96; Survey 1 item 105 (WCAG 1.4.1).
   - Problem: in the Default theme the fifth biggest entry is blue on a blue background and cannot be seen. The one-row bar has no legend, so no colour is tied to a name, and the rows below do not carry the slice colour, so the bar says "five parts" and nothing more. In the Mainframe theme the bar and the cyan folder rows break the one-hue design. Meaning is carried by colour alone. Heuristic: Accessibility (no colour-only meaning), Consistency (every sibling control takes its colours from `ColorScheme`).
   - Improvement: pick the slice colours from a list that leaves out the scheme's `Background` and `Foreground`, and tie them to the rows by writing a coloured `■` swatch in front of each of the first six rows (the same glyph the legend uses), so the bar maps to the list. Take the cursor row colours from `ColorScheme.SelectedFocusedForeground` and `SelectedFocusedBackground`, the folder rows from `Foreground` (the trailing `/` already marks a folder without colour) and the "other" row from `DisabledForeground`; the `▶` already carries the cursor without colour. Add a `ScreenBuffer` test per theme that no slice colour equals the background.
   - Effort: S to M.

115. **Finished and failed tasks leave the Task Manager at once** - Severity: **Low**. Kind: usability (error recovery). **Unverified** (what the progress window and the error prompt keep was not traced).
   - Where: [TaskManager.cs:191](../../iConsole/Tasks/TaskManager.cs) (`Tasks.Remove(task)` when the task ends), [BackgroundTask.cs:49](../../iConsole/Tasks/BackgroundTask.cs) (`Error`) and `:70` (`Failure`, kept whole), [TaskManagerDialog.cs:36](../../iTerminal.Presentation/Dialogs/TaskManagerDialog.cs) ("No background tasks are running."). Survey 1 item 104 marked the task list present; yazi's list also keeps failed tasks. Survey 2 item 128.
   - Problem: a copy that failed while the user was in another dialog is gone from the only screen that lists tasks, and with it the reason. Heuristic: Error recovery, Visibility of status.
   - Improvement: keep the last ten ended tasks in a second group under the running ones, with "done", "cancelled" or the `Error` text, cleared by a key; the dialog already has the Delete question pattern for the running ones.
   - Effort: M.

117. **Text in the three dialogs that is not localized, and Disk usage keeps two key lists** - Severity: **Low**. Kind: localization, consistency.
   - Where: [DiskUsageDialog.cs:257](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs) to `:259` (" in ", " files, ", " folders", "(some of it could not be read)", " of "), `:282` ("(empty)", written as a line, not `EmptyText`), [TaskManagerDialog.cs:51](../../iTerminal.Presentation/Dialogs/TaskManagerDialog.cs) ("[paused] "), [BatchOperationTask.cs:42](../../iTerminal.Presentation/Tasks/BatchOperationTask.cs) (the plural). The `DiskUsage.*` resource keys are only `ByName`, `BySize`, `Hints`, `Measuring`, `Partial` and `SoFar`. The footer at [DiskUsageDialog.cs:476](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs) (`DiskUsage.Hints`) and `GetKeyHints` at `:304` are separate lists (same family as findings 69 and 97).
   - Problem: the totals line under a folder's name, the most read line of the dialog, stays English in the five other languages, and the footer and the F1 list name different keys (the footer leaves out paging and Home/End). Heuristic: Consistency (text), Localization.
   - Improvement: one `DiskUsage.Totals` key with the size, file and folder counts as arguments (and `DiskUsage.PartialNote`, `DiskUsage.Percent`), in all six `.resx` files in sorted position; use `EmptyText` semantics for the empty folder; draw the footer from `GetKeyHints()` through `FitHints`, as `key-patterns.md` describes.
   - Effort: S.
   - Status: partly fixed by #1100. The paused mark is localized; the Disk usage texts were not re-read.

119. **Disk usage cuts and pads names by UTF-16 length** - Severity: **Low**. Kind: resilience to content. **Unverified** (no render of wide text).
   - Where: [DiskUsageDialog.cs:290](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs) (`name.Cut(nameWidth).ExpandRight(nameWidth)`), [StringHelper.cs:37](../../iConsole/Helper/StringHelper.cs) (`Cut` counts chars), [TextWidth.cs:95](../../iConsole/Display/TextWidth.cs) (`Fit`). Related: findings 4 and 92.
   - Problem: file and folder names are user data and are the most likely place for CJK and emoji; a wide name pushes the bar, size and percentage columns right and the renderer cuts the row. Heuristic: Resilience to content.
   - Improvement: use `TextWidth.Fit` for the name cell, as `CsvGrid` does; the `FitPath` helper shortens a path by chars too (`Shrink`).
   - Effort: S.

120. **Disk usage rebuilds every line on each idle pass while it scans, and sorts the children several times per key** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
   - Where: [DiskUsageDialog.cs:167](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs) to `:178` (`UpdateLines` on every `OnIdle` while the scan runs, which also calls `StateHasChanged`), `:191` to `:208` (`Rows()` copies and, by name, sorts the children), `:74` to `:81` (`Selected` calls it), `:316` to `:371` (a key calls `Rows()`, then `UpdateLines` calls it again, and `UpdateChart` sorts the rows once more at `:150`).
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
- Dev overview item 8 (attach to a running process) is not built (`DebugSession` only launches). When it is, `ProcessManagerDialog` and `ProcessService` are the picker; that needs a layout decision (a pick mode, a column for the user name); the end-process key is built (see Resolved).
- The profiling overview lists `ProcessManagerDialogTest` among the slowest classes (13 tests, 18.8 s). The dialog's one-second `RefreshInterval` is an `internal static readonly` field, which is also where Survey 2 item 127 would put a setting.
- No console, AI or security item concerns these dialogs. The console overview's item 144 (editable list) and item 141 (undo) are not relevant here. Findings 4, 92 and 119 are one family (wide characters); finding 113 belongs with 1, 96 and 109 (fixed colours and contrast).
- The architecture text has no Process manager section: `dialogs.md` and `panels-and-drives.md` name only the Task Manager and Disk usage. The page that should list its keys is `dialogs.md`.

### Suggested order

1. Quick wins (S): finding 117 (keys and one key list), finding 119 (`TextWidth.Fit`), finding 120 (cache the rows).
2. Medium: finding 110 (readable Task Manager rows), finding 113 (chart colours and swatches), finding 112 (mounts and size model), then the rest of finding 111 (re-measure one folder, Delete with y/n).
3. Then finding 115 (ended tasks), which is a new feature more than a repair.

## Settings dialog: the eight pages, their text fields and their small-terminal layout

Scope: `SettingsDialog` (Tools > Settings, Shift+F8) and its eight tab pages: Global, Network, Indicators (`SettingsQuotesTabPage`), Music, Documents, Panels, Background and Screen saver. Taken as one area because every page is a short form built from the same few controls (`CheckBox`, `ComboBox`, `TextBox`, `NumericUpDown`, `Slider`, `Label`) inside the vertical `Tab`, so a layout or text rule that fails on one page usually fails on its neighbours, and because Survey 3 (items 147 to 154) bears on it (small-terminal reflow, settings that apply at once, grouping by topic). Reviewed on 2026-12-02 at commit 4af5bc13 on branch `docs/design-settings-dialog` (cut from `main`). Read: `CLAUDE.md`, `ui-framework.md`, `key-patterns.md`, `dialogs.md` (screen saver and language sections), `mc-parity.md` (the settings lines), the research overviews (only `tui-library-comparison.md` items 3, 26, 60 and 124 and the console overview's item 144 touch this scope), the source of `SettingsDialog`, the eight pages, `Tab` (vertical layout, hot keys, key hints), `Label`, `SettingsService`, `MusicLibraryService.ResolveMusicFolder`, `DocumentLibraryService.ResolveDocumentsFolder`, `BackgroundServices`, and the names of the tests in `iTerminal.Core.Test/Dialogs/Settings*`. Not done: no app launch, no render dump, no tests run. Widths at 80 columns are worked out from the layout code (dialog = 0.8 of the screen, tab strip = longest page name + 6), not drawn, so the findings that depend on them are marked **unverified**.

### Summary

- The pages follow the project's rules well: each change is saved as it is made, the Panels page drops its spacer rows on a short terminal, the Global page wraps its text, and the screen saver and background pages say when a change takes effect.
- The earlier biggest problem, a developer's home path as the default music folder on Linux (finding 139), is fixed.
- The folder boxes on the Music and Documents pages save and test the disk on every keystroke, on the key handler (finding 140).
- At 80 columns the page area is about 42 cells wide. The Background page cuts its labels, and most hint lines on the other pages are cut at the edge (findings 141 and 142, **unverified** until drawn).
- Wins: nothing is lost by Esc, there is no OK or Apply to find, and the Panels page is the model of how a page should shrink.

### Findings

140. **The folder boxes save on every keystroke and call `Directory.Exists` on the key handler** - Severity: **Medium**. Kind: performance, usability (error prevention).
    - Where: [SettingsMusicTabPage.cs:46](../../iTerminal.Presentation/Dialogs/SettingsMusicTabPage.cs) and `:91` to `:116` (`TextBox.PropertyChanged` -> `Set` -> `UpdateHint` -> `Directory.Exists` at `:122`), [SettingsDocumentsTabPage.cs:47](../../iTerminal.Presentation/Dialogs/SettingsDocumentsTabPage.cs), `:81` to `:93` and `:114`. `TextBox` has a `Submitted` event on Enter ([TextBox.cs:25](../../iConsole/Controls/TextBox.cs)). Survey item 151.
    - Problem: each character typed or pasted runs a disk probe inside the key handler, which on a mapped drive or a UNC path that is asleep can stall past the 200 ms budget, once per keystroke. The same keystroke writes the half-typed path into the setting, and the page's own comment says the indexing job polls that setting: `/` or `C:\` is a real folder, so a path typed from the root can point the indexer at a whole drive for a moment. Heuristic: Performance (blocking I/O in a handler), Error prevention. The GNOME guidance the survey read says to validate a text field when focus leaves it, not while it is typed in.
    - Improvement: write the setting on Enter (`Submitted`) and when the box loses focus, not on each change; keep the typed text as it is until then. Run the `Directory.Exists` check on a background task and park the result for `OnIdle`, with an "Checking…" text meanwhile (the pattern of `EnvironmentVariablesDialog`'s `Outcome`). Esc should still leave the saved value alone.
    - Effort: M. **Unverified**: how often and how soon the indexer reads the setting was not traced; a `ConsoleAppDriver` test that types a path and counts reads would show it.

141. **The Background page cuts its labels on an 80-column screen** - Severity: **Low**. Kind: usability (resilience to size). **Unverified**: arithmetic from the layout, not drawn.
   - Where: [SettingsDialog.xaml:86](../../iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml) and the rows under it (label `Fill 3`, drop-down `Fill 2`).
   - Problem: the drop-downs have room now, but the label gets three fifths of the page, about 25 cells on 80 columns, and the longest labels are over 40 characters, so the reader sees which mode is chosen and not always for what. Heuristic: Resilience to size.
   - Improvement: shorten the labels (drop the repeated name in brackets), or put the drop-down under its label below a width threshold; assert on a drawn page at 80x24.
   - Effort: S.
   - Status: partly fixed by #1100; the one-cell drop-down is gone, the cut labels remain.

142. **Hint and label text on seven of the eight pages is cut at the page edge; only the Global page wraps** - Severity: **Medium**. Kind: usability (resilience to size), localization.
    - Where: [Label.cs:39](../../iConsole/Controls/Label.cs) (pads to the width and writes; no wrapping), cut lines at [SettingsBackgroundTabPage.cs:49](../../iTerminal.Presentation/Dialogs/SettingsBackgroundTabPage.cs) (about 105 characters), [SettingsScreenSaverTabPage.cs:55](../../iTerminal.Presentation/Dialogs/SettingsScreenSaverTabPage.cs) (about 85), [SettingsMusicTabPage.cs:121](../../iTerminal.Presentation/Dialogs/SettingsMusicTabPage.cs) to `:123` and [SettingsDocumentsTabPage.cs:113](../../iTerminal.Presentation/Dialogs/SettingsDocumentsTabPage.cs) to `:119` (the hint holds a full path), [SettingsPanelsTabPage.cs:57](../../iTerminal.Presentation/Dialogs/SettingsPanelsTabPage.cs) (the natural-order check box label is 53 characters). The Global page's own comment records the same cut on 80 columns ("…remote hosts: Folde") and fixes it with `WrapWords` ([SettingsGlobalTabPage.cs:93](../../iTerminal.Presentation/Dialogs/SettingsGlobalTabPage.cs), [StringHelper.cs:49](../../iConsole/Helper/StringHelper.cs)). Survey item 147.
    - Problem: the sentence that says when a change takes effect ("Applies the next time iTerminal starts…") is the one that must be read, and on a 42-cell page it ends in the middle of a word. The Music hint with a long default path loses the path. Heuristic: Resilience to size, Feedback (the note is the feedback).
    - Improvement: add one `WrappedLabel` to `iConsole` (a `Label` that wraps with `WrapWords` and sets its own height at layout, the way the Global page does by hand) and use it for the hints and the long check box labels; or let each page lay out its hint under a rule at `ViewSize.Height`. Test each page at 80x24 with `ScreenBuffer` for the last word of its hint.
    - Effort: M. **Unverified**: not drawn; widths worked out as in finding 141.

143. **The folder boxes have no completion and no browse key** - Severity: **Low**. Kind: usability (efficiency).
    - Where: [SettingsMusicTabPage.cs:43](../../iTerminal.Presentation/Dialogs/SettingsMusicTabPage.cs) to `:47`, [SettingsDocumentsTabPage.cs:43](../../iTerminal.Presentation/Dialogs/SettingsDocumentsTabPage.cs) to `:48` (a bare `TextBox`). `FolderPathCompletionModel` and `AutoCompletion` already serve the folder selector's path page ([FolderSelectorPathTabPage.cs:63](../../iTerminal.Presentation/Dialogs/FolderSelectorPathTabPage.cs)).
    - Problem: a path of forty characters has to be typed in full; the hint tells only whether it exists afterwards. Heuristic: Efficiency, Consistency with the folder selector.
    - Improvement: attach the same completion with `WithAutoCompletion`, and let Ctrl+F1 or a "Browse" key choose a folder through the folder selector. Do it after finding 140, since both change the same handler.
    - Effort: S to M.

145. **Two of eight pages only point elsewhere, and the pointers cannot be used** - Severity: **Low**. Kind: usability (discoverability, efficiency).
    - Where: [SettingsGlobalTabPage.cs:20](../../iTerminal.Presentation/Dialogs/SettingsGlobalTabPage.cs) to `:22`, [SettingsNetworkTabPage.cs:16](../../iTerminal.Presentation/Dialogs/SettingsNetworkTabPage.cs) to `:17` (plain `Label` lines such as "Colour theme: Theme manager (Alt+F6)."), the page names `1-Global ` and `2-Network`. The Network page is two lines with no setting on it. `LinkLabel` exists in `iConsole`. Survey items 148 and 152; library comparison item 124.
    - Problem: the first page the dialog opens on is a list of places where settings are, with one check box; the user must close the dialog and press the key shown. "Global" tells nothing, and the second pointer line ("Network manager.") gives no key although the command has one (Ctrl+F5, [NetworkManagerDialogCommand.cs:12](../../iTerminal.Presentation/Commands/NetworkManagerDialogCommand.cs)). Heuristic: Discoverability, Efficiency, Consistency (the other six pages edit what they name).
    - Improvement: make each pointer line a `LinkLabel`-style row whose Enter closes the dialog and runs the named command through its `Command.RunAsync`; add the missing key text; rename page 1 for what it holds (for example "Display and themes") and fold page 2 into it, which also frees a number. Keep the numbers stable for anyone who learned them, or accept the shift and update `Settings.Hint` and the documentation.
    - Effort: M.
   - Status: partly fixed by #1100. The network pointer names Ctrl+F5; the pointers are still plain text.

### What works well

- Every page applies a change as it is made and says so in its class comment; Esc cannot lose anything, and no page needs an OK or Apply ([SettingsPanelsTabPage.cs](../../iTerminal.Presentation/Dialogs/SettingsPanelsTabPage.cs), `_loading` flag so filling the controls is not read as a change).
- The Panels page is the model of how to shrink: spacer rows drop below `RoomyHeight`, and a control with no row gets no height instead of painting over the frame.
- The Global page wraps its text to the width and ends with an ellipsis when it does not fit; its comment records the bug that led to it.
- Pages that need a restart or a later event say so in the page (`Settings.BgHint`, the OCR hint "Applies to images indexed from now on", `ScreenSaver.Hint`), so the cause of "nothing happened" is on screen.
- Choosing an unchanged value does not rewrite the setting (`OnModeChanged`, `OnEffectChanged`); the combo boxes keep their mode order as the stored value.
- The Music and Documents hints name the folder an empty box falls back to, so an empty box never reads as "nothing is indexed".
- Tab pages carry a digit hot key, shown highlighted in the page name, and `Tab.GetKeyHints` documents it in F1.

### Research cross-reference

- **Library comparison item 124 (property grid for settings):** confirmed as the larger fix. Findings 141, 142 and 143 repeat across pages because each page lays out its rows by hand; a grid with a label column that shrinks and a wrapped hint row would remove the cause. Not a finding of its own, since it needs a layout decision first (one column or label above field below a width).
- **Console overview item 144 (editable list):** unaffected; no page here edits a list.
- **Library comparison items 3 and 26 (colour depth, plain mode) and 60 (colour-scheme notice):** the Settings dialog has no colour-depth, plain-mode or follow-the-terminal choice; Survey 3 item 153 and Survey 1 item 107 would add one. They need the Global page to become a real page first (finding 145).
- **Survey 2 item 125 (a filter box in the settings):** with eight pages and about two dozen controls it stays Low; finding 145's idea of a page of links is a smaller step. Survey 3 item 148 (settings as palette entries) is the cheaper way to reach the same goal.
- **Finding 109 (cursor colours):** unrelated to the dialog, but the check boxes and combo boxes here inherit the same pairs.
- **AI, security and development overviews:** no item changes this dialog; the studio and AI settings live in their own dialogs (`dialogs.md`, "Settings. Ctrl+," in the studio).

### Suggested order

1. Quick wins (S): none left; findings 139, 144 and 146 are fixed.
2. Medium: finding 140 (commit on Enter or blur, background check), then findings 141 and 142 together (one wrapped label and one width rule, with an 80x24 `ScreenBuffer` test per page).
3. Then finding 143 (completion) and finding 145 (actionable pointers).

Nothing in this review is High: no finding loses data or blocks a task that has no other route, and the 200 ms risk in finding 140 depends on a slow drive.

## Settings theme and language pickers: the theme manager and the language dialog

Scope: `ThemeManagerDialog` (Alt+F6) and `LanguageDialog` (Ctrl+Shift+F3), and the Global page's pointers to them. Reviewed on 2026-12-07 at commit `839b5bf3` (a detached checkout of `main`), by reading the source only. Findings 139 to 146 already cover the settings pages' layout, text and hot keys, so only the picker behaviour that they do not cover is listed here.

### Findings

155. **The theme manager keeps what the user tried: Esc does not go back, and nothing previews** - Severity: **Low**. Kind: usability (error recovery).
    - Where: [ThemeManagerDialog.cs:131](../../iTerminal.Presentation/Dialogs/ThemeManagerDialog.cs) to `:140` (`TrySetTheme`, then `ThemePersistence.Save`, at Enter or Space), `:162` to `:168` (Enter and Space apply), [ThemeService.cs:39](../../iConsole/Services/ThemeService.cs) to `:51` (three themes: blue, black, green on black; no light theme and no high-contrast one).
    - Problem: to see a theme the user must apply it, and applying saves it for the next start. Esc closes the dialog but leaves the last theme tried in force and saved, so "I only wanted to look" costs a second visit to put the old theme back. The status line that says what happened, `{theme} theme applied.` ([ThemeManagerDialog.cs:141](../../iTerminal.Presentation/Dialogs/ThemeManagerDialog.cs)), is a literal English string and has no `.resx` key. This is the usability angle of Survey 1 items 106 and 107 and finding 109: a theme that is hard to read cannot be undone with Esc either. Heuristic: User control and error recovery.
    - Improvement: remember the theme at open; apply on Up and Down as a preview without saving (one `GetRootControl()?.Refresh()` per move, as `ApplySelected` already does), save on Enter, and restore the old theme on Esc. If previewing is too costly on a slow terminal, keep Enter and change the footer to say "Esc: close (the theme stays)".
    - Effort: S.
   - Status: partly fixed by #1100. The status messages and the title are localized; Esc and preview are unchanged.

156. **The language dialog takes no letter, and its Enter, Space and click rules are written nowhere** - Severity: **Low**. Kind: consistency. Extends finding 43. Partly fixed by #1011: Space now applies the language and a single click only moves the cursor.
    - Where: [LanguageDialog.cs:77](../../iTerminal.Presentation/Dialogs/LanguageDialog.cs) to `:110` (Up, Down, Home, End, Enter and Space; no type-ahead; the key list at `:77` says "Enter/Space"), [ThemeManagerDialog.cs:162](../../iTerminal.Presentation/Dialogs/ThemeManagerDialog.cs) (Enter and Space apply and the dialog stays open), `:48` (`EnableTypeAhead = true`).
    - Problem: the two pickers opened from neighbouring menu entries still differ in one thing a user feels: a letter jumps to a theme but does nothing in the language list, which has six rows and is the picker a person who cannot read the current language needs most. Which picker stays open (the theme manager) and which closes (the language dialog) is not written in `key-patterns.md`. Heuristic: Consistency.
    - Improvement: when finding 43's `ListBox<LanguageInfo>` replaces `InfoLines`, take type-ahead from it (the list shows each language in its own name, so a letter works in any language), and add one line to `key-patterns.md` on which picker stays open and why.
    - Effort: S.

157. **Zero-height controls on a short page may still take focus** - Severity: **Low**. Kind: accessibility (keyboard and focus). **unverified**.
    - Where: [SettingsPanelsTabPage.cs:195](../../iTerminal.Presentation/Dialogs/SettingsPanelsTabPage.cs) to `:215` (`control.ViewSize = new Size(width, y < height ? 1 : 0)`: a control without a row stays in the tree with no height), [SettingsGlobalTabPage.cs:105](../../iTerminal.Presentation/Dialogs/SettingsGlobalTabPage.cs) to `:113` (the same for spare labels, which cannot focus).
    - Problem: on a terminal of about 14 rows or fewer the lower check boxes of the Panels page get no height. If Tab still offers them, the focus goes to a control that is not drawn, and Space toggles a setting the user cannot see (WCAG 2.4.11 is the written form of this rule: the focused item must not be hidden). Heuristic: Keyboard and focus; Accessibility.
    - Improvement: set `IsEnabled = false` on a control that gets no row (an input control acts only when it has focus and is enabled, per `CLAUDE.md`) and enable it again when it gets one, and add a `ScreenBuffer` test of the Panels page at a height of 8 that Tab never rests on a hidden box. Confirm first with a `ConsoleAppDriver` test, since the focus walk may already skip zero-height controls.
    - Effort: S.

## System dialogs: Disk manager, Network manager and System information

Scope: the three read-mostly system dialogs that were rebuilt as tables, filters and live strips since the last pass: `DiskManagerDialog` (Alt+F9), `NetworkManagerDialog` (Ctrl+F5) and `SystemInfoDialog` (Ctrl+F11). They were picked because Survey 5 (htop, gdu, bottom, xplr and the WCAG error and target criteria) bears on them most, and because the commits #982, #988 to #989, #992 and #993 changed all three after the monitoring pass (findings 110 to 120) was written. Reviewed on 2026-12-11 at commit `11af4df9` on branch `chore/upgrade-nuget-packages`, by reading the source only. Read: `CLAUDE.md`, `ui-framework.md`, `key-patterns.md`, `dialogs.md` (the three entries on the disk list, the network manager and System information), the five research overviews (`network-features-overview.md` item 5, Wake-on-LAN from this dialog, is the one that touches the layout; no console, AI, security or dev item concerns these screens' usability), `mc-parity.md` (no row for them), the source of the three dialogs, `Drive`, `DriveInfoJob`, `DriveTypeText`, `NetworkInterfaceDetails`, `ProcessManagerDialog`, `TextViewerControl` (key hints, wrapping, horizontal scroll bar), `PopUpWindow.CenterInParent`, and the localization keys the three files use (a script found all 143 keys in all six `.resx` files, so nothing is missing from a language). Not done: no run-time check, no app launch, no tests run and no render dump; the layout figures below are arithmetic from the constants in the source, and each finding that rests on it says so.

### Summary

- The three dialogs follow the project's rules where the bug history points: reads run on worker tasks and land through `OnIdle`, the cursor follows a drive or an interface by identity through every refresh, a list says "Reading…" before its first pass, and Format asks for the drive letter back.
- The most useful keys of the Disk manager are bare letters on the table, so a person who types a letter expecting a filter, as the Network manager and the panel allow, ejects the drive under the cursor with no question (finding 162, fixed: see Resolved).
- System information's unmasked environment values and over-wide lines (findings 163 and 164) are fixed.
- The three dialogs answer Esc, `/`, first focus, the key line and a finished action differently from each other and from the Process manager (findings 166 and 169; 165 and 168 are fixed).
- Nothing here is High: no finding loses data (Format and its drive-letter check are sound), and nothing was shown to break the 200 ms budget.

### Findings

166. **The three monitor dialogs answer Esc, the first focus and the key line differently from each other and from the Process manager** - Severity: **Low**. Kind: consistency. Extends the Esc rule of resolved finding 118.
    - Where: [NetworkManagerDialog.cs:31](../../iTerminal.Presentation/Dialogs/NetworkManagerDialog.cs) (no `ITransientOverlayHost`; Esc closes the dialog with filter text in it; `dialogs.md` documents "Esc closes the dialog"), `:105` (filter first, so the sort keys written as "table focused" need a Tab first), `:440` to `:449` (no footer; only the F1 list), [DiskManagerDialog.cs:454](../../iTerminal.Presentation/Dialogs/DiskManagerDialog.cs) (Esc clears the filter first; `/` focuses it), `:911` to `:929` (a footer key line), [ProcessManagerDialog.cs:88](../../iTerminal.Presentation/Dialogs/ProcessManagerDialog.cs) (a filter box, Esc closes).
    - Problem: Disk manager: table first, `/` for the filter, Esc clears it, a footer lists the keys. Network manager and Process manager: the filter has the focus, a letter filters, Esc closes the dialog, no footer. The Disk manager's `T` kind filter is not cleared by Esc, though the text says Esc clears "the filter". A person moving between them has to relearn the first key each time. Heuristic: Consistency, Keyboard and focus (Esc closes one layer at a time).
    - Improvement: pick the Network and Process manager's model, which is the panel's and the better for a short list: a typed letter filters, Esc clears the text first, and the next closes. Give the Disk manager's actions Ctrl+letter or buttons-only keys while the filter has the focus, or make `E`, `F` and `M` need the table focus plus the eject question that finding 162 added (now in place). Draw the footer of all three from `GetKeyHints()` through `StringHelper.FitHints`, as `key-patterns.md` ("A dialog's footer shows its status and its keys") describes.
    - Effort: M.
   - Status: partly fixed by #1100. Esc clears the filter text first in the Network and Process managers, and clears the drive-kind filter in the Disk manager. The first focus and the footer still differ.

169. **System information has no key line and no way to find a word in its report** - Severity: **Low**. Kind: usability (discoverability, efficiency). **Unverified** for the F1 list (the viewer's scroll keys are listed by `TextViewerControl.GetKeyHints`; whether the dialog shows them was not traced).
    - Where: [SystemInfoDialog.cs:20](../../iTerminal.Presentation/Dialogs/SystemInfoDialog.cs) (no `GetKeyHints`, no footer, no close button), [TextViewerControl.cs:17](../../iConsole/Controls/Viewers/TextViewerControl.cs) (`SearchModel`), [FileViewerDialog.cs:231](../../iConsole/Dialogs/FileViewerDialog.cs) (the F3 viewer passes `SearchModel` to its search commands and hints).
    - Problem: the report has 16 sections and, with a normal environment, well over 100 lines. A person who wants the GPU driver or one variable scrolls by line or page; the F3 viewer in the same app lets them search. Nothing on screen says Esc closes or that the arrows scroll. Heuristic: Discoverability, Efficiency, Consistency with the F3 viewer.
    - Improvement: list Esc, scrolling and Find in `GetKeyHints`, attach the viewer's `SearchModel` and the F3 viewer's find commands the way `FileViewerDialog` does, and add Ctrl+Up and Ctrl+Down (or `[` and `]`) to jump to the previous and next section header.
    - Effort: M.

172. **Two small per-idle allocations: the Disk manager copies the drive list 20 times a second, and System information builds its report twice for each sample** - Severity: **Low**. Kind: performance. **Unverified** (no timing).
    - Where: [DiskManagerDialog.cs:209](../../iTerminal.Presentation/Dialogs/DiskManagerDialog.cs) to `:215` (`AsSnapshot()` and `SequenceEqual` on each idle pass, at the 50 ms throttle of `Dialog.OnIdle`), [SystemInfoDialog.cs:257](../../iTerminal.Presentation/Dialogs/SystemInfoDialog.cs) to `:265` (`BuildReport` runs `BuildReportRows` once to find the widest label and again to pad; the environment variables are sorted in both; then `Split(Environment.NewLine)`), `:48` (`LineChart.Foreground = Color.Cyan`, a fixed colour).
    - Problem: neither is near the 200 ms budget with ten drives and a few hundred variables (a few hundred microseconds is likely), but both run on the UI thread, the first twenty times a second for as long as the dialog is open. The fixed Cyan trend line is hard to read on a light terminal and out of the Mainframe theme's one hue (findings 1 and 113 are the same family). Heuristic: Performance, Accessibility.
    - Improvement: have `DriveInfoModel` expose a version number the dialog compares, as `NetworkManagerDialog` does with `_latestVersion`; compute the label width from the key list, or cache it per language, so the report is built once; take the trend colour from `ColorScheme`.
    - Effort: S.

### What works well

- Every read runs off the UI thread and lands through `OnIdle`: the facts of a drive on a task keyed by a generation number so a slow read cannot overwrite a faster one (`DiskManagerDialog.cs:480` to `:509`), the interface details on a worker every two seconds under a lock, and the System information snapshot from a sampler that gives each probe a budget and shows "not answering" instead of freezing.
- The Disk manager is a real table: columns by width, a sort that remembers the column, a second choice reversing it, a numeric order for the sizes, a kind filter, and the cursor kept on the same drive through every rebuild. Format needs the drive letter typed back and is refused for the system drive and for any drive a panel uses.
- "Reading the drives…" and "Reading the network interfaces…" show until the first pass, then the empty text says whether the system has none or the filter matched none (`EmptyText`, as `key-patterns.md` asks). A failed read says so on the pane (`Disk.ReadFailed`), and the usage bar carries its percentage in text as well as the red row.
- System information starts with a three-line summary, says "not reported", "not answering" or "measuring" for a value that is missing, notes when the last sample failed, re-formats on a language change without probing again, and keeps the scroll position when a new sample lands.
- The Network manager shows the outcome of a copy (or why nothing was copied) on the summary line and clears it on the next key; a clipboard failure is reported from `OnIdle`.
- All 143 localization keys the three files use are in the six `.resx` files.

### Research cross-reference

- Network overview item 5 (Wake-on-LAN from the network manager) needs the MAC address as a copyable and selectable value and a free row in the layout.
- Findings 98 and 163 are the same list in two dialogs and one helper serves both. Findings 118 and 166 are the same Esc rule. Finding 1, 113 and 172 (the trend colour) are the colour family.
- Survey 2 items 129 and 130 (ncdu's flags and apparent size) apply to the Disk usage dialog, not to these three. Survey 5 items 178 (column chooser) and 179 (a key table for every dialog) are the design side of resolved finding 165 and of finding 169.
- Security overview items that add a row to System information (LUKS, audit, and the like) are probes; each adds a line to the report, which makes finding 169 (search) more pressing.

### Suggested order

1. Quick wins (S): finding 172. Findings 162, 163, 164, 167, 168, 171 and 173 are done (see Resolved).
2. Then finding 166 (one first-focus and Esc model) and finding 169 (find in the report).

## Resolved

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
- **116. The Process manager can only look: no end-process key, no detail** (scope: Monitoring dialogs). Fixed by #984 and #991: Delete or the Kill button asks `End {name} (PID {id})?  y:yes  n:no` on the summary line, and y ends the process on a worker; the dialog's own process is refused and Esc takes the question down ([ProcessManagerDialog.cs:398](../../iTerminal.Presentation/Dialogs/ProcessManagerDialog.cs)). The rest of the finding (a detail view, refusing a system process by name) was not done; the silent failure is finding 173.
- **162. A bare E ejects the drive under the cursor** (scope: System dialogs). Fixed: `E` asks `Eject X?  y:yes  n:no` on the summary line for any drive except a removable one that no panel shows, and for a drive a panel shows it asks `… is open in a panel. Eject it?`. y ejects; n, Esc or any other key cancels. Only a removable drive that no panel shows is ejected at once ([DiskManagerDialog.cs](../../iTerminal.Presentation/Dialogs/DiskManagerDialog.cs), `Eject` and `RunEjectAsync`). Test: `EjectOfAFixedDrive_AsksFirst_AndOnlyYEjects`.
- **168. A Disk manager message never goes away** (scope: System dialogs). Fixed: the summary line keeps a message until the next key, and moving the cursor to another drive clears it and cancels an eject question ([DiskManagerDialog.cs](../../iTerminal.Presentation/Dialogs/DiskManagerDialog.cs), `HandleKeyEventAsync` and `FollowCursor`). The count comes back when the message clears. Test: `AMessage_IsClearedByTheNextKey`.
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
102. **A choice of filter mode** - lazygit's `gui.filterMode` picks substring or fuzzy matching, and nnn offers string, fuzzy and regex filters. **Partly present**: the panel takes Alt+printable for a type-to-search `Filter` ([ContentBrowser.cs:1379](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs) to `:1410`), and `FuzzyMatcher` serves the palette and the completion lists ([FuzzyMatcher.cs](../../iConsole/Helper/FuzzyMatcher.cs)). Not found: a way to choose the mode of the panel filter (searched: `RegexFilter`, `FilterMode`, `QuickFilter`). How the panel filter matches was not read, so the gap is **unverified**. Seen in: lazygit, nnn.
103. **Key bindings that reload without a restart** - k9s reloads its hot key file when it changes and lists the hot keys in `?`. **Partly present**: `keymap.json` rebinds commands and the help screen prints them, but it is read once at start-up and "edits take effect at the next start" (`key-patterns.md`, "User key map"; [KeyMapStartupHostedService](../../iTerminal.Composition/iTerminalApplicationBuilderExtension.cs) at `:166`). Searched for a watcher on the file: `FileSystemWatcher` near `keymap` (nothing). Seen in: k9s.

**Feedback**

104. **A list of background work** - yazi's `w` shows running and failed tasks. **Present**: `TaskManagerDialog` ([TaskManagerDialog.cs:13](../../iTerminal.Presentation/Dialogs/TaskManagerDialog.cs)) lists the background tasks and asks y or Delete before it cancels one; `TaskManagerDialogCommand` puts it in the Tools menu and the hot key bar. Seen in: yazi.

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

121. **A preview of the item under the cursor beside the listing** - ranger's third column and lf's `preview` show the current file next to the list. **Present**: Ctrl+F3 turns the other panel into a preview of the file under the cursor and back ([TogglePreviewCommand.cs](../../iTerminal.Presentation/Commands/Drives/TogglePreviewCommand.cs), `ContentModelPreview`, `FilePreviewService`). Missing: nothing for a file manager with two panels. Seen in: ranger, lf.
122. **A layout chosen by one key** - btop's presets 0 to 9 switch the set of boxes with one key. **Partly present**: `WorkspaceManagerDialog` (Ctrl+Shift+F2) saves and restores whole layouts, with the digits 1 to 9 inside the dialog ([WorkspaceManagerDialog.cs:247](../../iTerminal.Presentation/Dialogs/Workspaces/WorkspaceManagerDialog.cs)), and Ctrl+Shift+Z zooms a panel (Survey 1 item 100). Not found: a chord outside the dialog that jumps to workspace N. Searched: `SwitchWorkspace`, `WorkspaceNumber`, `ApplyPreset`. Seen in: btop. Low value; two panels need few layouts.

**Navigation and keys**

123. **A sort key pressed again reverses the order, and a sort by count or date** - ncdu reverses on the second press and sorts by name, size, item count and modified time; Double Commander does it by header click. **Partly present**: the Process manager and `Table` reverse on the same column ([ProcessManagerDialog.cs:231](../../iTerminal.Presentation/Dialogs/ProcessManagerDialog.cs)); Disk usage only toggles name and size with `S` ([DiskUsageDialog.cs:355](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs)). Missing there: reverse, sort by file count. Seen in: ncdu. Related: finding 111.
124. **Vi-style movement keys in lists** - ranger, lf, ncdu and btop (`vim_keys`) take h, j, k and l. **Not adopted, and not a gap for the panel**: plain letters in the panel type into the command line, so h, j, k and l cannot move the cursor there. A dialog with no text input could accept j and k, but the dialogs' own letter keys (`s`, `r`, `g`, `n`, `e`, `d`) would then need a map per dialog. Searched: `VimKeys`, `ViMode`, `vim_keys`, `hjkl` (nothing). Seen in: ranger, lf, ncdu, btop. Skip unless a user asks.
125. **A filter box in the settings** - Double Commander's configuration window has a filter by parameter name (**unverified**, from a search snippet). **Not found**: `SettingsDialog` is a set of tab pages (global, panels, music, documents, network, background, quotes, screen saver) with no filter, and the command palette finds commands, not settings. Searched: `SettingsFilter`, `SettingSearch`, `FilterSettings`, `SearchSettings`, and `Filter` or `Search` in the `Settings*TabPage` files (only comments about the document and music folders). Seen in: Double Commander. Heuristic: Nielsen 6 (recognition) and 7 (efficiency). A setting that is easy to find is also easier to put under the NO_COLOR, theme and key-map items of Survey 1.
126. **The context menu key** - the WAI-ARIA guidance names Shift+F10 as the conventional key for the context menu. **Partly present**: the Menu key and Edit | Context Menu open the panel's menu ([PanelContextMenuCommand.cs](../../iTerminal.Presentation/Commands/PanelContextMenuCommand.cs), Resolved 73), but Shift+F10 is the user menu (mc's F2, [UserMenuDialogCommand.cs](../../iTerminal.Presentation/Commands/UserMenuDialogCommand.cs)) by decision, so a person who expects the common key gets a different dialog. Not changed; worth a line in the Help menu or in the user menu's title, so the choice is findable. Seen in: WAI-ARIA keyboard guidance.

**Feedback**

127. **A refresh interval the user can change** - btop has `update_ms` and `background_update`. **Not found** for the live dialogs: the Process manager's `RefreshInterval` is an `internal static readonly` one second ([ProcessManagerDialog.cs:22](../../iTerminal.Presentation/Dialogs/ProcessManagerDialog.cs)). Searched: `UpdateMs`, `SampleInterval`, `RefreshRate`, `RefreshSeconds` (nothing); `RefreshInterval` finds only constants of the clock, the music session and the document indexer. Seen in: btop. Low; the test suite would also gain from a constructor argument (the profiling overview lists `ProcessManagerDialogTest` among the slow classes).
128. **A list of work that shows progress and what failed** - lf's status line shows file-operation progress, and Double Commander's Operations Viewer lists operations and lets the user reorder, pause and stop them. **Partly present**: `TaskManagerDialog` pauses (`P`), reorders (Ctrl+↑/↓) and cancels (Del, then y), but a row has no progress or state and an ended task leaves at once (findings 110 and 115). Seen in: lf, Double Commander (and yazi, Survey 1 item 104).
129. **Flags on rows for what could not be counted** - ncdu marks a row with one character for a read error, another filesystem, a Linux pseudo filesystem, a link, a hard link already counted and an empty folder. **Partly present**: a folder that could not be read is flagged `Inaccessible` and the view shows the `PARTIAL` badge and "some of it could not be read" ([DiskUsageDialog.cs:257](../../iTerminal.Presentation/Dialogs/DiskUsageDialog.cs)); links are skipped without a row ([DiskUsageService.cs:179](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs)). Missing: a flag per row. Searched: `OtherFilesystem`, `OneFileSystem`, `CrossDevice`, `SameDevice` (the hits are the URL scheme code and the iPhone drive), `HardLink` (the link dialogs and `LinkService`, not the size view). Seen in: ncdu. See finding 112.
130. **Disk usage against apparent size** - ncdu's `a` switches between the space on disk and the file lengths. **Not found**: `DiskUsageService` counts `FileInfo.Length` only ([DiskUsageService.cs:199](../../iTerminal.Application/Services/DiskUsage/DiskUsageService.cs)). Searched: `SizeOnDisk`, `AllocationSize`, `BlocksUsed`, `StatBlocks`, `ApparentSize`. Seen in: ncdu. See finding 112.
131. **Delete from the size view, with a confirmation** - ncdu's `d` deletes the row under the cursor and asks first. **Not found in `DiskUsageDialog`**; the pattern exists in `DuplicateFinderDialog` (Delete, then y/n, recycle bin) and in `TaskManagerDialog`. Searched: `Delete`, `Recycle`, `DeleteFolder` in `DiskUsageDialog.cs` (nothing). Seen in: ncdu. See finding 111.
132. **Save a scan and open it again** - ncdu exports a scan to JSON or a binary file (`-o`) and imports it (`-f`), and disables refresh, delete and shell for an imported scan. **Not found**. Searched: `SaveScan`, `LoadScan`, `ExportScan`, `ScanToJson`. Seen in: ncdu. Low; useful for a scan of a network or a remote machine that takes a long time.
133. **End a process from the process list, with a confirmation** - btop sends a signal to the selected process. **Not found**: the Process manager only lists (finding 116). Searched: `Kill` (the hits are the OCR engine, the Ollama server, the shell sessions and the external process runner, never a row of the Process manager). Seen in: btop. The confirmation follows item 135.
134. **Errors stay visible when a hidden task fails** - the Command Line Interface Guidelines say the logs hidden behind a progress bar must come back when something fails. **Present**: `BackgroundTask.Error` is kept so that a window that closes itself stays on screen long enough to read why ([BackgroundTask.cs:36](../../iConsole/Tasks/BackgroundTask.cs) to `:49`, and `file-operations.md`, "Error keeps the window up"). Open: the Task Manager does not keep it (finding 115). Seen in: Command Line Interface Guidelines.
135. **Confirmation scaled to the risk** - the guidelines ask for no prompt on a mild action, a prompt and a dry run on a moderate one, and a typed name on a severe one. **Present**: Delete asks y/n in the footer, the secure wipe and strip metadata ask twice, `FormatDriveDialog` needs the drive letter typed back ([FormatDriveDialog.cs:59](../../iTerminal.Presentation/Dialogs/FormatDriveDialog.cs)), and folder synchronisation shows its plan before it runs. `CLAUDE.md` makes a destructive key ask. Missing: nothing found; a dry run for Delete would be a plan list, and the recycle bin already does the job where there is one. Seen in: Command Line Interface Guidelines.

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

#### Status after the pull of 2026-12-11

- Item 133 (end a process from the process list): partly built. The Process manager's Delete key and Kill button ask `End {0} (PID {1})?  y:yes  n:no` and end the process on a worker (`ProcessManagerDialog.BeginKill`, #984); the result of the end is not shown (finding 173) and no softer end exists (Survey 5 item 176). Finding 116 is Resolved.
- Items 121 to 132 and 134 to 138 were not re-checked, except by the searches under Survey 5 (`NO_COLOR`, `PrefersDark`, `PortraitMode`, `TabAccent` still find nothing).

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

159. **Esc clears the marks** - vifm's Escape clears the selection, and its commands reset it. **Partly present**: `ClearMarksCommand` ("Unmark all") is in the Edit menu and the command palette and has no key ([ClearMarksCommand.cs:6](../../iTerminal.Presentation/Commands/Marks/ClearMarksCommand.cs), [EditMenuItem.cs:80](../../iTerminal.Presentation/Controls/MenuBar/EditMenuItem.cs)); Esc in the file panel clears a filter and nothing else ([ContentBrowser.cs:1415](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs)). The rule to keep is `CLAUDE.md`'s "Esc closes one layer at a time": the filter first, then the marks. Searched for a key: `ClearMarks` with `Key` or `Escape` in `iTerminal.Core/Commands/Marks` (none). Seen in: vifm. Efficiency: after a copy the marks are consumed by the operation (finding 53), but a person who marked by mistake must open a menu.

160. **Query prefixes for a regular expression, content and a logical operator** - broot's `/`, `c/` and `!`, `&`, `|`. **Partly present**: the Find files dialog has separate boxes for the name (a `*.log` pattern), "Containing" text, folder, size and age ([FindFilesDialog.cs:89](../../iTerminal.Presentation/Dialogs/Search/FindFilesDialog.cs) to `:93`), which is easier to discover than prefixes. Not found: a regular expression, and "not containing". Searched: `Regex` in `FindFilesDialog.cs` and `FileSearch.cs` (nothing). Seen in: broot. Low; a check box "Regular expression" beside "Containing" would serve.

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

175. **Search that moves and cycles, apart from a filter that hides** - htop has both: F3 finds and moves the highlight and F3 or Shift+F3 goes to the next or the previous match, F4 hides the rows that do not match and Esc cancels it. **Partly present**: the file panel's Alt+letter filter hides the rows that do not match and puts the cursor on the first match, and Esc clears it ([ContentBrowser.cs:1432](../../iTerminal.Presentation/Controls/Contents/ContentBrowser.cs) to `:1470`, `ContentModelBase.FilteredEntries`); this settles the "unverified" in Survey 1 item 102: the panel's quick find is a hiding filter. Missing: a way to keep all rows and jump from hit to hit. Searched: `SearchNext` (nothing), `NextMatch` and `FindNext` (the text editor, the viewers and `LogView`, not the panel). Seen in: htop. Heuristic: Efficiency, Flexibility.
176. **A polite end before a hard kill, and the choice shown** - htop's F9 opens a list of signals and sends the one chosen. **Partly present**: the Process manager asks y or n and then ends the process with `Process.Kill(entireProcessTree: false)` ([ProcessService.cs:30](../../iConsole/Services/ProcessService.cs)), with no softer first step and no result shown (finding 173). Not found: `CloseMainWindow`, `SIGTERM` (nothing in non-test source). On Windows the polite form is `CloseMainWindow`; on Linux and macOS it is SIGTERM, which a person ending a stuck editor wants before SIGKILL. Seen in: htop. Heuristic: Error prevention, Flexibility.
177. **Tag several rows and act on all of them** - htop tags with Space and F9 sends to every tagged process. **Present for files**: Insert, Space and Shift+arrows mark panel entries and file operations act on them (`file-operations.md`). Not present in the Process manager, the Task Manager or the Disk manager, which act on the row under the cursor only. Low; ending a process group by name is rare. Seen in: htop.

**Settings**

178. **A column chooser** - htop's setup screen picks the columns and their order, and the colour scheme. **Not found**: the Disk manager, the Network manager and the Process manager choose their columns by width only (`ColumnsFor`, `ConfigureColumns`), and a user cannot make the label or the file system the column that stays. Searched: `ColumnChooser`, `ChooseColumns`, `ColumnPicker`, `ColumnVisibility` (the `VisibleColumns` hits are the Disk manager's own list and the text viewer's). The cheaper form for the finding 165 case: one key (`C`) that cycles which optional column stays at a narrow width. Seen in: htop. Heuristic: Flexibility.

**Feedback**

179. **A table of keys for each mode, with a help text on every action** - xplr keeps a key table per mode and leaves an action with no help text out of the help menu, so a key without text is invisible. **Partly present**: every control and dialog lists its keys through `GetKeyHints`, F1 shows them (`key-patterns.md`, "F1 help lists what a key would do"), and the hot key bar swaps its layers. A dialog without `GetKeyHints` (System information, finding 169) has no list. A test that every public `Dialog` subclass yields at least one hint, in the style of `DialogKeyHintsBatch22Test`, would keep it so. Searched: the files that declare a `Dialog` or `SplitPaneDialog` subclass in `iTerminal.Presentation/Dialogs/` and `iConsole/Dialogs/` and do not contain `GetKeyHints`: ten (`AboutDialog`, `ScreenManagerDialog`, `SettingsDialog`, `SplitPaneDialog`, `SystemInfoDialog`, `TerminalDialog`, `ConflictPromptDialog`, `ErrorPromptDialog`, `ReplaceTextDialog`, `SplashDialog`); some are prompts with a footer of their own and some inherit a list, so the count is a list to check, not a count of gaps (**unverified**). Seen in: xplr.
180. **An error that says what to do next** - WCAG 3.3.3 asks for the correction to be suggested where one is known, except when that would weaken security. **Partly present**: the Disk manager says "Choose a drive to eject." and gives the reason Format is refused, and `key-patterns.md` asks for errors that say what to do. Not so for "Could not read {0}: {1}" ([DiskManagerDialog.cs:499](../../iTerminal.Presentation/Dialogs/DiskManagerDialog.cs)), "Could not copy the address: {0}" ([NetworkManagerDialog.cs:194](../../iTerminal.Presentation/Dialogs/NetworkManagerDialog.cs)) and the silent kill failure (finding 173): each prints the exception text and no next step. Seen in: WCAG 2.2 (3.3.3). Heuristic: Error recovery.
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

199. **A key that cannot act is dimmed or hidden** - **Present**: the XAML key bar greys a button whose key can do nothing and leaves out the container keys where they do not apply ([KeyBar.cs:81](../../iTerminal.Presentation.Xaml/Controls/KeyBar.cs)). Seen in: Textual.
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

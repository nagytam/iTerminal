# Console and terminal UI features: overview

Current state as of 2026-12-31, checked on branch `claude/review-agents-file-managers-3d0dee` at commit `61bf425c` (the state of `main` when the run started). The document was consolidated in this run: the survey rounds were merged into this one text, and only active findings are kept.

**Highest item number used: 164.** The next new item takes 165. Numbers of surviving items are unchanged, and no number is reused. The older comparison `Documentation/architecture/ui-framework/tui-library-comparison.md` is a read-only record (its highest item is 131) and is not edited.

**Scope.** Console and terminal UI libraries, in languages that the older comparison and earlier rounds of this document do not cover, checked against iConsole and the iTerminal application layers.

**Basis.** The docs and README of each library, plus the repository record where one was read. These are not run-time behaviour. Items were checked by search, and the search terms are listed for each missing item.

**"Not found" convention.** A grep of `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/` (`*.cs`, case-insensitive) on the commit above. Some older notes name the former `iTerminal.Core/` tree; the paths below are the current ones.

**Removed in this consolidation (built, checked in source on 2026-12-31 or earlier):** item 136 (find in a log view), item 139 (metric tile, `MetricTile`), item 148 (find a control by name, `Control.FindControl<T>`), item 156 (user object on a control, `Control.Tag`). Item 71 (spinner variants, `Spinner.Style`) is built as well and is not kept.

**Run of 2026-12-31 (this run).** Five uncovered-language searches (Picat, Visual Prolog, Lily, Pliant, ISLISP and Gforth, AWK, RPG and Scilab) found no maintained terminal widget library. The Ruby and Lisp results were checked against the covered list: the Ruby gems are covered, and one Lisp lead (Tapestry, for Ditty Lisp) could not be read because its page did not load twice. No library was read in this run, so no new item was added. Apple Finder (asked for in the brief) is a graphical file manager, not a console UI library, so it is not compared here; the design researcher is the place for it.

## Where iConsole is already level or ahead

- A main-loop watchdog, lending the terminal to a child shell (Ctrl+O, `ConsoleOwnership`), and borders that join across boxes (`LineCanvas`, `BorderedGrid`) are not described by the libraries read.
- Localization with a completeness test: the HermesConsoleUI page describes internationalization; the other pages do not.
- Dialogs that move and resize from the keyboard (Ctrl+F7, Ctrl+F8) and the mouse.
- Paged data sources with read-ahead, cancellation and a stale-result rule (`PagedDataSource`).
- Level or ahead on: tree, table, tabs, splitter, progress group, live table, calendar, spinner, Markdown, toasts, context menus, tooltips, popovers, wizard, form, pie, scatter, histogram and candlestick charts, log view with follow, filters and find, and a test harness with input injection and virtual time.

## Missing features

| Feature | Seen in | Status in iConsole | Fits |
| --- | --- | --- | --- |
| Reorderable list (item 132) | SageTUI, fortran-dialog | Partly: `ListBox<T>` reorders; `VirtualListBox<T>` and mouse drag do not | `ListBox<T>`, `VirtualListBox<T>` |
| Diff view as a control (item 133) | SageTUI | Partly: the diff code is in `iTerminal.Presentation`, none in `iConsole` | `TextViewerControl`, `Table<T>` |
| Node-and-link diagram (item 134) | ConsoleMonster | Missing | `LineCanvas`, `BorderedGrid` |
| Grouped table rows (item 135) | ConsoleMonster | Missing | `Table<T>`, `VirtualTable<T>` |
| Export of table or list data (item 137) | ConsoleMonster, termr | Partly: CSV, JSON and XML exist; no Markdown; no list or table control calls them | `Table<T>`, `ListBox<T>` |
| Chart zoom, pan and crosshair (item 138) | ConsoleMonster | Missing | `ScatterChart`, `ChartCanvas` |
| Data profile of a table (item 140) | termr | Missing | `Table<T>`, the CSV viewer |
| Undo and redo in a single-line field (item 141) | SageTUI, QB64_GJ_LIB | Partly: the editor has undo, `TextBox` does not | `TextBox` |
| Crash banner and restore after an unhandled exception (item 142) | SageTUI | Missing as a banner | `iConsoleApplication`, `Desktop`, `ConsoleOwnership` |
| Indent and dedent helpers (item 143) | mist | Partly: the editor indents; the string helpers do not | `StringHelper` |
| Editable list (item 144) | Emacs Widget Library | Missing | `ListBox<T>` with `TextBox` rows, or `FormPanel` |
| Row identity in the virtual controls (item 145) | vui.el | Partly | `VirtualRowsControl<T>`, `IVirtualDataSource<T>` |
| Alternate screen buffer (item 146) | termax.pony | Missing for the application's own screen | `SystemConsoleDriver`, `VirtualSequenceConsoleDriver`, `Desktop` |
| Hot-key marker in a caption (item 147) | simple_tui | Partly: `&` is read in `ContextMenuItem` only | `Button`, `MenuItem`, `MenuBar` |
| Colour picker with channel sliders and hex input (item 149) | QB64_GJ_LIB | Partly: `ColorPicker` is a sixteen-swatch grid | `ColorPicker`, `Slider` |
| Colour spaces beyond RGB (item 150) | QB64_GJ_LIB | Missing; depends on items 3 and 34 | `Color`, `AnsiRenderer` |
| Circle, ellipse and triangle primitives (item 151) | Red View text UI backend | Missing | `ChartCanvas`, `LineCanvas` |
| Thumbnail grid for file lists (item 152) | QB64_GJ_LIB | Missing | `FilePicker`, `VirtualListBox<T>` |
| ANSI art file viewer (item 153) | ANSI-Print-64 | Missing | `TextViewerControl`, the F3 viewer |
| Named areas in the grid layout (item 154) | tui.mbt | Missing | `GridPanel`, `BorderedGrid` |
| Reusable location list, quickfix style (item 155) | vim-quickui | Partly: the search drive and its status bar only | `VirtualListBox<T>`, `VirtualTable<T>`, `TextViewerControl` |
| Cursor save and restore (item 157) | afTerminal | Missing for the renderer; the embedded pane's emulator saves the cursor for child output | `AnsiRenderer`, `IConsoleDriver` |
| Overwrite mode in a text field (item 158) | Harbour-CUI | Missing | `TextBox`, `TypeCommand`, `TextEditorControl` |
| Mouse capture for a drag (item 159) | Harbour-CUI | Partly: no capture; splitter and slider keep their own drag flag | `Control.HandleMouseEventAsync` |
| One action in a menu, a toolbar and a context menu (item 160) | Harbour-CUI | Partly: `ToolbarItem` has no command | `Toolbar`, `ToolbarItem`, `ContextMenuItem` |
| Console code page setting (item 161) | LibCon (AutoHotkey) | Missing | `SystemConsoleDriver`, the Windows input project |
| ASCII fallback for box and symbol glyphs (item 162) | rexxcurses | Missing | `BorderStyle`, `AnsiRenderer` |
| Terminal capability lookup from terminfo (item 163) | TermInfos (Ulm Oberon library) | Missing; the name tests cover the terminals iTerminal meets | `AnsiRenderer`, `TerminalSequences` |
| Manual full-repaint key (item 164) | VISTA | Partly: the renderer repaints after a lend and once a second; no command asks for it | `Desktop`, a command in `iTerminal.Presentation` |

## Suggested order

Ranked for iTerminal across all active items. Items with a higher rank are the ones a user would meet first or that unblock others.

1. Item 142 (crash banner and restore): a terminal left broken by a crash is the most visible failure. The restore path in `iConsoleApplication.RunAsync` and `Desktop.StopAsync` is read; a real crash has not been run.
2. Item 132 (reorderable list): finish `VirtualListBox<T>` and mouse drag; the Ctrl+Up and Ctrl+Down keys wait for the user's confirmation.
3. Item 137 (export of table data): add Markdown to `TableExportFormat` and let a table or list control call the exporter.
4. Item 133 (diff view in `iConsole`): move the diff drawing out of `iTerminal.Presentation.Xaml` and remove the second copy later.
5. Item 155 (location list): one list for search, build and git output, with next and previous jumps. Priority medium.
6. Item 141 (undo in `TextBox`): rename and filter fields.
7. Item 145 (row identity): removes the hand-written restore code in the dialogs that restore a position.
8. Item 144 (editable list): settings pages that list folders, rules or entries would use it.
9. Item 162 (ASCII fallback): medium for a host without a UTF-8 console; confirm the problem on such a console first.
10. Item 146 (alternate screen): a terminal fidelity fix; read the exit path and the lend path first.
11. Item 147 (caption hot keys): small; menu and button titles could take the `&` marker that the context menu already reads.
12. Item 158 (overwrite mode): small; it must leave Insert alone in the file panels.
13. Item 135 (grouped table rows).
14. Item 138 (chart zoom and crosshair).
15. Item 143 (indent and dedent helpers).
16. Item 160 (one action for several menus).
17. Item 159 (mouse capture): only when a new drag control needs a pointer that leaves its bounds.
18. Item 164 (manual repaint): a palette entry first, because the editor takes Ctrl+L.
19. Item 157 (cursor save and restore): low; build it with item 28 (inline output), its first user.
20. Item 161 (console code page): low; check the Windows output on a real console first.
21. Item 134 (node-and-link diagram).
22. Item 149 (colour picker with sliders): waits for true-colour support (items 3 and 34).
23. Item 152 (thumbnail grid).
24. Item 153 (ANSI art viewer): niche; the F3 viewer already opens text.
25. Item 140 (data profile): low, for the CSV viewer.
26. Item 151 (circle, ellipse and triangle primitives): low.
27. Item 150 (colour spaces): low; follows item 149.
28. Item 154 (named grid areas): low; numbered spans cover the current dialogs.
29. Item 163 (terminfo lookup): low; only if a terminal is found whose name tests give the wrong answer.

## Items

### Controls

#### 132. Reorderable list

- Status: Partly. `ListBox<T>` has the `Reorderable` flag (off by default), and Ctrl+Up and Ctrl+Down move the item under the cursor (`iConsole/Controls/ListBox.cs`, `MoveCursorItem`). The order is written into the model through `IListBoxModel<T>.MoveItemPast` (`iConsole/Model/ListBoxModel.cs`), so a refresh keeps it. The playing queue moves its tracks the same way (`MoveInMusicPlaylistCommand`).
- Still missing: the same in `VirtualListBox<T>`, and mouse drag. The two keys need the user's confirmation.
- What it is: move a row up or down with keys or the mouse, and keep the new order in the list's model.
- Seen in: [SageTUI](https://github.com/WillEhrendreich/SageTUI) (`OrderableList`, `OrderableVirtualList`), [fortran-dialog](https://github.com/interkosmos/fortran-dialog) (`buildlist`).
- Fits: `ListBox<T>`, `VirtualListBox<T>`.

#### 133. Reusable diff view

- Status: Partly. `TextDiff` (`iTerminal.Presentation/Services/Compare/TextDiff.cs`), `FileDiffDialog`, `CompareFoldersDialog` and its `DiffListBox` row control, all in `iTerminal.Presentation.Xaml` or `iTerminal.Presentation`, draw the diff. Nothing is in `iConsole`.
- What it is: show two texts side by side or as one list, with changed rows marked, as a control in the library.
- Seen in: [SageTUI](https://github.com/WillEhrendreich/SageTUI) (`DiffView`).
- Search terms over the trees, 2026-12-31: `DiffView`, `ComputeDiff`, `class TextDiff` (the only match is `TextDiff.cs` in `iTerminal.Presentation`, not `iConsole`).
- Fits: `TextViewerControl`, `Table<T>`.

#### 134. Node-and-link diagram

- Status: Missing.
- What it is: boxes joined by lines, grouped, drawn in cells.
- Seen in: [ConsoleMonster](https://github.com/EvotecIT/ConsoleMonster) (diagrams with nodes, links and groups).
- Search terms that found nothing in `iConsole`, `iTerminal.Application`, `iTerminal.Presentation` and `iTerminal.Infrastructure`, 2026-12-31: `Diagram`, `NodeLink`, `GraphNode`, `DrawNode`.
- Fits: `LineCanvas`, `BorderedGrid`, `Shadow`.

#### 135. Grouped table rows

- Status: Missing.
- What it is: a `Table<T>` or `VirtualTable<T>` whose rows sit under group headings that can be folded.
- Seen in: [ConsoleMonster](https://github.com/EvotecIT/ConsoleMonster) (tables with grouping).
- Search terms that found nothing in `iConsole/Controls/`, 2026-12-31: `GroupBy`, `GroupHeader`, `RowGroup`, `Grouping`, `GroupedTable`. `Expander` and `Accordion` fold one control, not the rows of a table.
- Fits: `Table<T>`, `VirtualTable<T>`.

#### 137. Export of table or list data

- Status: Partly. `TableExportFormat` has three values: Csv, Json and Xml (`iTerminal.Application.Formats/Csv/TableExportFormat.cs`), written by `TableExport` and `TableExporter` in the same folder. The format viewer's prompt uses them (`iTerminal.Presentation.Xaml/Dialogs/FormatViewerDialog.cs`). `ScreenRecorder` saves the screen as text, HTML and SVG (item 77 of the older comparison, built).
- Still missing: a Markdown format, and a table or list control that exports its own rows without the viewer.
- What it is: write the rows of a table, list, search result or log to a file as CSV, Markdown or JSON.
- Seen in: [ConsoleMonster](https://github.com/EvotecIT/ConsoleMonster) (views to Markdown, HTML, SVG and text), [termr](https://github.com/menshikovs/termr) (Markdown and JSON snapshots).
- Search terms that found nothing, 2026-12-31: `ToMarkdown`, `ExportMarkdown`, `Markdown.*Export`.
- Fits: `Table<T>`, `ListBox<T>`, `ScreenRecorder`.

#### 138. Chart zoom, pan and crosshair

- Status: Missing.
- What it is: zoom or pan the value range of a chart, and show the point under the pointer.
- Seen in: [ConsoleMonster](https://github.com/EvotecIT/ConsoleMonster) (interactive charts with crosshair, zoom and pan).
- Search terms that found nothing in `iConsole/Controls/Charts/`, 2026-12-31: `Crosshair`, `Zoom`, `Pan`. `Zoom` matches only the panel zoom command in `iTerminal.Presentation`.
- Fits: `ScatterChart`, `ChartCanvas`.

#### 140. Data profile of a table

- Status: Missing.
- What it is: for each column, the type, the count of empty values, the count of distinct values, the minimum and the maximum.
- Seen in: [termr](https://github.com/menshikovs/termr) (data profiles).
- Search terms that found nothing, 2026-12-31: `DataProfile`, `ColumnProfile`, `TableProfile`.
- Fits: `Table<T>` and the CSV viewer.
- Priority: low.

#### 141. Undo and redo in a single-line field

- Status: Partly. `TextEditorControl` has `Undo()` and `Redo()` (`iConsole/Controls/Editors/TextEditorControl.cs`); `TextBox` has none. The mentions in `TextBox.cs` are comments.
- What it is: undo and redo in a single-line field.
- Seen in: [SageTUI](https://github.com/WillEhrendreich/SageTUI) (undo and redo listed as a program add-on; whether it applies to fields is not stated). Also [QB64_GJ_LIB](https://github.com/grymmjack/QB64_GJ_LIB) (`TEXT_INPUT`, with undo and redo).
- Search terms that found nothing in `iConsole/Controls/TextBox*.cs`, 2026-12-31: `UndoStack`, `Undo(`, `Redo(`.
- Fits: `TextBox`.

#### 142. Crash banner and restore after an unhandled exception

- Status: Missing as a banner. A restore after a real crash is not confirmed.
- What is read: `iConsoleApplication.RunAsync` (`iConsole/Application/iConsoleApplication.cs`) stops the host in a `finally` when the run did not reach the orderly stop; `Desktop.StopAsync` runs each job's `OnAfterStop`; the Posix input job turns focus and mouse reporting off and on again on hand-back; `SystemConsoleDriver.OnConsoleReleased` resets the cursor and colours. `EditorBackupStore` (`iConsole/Services/EditorBackupStore.cs`) keeps a copy of unsaved editor text, which is a recovery of text, not a banner.
- What it is: after a crash, put the terminal back and show a banner on the next start that offers the log.
- Seen in: [SageTUI](https://github.com/WillEhrendreich/SageTUI) (a crash-recovery banner and terminal restoration after unhandled exceptions).
- Search terms that found nothing in `iConsole`, `iTerminal.Application`, `iTerminal.Presentation` and `iTerminal.Infrastructure`, 2026-12-31: `CrashBanner`, `UnhandledException`, `CrashReport`, `CrashRecovery`, `RestoreTerminal`.
- Fits: `iConsoleApplication`, `Desktop` shutdown, `ConsoleOwnership`.

#### 144. Editable list

- Status: Missing.
- What it is: a list whose rows can be added, removed and edited in place, each row a control of its own, with an add row at the end.
- Seen in: [Emacs Widget Library](https://www.gnu.org/software/emacs/manual/html_mono/widget.html) (`editable-list`, where each item is itself a widget).
- Search terms that found nothing in `iConsole/` and `iTerminal.Presentation/`, 2026-12-31: `EditableList`, `ListEditor`, `EditList`, `RowEditor`, `AddItem`. The `RemoveItem` match is an override in `ConcurrentObservableCollection<T>`, not a control.
- Notes: some dialogs may build such lists by hand; that was not searched (**unverified**).
- Fits: `ListBox<T>` with `TextBox` rows, or `FormPanel`.

#### 145. Row identity in the virtual controls

- Status: Partly. `ListBox<T>` keeps the selection on the item (`ListBoxModel.SelectedItem`). `VirtualListBox<T>` and `VirtualTable<T>` keep the cursor as a row number (`iConsole/Controls/VirtualRowsControl.cs`), clamped to the new count, so a refresh can move it to another row.
- What it is: a cursor that stays on the same row, found by key, when the rows are replaced, re-sorted or filtered, and a lookup of a row by its key.
- Application code restores a position by hand in several places, by URL, name or path (for example `ContentModelBase.RestoreFocusedEntry` and the `RestoreCursor` of `VirtualMachineManagerDialog`). These paths were read on 2026-12-02 and not re-read on 2026-12-31.
- Seen in: [vui.el](https://github.com/d12frosted/vui.el) (key-based dynamic lists, and queries that find a keyed row).
- Search terms that found nothing in `iConsole/`, 2026-12-31: `PreserveSelection`, `KeepSelection`, `RestoreSelection`, `SelectByKey`, `KeyOf`.
- Fits: `VirtualRowsControl<T>`, `IVirtualDataSource<T>`.

#### 147. Hot-key marker in a caption

- Status: Partly. An `&` before a letter makes that letter the hot key in `ContextMenuItem` only (`iConsole/Controls/ContextMenuItem.cs:69-91`); `&&` is a literal ampersand. `Button`, `CheckBox`, `TextBox`, `Tab`, `ComboBox`, `NumericUpDown` and `MenuItem` take a `HotKeyChar` set in code (`iConsole/Controls/Control.cs:1007`), and their captions are not parsed.
- What it is: the caption marker on those controls and on menu titles.
- Seen in: [simple_tui](https://github.com/simple-eiffel/simple_tui) (`&` markers on menu bar items and drop-down menus).
- Search terms in the caption parse, 2026-12-31: `'&'` matches `ContextMenuItem.cs` and the input-mask code only.
- Notes: a marker on a menu bar title must keep Alt+letter out of the global hot keys (CLAUDE.md); a caption hot key that acts only while its control has focus does not break that rule.
- Fits: `Button`, `MenuItem`, `MenuBar`.
- Priority: small.

#### 149. Colour picker with channel sliders and hex input

- Status: Partly. `ColorPicker` (`iConsole/Controls/ColorPicker.cs`) is a grid of the sixteen console colours (`SwatchWidth`) and nothing else; a continuous picker needs true-colour values first (items 3 and 34 of the older comparison).
- What it is: a picker that sets one colour from red, green and blue, or from hue, saturation and value, with sliders, a hex field and a history of recent colours.
- Seen in: [QB64_GJ_LIB](https://github.com/grymmjack/QB64_GJ_LIB) (`COLOR_PICKER`, and `ADV_COLOR_PICKER` with a hue ring and history).
- Search terms that found nothing, 2026-12-31: `ParseHex`, `HexColor`, `HueRing`, `HueWheel`, `SwatchPicker`.
- Fits: `ColorPicker`, `Slider`.

#### 150. Colour spaces beyond RGB

- Status: Missing. It depends on items 3 and 34 of the older comparison, because the application has no true-colour type.
- What it is: conversion between RGB, HSV, HSL and the perceptual spaces CIELAB and OKLab, with gamut mapping into a palette.
- Seen in: [QB64_GJ_LIB](https://github.com/grymmjack/QB64_GJ_LIB) (`COLOR`: OKLab, OKLCh, CIELAB, XYZ and gamut mapping; `COLOR_PICKER`: HSV, RGB and HSL).
- Search terms that found nothing, 2026-12-31: `ColorSpace`, `Hsl`, `Hsv`, `ToLab`, `OkLab`, `HsvColor`, `HslColor`.
- Fits: `Color` (`iConsole/Display/Color.cs`) and `AnsiRenderer`.
- Priority: low.

#### 151. Circle, ellipse and triangle primitives

- Status: Missing.
- What it is: outlines or filled shapes of circles, ellipses and triangles drawn on the character canvas.
- Seen in: [Red View text UI backend](https://red-lang.org/2024/06/text-ui-view-backend.html) (drawing of triangle, circle and ellipse, block-based).
- Search terms that found nothing in `iConsole/`, 2026-12-31: `DrawCircle`, `DrawEllipse`, `DrawTriangle`, `MidpointCircle`, `FillCircle`. The only `Circle` and `Ellipse` matches are in `PieChart`, which sizes its own circle.
- Fits: `ChartCanvas` and `LineCanvas`.
- Priority: low.

#### 152. Thumbnail grid for file lists

- Status: Missing.
- What it is: the files of a folder shown as a grid of image thumbnails, next to the list and detail views.
- Seen in: [QB64_GJ_LIB](https://github.com/grymmjack/QB64_GJ_LIB) (`FILE_DIALOG`, with list, detail and thumbnail views).
- Search terms that found nothing in `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/`, 2026-12-31: `Thumbnail`. The single-image preview exists and is not a grid.
- Fits: `FilePicker`, `ListBox<T>`, `VirtualListBox<T>`, with the image preview.

#### 153. ANSI art file viewer

- Status: Missing.
- What it is: open `.ans`, `.asc`, `.diz` and `.nfo` files with their code-page glyphs, read the SAUCE record at the end of the file (the metadata block used for ANSI art), and play ANSI animation.
- Seen in: [ANSI-Print-64](https://github.com/a740g/ANSI-Print-64) (loads ANS, ASC, DIZ, NFO and TXT files and plays ANSImation; its README does not name SAUCE).
- Search terms that found nothing, 2026-12-31: `SAUCE`, `AnsiArt`, `CP437`.
- Fits: `TextViewerControl` and the F3 viewer.
- Priority: low to medium.

#### 154. Named areas in the grid layout

- Status: Missing.
- What it is: name the tracks or cells of a `GridPanel` and place children by name.
- Today `GridPanel` places a child by row, column and span numbers.
- Seen in: [tui.mbt](https://github.com/xrr2016/tui.mbt) (a grid with named areas and spanning cells, from its README).
- Search terms that found nothing, 2026-12-31: `GridArea`, `NamedArea`, `DefineArea`, `TemplateArea`.
- Fits: `GridPanel`, `BorderedGrid`.
- Priority: low, because numbered spans cover the current dialogs.

#### 155. Reusable location list (quickfix style)

- Status: Partly. The search drive shows hits in a panel and `SearchResultsIndicator` (`iConsole/Controls/StatusBar/SearchResultsIndicator.cs`) shows the count; no list of hits exists as a reusable control.
- What it is: a list of places, each a file, a line and a text, with next and previous jumps that open the line in a viewer or editor.
- Seen in: [vim-quickui](https://github.com/skywind3000/vim-quickui) (a quickfix preview built on its popups).
- Search terms that found nothing, 2026-12-31: `Quickfix`, `QuickFix`, `LocationList`, `ProblemList`, `DiagnosticList`, `ErrorList`.
- Fits: `VirtualListBox<T>` or `VirtualTable<T>` for the list, `TextViewerControl.ShowLine(line, column)` for the jump. Build, git and search output would share it.
- Priority: medium.

### Input

#### 158. Overwrite mode in a text field

- Status: Missing. A text field inserts at the cursor only.
- What it is: a switch between insert and overwrite in a text field, with the Insert key.
- Seen in: [Harbour-CUI](https://github.com/omm/Harbour-CUI) (HTLineEdit, where Ins toggles insert mode, from its README).
- Search terms that found nothing in `iConsole/` and `iTerminal.Presentation/`, 2026-12-31: `OverwriteMode`, `InsertMode`, `OverType`, `IsInsert`. Insert is paste or copy in `ClipboardKeys.cs`, and the file panel binds Insert to invert the selection, so a switch would have to apply only while a text field has focus.
- Fits: `TextBox`, `TypeCommand` (`iConsole/Commands/TypeCommand.cs`), `TextEditorControl`.
- Priority: low.

#### 159. Mouse capture for a drag

- Status: Partly. `Control.HandleMouseEventAsync` offers an event to each child in turn, so a control with its own drag state (`Splitter` and `Slider`, which keep a `_dragging` flag) still gets moves after the pointer leaves it. No capture exists: a pressed control does not own the pointer until release.
- What it is: a control that receives the moves and the release while the button is held, even outside its bounds.
- Seen in: [Harbour-CUI](https://github.com/omm/Harbour-CUI) (widgets opt in to moves and release while a button is held, even outside their bounds, from its README).
- Search terms that found nothing, 2026-12-31: `MouseCapture`, `CaptureMouse`, `CapturePointer`, `CapturedControl`, `DragCapture`, `BeginDrag`.
- Fits: `Control.HandleMouseEventAsync`, `TerminalInputConsumerJob`.
- Priority: low, because the splitter, the slider and window drag already work.

### Framework

#### 160. One action in a menu, a toolbar and a context menu

- Status: Partly. A menu entry takes an `ICommand` (`MenuItem`), and `ContextMenuItem` runs an `Execute` delegate. `ToolbarItem` carries only a caption, a key hint and an enabled flag, and `Toolbar` reports the chosen index through `ItemInvoked`, so a toolbar cannot share a command with a menu without extra wiring.
- What it is: one action object that the menu bar, a toolbar and a context menu all use.
- Seen in: [Harbour-CUI](https://github.com/omm/Harbour-CUI) (HTAction, one action object used by the menu bar, toolbar and context menu, from its README).
- Search terms that found nothing, 2026-12-31: `IAction`, `ActionItem`, `ToolbarItem.Command`. `AiActionApprovalDialog` is a dialog.
- Fits: `Toolbar`, `ToolbarItem`, `ContextMenuItem`.
- Priority: low.

#### 164. Manual full-repaint key

- Status: Partly. After a lend the console buffer marks every cell unknown and redraws the whole screen (`ConsoleBufferRendererJob.OnConsoleReacquired`), and `ForceRedraw` clears the last frame once a second (`iConsole/Jobs/ConsoleBufferRendererJob.cs`), so stray output is repainted within a second. No key or palette command asks for an immediate full repaint.
- What it is: a key or palette entry that repaints the whole screen at once.
- Seen in: [VISTA](https://pdp-10.trailing-edge.com/decuslib20-04/01/decus/20-0135/vista.man.html) (a form-feed or escape key restores the whole screen; from the manual).
- Search terms that found nothing as a command, 2026-12-31: `RefreshScreen`, `FullRepaint`. Ctrl+L is the editor's show-whitespace key (`TextEditorControl.cs`), so a global key needs a palette entry or another key.
- Fits: `Desktop`, and a command in `iTerminal.Presentation`.
- Priority: low.

### Terminal protocol

#### 146. Alternate screen buffer

- Status: Missing for the application's own screen. The drivers clear the console instead (`SystemConsoleDriver.OnConsoleReleased`, `OnConsoleReacquired` and `Clear()` call `Console.Clear()`). The embedded pane's emulator handles `?1049` for the child shell (`iConsole/Emulation/TerminalEmulator.Sequences.cs:254`), which is not the application's screen.
- What it is: switch to the terminal's alternate screen when the application starts (`CSI ? 1049 h`) and back when it ends, so the shell's own screen returns as it was.
- Seen in: [termax.pony](https://github.com/nogginly/termax.pony) (switches between the normal and alternate screen buffers, per its README).
- Search terms that found nothing for the application, 2026-12-31: `1049h`, `1049l`, `?47h`, `?1047`, `AlternateScreen`, `EnterAlt`. The one `1049` match is the emulator.
- Fits: `SystemConsoleDriver`, `VirtualSequenceConsoleDriver`, `Desktop` start and stop. A switch must also be undone when the terminal is lent with Ctrl+O (`ConsoleOwnership`), or the child shell would run on the alternate screen.
- Priority: a terminal fidelity fix; read the exit path and the lend path before work starts.

#### 157. Cursor save and restore

- Status: Missing for the renderer. The embedded emulator saves the cursor with DECSC for child output (`iConsole/Emulation/TerminalEmulator.Grid.cs`); the application's renderer has no save or restore.
- What it is: save the cursor position with `ESC 7` and restore it with `ESC 8` (DECSC and DECRC), or `CSI s` and `CSI u`.
- Seen in: [afTerminal](https://github.com/Fantom-Factory/afTerminal) (cursor save and restore, from its README).
- Search terms that found nothing for the renderer, 2026-12-31: `SaveCursor`, `RestoreCursor` (the one match is a list-row helper), `DECSC`, `\u001b7`, `\u001b8`. The renderer positions every cell with an absolute `CSI row;col H`, so the sequence is needed only for output that moves the cursor away from the screen. `CSI u` is taken by the Kitty keyboard protocol, so a restore should use `ESC 8`.
- Fits: `AnsiRenderer`, `IConsoleDriver`. Item 28 of the older comparison (inline output) would be its first user.
- Priority: low.

#### 161. Console code page setting

- Status: Missing. The app sets no code page on the console.
- What it is: read and set the input and output code pages of the Windows console.
- Seen in: [LibCon](https://github.com/joedf/LibCon.ahk) (input and output code pages, read and set, per its docs; the docs page shows no release date).
- Search terms that found nothing in `iConsole/`, `iConsole.Inputs.Posix`, `iConsole.Inputs.Windows` and `iTerminal.*`, 2026-12-31: `SetConsoleOutputCP`, `SetConsoleCP`, `GetConsoleOutputCP`, `GetConsoleCP`, `OutputEncoding`, `InputEncoding`. The `OutputEncoding` lines are inside PowerShell scripts run in a child process, and the `CodePage` hits are file readers.
- Notes: whether the Windows output is wrong without it was not run, so it is **unverified**.
- Fits: `SystemConsoleDriver` and the Windows input project.
- Priority: low.

#### 163. Terminal capability lookup from terminfo

- Status: Missing. A terminal's abilities are decided from the `TERM` name: `AnsiRenderer`, `CursorShape`, `SynchronizedOutput`, `TerminalFocusReporting` and `TerminalSequences` each test for `linux` or `dumb` by name, and no capability database is read.
- What it is: read the boolean, numeric and string capabilities of the terminal named by `TERM` from the terminfo database.
- Seen in: [TermInfos](https://www.mathematik.uni-ulm.de/oberon/0.5/lib/man/TermInfos.html) (Ulm Oberon library; reads the capabilities for the `TERM` name; revision 1.7, 2005). The SWI-Prolog `tty_get_capability/3` (termcap, Unix only) does the same job in its own language.
- Search terms that found nothing, 2026-12-31: `terminfo`, `TERMINFO`, `TermInfo`, `infocmp`, `setupterm`, `tigetstr`.
- Fits: `AnsiRenderer`, `TerminalSequences`.
- Priority: low; the name tests cover the terminals iTerminal meets, and a database would not exist on Windows.

### Text

#### 143. Indent and dedent helpers

- Status: Partly. `StringHelper` has `WrapWords`, `Cut` and `Expand`, and `HelpDialog.WrapToWidth` is a second word wrap. The editor indents and outdents the selected lines (`TextEditorControl.Indent(bool outdent)`, `iConsole/Controls/Editors/TextEditorControl.cs:221`). No string-level `Indent(` or `Dedent(` helper exists in `iConsole/Helper/`.
- What it is: indent and dedent helpers for text, so the editor and the help text share one routine.
- Seen in: [mist](https://github.com/thatstoasty/mist) (indent, dedent, wrap and truncate).
- Fits: `StringHelper`; the copy in `HelpDialog` would move there.
- Priority: low.

### Glyphs

#### 162. ASCII fallback for box-drawing and symbol glyphs

- Status: Missing. `BorderStyle` (`iConsole/Display/BorderStyle.cs`) maps each style to Unicode box characters; no set of plain characters (`+`, `-`, `|`) is chosen for a terminal that cannot show Unicode. Other glyphs are drawn without a check: the check mark and submenu arrow of `ContextMenuItem`, and the braille frames of `Spinner`.
- What it is: a plain-character set for box lines and symbols, chosen when the terminal cannot show Unicode.
- Seen in: [rexxcurses](https://rexxcurses.sourceforge.net/doc/index.html) (an alternate character set with a run-time support check, and `#` for a character the terminal cannot show). TermLineGraphics, a module of the Ulm Oberon library for line graphics on ASCII terminals, is named in its index only (**unverified**).
- Search terms that found nothing, 2026-12-31: `AsciiBorder`, `UseAscii`, `AsciiOnly`, `LineDrawing`, `AcsChar`, `BoxDrawing`, `ITERMINAL_ASCII`.
- Fits: `BorderStyle` and a glyph set, with the choice placed beside the existing `TERM` tests in `AnsiRenderer`.
- Priority: medium for a host without a UTF-8 console, low elsewhere. Confirm the problem on such a console before any work.

## Older-comparison items these items cite

These are numbers of the read-only older comparison. Their status is as last recorded in this document, not re-searched on 2026-12-31 unless a term is given.

- Item 3 (colour depth detection, `NO_COLOR`, `COLORTERM`): missing for the application, searched 2026-12-31 (`COLORTERM`, `NO_COLOR`, none). `AnsiSgr` parses `38;5` and `38;2` for the child output in the embedded pane only (`iConsole/Helper/AnsiSgr.cs`).
- Item 34 (256-colour palette): missing for the application; the application's `Color` keeps its sixteen values.
- Item 28 (inline output that redraws its own lines): missing.
- Item 94 (message and wait dialogs): missing.
- Item 104 (inline cell editing in a table): missing.
- Item 124 (property grid): missing.
- Item 2 (bracketed paste, `2004h`): missing, searched 2026-12-31 (`2004h`, `BracketedPaste`, none).
- Item 6 (Kitty keyboard with key release): partly; the application pushes flag 1 only.
- Item 36 (braille and block canvas): partly; `SchematicWorldMap` draws Braille dots for one control.

## Libraries surveyed

The libraries whose features are the basis of an active item. The "Items" column lists the item numbers that cite each library. Dates are as checked on the dates shown; no library was re-read on 2026-12-31.

| Library | Language | Licence | Date checked | Release (as found) | Items | Links |
| --- | --- | --- | --- | --- | --- | --- |
| SageTUI | F# | Not stated | 2026-11-20 | 0.9.10, 5 August 2026 (NuGet page) | 132, 133, 141, 142 | [GitHub](https://github.com/WillEhrendreich/SageTUI), [NuGet](https://www.nuget.org/packages/SageTUI) |
| fortran-dialog | Fortran | Not stated | 2026-11-20 | No release; work in progress | 132 | [GitHub](https://github.com/interkosmos/fortran-dialog) |
| ConsoleMonster | PowerShell (and .NET) | Not stated | 2026-11-20 | 2.3.0 on the site; NuGet lists 3.0.0 as newer | 134, 135, 137, 138 | [site](https://consolemonster.dev/), [GitHub](https://github.com/EvotecIT/ConsoleMonster) |
| termr | R | Not stated | 2026-11-20 | Not confirmed (**unverified** release) | 137, 140 | [README](https://rdrr.io/cran/termr/f/README.md), [repository](https://github.com/menshikovs/termr) |
| mist | Mojo | Not stated | 2026-11-20 | No release on the page | 143 | [GitHub](https://github.com/thatstoasty/mist) |
| QB64_GJ_LIB | QB64-PE (BASIC) | MIT | 2026-11-20 | No GitHub release; last pushed 19 November 2026 | 141, 149, 150, 152 | [GitHub](https://github.com/grymmjack/QB64_GJ_LIB) |
| ANSI-Print-64 | QB64-PE (BASIC) | MIT | 2026-11-20 | No GitHub release; last pushed 27 July 2026 | 153 | [GitHub](https://github.com/a740g/ANSI-Print-64) |
| Red View text UI backend | Red | BSL-1.0 | 2026-11-20 | Red v0.6.6, 19 March 2025 | 151 | [blog](https://red-lang.org/2024/06/text-ui-view-backend.html), [GitHub](https://github.com/red/red) |
| vui.el | Emacs Lisp | GPL-3.0 | 2026-11-20 | v1.4.0, 18 August 2026 | 145 | [GitHub](https://github.com/d12frosted/vui.el) |
| Emacs Widget Library | Emacs Lisp | Built into GNU Emacs | 2026-11-20 | Ships with Emacs | 144 | [manual](https://www.gnu.org/software/emacs/manual/html_mono/widget.html) |
| termax.pony | Pony | BSD-2-Clause | 2026-11-20 | 0.2.2, 13 July 2022; not ready for production | 146 | [GitHub](https://github.com/nogginly/termax.pony) |
| simple_tui | Eiffel | MIT per the README badge | 2026-11-20 | No release; last commit 8 November 2026 | 147 | [GitHub](https://github.com/simple-eiffel/simple_tui) |
| tui.mbt (fork of mizchi/tui) | MoonBit | None shown | 2026-11-21 | Tag v0.5.0, dated 4 February 2026 | 154 | [GitHub](https://github.com/xrr2016/tui.mbt) |
| vim-quickui | Vim script | MIT | 2026-11-21 | 1.5.6, released 3 May 2026 | 155 | [GitHub](https://github.com/skywind3000/vim-quickui), [manual](https://raw.githubusercontent.com/skywind3000/vim-quickui/master/MANUAL.md) |
| afTerminal (ANSI Terminal) | Fantom | ISC (README badge) | 2026-11-22 | 0.9.0; no tag; last commit 13 November 2017; unmaintained | 157 | [GitHub](https://github.com/Fantom-Factory/afTerminal), [API docs](https://eggbox.fantomfactory.org/pods/afTerminal/doc) |
| Harbour-CUI (omm fork of digikv/Harbour-CUI) | Harbour | MIT | 2026-11-24 | No release; last push 19 November 2026 | 158, 159, 160 | [GitHub](https://github.com/omm/Harbour-CUI) |
| LibCon (AutoHotkey) | AutoHotkey | Not checked | 2026-11-26 | No release or date on the docs page | 161 | [GitHub](https://github.com/joedf/LibCon.ahk), [docs](https://github.com/joedf/LibCon.ahk/blob/4d582be23abe4e11298e5035ee0ff603553a35a1/LibCon_docs.md) |
| rexxcurses | Rexx | Not stated | 2026-11-28 | 2.0, 3 February 2015; no widgets | 162 | [docs](https://rexxcurses.sourceforge.net/doc/index.html), [project](https://rexxcurses.sourceforge.net/) |
| TermInfos (Ulm Oberon library) | Oberon | Not stated | 2026-11-28 | Revision 1.7, 9 February 2005; no widgets | 163 | [docs](https://www.mathematik.uni-ulm.de/oberon/0.5/lib/man/TermInfos.html) |
| VISTA | Simula (DECsystem-10) | Not stated | 2026-12-02 | Manual dated March 1976, last update 23 November 1977 | 164 | [manual](https://pdp-10.trailing-edge.com/decuslib20-04/01/decus/20-0135/vista.man.html) |

Libraries cited in the older text that have no active item are not listed (for example `purescript-blessed`, `tui.el` and `Mire`).

## Considered and skipped

Libraries and language searches that were read or searched and did not add an item. Reasons are given by group.

- **Abandoned, or not maintained.** PoshTui (PowerShell, alpha, last release July 2025), lister and basil (Bash), jermbox and jtermbox (Janet, archived or no widgets), roc-tui (Roc, archived March 2025), OCCurses (last push 2011), tui.el (Emacs Lisp, last push 2024), cobcurses (COBOL, last push 2017), libvt (FreeBASIC; its pages returned 404), fbUI (archived 2016), libtui (Harbour, last push 2020), the very uncool console widget library (C++, revision of 2008). afTerminal (Fantom, last commit 2017) is kept only as the source of item 157.
- **Not a widget library.** lean-tui and Leansi (output only), the ncurses bindings for Idris and Chicken, Harbour's terminal drivers, and the Elvish and Lua shells. Also GUI-only systems: Micro Focus Panels (vendor pages returned 403), Liberty BASIC, GNU Smalltalk BLOX, Squeak MVC and Morphic, Factor UI, Wolfram GUIKit and Octave.
- **Languages covered by earlier rounds or the older comparison.** Ruby (tuile, tui_tui, ratatui_ruby, RubyTUI), Python, Rust, Go, C++, C, JavaScript and TypeScript, Java, Kotlin, Scala, Swift, Dart, Haskell, OCaml, Elixir, Gleam, Erlang, Zig, Nim, PHP, Julia, Perl, Raku, Common Lisp, Pascal and Delphi, Ada, Haxe, D, V, Lua, Racket, Odin, Clojure, Crystal, Elm, Tcl, Pharo, Vala, F#, PowerShell, R, Scheme, Mojo, Fortran, Bash, Pony, Roc, Objective-C, Emacs Lisp, Gren, PureScript, Eiffel, Vim script, MoonBit, Fantom, Yabasic, Harbour, Red, QB64-PE, Rexx, Ring, Oberon, AutoHotkey, COBOL, Prolog, Lean 4, LFE, Simula, Pike, Mercury, Euphoria, Octave, Hy, NASM, Janet, Gambas, FreeBASIC, PureBasic, Xojo, Visual Basic .NET and Nushell (Rust).
- **Searched in 2026-12-31 with no maintained terminal widget library found.** Picat, Visual Prolog (the results are GUI or Windows menus), Lily, Pliant, ISLISP, Gforth (the results were Go and Dart), AWK (ncurses results only), RPG on IBM i (the User Interface Manager and 5250 display files; not a text library), and Scilab.
- **Open lead, not read.** Tapestry (Codeberg, a TUI library for Ditty Lisp, with ANSI escapes, text layout and Elm-style components; the latest commits are July 2026). Ditty Lisp is not in the covered list, so it is a candidate for a later run. The fetch failed twice on 2026-12-31 (no response), so its widget set and licence are unverified and no item is drawn from it.

## Items checked against the older comparison's "already covered" list

Built features that earlier rounds listed as covered are no longer kept here. Examples of the groups: layouts (`StackPanel`, `GridPanel`, `DockPanel`, `SizeRule`), borders (`BorderStyle`, `BoxPanel`, `Shadow`), the command palette, tabs, toasts, tooltips, context menus, prompts, `Wizard`, `FormPanel`, `PasswordBox` (item 130), `LogView` with follow and find (item 136), `MetricTile` (item 139), `Control.FindControl<T>` (item 148), `Control.Tag` (item 156), `Spinner.Style` (item 71), OSC 9;4 progress (item 129), the window title (`TerminalTitleService`), focus reporting (`TerminalFocusReporting`), cursor shape and pointer shape (`CursorShape`, `PointerShapeService`), wide characters (`TextWidth`, partly), and Sixel images. These are in `ui-framework.md` and the older comparison.

### Surveys after the consolidation

#### Survey 16: Ditty Lisp (Tapestry), Modula-2 (Ulm library) and S-Lang

The libraries are Tapestry (Ditty Lisp), the `Windows` module of the Ulm Modula-2 library and S-Lang, checked on 2027-01-01. Basis: docs and README, not run-time behaviour. "Not found" means a grep of `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/` (`*.cs`, case-insensitive) on branch `feature/sun-quake-swiss-air-widgets` at commit `56c1c4fc`. This survey found **no new item**. Only two libraries with a widget or window layer were usable, not the six to ten the brief asks for: the searches of the other languages found no terminal widget library (see "Considered and skipped"). The consolidation of this document dropped the list of languages that the earlier surveys covered. The text before it (commit `5bd37fcc^`, `Documentation/research/console-features-overview.md`) still has that list, and a later run should read it there.

| Library | Language | Repository | Docs link | Version and release date | Features (source) |
| --- | --- | --- | --- | --- | --- |
| Tapestry | Ditty Lisp (Common Lisp code) | https://codeberg.org/thomasc/tapestry | https://codeberg.org/thomasc/tapestry | No tag; last commit 30 November 2026; needs Ditty 0.9.0.14 or newer; MIT | Progress bars, tables, menus and badges; box drawing and text layout; an Elm-style runtime; text input helpers; mouse, focus, paste and clipboard input; the kitty keyboard protocol; synchronised output; sixel, kitty and iTerm2 graphics overlays (README, fetched 2027-01-01) |
| Ulm Modula-2 library, `Windows` module | Modula-2 | None found; the Ulm site is the source | https://www.mathematik.uni-ulm.de/modula/man/man3/Windows.html | Page revision 1.4, 10 December 2003; no later release found; old and not maintained | Windows on a terminal device; sub-windows placed relative to a parent window; scrolling; display modes (the example is reverse video); reads with no delay and function-key helpers; optimised flush; suspend and restore of a device for shell escapes; terminfo; a coroutine manager for several terminals (module page, fetched 2027-01-01) |
| S-Lang | S-Lang (C library and language) | Not read | https://www.jedsoft.org/slang/ | 2.3.3; the release date is not on the page | Display management, keyboard input and keymaps; no widgets, colour depth or mouse are described (page, fetched 2027-01-01). Skipped, see below |

**No new items.** Every feature of Tapestry and the Ulm module is built, is already an item, or does not apply to a console UI library. Each is listed below with its item number.

#### Candidates already covered

- Elm-style runtime (Tapestry, `app.lisp`): item 27, still missing.
- Sixel, kitty and iTerm2 graphics overlays (Tapestry): item 7, partly built.
- Paste and clipboard input (Tapestry): item 2, still missing; the OSC 52 clipboard is built (`ui-framework.md`).
- Kitty keyboard protocol (Tapestry): item 6, built for the first flag.
- Synchronised output (Tapestry): item 4, built.
- Focus reporting (Tapestry): item 5, built.
- Progress bars, tables and menus (Tapestry): built (`ProgressGroup`, `Table`, `MenuBar`); item 29 is partly built.
- Badges (Tapestry): built (`Badge`, `iConsole/Controls/Badge.cs`); `Chips` and `Breadcrumb` are built too.
- Box drawing and text layout (Tapestry): built (`BoxPanel`, items 11 and 41; `StringHelper.WrapWords`).
- Suspend and restore of a device for a shell (Ulm): built, the lending of the terminal (Ctrl+O, `ConsoleOwnership`).
- Terminfo lookup (Ulm): item 163.
- Scrolling window (Ulm): built (`ScrollView`, item 24).
- Display modes (Ulm): built (`Conxel` attributes, bold, reverse and the rest).
- Function-key helpers (Ulm): built (`KeyEvent`, `ConsoleKey`).
- Several terminals served from one process (Ulm): item 40 covers a remote driver; the desktop application has one terminal, so this is not a gap.
- Keymaps (S-Lang): item 25, partly built (see the status below).

#### Considered and skipped

- **Tapestry and the Ulm module:** read; no new item (above).
- **S-Lang:** read; a display and keyboard library whose page names no widgets, colour depth or mouse support. Not itemised.
- **retroForth (Forth):** the manual page failed to load twice (TLS alert). Search found only the word lists and the RETRO Book in `https://brew.bsd.cafe/crc/retroforth`. A lead for a later run; no widget library is known.
- **Input pushback and read-back in the Ulm module:** input pushback (`WindowUnget`) and reading a character back from a position (`DeviceChar`). Not added: the key router already offers a declined key to every control, and tests read the screen buffer.
- **Groovy:** no Groovy library in the results; Lanterna is a Java library, and Java is covered.
- **Searched, no terminal widget library found** (the results were other languages, GUI toolkits, or bindings to covered libraries): Standard ML, Wren, Hare, Ballerina, Dylan, Carbon, Fennel, Clean, C3, Arturo, Squirrel, Boo, Carp, Unicon, Chapel and Modula-3.
- **Jai:** `serial-jai`, a termios binding only.
- **Io:** the `curses` repository under `iolanguage`, last pushed in 2018; not maintained.
- **Chapel:** `TerminalColors`, which styles text (colour and attributes) and has no widgets or input.
- **Seed7:** a console type only, without a widget library.
- **ReScript:** bindings to OpenTUI and Ink, both covered.
- **Rebol:** Red's text backend, which is covered by the earlier Red entry.

#### Suggested order

No new items, so there is no order for this survey.

#### Status after the pull of 2027-01-01

- **Item 25 (pluggable key bindings, older comparison): now partly built.** `KeyMap` (`iConsole/Commands/KeyMap.cs`) and `KeyMapFile` (`iTerminal.Application/Services/KeyBindings/KeyMapFile.cs`) read `keymap.json` and give a command a key by its type name, or none; a key that the rules refuse, or one already given to an earlier binding, is skipped and reported. Not checked: whether the help screen is generated from the map. Search terms: `keymap.json`, `KeyMap`, `KeyMapFile`.
- **Item 7 (inline images, older comparison): partly built.** Sixel is built (`iConsole/Graphics/SixelEncoder.cs`, `SixelOverlay.cs`, `TerminalGraphics.cs`). Kitty graphics and iTerm2 inline images are missing. Search terms that found nothing: `kitty` (the graphics use), `iterm`, `1337`, `File=inline`, and the APC start of a kitty graphics command. The one `iterm` match is a sixel check for the iTerm.app program (`TerminalGraphics.cs`, line 169).
- **Item 2 (bracketed paste): still missing.** Search terms that found nothing: `2004h`, `BracketedPaste`, `PasteEvent`. `PasteHelper.IsPasteKey` (`iTerminal.Presentation/Helper/PasteHelper.cs`) tests the Ctrl+V key, not pasted text.
- **Item 146 (alternate screen buffer): still missing** for the application. `1049` appears only in the embedded emulator (`iConsole/Emulation/TerminalEmulator.Sequences.cs`).
- **Item 27 (declarative or reactive UI): still missing.** Search terms `Elm` and `ModelUpdateView` found nothing relevant (the `Elm` hits are substrings such as `LevelMIndicator`).

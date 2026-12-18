# XAML application: parity with the original

The XAML application (`iTerminal`, `iTerminal.Presentation.Xaml`) is to match the original's window frames, hot keys and
layout, rewritten in XAML. This list records what is known to differ. An area is done when its screens have been compared side
by side with the original.

The original application was removed from the tree; it is in git history at commit `f5e810fe`.

## Done

- Global hot keys.
- Menu bar: the File, Edit, Navigate, Tools, Development and Help menus with the original's entries, order and key labels.
- Find Files: the *Larger MB* and *Older days* fields.
- Panels: the frame with the centred path, the name, size, date and time columns, the scrollbar, the entry and mark counts in
  the bottom frame, the line about the row under the cursor, and marked rows in yellow.
- Menu bar indicators: clock, connection, audio, battery, tasks, quotes, weather and keyboard layout, placed by the original's rules.
- AI bar: one line saying why while no model answers, otherwise the framed box; Tab reaches it after the right panel.
- Bottom line: the clickable function-key bar with its Shift, Ctrl and Alt layers, fitted on narrow screens as the original's,
  and the area name and key hints while the AI bar, the command log or the shell has the focus.
- Brief listing (Alt+Shift+F11).
- File context menu (Menu key, right click, Edit menu).
- Bottom bars: Ctrl+B cycle, the Ctrl+Shift+F switch menu, the shell at two fifths of the screen.
- Command log: the bottom command line and the full screen (Ctrl+Shift+O), with Tab completion and Alt+P/Alt+N history.
- F1 help: the original's help dialog, listing the commands of the current context. Ported to XAML (`HelpDialog`, `HelpModel`): same
  box, footer and scrolling as the original; the command rows differ because the two apps have different commands.
- File context menu (Menu key, Shift+F10, right click) and the bottom-bar switch menu: ported to a XAML pop-up (`ContextMenuPopUp`,
  `ContextMenuModel`). Row layout, shortcuts, highlight, keys and placement match the original. Submenus and `&` hot keys are not
  ported; neither menu uses them.
- Date pop-up (Shift+Alt+F1) and the `[Calendar]` key-bar button: a non-modal XAML pop-up (`DateTimePopUp`), with a `[X]` close button.
  Not yet drag-movable (Ctrl+F7, Ctrl+F8).
- Folder selector (Ctrl+F1): the original's frame, boxed page strip, footer on the border and favourites buttons (`FolderSelectorDialog`).
- Splash screen at start-up (`SplashDialog`): the same box cell for cell. It closes from the screen's idle pass, not a timer thread.
- Screen saver (`ScreenSaverOverlay` and the Starfield, Matrix rain and Clock effects in `iTerminal.Presentation.Xaml/ScreenSavers`):
  the same kinds, idle minutes and dismissal as the original. Compared in dumps of both apps: the same colours and glyph sets, the same
  clock box and date line, the panels covered and restored. The frames are random, so they are compared by structure, not cell by cell.
- Overwrite question during copy and move (`ConflictPromptDialog`, `XamlConflictPromptService`): the original's 74×12 box and keys
  (Ctrl+O, Ctrl+S, Ctrl+R, Ctrl+N, Ctrl+L, Ctrl+C, Space for the tick, Esc).
- Editor replace (Ctrl+R in the editor): `ReplaceTextDialog`, with the original's rows and buttons.
- Viewer go to offset (F5): `GoToOffsetDialog`. In the viewer's hex dump F5 goes to the exact byte; in the text it goes to the line
  the offset falls in.
- Hex view of the editor and the viewer (F4, `HexDumpView`): the same rows, cursor and footer as the original, and the editor's bytes are
  typed over and saved (a file the text editor does not take opens as its bytes). The editor backs up unsaved text while it changes
  (`EditorBackupStore`, shared with the original) and removes the backup on save or close.
- The user's `keymap.json` now reaches the XAML commands: the XAML assembly is one the key map scans (`XamlCommandAssembly`),
  and dispatch reads `ActiveKey`. Checked in the running XAML app: a remapped command answers to its new key and not its old one. The
  panel's own key loop used to read the default key, which is fixed.

### Dialogs

Compared side by side and matching: copy, move, rename, delete (with *Verify after copy*, which was missing), new folder,
new file, create link, sort, compress (the XAML one had no source line, password, encryption, level slider or replace options), properties (the XAML one could not change anything), theme,
language, task manager, screen manager, calculator, find files, command palette (layout and command names), settings (nine pages), about, remote connections, environment variables, contacts, workspaces, voice recorder, scanner, mail, permissions, start-up warnings, mark by pattern, software updates, user menu, extract, multi-rename, network tools, unit converter, plugin manager, Bluetooth devices, users and groups, to-do list, calendar, checksums.

Brought in line in the parity sweep (box rows compared against regenerated original dumps; the figures and the remaining differences are in `dialog-parity.md`):
virtual machines, disk manager, network browser, system info, torrents, benchmark, passwords, system settings, print, network manager,
processes, compare folders, duplicates, package manager, document manager, AI manager, delete, rename, create link, edit link, secure wipe,
open with, file encryption, git sync, compress, mount image, properties, signature, editor, file diff, manifest, git client, disk usage,
browser, terminal, and checksums. Most of the remaining differences there are seeded data (drive contents, file names, timestamps), not layout.

- Drive-folder copies: decided by the user to add the listing call. A folder on a drive is now copied through `IFolderListingFileSystem`, and a drive that cannot list its folders still skips them.
- Copy and move ask about each existing target, and show the progress window, for local folders and for drives. A folder on a drive is copied through its listing; a drive that cannot list its folders still skips them, and a drive file is read whole into memory.
- The command palette lists 155 commands in the XAML and 116 in the original (145 in one later run). Decided by the user: the XAML superset is kept.

## Open: main screen

- Panels: a folder under the cursor shows its file count ("Files: N", counted in the background), and a disguised file shows the
  warning in place of its name, as the original's info line does. Both are checked by one end-to-end test; the warning is cut to the
  panel's width as the original's is.
- A message line and a command line appear above the key bar while there is something on them; the original has neither there.
- Every XAML command in the Commands folder has its own description for F1 help and the palette. The widgets' and the dialogs' own commands are not checked yet.

## Open: dialogs

Not matching yet: the Watch dialog (see below), and the layout gaps listed in `dialog-parity.md`.

- The Watch dialog matches the original on all four tabs (World clock, Alarm, Stopwatch, Timers) inside the dialog frame at 140×40,
  compared through Tools > Office > Watch; the original has no key for it. The bottom-hint overflow was not reproduced at that size.
  The XAML's Ctrl+Shift+T is its own binding.
- The layout gaps still open are listed in `dialog-parity.md` (for example the Signature status row, the Editor key hints row, the
  Secure wipe method (a dropdown, not the original's keys), and the System settings pointer marker). The wipe's byte count is now measured on a worker, not the key handler.
- Dialog labels of the other XAML dialogs are English only.

## Open: keys and commands

- Date pop-up (Shift+Alt+F1): ported as a pop-up (see Done), and the `[Calendar]` key-bar button opens it. Still open: moving and
  resizing it with Ctrl+F7 and Ctrl+F8.
- The XAML command palette still lists a few commands the original's does not (tools such as Stopwatch and Timers, Permissions, Runtime dependencies).

## Found in the original

- Remote connections (Alt+F2): on the virtual terminal the original's edit form draws no fields, only its heading and status. The XAML form shows them. Check in a real terminal.

## How self-drawn dialogs are ported

Where the original dialog paints itself cell by cell, its state, drawing and key code move into the XAML project, and the `.xaml`
page declares only the `DrawingSurface` it paints on (environment variables, contacts, benchmark, workspaces, voice recorder, scanner,
mail, permissions, start-up warnings). The screens match exactly, but these pages are not laid out in markup; doing that is still open
if wanted.

## Open: found while comparing

- The original to-do dialog never shows its empty-list text or column titles while there are no tasks (the dialog paints over the table). The XAML dialog does the same.

- XAML dialogs that have not been ported (the disk manager, for one) give the key bar no hints of their own.
- Tools has separate Stopwatch, Timers, Alarms and World clock dialogs that the original does not: there the one Watch dialog
  holds all four as tabs. They are kept until someone decides to drop them.

- The folder selector (Ctrl+F1) has the original's frame, boxed strip, footer and favourites buttons. Still open: the Path page's
  suggestion list is not in a box (the markup has no bordered list control), the Drives, Recent, Places and SMB pages show different rows
  and buttons from the original's, the FTP/SFTP page's "New server…" button is missing, and the SSH and Path boxes have no placeholder
  text. The favourites keys are Ins and Del.

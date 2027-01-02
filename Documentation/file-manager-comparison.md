# File manager comparison and feature gaps

A UI/UX review of iTerminal against the file managers a user might compare it with, and a
list of the features those managers have that iTerminal does not yet have. It extends
[mc-parity.md](mc-parity.md), which gives the prioritized gap list; this document goes wider
(GUI shells, more TUI managers, and interaction design) and records what each feature costs in
keystrokes, discoverability and terminal constraints.

**Managers compared.** Terminal: Midnight Commander (mc), Total Commander (TC), Far Manager
(Far), Double Commander (DC), Free Commander (FC), Ranger, Yazi. Desktop: Directory Opus (Opus),
Windows Explorer, Finder, Nautilus and Dolphin (combined as "GNOME/KDE").

**How it was checked.** iTerminal's column was checked on 2026-12-31 against the source on
`main` (61bf425c: types, commands, dialogs, settings, services of the XAML application), not by
running the app. A cell marked `P` (partial) means the feature exists in a reduced form. The
Finder column was checked against Apple's documentation (listed in
[mc-parity.md, Sources](mc-parity.md#sources)); where a page does not state a point outright
it rests on general knowledge. The other columns come from general knowledge of each product,
are approximate and are not verified against current releases. Feature numbers in section 4 are
stable (other documents cite them); the highest number used is 37.

Legend: `Y` present, `P` partial, `-` absent, `n/a` not applicable to a terminal, `?` not
verified.

## 1. What the comparison shows

- **iTerminal is strong where most managers are weak:** remote and virtual drives (SSH, SMB,
  FTP/FTPS, WebDAV, MTP, cloud, Docker, git revisions, archives, recycle bin and freedesktop
  Trash), integrity (checksums with automatic verification, signing, a duplicate finder),
  folder comparison with plan-then-confirm sync, and built-in document, media and developer
  tools that other managers do not ship.
- **Most of the classic dual-pane workflow is in place:** function-key bar, marks by pattern,
  Brief and Long listings, a multi-rename dialog with a live preview, a conflict prompt with
  apply-to-all, verify-after-copy, a plug-in loader for viewers and editors, a quick view
  (Ctrl+F3), a `keymap.json` key map and a command palette.
- **The biggest gaps are layout, customisation and transfer handling.** iTerminal has one panel
  layout, one model per panel, no tabs, no keymap presets and no scripting API; file transfers
  have no queue, no free-space check and almost no undo.
- **Some everyday panel behaviour is missing:** no type-to-search, no cursor on the folder just
  left after going up, and local panels do not notice changes made by other programs.
- **On macOS, Finder has things iTerminal does not reach:** Put Back from the Trash, Finder
  tags, Quick Look, AirDrop, iCloud Drive download state and column view (section 2.10).
- **Several GUI-shell conveniences are absent for structural reasons,** not oversight: drag and
  drop between windows, shell context-menu verbs, thumbnails in the panel, and graphical quick
  look. The terminal offers only partial substitutes (Sixel images in the viewer, the Preview
  drive, mouse selection). These are design decisions to revisit, not bugs.

## 2. Feature matrix

### 2.1 Panels and layout

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Dual pane | Y | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Single pane / tree-only view | P (one panel per side, can be a Preview) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Tabs per panel | - | - | Y | - | Y | Y | Y | Y | Y | Y | Y (Ranger) |
| Horizontal split (panels stacked) | - | Y | Y | Y | Y | Y | - | - | - | - | - |
| Adjustable panel width ratio | - | Y | Y | Y | Y | Y | Y | - | - | Y | Y |
| Hide one panel | Y (Ctrl+Shift+Z zooms one panel) | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Brief (multi-column names) | Y (Alt+Shift+F11) | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Long (attributes column) | Y (palette) | Y | Y | Y | Y | Y | Y | Y | P (no permissions column) | Y | Y |
| Full detail (size, date, attributes) | Y | Y | Y | Y | Y | Y | Y | Y | P (no attributes column) | Y | Y |
| Info panel (other panel's entry details) | Y (palette) | Y | Y | Y | Y | Y | Y | - | Y | - | - |
| Tree panel (folder tree as a panel) | P (in folder selector only) | Y | Y | Y | Y | Y | Y | Y | P (expandable list view) | Y | Y |
| Thumbnails in panel | - | - | Y | - | Y | Y | Y | Y | Y | Y | Y (Yazi) |
| Quick view of the cursor file in the other panel | Y (Ctrl+F3; info listing too) | Y | Y | Y | Y | Y | Y | - | Y (Space) | Y | Y |
| Custom columns (extension, tags, hash, EXIF, owner) | - | P | Y | Y | Y | Y | Y | Y | P (built-in set) | Y | - |
| Sort by any column, reversed | Y (sort modes, Panels page) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Group by folder, date or type | - | - | P | - | P | Y | - | Y | Y | Y | - |
| Synchronised (mirror) browsing | - | - | Y | - | Y | Y | - | - | - | - | - |
| Breadcrumb path bar, editable | P (path in the title, editable via the folder selector) | - | Y | - | Y | Y | Y | Y | P (path bar; editing through Go to Folder) | Y | - |
| Per-panel back / forward history | P (folder history in the folder selector) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |

### 2.2 Navigation and bookmarks

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Favourites / hotlist | Y (folder selector) | Y | Y | Y | Y | Y | Y | Y (Quick access) | Y | Y | Y (marks) |
| Jump-to-bookmark by one key | - | - | Y | Y | Y | Y | - | - | - | - | Y (`'x`) |
| Named aliases (`@home`, `docs:`) | - | - | P | P | P | Y | - | - | - | - | - |
| Recent folders list | Y (folder history) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Type-to-search / quick filter | - (typing goes to the command line) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Command-line path completion | Y | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Quick cd path box on a chord | P (Go > Location, no key) | Y | Y | Y | Y | Y | - | - | Y (Go to Folder) | - | Y |
| Go to parent with cursor kept on the child | - | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Address bar that also accepts URLs | Y (remote URL schemes) | - | Y | - | Y | Y | Y | Y | P (Connect to Server) | Y | - |

### 2.3 Selection and batch work

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Marks, invert, mark by pattern | Y | Y | Y | Y | Y | Y | Y | P | P | P | Y |
| Mark by attribute / size / date | P (find large or old) | - | Y | Y | Y | Y | Y | - | - | - | - |
| Multi-rename with tokens | P (`[N]`, `[N:n]`, `[C]`, `[E]`, plain Find/Replace) | - | Y | Y | Y | Y | Y | P | - | Y | - |
| Multi-rename with regex, case change, date and EXIF tokens | - | - | Y | Y | Y | Y | Y | - | P (date only) | - | - |
| Multi-rename undo | - | - | Y | - | Y | Y | Y | - | Y | - | - |
| Batch attribute / timestamp change | P (properties, one entry or marks) | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Create many files from a template | - | - | - | - | - | Y | - | - | - | - | - |

### 2.4 File operations and safety

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Copy / move / delete with confirmation | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Recycle bin / Trash with restore | Y (on macOS: to the Trash only, no restore) | P (Trash) | Y | P | Y | Y | Y | Y | Y | Y | Y |
| Secure wipe | Y | - | Y | - | Y | Y | - | - | - | - | - |
| Per-file conflict prompt (overwrite, skip, rename, keep newer, keep larger) | Y | Y | Y | Y | Y | Y | Y | Y | P (keep both, stop, replace) | Y | - |
| Apply a conflict choice to all | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y | - |
| Verify after copy (hash compare) | Y (local and drive copies, paste) | - | Y | - | Y | Y | - | - | - | - | - |
| Resume interrupted copy | - | - | Y | - | P | Y | - | - | ? | - | - |
| Bandwidth limit for transfers | - | - | Y | - | P | Y | - | - | - | - | - |
| Background queue, pause, reorder | Y (F5, F6, paste in one lane; Task Manager) | P | Y | P | Y | Y | - | - | - | - | - |
| Free-space check before copy | Y (local targets) | - | Y | - | Y | Y | Y | Y | Y | Y | - |
| Undo of rename and of dialog moves | P (last single rename only, Ctrl+Z) | - | - | - | - | Y | - | - | Y | - | - |
| Undo of copy and delete | - | - | - | - | - | Y | - | - | Y | - | - |
| Symbolic and hard link creation | Y | Y | Y | Y | Y | Y | Y | Y | P (aliases only) | Y | Y |
| NTFS junction creation | - | n/a | P | P | P | Y | P | P | n/a | n/a | n/a |
| NTFS alternate data streams | Y (Streams dialog) | n/a | P | P | P | Y | P | - | n/a | n/a | n/a |
| Hard-link count column | - | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Owner and ACL editing | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y | - |
| Split and join files | - | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Checksums with `.sha256` / `SHA256SUMS` verification | Y | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Signing (gpg, Authenticode, key file) | Y | - | - | - | - | - | - | - | - | - | - |
| Duplicate finder | Y | - | Y | Y | Y | Y | Y | - | - | - | - |
| Disk usage | Y | Y | Y | Y | Y | Y | Y | Y | P (sizes in Get Info and list view) | Y | - |
| File associations / open with | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |

### 2.5 Comparing and syncing

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Folder compare, marks the differences | Y | - | Y | Y | Y | Y | Y | - | - | - | - |
| One-way and two-way sync with plan | Y | - | Y | Y | Y | Y | Y | - | - | - | - |
| Text diff | Y | P (external) | Y | Y | Y | Y | Y | - | - | - | - |
| Binary diff | Y | - | Y | Y | Y | Y | - | - | - | - | - |
| Three-way merge | - | - | - | - | - | - | - | - | - | - | - |

### 2.6 Search

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Name search (wildcards) | Y | Y | Y | Y | Y | Y | Y | Y | P (no wildcards) | Y | Y |
| Content search | Y | P | Y | Y | Y | Y | Y | P | Y | Y | Y (fzf) |
| Regex in name and content | Y | - | Y | Y | Y | Y | Y | - | - | - | - |
| Index-backed instant search | P (document index only; Find walks the disk) | - | P | - | - | P | P | Y | Y | Y | - |
| Results as a panel (virtual folder) | P (kept until the application closes) | - | Y | Y | Y | Y | Y | P | Y | Y | - |
| Saved searches / Smart Folders | Y | - | Y | - | Y | Y | Y | Y | Y | - | - |
| Search inside archives | Y | P | Y | Y | Y | Y | Y | - | - | - | - |

### 2.7 Archives and remote locations

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Archives as folders (read) | Y (zip, tar, 7z, rar, iso, cab) | Y | Y | Y | Y | Y | Y | P | - (expands them) | Y | P |
| Write into archives in place | P (rewrites zip and tar) | P | Y | Y | Y | Y | Y | - | - | - | - |
| Create archives, encrypted and split | Y (compress; encryption in file operations) | Y | Y | Y | Y | Y | Y | Y | P (zip) | Y | - |
| SSH / SFTP | Y | Y | Y | Y | Y | Y | Y | - | - | Y | - |
| SMB / network shares | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y | - |
| FTP / FTPS / WebDAV | Y | Y | Y | Y | Y | Y | Y | P | P | Y | - |
| Cloud (OneDrive, Google Drive, S3) | Y (OneDrive, Google Drive, S3, Dropbox, Azure Blob) | - | P (plug-ins) | P | P | Y | - | Y | Y (iCloud Drive and provider folders) | Y | - |
| Phone / MTP | Y | P | P | - | P | Y | - | Y | P (iPhone and iPad file sharing) | Y | - |
| Saved site manager with stored credentials | Y (SSH, PowerShell, FTP, WebDAV, SMB, S3) | Y | Y | Y | Y | Y | Y | - | P (server list, Keychain) | Y | - |
| Keep-alive and reconnect | P (SSH and FTP keep-alive; reconnect not verified) | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Git revisions as folders | Y | - | - | - | - | - | - | - | - | - | - |
| Docker containers as folders | Y | - | - | - | - | - | - | - | - | - | - |
| Recycle bin as folder | Y | - | Y | - | Y | Y | Y | Y | Y | Y | - |

### 2.8 Viewing and editing

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Text viewer with search and wrap | Y | Y | Y | Y | Y | Y | Y | - | P (Quick Look, no search) | - | Y |
| Hex view with edit | Y (F4 editor, hex mode) | Y | Y | Y | Y | Y | Y | - | - | - | - |
| Image viewer | Y (ASCII art or Sixel) | P | Y | Y | Y | Y | Y | Y | Y | Y | P (Kitty and Sixel) |
| Built-in editor with syntax colouring | Y | P | Y | Y | Y | Y | Y | - | - | - | - |
| Plug-in viewers and editors (F3, F4) | Y (loader, plug-in folder) | - | Y (WLX, WCX) | Y (Lua) | Y (Lua) | Y | - | - | P (Quick Look extensions) | - | - |
| Custom viewer per file type | P (plug-ins) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| PDF, Office, audio and video preview | Y (document index, music and video players) | - | P | P | P | Y | P | Y | Y | Y | P |

### 2.9 Integration and extensibility

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Command line under the panels | Y | Y | Y | Y | Y | Y | Y | - | - | - | Y |
| User menu / custom commands | Y | Y | Y | Y | Y | Y | Y | - | P (Quick Actions) | - | Y |
| Command palette | Y | - | Y | Y | Y | Y | - | Y | P (Help menu search) | Y | - |
| Key remapping / keymap file | P (`keymap.json`, no presets) | Y | Y | Y | Y | Y | Y | - | P (App Shortcuts) | - | Y (config file) |
| Scripting / plug-in API for commands and columns | - | - | Y (WCX, WFX) | Y (Lua, .NET) | Y (Lua) | Y | - | - | P (AppleScript, Automator, extensions) | - | Y (config files) |
| Themes | Y | Y | Y | Y | Y | Y | Y | P | P | Y | Y |
| Drag and drop to and from other apps | - | - | Y | - | Y | Y | Y | Y | Y | Y | - |
| Shell context menu verbs | - | n/a | Y | - | Y | Y | Y | Y | Y | Y | - |
| Clipboard of files (paste into another panel or app) | Y | - | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Mouse support (select, scroll, click to open) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |
| Headless / CLI automation | - | P | P | P | P | Y | - | - | - | - | P |
| Localisation | Y (6 languages, run-time switch) | P | Y | P | Y | Y | Y | Y | Y | Y | - |
| Accessibility (screen reader, high contrast) | - | - | Y | P | Y | Y | Y | Y | Y | Y | P |
| Help and hints on screen | Y (F1 getting started, footer hints) | Y | Y | Y | Y | Y | Y | Y | Y | Y | Y |

### 2.10 Features from Finder

Features of macOS Finder that the tables above have no row for (Quick Actions correspond to the
user-menu row in 2.9, Smart Folders to 2.6, batch rename to 2.3, Compress to 2.7, drag and drop
to 2.9 and Spotlight to 2.6).

| Feature | iTerminal | mc | TC | Far | DC | Opus | FC | Explorer | Finder | GNOME/KDE | Ranger/Yazi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Full preview pop-up (Quick Look) | P (text quick view, F3 viewers) | P | Y | P | Y | Y | Y | P | Y | Y | Y |
| Column (Miller) view | - | - | - | - | - | ? | - | - | Y | P | Y |
| Gallery view (large preview over a strip) | - | - | ? | - | ? | ? | ? | P | Y | ? | - |
| File tags or colour labels | Y (own database, not Finder tags) | - | P | P | ? | Y | ? | P | Y | P | P |
| Automatic grouping into Stacks | - | - | - | - | - | - | - | - | Y (desktop) | - | - |
| Send to nearby devices (AirDrop) | P (Bluetooth file transfer, Linux) | - | - | - | - | - | - | Y | Y | P | - |
| Cloud folder with on-demand download state | - | - | ? | - | - | P | - | Y | Y | ? | - |
| Share menu / collaboration link | - | - | - | - | - | ? | - | Y | Y | P | - |
| Get Info / properties window | Y | P | Y | Y | Y | Y | Y | Y | Y | Y | P |
| Restore from version backups (Time Machine) | - | - | - | - | - | - | - | Y | Y | ? | - |
| Network discovery of nearby servers | P (subnet scan and SMB shares) | - | Y | Y | ? | Y | ? | Y | Y | Y | - |
| Mount disk images and eject | Y (`hdiutil`, `diskutil` on macOS) | - | P | P | - | Y | ? | Y | Y | Y | - |

## 3. UX observations

These are the design points that decide whether a feature gap matters to a user. They are
written for whoever plans the next round of work.

1. **Keyboard-first density.** The F-key bar is the main discoverability surface for
   Total Commander, Far and mc users. Anything added should either fit an F-key or appear in the
   command palette with its key shown. The palette already shows keys, so new commands should
   go there first, then into the bar only if they are used every day.
2. **Terminal constraints shape the answers.** Drag and drop, shell verbs and thumbnails depend
   on a GUI process. Where iTerminal cannot match them, the better answer is a terminal-native
   equivalent: a Sixel or Kitty thumbnail strip with an ASCII fallback, a "send to clipboard"
   or "open in default app" action instead of drag, and a quick-view that renders in the other
   panel.
3. **Layout is the most visible gap.** Users of Total Commander and Directory Opus expect to
   stack panels, hide one, or drag a splitter. Workspaces already save locations; they should
   also save geometry so a saved layout restores the whole screen.
4. **Tabs should not be a second navigation model.** Panel tabs need the same key, the same
   footer and the same hotlist as the current panel, with a small tab strip that does not take
   a row from the listing when there is only one tab.
5. **Undo should match what the user sees.** Ctrl+Z currently undoes one single rename and
   nothing else. A user who moves five files with F6 and presses Ctrl+Z expects the batch back. A
   journal with a visible "Undo last N operations" entry would close that expectation gap.
6. **Keymap changes are a trust problem.** `keymap.json` refuses the keys that the rules in
   `CLAUDE.md` forbid, but a binding is only checked against other bindings in the file, not
   against default keys. Presets for mc and Total Commander users should come with that check.
7. **Accessibility is a gap to name, not hide.** The console renderer draws everything through
   one buffer, so a screen reader cannot read the panels today. A mode that prints the focused
   entry and the footer as plain lines would be the first step; it is not built.

## 4. Features not available in iTerminal yet

The list is ordered by how often a user who compares managers would notice the gap. "Source
check" says what was found in the code; "Build notes" says what the feature needs.

### 4.1 High priority

| # | Feature | Seen in | Source check | Build notes |
| --- | --- | --- | --- | --- |
| 1 | **Panel tabs** | TC, DC, Opus, FC, Explorer, Finder, Ranger | Confirmed absent: no tab type for panels; `Tab` exists only for dialogs | Each tab keeps its own location, history and lock. Key chord must follow the no-Alt+letter rule. |
| 2 | **Horizontal split and panel width ratio** | mc, TC, Far, DC, Opus, FC | Confirmed absent: side by side only, with zoom (Ctrl+Shift+Z); `WorkspaceLayout` stores locations, not geometry | Extend `WorkspaceLayout` with orientation and ratio; route resize through `Buffer.SyncLock`. |
| 3 | **Thumbnails and graphical preview in the panel** | TC, DC, Opus, FC, Explorer, Finder, GNOME/KDE, Yazi | Partial: `SixelEncoder` serves the picture viewer and the splash, not the panels | Thumbnail column or strip using Sixel or Kitty graphics, ASCII fallback, cache keyed by path and mtime, decoded off the render thread. |
| 4 | **Scripting / plug-in API for commands and columns** | TC (WCX, WFX), Far (Lua, .NET), DC (Lua), Opus | Partial: `PluginManagerService` loads viewers and editors (F3, F4) only | Extend the plug-in contract to commands and custom columns. Plug-ins must not block key handlers (CLAUDE.md, 200 ms budget). |
| 5 | **Undo journal for multi-rename, copy, move and delete** | Opus, Explorer, Finder | Partial: `UndoRenameCommand` keeps one single rename (`ShellViewModel._renamed`) | A bounded journal of operations with source and target, with "Undo last N" in the footer. Deletes go to the bin and are recoverable (on macOS only through Finder, see 26). |
| 24 | **Transfer queue with pause and reorder** | TC, DC, Opus | Confirmed absent: XAML copy and move are not Task Manager tasks; the progress window only cancels | Run transfers as background tasks of the existing Task Manager. |
| 25 | **Free-space check, and verification on drive transfers** | TC, DC, Opus, FC, Explorer, Finder | Confirmed: `ShellViewModel.TransferAsync` does not use `TransferSpaceGuard`; drive transfers ignore *Verify* | Call the guard from the XAML transfer path and pass the verify flag to the drive copy. |
| 35 | **Type-to-search in the panels** | mc, TC, Far, DC, Opus, FC, Explorer, Finder, GNOME/KDE, Ranger/Yazi | Confirmed absent in the XAML panel: printable keys go to the command line; the Alt+letter search is in the unused console `ContentBrowser` | Alt+printable in the XAML panel, with end-to-end coverage. |
| 36 | **Cursor on the folder just left after going up** | all compared managers | Confirmed absent: `ShellViewModel.GoUp` does not restore it | Pass the child's name to the navigation. |
| 37 | **Refresh local panels on outside changes** | TC, DC, Opus, Explorer, Finder, GNOME/KDE | Confirmed absent: only drive listings are watched; Ctrl+R re-reads | A file-system watcher per panel folder, with the stale-result check. |

### 4.2 Medium priority

| # | Feature | Seen in | Source check | Build notes |
| --- | --- | --- | --- | --- |
| 6 | **Keymap presets** | mc, TC, Far, DC, Opus, FC, Ranger, Yazi | Partial: `keymap.json` rebinds commands; no presets, no check against default keys | mc, TC and Far preset files and a default-key registry for the conflict report. |
| 7 | **Tree as a panel mode** | mc, TC, Far, DC, Opus, FC, Ranger | Partial: the tree exists only in the folder selector | Reuse the folder selector's tree page as a panel mode. |
| 8 | **Custom columns and sort by them** | TC, Far, DC, Opus, FC, Explorer | Confirmed absent: fixed columns, `SortKey` is name, extension, size, date or as listed | Column registry (tags, colour label, EXIF date, hash, owner, hard-link count); sort mode per column. |
| 9 | **Synchronised browsing (mirror panels)** | TC, DC, Opus | Confirmed absent (Ctrl+Shift+D copies the folder once) | Toggle that makes the other panel follow the same relative path. Needs a rule for remote and archive panels. |
| 10 | **Aliases and jump-to-bookmark by one key** | TC, Far, DC, Opus, Ranger | Partial: folder selector has favourites and history; no one-key jump | Named aliases (`@name`) and a bookmark key list in the folder selector. Keys must not be Alt+letter. |
| 11 | **Multi-rename with regex, case change, date and EXIF tokens** | TC, Far, DC, Opus, FC | Partial: `MultiRenamePattern` has `[N]`, `[N:n]`, `[C]`, `[E]` and plain ordinal Find/Replace | Add regex Find/Replace with capture groups, case tokens (`[U]`, `[L]`), date tokens (`[d]`) and EXIF or tag tokens. The live preview already exists. |
| 12 | **Resume and bandwidth limit for transfers** | TC, Opus, DC (partial) | Confirmed absent | Resume needs ranged reads on the remote drives (FTP REST, WebDAV range); a per-transfer rate limiter in the copy loop. |
| 13 | **Index-backed instant name search** | Explorer, Finder, GNOME/KDE, TC, Opus | Confirmed absent: `FolderIndexJob` indexes only the folder tree; Find walks the disk | Ask the system index (`mdfind` on macOS, Windows Search, `locate`) from a background task, or index file names. |
| 14 | **Shell context menu verbs and drag and drop** | Explorer, Finder, GNOME/KDE, TC, DC, Opus, FC | Confirmed absent | Windows: a shell bridge for verbs. Terminal: drag and drop is not available; offer "copy path" and "send to" instead. |
| 15 | **Accessibility mode** | Explorer, Finder, GNOME/KDE, TC, DC, Opus, FC | Confirmed absent | A linear text mode that prints the focused entry, the footer and the dialog in plain lines; high-contrast theme. |
| 26 | **macOS: list the Trash and Put Back** | Finder | Confirmed absent: `RecycleBinService.CreateStore` returns an unavailable store on macOS | A macOS store for `recycle://`; where the original location of a trashed item is recorded needs to be settled first. |
| 27 | **Finder tags** | Finder | Confirmed absent: labels are in iTerminal's database; the attribute is visible only raw in the Streams dialog | Read and write `com.apple.metadata:_kMDItemUserTags`; check that copy and move keep it (**unverified**). |

### 4.3 Lower priority

| # | Feature | Seen in | Source check | Build notes |
| --- | --- | --- | --- | --- |
| 16 | Clickable breadcrumb in the panel title | Explorer, Finder, GNOME/KDE, TC, DC | Partial: path in title; `iConsole` has a `Breadcrumb` control the panels do not use | Use the control with its mouse support. |
| 17 | Group by folder, date, type or tag (and Stacks) | Opus, Explorer, Finder, GNOME/KDE | Confirmed absent | Grouping headers in the panel list; sort is in place, grouping is not. |
| 18 | Create many files from a template | Opus | Confirmed absent | Template dialog that uses the multi-rename token engine. |
| 19 | NTFS junction creation and hard-link count column | TC, Far, DC, Opus, FC, Explorer | Confirmed absent (alternate data streams are covered by the Streams dialog) | Windows-only; needs a Windows-only code path and tests that run on Windows. |
| 20 | Three-way merge | Opus (via external tools), DC | Confirmed absent | Also tracked in `mc-parity.md` item 15. |
| 21 | Headless CLI (`iterminal sync`, `find`, `dedupe`) | Opus, DC (partial) | Confirmed absent | Reuse the sync, compare and duplicate engines. |
| 22 | Reconnect for remote panels | TC, Far, DC, Opus, FC | Keep-alive exists for SSH and FTP; reconnect **unverified** | Check the remote services for reconnect behaviour before building. |
| 28 | Quick Look hand-off on macOS | Finder | Confirmed absent | A command that runs `qlmanage -p` on the row. |
| 29 | AirDrop and Share hand-off, Quick Action (Shortcuts, Automator) presets | Finder | Confirmed absent; the user menu runs command lines only | An AppKit sharing call or preset user-menu entries. |
| 30 | iCloud Drive download state and download or remove download | Finder, Explorer (OneDrive) | Confirmed absent | Mark files that are not on disk; never download from a key handler. Behaviour on reading an evicted file is **unverified**. |
| 31 | Column (Miller) view | Finder, Ranger, Yazi | Confirmed absent | A panel mode that shows parent, current and child columns. |
| 32 | Bonjour discovery and NFS | Finder, GNOME/KDE | Confirmed absent: `NetworkDiscoveryService` scans a subnet and lists SMB shares | mDNS browsing for `_smb`, `_sftp-ssh` and `_nfs`; an NFS mount helper. |
| 33 | Gallery view | Finder | Confirmed absent | Depends on item 3. |
| 34 | Browse previous versions (Time Machine, shadow copies) | Finder, Explorer | Confirmed absent | A read-only drive over local snapshots. |

## 5. Features iTerminal has that the others mostly lack

For balance, and because these should be kept in any future comparison:

- Remote drives beyond the usual protocol set: Docker containers, git revisions, the recycle bin
  and freedesktop Trash, cloud drives, MTP, and a memory drive.
- Integrity tools built in: checksums with automatic verification of `.sha256` and
  `SHA256SUMS` files, signing with gpg, Authenticode and key files, a duplicate finder and disk
  usage.
- Plan-then-confirm folder sync, with a comparison that ends in marks.
- Terminal-native operation: works over SSH on a headless machine and can lend the whole
  terminal to a child shell (Ctrl+O).
- The editor, viewer, document index and media players in one application, with a password
  manager, a translator and a currency converter.

## 6. Suggested sequence

1. The transfer safety item (25) and the basic panel behaviour (35 to 37), then the transfer
   queue (24) and the undo journal (5).
2. Panel tabs, horizontal split and width ratio (1, 2), because these decide whether a Total
   Commander or Opus user stays. They change layout code, so they should land with end-to-end
   coverage in `iTerminal.Xaml.Test`.
3. On macOS: Trash listing with Put Back, Finder tags, Quick Look hand-off (26 to 28).
4. Keymap presets, and a conflict check against default keys; an accessibility text mode.
5. Thumbnails and tree as a panel mode, custom columns, aliases, mirror browsing, resume and
   bandwidth limits.
6. Scripting API and headless CLI, after the command and column registries are stable.

Each item needs end-to-end coverage in `iTerminal.Xaml.Test` and, if it touches the real machine, a
`SandboxServices` replacement (CLAUDE.md, "Tests must not touch the real machine").

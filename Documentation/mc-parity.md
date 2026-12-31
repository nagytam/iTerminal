# File manager parity review

Originally a Midnight Commander (mc) comparison; now a comparison with the file managers a
user might leave for iTerminal: mc, Total Commander (TC), Far Manager (Far), Double Commander
(DC), Directory Opus (Opus), Windows Explorer and macOS Finder. The wider matrix, which also
has Free Commander, Nautilus/Dolphin and Ranger/Yazi, is in
[file-manager-comparison.md](file-manager-comparison.md). The file keeps its name because
other documents link to it.

**How it was checked.** Refreshed on 2026-12-31 against `main` (61bf425c) by looking for each
feature in the `iTerminal` layers and `iConsole` (types, commands, dialogs, settings). Nothing
was run. A gap marked **confirmed** means no type, command or setting for it exists in the XAML
application; **unverified** means it may exist under a name the search did not find, or may
behave differently from the competitor's version. Only open gaps are listed. Item numbers are
stable (other documents cite them); the highest number used is 25.

## What iTerminal has that most managers lack

| Area | Detail |
| --- | --- |
| Drives | `ssh`, `smb`, `ftp`/FTPS, `dav`/`davs`, `mtp`, `obex` (Bluetooth file transfer, Linux), `s3`, `onedrive`, `gdrive`, `dropbox`, `azblob`, `iphone`, `docker`, `git` (browse any revision), `archive` (zip/tar/7z/rar/iso/cab), `recycle`, `search`, `preview`, memory drive |
| Safety | Deletes go to the Recycle Bin, the freedesktop Trash or the macOS Trash; the bin can be browsed and restored from on Windows and Linux; secure wipe; no recursive delete through links; y/n on destructive actions; SSH/FTPS host pinning |
| Integrity | Checksums (MD5/SHA-1/256/512) with automatic `.sha256` / `SHA256SUMS` verification, signing (gpg, Authenticode, key file), duplicate finder, disk usage |
| Comparison | Folder compare ending in marks, two-way and one-way sync with plan-then-confirm, text and binary diff |
| Metadata | Colour labels and tags with filtering (kept in iTerminal's own database), EXIF/XMP/IPTC stripping, image metadata editor, music tag editor, extended attributes and NTFS streams viewer |
| Beyond files | Git client, Docker, solution viewer, package manager, AI bar, translator, currency converter, mail, web browser, map, music/video players, document index, password manager |
| Terminal-native | Works over SSH on a headless box; lends the whole terminal to a shell (Ctrl+O) |

## Feature matrix

`Y` present, `P` partial, `-` absent (confirmed), `?` unverified, `n/a` not applicable.
Competitor columns are from general knowledge of each product and are approximate, except the
Finder column, which was checked against Apple's documentation (see [Sources](#sources)).

| Feature | iTerminal | mc | TC | Far | DC | Opus | Explorer | Finder |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Dual panes, F-key workflow | Y | Y | Y | Y | Y | Y | - | - |
| **Tabs per panel** | **-** | - | Y | - | Y | Y | Y | Y |
| **Multi-rename (patterns, counters, regex, preview)** | **P** (`[N]`, `[N:n]`, `[C]`, `[E]`, plain Find/Replace, live preview; no regex, case or date tokens) | - | Y | Y | Y | Y | P | P (replace text, add text, name with index, counter or date) |
| Marks by pattern, invert | Y | Y | Y | Y | Y | Y | P | P |
| Conflict prompt (overwrite/skip/rename/newer/all) | Y (per file, keep newer/larger, apply to all) | Y | Y | Y | Y | Y | Y | P (keep both, stop, replace, merge) |
| Verify after copy | Y (between local folders only) | - | Y | - | Y | Y | - | - |
| Resume / bandwidth limit for transfers | - | - | Y | - | P | Y | - | ? |
| Undo of rename / move / copy | **P** (Ctrl+Z undoes the last single rename only) | - | - | - | - | Y | Y | Y |
| Transfer queue, pause, reorder | - (a progress window that Esc cancels) | P | Y | P | Y | Y | - | - |
| **Brief / Long / Thumbnail panel modes** | **P** (Full, Brief, Long, Info; no thumbnails) | Y | Y | Y | Y | Y | Y | Y (icon, list, column, gallery) |
| Tree panel, Info panel as panel modes | P (Info only; tree only in the folder selector) | Y | Y | Y | Y | Y | Y | P (expandable list, Preview pane) |
| Column (Miller) view | - | - | - | - | - | ? | - | Y |
| Custom columns (EXIF, tags, hash, ...) | - | P | Y | Y | Y | Y | Y | P (built-in set) |
| Group by date, kind or tag; Stacks | - | - | P | - | P | Y | Y | Y |
| Horizontal split, panel ratio, hide a panel | P (Ctrl+Shift+Z zooms one panel; no split or ratio) | Y | Y | Y | Y | Y | - | - |
| Synchronised browsing / mirror panels | - | - | Y | - | Y | Y | - | - |
| Folder hotlist | Y (Favourites) | Y | Y | Y | Y | Y | Y | Y (sidebar) |
| Aliases (`@home`, `docs:`) / jump-by-key bookmarks | - | - | P | P | P | Y | - | - |
| Type-to-search / quick filter while typing | - (typing goes to the command line; panels filter by label only) | Y | Y | Y | Y | Y | Y | Y |
| Index-backed instant search | P (document index only; Find walks the disk) | - | P | - | - | P | Y | Y (Spotlight) |
| Saved searches / Smart Folders | Y (saved by name; one `search://` panel per kept search, until quit) | - | Y | - | Y | Y | Y | Y |
| Archives as folders | Y (read), compress/extract | Y | Y | Y | Y | Y | P | - (expands and compresses zip) |
| Write into an archive in place | P (rewrites ZIP/TAR) | P | Y | Y | Y | Y | P | - |
| Remote protocols | Y (8 + phone) | Y | Y | Y | Y | Y | P | P (SMB, NFS, WebDAV, FTP read-only) |
| Saved connections (site manager) | Y (SSH, PowerShell, FTP, WebDAV, SMB, S3) | Y | Y | Y | Y | Y | P | P (server list) |
| Network discovery | P (subnet scan and SMB shares) | - | Y | Y | ? | Y | Y | Y |
| Cloud folder with on-demand files and sync state | - (separate cloud drives) | - | ? | - | - | P | Y | Y (iCloud Drive) |
| Send to nearby devices (AirDrop) | P (Bluetooth file transfer, Linux) | - | - | - | - | - | Y | Y |
| Share menu / collaboration | - | - | - | - | - | ? | Y | Y |
| Full preview pop-up (Quick Look) | P (text quick view, F3 viewers) | P | Y | P | Y | Y | P | Y |
| Viewer: text, hex, search, image | Y | Y | Y | Y | Y | Y | P | P (images and previews, no hex or search) |
| Editor with syntax colouring (also in the viewer, wrapped or not) | Y (indent, auto-indent, undo, replace, bookmarks, save as read, unsaved-changes prompt, move/duplicate/comment lines, trim/join/dedupe/blank-line removal, tabs to spaces, show whitespace and line ends, edge column, fold or open every region, auto-close brackets and quotes, encoding change on save, unsaved-text backups restored after a crash) | Y | P | Y | Y | - | - | - |
| Internal 3-way merge | - | - | - | - | - | - | - | - |
| Command-line integration | Y | Y | Y | Y | Y | Y | P | - |
| User menu / custom commands / Quick Actions | Y | Y | Y | Y | Y | Y | - | P (Quick Actions) |
| **Scripting / plugin API** | **-** | - | Y (WCX/WFX/WLX/WDX) | Y (Lua, .NET) | Y (Lua) | Y | - | P (AppleScript, Shortcuts, Automator, extensions) |
| **Key remapping / profiles** | **P** (`keymap.json`; no presets) | Y | Y | Y | Y | Y | - | P (App Shortcuts for menu items) |
| Themes | Y | Y | Y | Y | Y | Y | P | P (appearance only) |
| chown / owner / ACL editing | Y (NTFS ACL + owner; POSIX ACL, owner and group) | Y | Y | Y | Y | Y | Y | Y (Get Info) |
| NTFS streams, junction creation, VSS | P (streams and extended attributes viewer) | n/a | P | P | P | Y | P | n/a |
| Version backups (Time Machine, previous versions) | - | - | - | - | - | - | Y | Y |
| Shell context menu (Explorer verbs) | - | n/a | Y | - | Y | Y | Y | Y (its own menu) |
| Drag and drop to/from other apps | - | - | Y | - | Y | Y | Y | Y |
| Thumbnails / graphical preview | - (image and ASCII art in the viewers only) | - | Y | - | Y | Y | Y | Y |
| Headless / CLI automation | - | P | P | P | P | Y | - | P (AppleScript) |
| Accessibility (screen reader) | - | - | Y | P | Y | Y | Y | Y (VoiceOver) |

## Gaps, in priority order

Priority: **P1** the reason people stay with Total Commander, Opus, Explorer or Finder, or a
safety loss; **P2** expected by power users; **P3** polish or niche.

### P1

1. **Multi-rename tokens.** `MultiRenameDialog` has `[N]`, `[N:n]`, `[C]`, `[E]`, plain
   Find/Replace and a live preview. Missing: regex Find/Replace, case-change tokens, `[d]` date
   and EXIF/tag tokens. See file-manager-comparison.md, item 11.
2. **Panel tabs.** Confirmed absent. The workspace manager swaps whole layouts; tabs are many
   locations per panel with history, lock and duplicate.
3. **Undo journal for rename batches, move, copy and delete.** Ctrl+Z (`UndoRenameCommand`)
   undoes only the last Shift+F6 rename: `ShellViewModel.MultiRenameAsync` and `TransferAsync`
   record nothing, and there is no journal of several operations.
4. **Panel listing modes.** Brief, Long and Info exist. Missing: a tree panel mode, a column
   (Miller) view and thumbnails (Kitty/Sixel with an ASCII fallback). Sixel serves the
   picture viewer and the splash, not the panels.
17. **Free-space check and verification on every transfer.** Confirmed: the XAML copy and move
    (`ShellViewModel.TransferAsync`) never call `TransferSpaceGuard`, which only the retired
    transfer tasks use, and *Verify after copy* is ignored when either panel shows a drive
    (`TransferWithDrivesAsync` does not get the flag).

24. **Type-to-search and cursor on the folder just left.** Confirmed: the XAML file panel has no
    type-ahead (`EntryList` does not enable it, and `MainScreen` sends printable keys to the
    command line; the Alt+letter search is in the console `ContentBrowser`, which the XAML
    screen does not use), and `ShellViewModel.GoUp` navigates without restoring the cursor to the
    folder left.
25. **Local panels do not follow outside changes.** Confirmed: only drive listings are watched
    (`ShellViewModel.Watch`); a local folder changed by another program shows it after Ctrl+R.

### P2

6. **Index-backed name search.** Find walks the disk; `FolderIndexJob` indexes only the folder
   tree for the folder selector, and the document index covers only its own folders. On macOS,
   `mdfind` (Spotlight) could answer a name or content search at once; Windows Search and
   `locate` are the counterparts.
7. **Panel geometry.** Horizontal split and width ratio (hiding the other panel is covered by
   Ctrl+Shift+Z); extend `WorkspaceLayout` to carry them.
8. **Custom columns, sort by them and group by them** (tags, label, EXIF date, hash, owner,
   kind). Sorting today is name, extension, size, date or as listed; there is no grouping.
9. **Keymap presets** (mc, Total Commander, Far), and a conflict check against the default keys
   of commands the file does not mention (`keymap.json` checks only its own bindings).
10. **Aliases and synchronised browsing.** `@name` / `home:` jump targets and a mirror-panels
    toggle (Ctrl+Shift+D copies the folder once, it does not follow).
11. **Scripting / plugin layer** over commands, drives and columns (Lua or a .NET plug-in
    folder; the current plug-ins cover viewers and editors). Plug-ins must never block key handlers.
12. **Windows depth:** junction creation, hard-link count column, shadow-copy browsing,
    Explorer context-menu verbs through a shell bridge.
13. **Transfer extras:** bandwidth limits and resume for remote copies.
14. **Quick cd path box.** Go > Location opens a folder or a URL but has no key and no path
    completion; give it a chord that is not Alt+letter.
18. **Transfer queue.** File copies and moves are not background tasks of the Task Manager
    (F9): there is no queue, pause or reorder, only a progress window that Esc cancels.
19. **macOS: browse the Trash and put back.** Deletes go to the system Trash
    (`MacOsTrash`), but `recycle://` reports that it cannot list or restore there
    (`RecycleBinService.CreateStore`). Finder has Put Back.
20. **Finder tags.** iTerminal's colour labels and tags live in its own database; Finder tags
    (the `com.apple.metadata:_kMDItemUserTags` attribute) are neither shown, filtered nor set.
    Whether copy and move keep extended attributes across volumes is **unverified**.

### P3

15. 3-way merge inside the file diff, and in the Git client (in-pane conflict resolution is not
    built); more cloud providers (Box, B2 as a native drive) on `HttpFileSystemServiceBase`;
    drag and drop; accessibility mode; a headless CLI (`iterminal sync|find|dedupe`) over the
    sync, compare and duplicate engines.
16. Real-device verification of what is marked unrun in the architecture docs (**unverified**
    here): MTP backends, Unix elevation, live OneDrive/Google/S3, gpg and certificate signing,
    Linux clipboard.
21. **macOS hand-offs:** open the row in Quick Look (`qlmanage -p`), send with AirDrop or the
    Share menu, and run a Shortcuts or Automator Quick Action on the marked files. The user
    menu can run a command line, but no preset or command does these.
22. **iCloud Drive state.** The folder lists as a local folder; there is no sign of which files
    are not downloaded and no download or remove-download action. How an evicted file behaves
    when a viewer or copy reads it is **unverified**.
23. **Network discovery and NFS:** Bonjour browsing of nearby file servers and an NFS drive or
    mount helper (Connect to Server offers both in Finder).

## Suggested order

1. Items 17, 24 and 25, which the application had before the move to XAML.
2. Multi-rename tokens (1) and panel tabs (2). These decide whether a Total Commander or Opus
   user stays.
3. Undo journal (3), transfer queue (18), and tree, column and thumbnail modes (4).
4. macOS Trash browsing (19) and Finder tags (20).
5. Name search (6), panel geometry (7), custom columns (8), keymap presets (9).
6. Scripting layer, aliases, Windows depth, then the P3 items.

Each item needs end-to-end coverage in `iTerminal.Xaml.Test` (a unit test of a control alone does
not prove key routing) and, if it touches the real machine, a `SandboxServices` replacement.

## Sources

Apple documentation behind the Finder column, read on 2026-12-31. A cell the pages do not
state outright (keep both, undo of file operations, AppleScript automation, on-demand iCloud
files) rests on general knowledge.

- [Change how folders are displayed in the Finder](https://support.apple.com/guide/mac-help/change-folders-displayed-finder-mac-mchldaafb302/mac), [Preview pane](https://support.apple.com/guide/mac-help/use-the-preview-pane-in-the-finder-on-mac-mchl1e4644c2/mac), [Change how folders open (tabs)](https://support.apple.com/guide/mac-help/change-how-folders-open-in-the-finder-on-mac-mchlp1032/mac)
- [Sort and arrange items](https://support.apple.com/guide/mac-help/sort-and-arrange-items-in-the-finder-on-mac-mchlp1745/mac), [Desktop stacks](https://support.apple.com/guide/mac-help/organize-files-on-your-desktop-mh35846/mac), [Tags](https://support.apple.com/guide/mac-help/tag-files-and-folders-mchlp15236/mac)
- [Quick Look](https://support.apple.com/guide/mac-help/preview-a-file-mh14119/mac), [Quick Actions](https://support.apple.com/guide/mac-help/perform-quick-actions-in-the-finder-on-mac-mchl97ff9142/mac), [Keyboard shortcuts](https://support.apple.com/en-us/102650), [App Shortcuts](https://support.apple.com/guide/mac-help/create-keyboard-shortcuts-for-apps-mchlp2271/mac)
- [Rename files](https://support.apple.com/guide/mac-help/rename-files-folders-and-disks-on-mac-mchlp1144/mac), [Organise files (copy, merge, replace)](https://support.apple.com/guide/mac-help/organize-files-with-folders-mh26885/mac), [Delete and Put Back](https://support.apple.com/guide/mac-help/delete-files-and-folders-on-mac-mchlp1093/mac), [Zip and unzip](https://support.apple.com/guide/mac-help/zip-and-unzip-files-and-folders-on-mac-mchlp2528/mac)
- [Narrow search results and save a Smart Folder](https://support.apple.com/guide/mac-help/narrow-search-results-in-finder-mh15155/mac), [Smart Folders](https://support.apple.com/guide/mac-help/create-or-change-a-smart-folder-on-mac-mchlp2804/mac)
- [Servers you can connect to](https://support.apple.com/guide/mac-help/servers-shared-computers-connect-mac-mchlp3015/mac), [iCloud Drive](https://support.apple.com/guide/mac-help/store-files-in-icloud-drive-mchle5a61431/mac), [Share and collaborate](https://support.apple.com/guide/mac-help/share-and-collaborate-on-files-and-folders-mchl91854a7a/mac), [AirDrop](https://support.apple.com/guide/mac-help/use-airdrop-to-send-items-to-nearby-devices-mh35868/mac), [Time Machine restore](https://support.apple.com/guide/mac-help/restore-files-mh11422/mac)
- [Get Info and path bar](https://support.apple.com/guide/mac-help/get-file-folder-and-disk-information-on-mac-mchlp1774/mac), [Permissions](https://support.apple.com/guide/mac-help/change-permissions-for-files-folders-or-disks-mchlp1203/mac), [Open with and Change All](https://support.apple.com/guide/mac-help/choose-an-app-to-open-a-file-on-mac-mh35597/mac), [VoiceOver and vision features](https://support.apple.com/guide/mac-help/accessibility-features-for-vision-mchl67c83f41/mac)

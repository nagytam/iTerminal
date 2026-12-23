# macOS

iTerminal runs on macOS on Apple silicon (arm64) and Intel (x64). The release builds are self-contained: no .NET runtime is needed. This page is what a user needs to install and start it, what behaves differently from Windows and Linux, and what has been verified. The packaging is described in [portable.md](portable.md) and [README.md](README.md); the build is in [../architecture/build-and-packaging.md](../architecture/build-and-packaging.md).

## Which file to download

Every release `v<version>` has, for each architecture:

| File | For | How to start |
| --- | --- | --- |
| `iTerminal-<v>-osx-arm64.dmg`, `iTerminal-<v>-osx-x64.dmg` | Most people | Open the disk image and drag **iTerminal** to **Applications** |
| `iTerminal-<v>-osx-arm64-portable.tar.gz`, `iTerminal-<v>-osx-x64-portable.tar.gz` | Terminal users, servers, no Finder | `tar -xzf` the archive, then `./iTerminal` from the folder |

Apple silicon Macs take the `arm64` files; Intel Macs take `x64`. The Mac's own answer is in **About This Mac** (*Chip* reads Apple M-something on Apple silicon, *Processor* reads Intel).

## The disk image: `iTerminal.app`

`iTerminal.app` is a bundle whose executable is a launcher. A console program needs a terminal, and Finder starts an application without one, so the launcher opens **Terminal.app** and runs iTerminal in a new window there. The program itself is in `iTerminal.app/Contents/Resources/app`, beside the `iTerminal.portable` marker, so its updates are the portable kind (see [portable.md](portable.md#updates)).

- **First start.** The app is not signed with an Apple Developer ID and not notarized (see *Signing and notarization* below), so Gatekeeper refuses the first start. On macOS 13 and earlier, right-click the app and choose **Open**, then **Open** again in the dialog. On macOS 14 and later, try to open it, then allow it under *System Settings → Privacy & Security* (*Open Anyway*). Or remove the download flag once:

  ```bash
  xattr -dr com.apple.quarantine /Applications/iTerminal.app
  ```

- **Automation.** The first start asks whether the launcher may control **Terminal**. Allow it; without it the app does not start. It is under *System Settings → Privacy & Security → Automation*.
- **Minimum system.** The bundle says it needs macOS 12 or later (`LSMinimumSystemVersion`); the Finder then refuses to start it on an older system instead of failing inside the program.

- **Running it from the portable archive** needs no launcher: start `./iTerminal` in Terminal.app, iTerm2 or any terminal.

## Terminal settings that matter

- **Alt chords** (Alt+F1 for the AI bar, the Alt+printable type-to-search, the menus). Terminal.app sends the Option key as a special character unless it is told to act as Alt. In Terminal.app: *Settings → Profiles → Keyboard → Use Option as Meta key*. iTerm2 has the same setting under *Profiles → Keys*. The first start shows a notice about this once, for 20 seconds.
- **Function keys.** F1 to F12 are the media keys on the built-in keyboard by default. Hold Fn, or turn on *Use F1, F2, etc. keys as standard function keys* in *System Settings → Keyboard*.
- **Mouse.** Clicks, the wheel and the panel selection use the terminal's mouse reporting, which Terminal.app and iTerm2 support.
- **Graphics.** Sixel pictures are drawn where the terminal reports Sixel support (`ITERMINAL_SIXEL` forces the choice); elsewhere the text is shown.
- **Kitty keyboard protocol.** On by default. It is asked for only once the terminal answers the query; `ITERMINAL_KITTY_KEYBOARD=0` turns it off.

## Files and folders

- **Data folder.** The database, the vault keys, the playlists, the known hosts and the password store are in `~/Library/Application Support/iTerminal` (macOS's own place for application data). Earlier builds used `~/.config/iTerminal`; move that folder there to keep your settings, or set the `DataDirectory` key.
- **Move to Trash.** The Delete dialog's box reads *Move to Trash* on macOS. The move is the system's own (`NSFileManager trashItemAtURL`), so the file lands where Finder keeps its Trash, on the boot disk or on the disk it is on, and Finder's *Put Back* restores it to where it was. iTerminal does not list the Trash; restore is done in Finder.
- **Case.** The usual macOS volume ignores case, so `Report.txt` and `report.txt` are one file there; the comparisons of names (the folder compare, sync, duplicates, archives and links) follow that. A case-sensitive APFS volume is compared the same way, which is the price of the default.
- **Privacy prompts.** macOS asks the first time iTerminal reads Documents, Desktop, Downloads, a removable disk or another app's data. Declining turns the read into *Operation not permitted*. Grant access under *Privacy & Security → Files and Folders*, or *Full Disk Access* for the whole folder tree.
- **Quarantine and origin.** The Properties dialog shows where a downloaded file came from (`com.apple.quarantine` and the `xattr` tool), as on Linux.
- **Extended attributes.** The Streams dialog lists and removes a file's extended attributes through `listxattr`, `getxattr` and `removexattr` with `XATTR_NOFOLLOW`. Those imports have not been run on a Mac.
- **Links.** The link editor reads a file's name count from `stat`. On macOS that is the 16-bit `st_nlink` field (not the Linux offset), so an ordinary file is not offered as editable; only a file with a second name, and a symbolic link, are. Intel Macs call `stat$INODE64` for the same field; that path has not been run on an Intel Mac.
- **.NET installs.** The SDKs are found under `/usr/local/share/dotnet`, `/opt/homebrew/opt/dotnet/libexec` and the other usual folders, and an install reached through a link (for example under `/var`, which is `/private/var`) is listed once.
- **Self-signed certificate (file share over TLS).** The certificate is loaded with an exportable key on macOS: .NET there refuses the in-memory key flag used on Windows and Linux.

## Features that differ or are missing

| Feature | On macOS |
| --- | --- |
| Embedded shell pane (the terminal pane inside iTerminal) | Not offered. It needs a pseudo-terminal with the window size and the session set, and the macOS calls for those differ from Linux (the terminal's `ioctl` is variadic, which a P/Invoke cannot call on Apple silicon, and the spawn flag for a new session is not confirmed on a Mac). Ctrl+O still hands the whole terminal to the shell. |
| Audio output (music player, F3 audio) | Through CoreAudio's AudioQueue to the default output. Only the default output is listed: the others need AudioObject enumeration, which is not done yet. Voice input records through `ffmpeg -f avfoundation` (the Homebrew directories are searched for it), and the inputs of the selector are the ones ffmpeg lists. |
| Ejecting disks | `diskutil eject` on the mount point, which ejects the whole disk, as the Finder does. The boot volume is refused. |
| Mounting disk images | `.iso` and `.dmg` through `hdiutil attach`, read-only, under `/Volumes`. `.vhd` and `.vhdx` are Windows formats and are refused. |
| Formatting | Not offered: it erases a volume, and the format list in the dialog is the Windows one. |
| System clipboard for files | The files go on the pasteboard as file URLs, so Cmd+V in Finder pastes them and a copy from Finder pastes here. A cut is remembered only inside iTerminal, because the pasteboard has no cut. Text goes through `pbcopy` and `pbpaste`. |
| Virtual machine manager | Not offered (no backend): libvirt is Linux-only, and the VirtualBox backend is not wired for macOS, so Shift+Alt+F9 does nothing there. |
| Pictures (F3 viewer) | PNG, JPEG, GIF and the other bitmap formats are decoded through ffmpeg; SVG, icons, PSD and raw camera files are built in. Install ffmpeg (*Tools → Runtime Dependencies*, or Homebrew). Until then the picture area is empty, and the viewer does not say why: a gap to close. |
| Bluetooth file transfer (`obex://`) | Not offered (BlueZ is Linux only). |
| MTP phones and cameras (`mtp://`) | Not offered (GVfs on Linux, the shell on Windows). |
| llama.cpp models | Not offered: the llama.cpp build is not carried for macOS. Ollama and the OpenAI-compatible providers work. |
| GPU and disk figures in the system information | Not shown: they need IOKit. CPU, memory and network figures are read through the kernel (`sysctl`, `host_statistics`); the battery comes from `pmset -g batt`, read at most every five seconds. |
| Trash listing | Not listed (restore is Finder's Put Back, see above). |

## Signing and notarization

The release archives and disk images are not signed with a Developer ID certificate and not notarized, because the signing identity and the notary credentials belong to the maintainer and are not in the repository. The bundle is signed ad hoc by `Tools/macos/make-app.sh` (which Apple silicon needs in order to run anything), which is why Gatekeeper still asks on the first start. To remove that, the release job would need a *Developer ID Application* certificate and an App Store Connect key for `notarytool`; the steps are `codesign --options runtime --timestamp` over every Mach-O file of the bundle, then `xcrun notarytool submit --wait` and `xcrun stapler staple` on the disk image.

## Verification status

- **Built and checked in CI** (`release.yml`, the `macos` job on `macos-latest`): both architectures publish, the portable archives are made, the bundle and disk image are built, and the program is started for ten seconds and must not exit with 126, 127 or 137.
- **Checked on a Mac** (macOS 27, Apple silicon): the whole solution builds and every unit test project passes (11 336 tests, none failing), including the battery report, the AVFoundation device list, the disk-image plists, the Trash, and a short silence played through CoreAudio. The Trash test moved a file through `NSFileManager` into the home Trash and removed it again. The end-to-end suite passes too: 285 tests, 8 skipped, where the skips are the virtual machine manager (not offered on macOS) and the three picture tests that need ffmpeg on the PATH.
- **Bugs found on the Mac and fixed**: the hard-link count was read from the Linux offset of `struct stat`, which made every ordinary file look hard-linked and so editable in the link editor (data-safety); the self-signed certificate of the file share failed to load (`EphemeralKeySet` is refused on macOS); an install reached through a link under `/var` was listed under a second root. The tests now pin the invariant number format, and the end-to-end sandbox sits in `/tmp` on macOS, where the panels show the whole path.
- **Known, not fixed**: a project folder under a link such as `/tmp` gets build errors reported under the resolved `/private/tmp` path, so the errors list names a path that differs in spelling from the open file. The file is the same; only the spelling differs.
- **Not run on a Mac yet**: the keyboard and mouse input through Terminal.app, the interrupt shield (Ctrl+C while a program runs in the lent terminal), the Automation prompt of the launcher, eject and mount of real disks, a voice recording through ffmpeg, and the file clipboard between iTerminal and Finder.

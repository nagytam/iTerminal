# Embedded terminal pane

A shell in a pane under the file panels, on a pseudo-terminal. It is the third stage of the plan in
[terminal-emulator.md](terminal-emulator.md); the emulator it draws from is specified there.

## Layers

| Layer | Where | Role |
| --- | --- | --- |
| Emulator | `iConsole/Emulation/` | Pure: text in, screen and scrollback out. `Feed` is the only entry point. |
| SGR parser | `iConsole/Helper/AnsiSgr.cs` | Shared with `AnsiText`, so the log view and the pane read colours the same way. |
| Pseudo-terminal | `iConsole/Pty/`, `iConsole/Interop/LibcPseudoTerminal.cs` | Starts a program on a pty and moves bytes. `IPseudoTerminalService` is the seam the pane uses. |
| Pane | `iTerminal.Core/Controls/Terminals/EmbeddedTerminalPane.cs` | Owns one session, draws the screen, forwards keys. |
| Key encoder | `iTerminal.Core/Controls/Terminals/TerminalKeyEncoder.cs` | Pure: a `KeyEvent` to the bytes a program reads. |
| Toggle | `iTerminal.Core/Commands/ToggleEmbeddedTerminalCommand.cs`, `Content.ToggleEmbeddedTerminal` | Ctrl+Shift+P. |

## Linux back end

- `posix_openpt`, `grantpt`, `unlockpt` and `ptsname_r` make the pair. The master is opened `O_CLOEXEC`.
- `posix_spawnp` starts the program with `POSIX_SPAWN_SETSID`. Its file actions open the slave as descriptor 0, then
  copy it to 1 and 2. The open happens after the new session starts, so the slave becomes the controlling terminal:
  Ctrl+C reaches the program as SIGINT, and job control works. A test checks this (`CtrlC_InterruptsTheProgram...`).
- One reader thread owns the master. It reads until the slave closes, reaps the program with `waitpid(WNOHANG)`, closes
  the master and then calls the exit callback.
- One writer thread takes input and resizes from a queue. The key handler never waits on the kernel's input buffer.
- `Dispose` sends SIGHUP, and SIGKILL after 500 ms if the program is still there.
- The libc calls use `DllImport`, because the project does not allow unsafe code. The constants are for glibc on x86-64 and arm64.

Windows has no back end yet. `PseudoTerminalService.IsSupported` is false there, and the pane shows a line saying so.

## The pane

- **Session.** The shell comes from `InteractiveShellCommand.ChooseLaunch()`, so it runs where the focused panel is: a local
  folder, a Docker container or an SSH host. One session runs at a time. Hiding the pane keeps it running.
- **Threads.** Output arrives on the reader thread. It is decoded (a character may span two reads) and fed to the emulator
  under `_screenLock`. The pane never touches the control tree there: it sets a flag, and `OnIdle` calls `StateHasChanged`.
  `Draw` copies the visible rows under the same lock, so the render thread never reads a grid that `Feed` is changing.
- **Drawing.** Runs of cells with one style become one `ConxelString` each. Palette colours map through `AnsiText.FromIndex`,
  24-bit colours through `AnsiText.Nearest`. Reverse video and the cursor swap the two colours; bold, italic, underline and
  strikethrough pass through.
- **Keys.** Every key goes to the program except the toggle (Ctrl+Shift+P, which returns `false` so the content handles it),
  and Shift+PageUp and Shift+PageDown, which scroll the scrollback. Any key sent to the program returns to the live screen.
  After the program exits the last row says so, and Enter starts a new shell.
- **Size.** The pane takes two fifths of the height (at least four rows) above the bottom bar. A layout change resizes the
  emulator and the program's window.
- **Not in the pane.** Focus cannot move from the pane to a file panel without hiding the pane, because Tab goes to the
  shell. Tab cycling does not include the pane. Application cursor mode, the mouse and bracketed paste are not supported,
  as the spec says.

## Tests

- `iConsole.Test/Emulation/`, `iConsole.Test/Helper/AnsiSgrTest.cs`: the emulator rules in the spec.
- `iConsole.Test/Pty/LinuxPseudoTerminalTest.cs`: real programs on a pty (output, exit code, input, Ctrl+C, resize,
  dispose). They are Linux-only and inconclusive elsewhere.
- `iTerminal.Core.Test/Controls/Terminals/EmbeddedTerminalPaneTest.cs` and `TerminalKeyEncoderTest.cs`: the pane with a fake
  pseudo-terminal service, so no process starts.

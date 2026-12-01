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
| Toggle | `iTerminal.Core/Commands/ToggleEmbeddedTerminalCommand.cs`, `Content.ToggleEmbeddedTerminal` | Ctrl+Shift+P: opens the shell in the bottom slot, or leaves it. |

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

## Windows back end

- `CreatePipe` makes the input and output pipes, and `CreatePseudoConsole` (ConPTY) joins them to a console. The parent's
  copies of the console-side pipe ends are closed at once.
- `CreateProcessW` starts the program with the pseudo-console in its `STARTUPINFOEX` attribute list. The environment is the
  inherited one plus the changes, as a sorted UTF-16 block.
- The writer thread owns the input pipe and the console. It is the only thread that writes, resizes, or closes the console.
- A waiter thread records the exit code when the program ends, waits until the output has been quiet for 200 ms (at most
  3 s), then asks the writer to close the console. The console renders on a timer, so closing it at once dropped the last
  text the program wrote. Closing the console ends the output, so the reader reports the exit.
- `Kill` and `Dispose` call `TerminateProcess`. Windows has no SIGHUP equivalent here. The waiter closes the process
  handle under the same lock that guards the terminate call, so a handle is never used after it closes.
- Available on Windows 10 version 1809 (build 17763) and later. Earlier systems get the unavailable message.
- Verified by the Windows CI job only (`WindowsPseudoTerminalTest`); the Linux development machine cannot run it.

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
  After the program exits the last row says so, and Enter starts a new shell. The arrows, Home and End follow the program's
  application cursor mode (DECCKM): SS3 when it is on, CSI when it is off, and CSI with a parameter when a modifier is held.
- **Answers.** The emulator's replies to the program's questions (cursor position, device attributes, device status) are
  written back to the program's input. They are written by the reader thread under the screen lock, and only queue bytes.
  A question asked before the terminal is assigned is answered right after the start, so it is not lost.
- **Where it sits.** The pane is one of the three modes of the bottom slot, with the AI prompt and the command line
  (`BottomBarMode.Shell`, `Content`). Ctrl+B cycles AI prompt, command line, shell and back (`Content.CycleBottomBarMode`). Only
  one is on screen. Ctrl+Shift+P opens the shell from either bar, and with the shell focused returns to the bar it came from.
  Ctrl+B is not taken from the shell, which needs it for the readline key; leave the shell with Ctrl+Shift+P first.
  A workspace saves the shell as `WorkspaceBar.Shell`. The shell is two fifths of the height (at least four rows). A layout
  change resizes the emulator and the program's window.
- **Not in the pane.** Focus cannot move from the pane to a file panel without hiding the pane, because Tab goes to the
  shell. Tab cycling does not include the pane. The mouse and bracketed paste are not supported, as the emulator spec says.

## Tests

- `iConsole.Test/Emulation/`, `iConsole.Test/Helper/AnsiSgrTest.cs`: the emulator rules in the spec, and the replies
  (`TerminalEmulatorQueriesTest`).
- `iConsole.Test/Pty/LinuxPseudoTerminalTest.cs`: real programs on a pty (output, exit code, input, Ctrl+C, resize,
  dispose, and a cursor position answer that reaches the program). They are Linux-only and inconclusive elsewhere.
- `iTerminal.Core.Test/Controls/Terminals/EmbeddedTerminalPaneTest.cs` and `TerminalKeyEncoderTest.cs`: the pane with a fake
  pseudo-terminal service, so no process starts.
- `iTerminal.Core.Test/Controls/Contents/ContentBehaviourTest.cs` (the `CreateWithShell` tests): Ctrl+B visits the three modes in
  turn, the shell keeps its session while hidden, Ctrl+Shift+P returns to the bar it came from, and the full-screen log hides it.

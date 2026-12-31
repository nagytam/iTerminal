# XAML application: parity with the original

The XAML application (`iTerminal`, `iTerminal.Presentation.Xaml`) is to match the original's window frames, hot keys and
layout. This list records only what is still open. The original application was removed from the tree; it is in git history
at commit `f5e810fe`. Last checked against `main` (61bf425c) on 2026-12-31 by reading the source; nothing was run.

## Open: panels and main screen

- The file panel has no type-to-search: printable keys go to the command line.
- Going up leaves the cursor on the first row, not on the folder just left.
- A local panel does not show changes made by other programs until Ctrl+R.
- Verify after copy and the free-space guard do not apply to every transfer (see `mc-parity.md`, item 17).
- Undo covers only the last single rename (see `mc-parity.md`, item 3).
- A message line and a command line appear above the key bar while there is something on them; the original has neither there.
- Whether the widgets' and the dialogs' own commands all have descriptions for F1 help and the command palette is unchecked.

## Open: dialogs

- The layout differences still open are listed in [dialog-parity.md](dialog-parity.md).
- Some dialog strings are English only (for example the footers of Location and Go to line).
- Self-drawn pages (environment variables, contacts, benchmark, workspaces, voice recorder, scanner, mail, permissions,
  start-up warnings) declare only a `DrawingSurface` in `.xaml`; laying them out in markup is open if wanted.
- The to-do dialog never shows its empty-list text or column titles while there are no tasks, as the original did not
  (unverified).

## Open: decisions

- Tools has separate Stopwatch, Timers, Alarms and World clock dialogs that the original did not: there the one Watch
  dialog held all four as tabs. They are kept until someone decides to drop them.

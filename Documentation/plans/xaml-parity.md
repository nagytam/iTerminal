# XAML application: parity with the original

The XAML application (`iTerminal.Xaml`, `iTerminal.Presentation.Xaml`) is to match the original's window frames, hot keys and
layout, rewritten in XAML. This list records what is known to differ. An area is done when its screens have been compared side
by side with the original.

## Done

- Global hot keys.
- Menu bar: the File, Edit, Navigate, Tools, Development and Help menus with the original's entries, order and key labels.
- Find Files: the *Larger MB* and *Older days* fields.
- Panels: the frame with the centred path, the name, size, date and time columns, the scrollbar, the entry and mark counts in
  the bottom frame, the line about the row under the cursor, and marked rows in yellow.
- Menu bar indicators: clock, connection, audio, battery, tasks, quotes, weather and keyboard layout, placed by the original's rules.
- AI bar: one line saying why while no model answers, otherwise the framed box; Tab reaches it after the right panel.
- Bottom line: the clickable function-key bar with its Shift, Ctrl and Alt layers, fitted on narrow screens as the original's.

## Open: main screen

- Panels: no file count for a folder under the cursor, no disguise warning text, and no Brief (column) listing to compare.
- Function-key bar: no area name and key hints while a dialog, the AI bar or the shell has the focus.
- A message line and a command line appear above the key bar while there is something on them; the original has neither there.
- Bottom bars: no Ctrl+B cycle or Ctrl+Shift+F switch between the AI bar, a terminal bar and a shell.
- Command log panel (Ctrl+Shift+O) and the file context menu (Menu key) are missing.
- F1 help is a short fixed list, not the commands of the current context.
- The user's `keymap.json` is not applied to the XAML commands.
- No splash screen or screen saver (not yet compared).

## Open: dialogs

None has been compared side by side for frame, size, field order and keys.

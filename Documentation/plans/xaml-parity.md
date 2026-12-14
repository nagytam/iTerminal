# XAML application: parity with the original

The XAML application (`iTerminal.Xaml`, `iTerminal.Presentation.Xaml`) is to match the original's window frames, hot keys and
layout, rewritten in XAML. This list records what is known to differ. An area is done when its screens have been compared side
by side with the original.

## Done

- Global hot keys.
- Menu bar: the File, Edit, Navigate, Tools, Development and Help menus with the original's entries, order and key labels.
- Find Files: the *Larger MB* and *Older days* fields.

## Open: main screen

- Panels: no size, date and time columns, no scrollbar, no entry count in the bottom frame, no "Up to:" information lines.
- Menu bar: no indicators (tasks, mute, online, battery, weather, quotes, clock).
- Bottom line: the original's clickable function-key bar with its Shift, Ctrl and Alt layers is a fixed line of text.
- AI bar: not framed, and hidden until a model answers; no Ctrl+B cycle or Ctrl+Shift+F switch.
- Command log panel (Ctrl+Shift+O) and the file context menu (Menu key) are missing.
- F1 help is a short fixed list, not the commands of the current context.
- The user's `keymap.json` is not applied to the XAML commands.
- No splash screen or screen saver (not yet compared).

## Open: dialogs

None has been compared side by side for frame, size, field order and keys.

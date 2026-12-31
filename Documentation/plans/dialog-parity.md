# Dialog parity: open differences

The XAML dialogs were compared with those of the original application at 140 by 40. The original has since been removed
from the tree (it is in git history at `f5e810fe`), so this file lists only the differences that are still open. Dialogs
that matched, differed by seeded data only, or differ by a decision of the user are not listed. Last checked against
`main` (61bf425c) on 2026-12-31 by reading the source; nothing was run or compared on screen.

| Dialog | Open difference | Checked |
|---|---|---|
| Packages (Alt+F8) | The footer key bar differs from the original's. | unverified |
| Terminal (F2), 4-Command page | Keeps a run list above the text viewer of the details; the original has only the details. | unverified |
| Signature (Ctrl+Shift+F7) | The status text is plain; the original's is coloured. | unverified |
| Task manager (F9) | The footer title shows the task count; the original's does not. | unverified |
| Editor replace (Ctrl+R) | *Replace all* is Space or a click; in the original it is Enter. | source |
| F1 help | F1 inside the help does nothing; the original beeps. | source |
| Streams and attributes | The original's title carries a "— Streams" tab label; the XAML dialog names the file in its body. | unverified |
| Folder selector (Ctrl+F1) | The Drives, Recent, Places and SMB pages show different rows and buttons; the FTP/SFTP page's row format and empty text differ. | unverified |
| AI manager (Ctrl+F2) | The ported header rows have not been checked on screen against the original. | unverified |

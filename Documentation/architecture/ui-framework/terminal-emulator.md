# Terminal emulator core (`iConsole/Emulation/`)

This is the specification for the pure terminal emulator that the embedded terminal pane will use. It is written
before the code so that every behaviour the pane depends on is decided here, and the tests are written from it.

The embedded pane is built in three stages:

1. **Emulator core** (this spec): a parser and screen model in `iConsole/Emulation/`. It consumes decoded text and
   has no process, no console and no UI.
2. **Pseudo-terminal backends**: ConPTY on Windows and a pseudo-terminal on Linux, with UTF-8 decoding into the core.
3. **Pane control and wiring** into `iTerminal.Core`, with its hot key and its placement under the file panels.

Nothing in this spec changes `iConsole.Display.Color`, `Conxel`, `TextWidth`, or the renderer.

**Status.** All three stages are built on Linux: the emulator and `AnsiSgr` in `iConsole/Emulation/` and `iConsole/Helper/AnsiSgr.cs`,
the pseudo-terminal in `iConsole/Pty/` (a pty on Linux, ConPTY on Windows 10 1809 and later), and the pane in
`iTerminal.Core/Controls/Terminals/EmbeddedTerminalPane.cs`. See
[embedded-terminal.md](embedded-terminal.md) for the pane, its keys and the back end.

## Scope

**In:** the grid; cursor; scroll region; origin mode; autowrap; the primary and alternate buffers; a scrollback;
tab stops at the default 8 columns; SGR attributes and colours; the editing and erase sequences listed in
[Sequences](#sequences); the DEC special-graphics charset; surrogate pairs; resize; a value-comparable snapshot.

**Out (ignored, with no state change):** mouse modes; DECSCUSR (cursor shape); OSC 8 hyperlinks; the window title as
state; IRM and REP; HTS and TBC (tab stops stay at 8); bracketed paste; RIS; the GR character set; 8-bit C1 controls
other than those listed in [C1 controls](#c1-controls); and every other mode. A later stage that needs one of these
adds it with its own spec change.

## Public API

```csharp
namespace iConsole.Emulation;

public sealed class TerminalEmulator
{
    public TerminalEmulator(int columns, int rows);
    public int Columns { get; }
    public int Rows { get; }
    public void Feed(string text);            // the only way text enters
    public void Resize(int columns, int rows);
    public IReadOnlyList<EmulatorCell[]> Screen { get; }      // live view of the active buffer's rows
    public IReadOnlyList<EmulatorRow> Scrollback { get; }     // oldest first
    public TerminalEmulatorState Snapshot();                  // a value-comparable copy
}
```

- `Feed` and `Resize` are the only mutators. The class is single-threaded.
- `Screen` is a live view. It is valid only until the next `Feed` or `Resize`. Stage 3 copies the visible rows
  before drawing; it never reads `Screen` on the render thread while `Feed` runs elsewhere.
- `EmulatorRow` is a sealed class wrapping an `EmulatorCell[]`, with `Equals` comparing cell by cell. Tests compare
  scrollback rows with `Equals`, never with reference equality.
- `TerminalEmulatorState` is a sealed class with a value-comparing `Equals` (see [Snapshot](#snapshot)).

## Colour

`EmulatorColor` is a struct with three kinds: `Default`, `Palette` (an index from 0 to 255) and `Rgb` (24 bits).

Stage 3 maps an `EmulatorColor` to `iConsole.Display.Color` (the 16-value enum) by the nearest RGB distance, with
palette indexes 0 to 15 mapped to their standard values and the 256-colour cube and grey ramp converted the same way.
This is the decision made for option A: the public `Color` and `Conxel` types stay as they are, so truecolour output
is approximated. `AnsiText`, the log view, also maps to `Color`.

## SGR: one parser for both consumers

`iConsole/Helper/AnsiSgr.cs` (new, static) owns every SGR parameter rule, so `AnsiText` and the emulator share one
parser. It does not own any state.

`AnsiSgr.Parse(string parameters)` returns `IReadOnlyList<SgrChange>`, where `SgrChange` is a `readonly record struct`
with a `Kind`:

| Kind | Fields | Codes |
| --- | --- | --- |
| `Reset` | | 0 |
| `Attribute` | `Flag` (`Bold`, `Dim`, `Italic`, `Underline`, `Blink`, `Reverse`, `Hidden`, `Strikethrough`), `On` | 1–5, 7–9 set; 21 sets `Underline`; 22 clears `Bold` and `Dim`; 23, 24, 25, 27, 28, 29 clear the matching flag |
| `ForegroundPalette` | `Index` | 30–37 (index 0–7), 90–97 (index 8–15) |
| `BackgroundPalette` | `Index` | 40–47 (index 0–7), 100–107 (index 8–15) |
| `ForegroundDefault` / `BackgroundDefault` | | 39 / 49 |
| `ForegroundRgb` / `BackgroundRgb` | `Rgb` | 38;2;r;g;b and 48;2;r;g;b |
| `ForegroundPalette` / `BackgroundPalette` | `Index` | 38;5;n and 48;5;n (the 256-colour form) |

- Both the semicolon form and the colon form (`38:2::r:g:b`, `38:5:n`) parse. An empty parameter means 0.
- An unknown code produces no change. A truncated extended colour (`38;5` with no index) produces no change.
- Overline (53, 55) is not parsed; it produces no change.
- Parameters above 255 for a palette index, or above 255 for an RGB component, are clamped to 255.

`AnsiText.Apply` calls `AnsiSgr.Parse` and maps each change onto its own `Style` and `Color` (its existing mapping,
which folds 256 and RGB colours to the nearest of the 16). Its behaviour and its public API do not change, and its
existing tests in `iConsole.Test/Controls/LogHighlightingAndLayoutTest.cs` must pass unchanged.

The emulator applies each change to its pen: `Reset` restores the default pen; `Attribute` sets or clears the flag;
the colour kinds set the foreground or background.

## Cells and the grid

`EmulatorCell` is a struct: a `char`, a set of attribute flags (the eight in the table above), a foreground and a
background `EmulatorColor`. Its size is about 20 bytes. A test asserts that
`System.Runtime.CompilerServices.Unsafe.SizeOf<EmulatorCell>()` is at most 24.

Wide characters follow `TextWidth`:

- A wide BMP character occupies its cell followed by `TextWidth.Continuation`. The continuation is never printed.
- A wide non-BMP character (most emoji) occupies two cells holding its high and low surrogate, as `TextWidth`
  describes. Those two cells are treated as a wide pair for every rule below.
- A zero-width character is dropped.
- A narrow non-BMP character is stored as `TextWidth.Replacement`.
- Layout uses `TextWidth.ToCells`.

**Wide-pair invariant.** After every operation (printing, erase, insert, delete, scrolling, resize), each wide
character is followed directly by its partner (a continuation, or the low surrogate), and each partner follows a wide
character. Any cell that breaks this is replaced by a space. This one rule covers every split: overwriting half of a
pair, `ICH`, `DCH`, `ECH`, `EL`, `ED`, `IL`, `DL`, scrolling, and resize.

**Wide character that does not fit.** At the last column, with autowrap on, a wide character wraps first. With
autowrap off, it is not written and the cursor does not move.

## Cursor and pending wrap

- Printing in the last column sets a **pending-wrap** flag and leaves the cursor in the last column. The next
  printable character wraps to the next line first, when autowrap is on. Any cursor movement clears the flag.
- `CUU`, `CUD`, `CUF`, `CUB`, `CNL`, `CPL`, `CHA`, `CUP`, `HVP`, `VPA` each clear the flag.
- A horizontal tab (`HT`) stops at the last column.
- Column movement never passes the screen edge, even with origin mode.

**Origin mode (DECOM, `?6`).** Off: the cursor's rows are relative to the screen, and movement clamps to the screen.
On: rows are relative to the top of the scroll region, and `CUP`, `HVP`, `VPA`, `CUU` and `CUD` clamp to the scroll
region. Setting origin mode homes the cursor to the top-left of the region.

## Scroll region and scrolling

`DECSTBM` (`CSI t ; b r`) sets the region. Omitted parameters mean the top row and the bottom row. If the top is at
or past the bottom, the sequence is ignored. A valid sequence homes the cursor (to the region's top-left when origin
mode is on, to 1,1 otherwise).

- `LF`, `VT`, `FF`, `IND` and `NEL` at the region's bottom row scroll the region up; elsewhere they move the cursor
  down. `LF`, `VT` and `FF` keep the column (there is no implicit carriage return). `NEL` also moves to column 0.
- `RI` at the region's top row scrolls the region down; elsewhere it moves the cursor up.
- `SU` and `SD` scroll the region.
- A row leaves the screen into [Scrollback](#scrollback) only when the region is the full screen **and** the primary
  buffer is active. The alternate buffer never feeds the scrollback.

**Erase colour.** Every blank cell made by erasing, by scrolling, by `IL`, `DL`, `ICH`, `DCH` and `ECH` takes the
current background colour, with the default foreground and no attributes (the xterm "background colour erase"
behaviour).

## Erase and edit

| Sequence | Behaviour |
| --- | --- |
| `ED 0` / `ED 1` / `ED 2` | From the cursor to the end / from the start to the cursor / the whole screen |
| `ED 3` | Clears the screen and the scrollback |
| `EL 0` / `EL 1` / `EL 2` | Cursor to end of line / start of line to cursor / whole line |
| `ECH n` | Blanks `n` cells from the cursor (default 1), without moving the cursor |
| `ICH n` | Inserts `n` blanks at the cursor, shifting the rest of the line right; cells pushed past the margin are lost |
| `DCH n` | Deletes `n` cells at the cursor, shifting the rest of the line left, filling the end with blanks |
| `IL n` / `DL n` | Inserts / deletes `n` lines at the cursor row, within the scroll region |

Default parameters: any count or position parameter that is omitted or 0 means 1, except `CUP` and `HVP`, where
omitted or 0 means 1 for each coordinate.

## Modes

| Mode | Name | Behaviour |
| --- | --- | --- |
| `?1` | DECCKM | Application cursor keys: a key encoder sends the arrows, Home and End as `ESC O` (SS3) rather than `CSI`. Off by default. Read with `ApplicationCursorKeys` |
| `?6` | DECOM | Origin mode, as above |
| `?7` | DECAWM | Autowrap; on by default |
| `?25` | DECTCEM | Cursor visible; on by default |
| `?47` | | Switches to the alternate buffer. Does not clear it, and does not save the cursor |
| `?1047` | | Switches to the alternate buffer and clears it on entry. Clears it again when leaving |
| `?1049` | | Saves the cursor and pen, switches to the alternate buffer, clears it on entry; on leaving, switches back and restores the saved cursor and pen |

Entering the alternate buffer keeps the primary buffer's contents and scroll region. Leaving restores the primary
buffer as it was. Each buffer has its own grid, and the scroll region is per buffer.

Any other private mode is ignored.

## Saved cursor

`ESC 7` (DECSC), `CSI s` and the save part of `?1049` save: the cursor position, the pen (attributes and colours),
the pending-wrap flag, the origin mode, and the charset designation. `ESC 8` (DECRC) and `CSI u` restore all of them.

A restored row or column is clamped to the current screen; a restored pending-wrap flag is restored as it was. The
saved state is kept per buffer. Resize clamps it (see [Resize](#resize)).

## Charset

- `ESC ( 0` and `ESC ( B` designate the G0 set to DEC special graphics or ASCII. `ESC ) 0` and `ESC ) B` designate G1.
- `SO` (0x0E) invokes G1 into the active set; `SI` (0x0F) invokes G0.
- A printed character uses the active set. Under DEC special graphics, the characters 0x5F to 0x7E map as in the
  table below; other characters print as they are.

DEC special graphics (0x5F to 0x7E):

| Code | Glyph | Code | Glyph | Code | Glyph | Code | Glyph |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0x5F | (space) | 0x68 | ␤ | 0x71 | ─ | 0x7A | ≥ |
| 0x60 | ◆ | 0x69 | ␋ | 0x72 | ⎼ | 0x7B | π |
| 0x61 | ▒ | 0x6A | ┘ | 0x73 | ⎽ | 0x7C | ≠ |
| 0x62 | ␉ | 0x6B | ┐ | 0x74 | ├ | 0x7D | £ |
| 0x63 | ␌ | 0x6C | ┌ | 0x75 | ┤ | 0x7E | · |
| 0x64 | ␍ | 0x6D | └ | 0x76 | ┴ | | |
| 0x65 | ␊ | 0x6E | ┼ | 0x77 | ┬ | | |
| 0x66 | ° | 0x6F | ⎺ | 0x78 | │ | | |
| 0x67 | ± | 0x70 | ⎻ | 0x79 | ≤ | | |

Other sets are not supported. `ESC ( <other>` is ignored.

## Surrogates

A high surrogate that ends a `Feed` call is held in the state, and it is part of the snapshot. The next `Feed` call
supplies the low surrogate, and the pair then prints as one wide character. If the next character is not a low
surrogate, the held high surrogate prints as `TextWidth.Replacement`, and the new character is processed normally.
A lone low surrogate prints as `TextWidth.Replacement`.

## C0 and C1 controls

**C0.** `BEL` is ignored. `BS` moves left one column (stopping at column 0). `HT` moves to the next tab stop.
`LF`, `VT`, `FF` are as described under [Scroll region](#scroll-region-and-scrolling). `CR` moves to column 0.
`SO` and `SI` are as described under [Charset](#charset). `CAN` (0x18) and `SUB` (0x1A) abort the current sequence
and print nothing. `ESC` inside a CSI or OSC aborts that sequence and starts a new escape sequence.

**C1.** Only these are defined; the others from U+0080 to U+009F are ignored:

| Char | Name | Behaviour |
| --- | --- | --- |
| U+0084 | IND | As `ESC D` |
| U+0085 | NEL | As `ESC E` |
| U+008D | RI | As `ESC M` |
| U+009B | CSI | Starts a control sequence |
| U+009C | ST | Ends an OSC or a string |
| U+009D | OSC | Starts an operating-system command |

## Sequences

Everything in this list is handled. Anything not listed is parsed and ignored with no state change, except that a
DCS, SOS, PM or APC sequence is skipped up to its ST so its payload is never printed.

- **Escape:** `ESC D`, `ESC E`, `ESC M`, `ESC 7`, `ESC 8`, `ESC (` and `ESC )` designations.
- **CSI cursor:** `A` (CUU), `B` (CUD), `C` (CUF), `D` (CUB), `E` (CNL), `F` (CPL), `G` (CHA), `H` and `f` (CUP and
  HVP), `d` (VPA), `s` and `u` (save and restore cursor).
- **CSI erase and edit:** `J` (ED), `K` (EL), `X` (ECH), `@` (ICH), `P` (DCH), `L` (IL), `M` (DL).
- **CSI scroll:** `r` (DECSTBM), `S` (SU), `T` (SD).
- **CSI SGR:** `m`.
- **CSI modes:** `h` and `l` with the private modes in [Modes](#modes).
- **CSI queries:** `c` (DA1, answered `CSI ? 62 ; 22 c`), `CSI > c` (DA2, answered `CSI > 0 ; 95 ; 0 c`), `5n` (answered
  `CSI 0 n`) and `6n` (CPR, answered with the one-based cursor position, as in [Replies](#replies)).
- **OSC:** `0` and `2` (the title is parsed and discarded). An OSC ends at BEL, at `ESC \`, or at U+009C.

## Replies

A program asks the terminal questions and waits for the answers: the cursor position (`CSI 6 n`), the device status
(`CSI 5 n`) and the device attributes (`CSI c`, `CSI > c`). The emulator does not write anything itself. Each answer is
queued, and `TakeResponses()` returns the queued text and clears it, so the owner writes it to the program's input, in
order. The emulator never reads the program's input.

- The cursor position is one-based. In origin mode it counts from the top margin, as xterm does.
- A question changes no state: the grid, the cursor and the pen are as they were before it.

## Parser limits

- An OSC longer than 4,096 characters is discarded until its terminator.
- A CSI with more than 32 parameters, or a parameter above 65,535, is discarded to its final byte.
- After a discard the parser returns to the ground state.
- A `Feed` call of any length is accepted. Stage 3 calls it off the render and key paths, because a large call can
  exceed the 200 ms budget.

## Resize

`Resize(columns, rows)` applies to **both** buffers.

- Each row keeps its leftmost columns and is padded with blanks (default colours) or truncated.
- A wide pair cut at the new right edge is repaired by the wide-pair invariant.
- Rows are truncated or padded at the bottom; the top rows are kept.
- The cursor, the saved cursor of each buffer, and the held surrogate are clamped to the new size.
- The scroll region of each buffer resets to the full screen.
- The pending-wrap flag is cleared.
- The scrollback is unchanged.

## Scrollback

The scrollback holds at most 5,000 rows, oldest first. When it is full, the oldest row is dropped. Rows are added
only as in [Scroll region](#scroll-region-and-scrolling). `ED 3` clears it.

At 200 columns, the worst case is 5,000 rows × 200 cells × about 20 bytes, which is about 20 MB. A fresh session
holds far less, because rows are stored only when they leave the screen.

## Snapshot

`Snapshot()` returns a sealed `TerminalEmulatorState`. Its `Equals` compares, by value:

- the active grid, cell by cell;
- the cursor (row, column, visible);
- the pen (attributes and both colours);
- the pending-wrap flag;
- the saved cursor state of the active buffer;
- the scroll region;
- the charset state (G0, G1, the active set);
- the held high surrogate;
- the modes: origin mode, autowrap, cursor visible, alternate buffer;
- the number of rows in the scrollback.

The title is not part of the snapshot. The scrollback rows are not compared by the snapshot; tests compare them with
`EmulatorRow.Equals`.

## Threading

`TerminalEmulator` is single-threaded. `Feed` and `Resize` are the only mutators. The renderer must not read `Screen`
while `Feed` runs; Stage 3 copies the rows it needs before drawing.

## Tests

Tests live in `iConsole.Test`. Each rule above has a test that fails if the rule is removed.

- `iConsole.Test/Helper/AnsiSgrTest.cs`: every row of the SGR table, the colon forms, the default parameter, a
  truncated extended colour, the clamp, and an unknown code producing no change.
- `iConsole.Test/Controls/LogHighlightingAndLayoutTest.cs`: the existing `AnsiText` tests, unchanged.
- `iConsole.Test/Emulation/EmulatorColorTest.cs`: the three kinds and their equality.
- `iConsole.Test/Emulation/EmulatorCellTest.cs`: the size bound.
- `iConsole.Test/Emulation/EmulatorScreenTest.cs`: erase colour; scrolling into the scrollback only on the full-screen
  primary buffer; the wide-pair invariant after each operation; resize.
- `iConsole.Test/Emulation/TerminalEmulatorTest.cs`: pending wrap; autowrap on and off; default parameters for each
  sequence in the tables; SGR 0–9, 38;5, 38;2 and the colon forms setting the pen and the cell attributes; origin
  mode clamping; DECSTBM with the ignored case; DECSC and DECRC including the pending-wrap flag; the C1 forms; OSC
  with BEL and with ST; the length limits; charset designation, SO and SI, and the DEC special-graphics table; a
  surrogate split across two `Feed` calls; a DCS payload not printed; and an unknown sequence leaving the snapshot
  equal to the one taken before it, while a known sequence makes it unequal.
- `iConsole.Test/Emulation/TerminalEmulatorModesTest.cs`: `?47`, `?1047`, `?1049`, `?6`, `?7`, `?25`, each checked
  through the snapshot's modes.

Run with `dotnet test iConsole.Test/iConsole.Test.csproj`.

## Not in this spec

The mouse, cursor-shape, hyperlink, title-state and bracketed-paste features listed under
Scope. Each of those needs its own spec change before it is built.

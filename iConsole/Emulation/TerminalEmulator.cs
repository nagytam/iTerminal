using System.Text;
using iConsole.Display;
using iConsole.Helper;

namespace iConsole.Emulation;

/// <summary>
/// A pure VT/xterm screen model: it reads decoded text and keeps the grid, the cursor, the pen and the scrollback. It
/// has no process, console or UI. The behaviour is specified in Documentation/architecture/ui-framework/terminal-emulator.md.
/// </summary>
/// <remarks>Single-threaded. <see cref="Feed"/> and <see cref="Resize"/> are the only mutators.</remarks>
public sealed partial class TerminalEmulator
{
    private const int MaxScrollback = 5000;
    private const int MaxOscLength = 4096;
    private const int MaxCsiParameters = 32;
    private const int MaxCsiParameterValue = 65535;

    private enum ParserState
    {
        Ground,
        Escape,
        EscapeDesignateG0,
        EscapeDesignateG1,
        EscapeIntermediate,
        CsiEntry,
        CsiParameter,
        Osc,
        OscEscape,
        SkipString,
        SkipStringEscape,
    }

    private ParserState _state = ParserState.Ground;
    private readonly StringBuilder _csiParameters = new();
    private readonly StringBuilder _oscText = new();
    private char _csiPrivate;
    private bool _csiIgnored;
    private bool _oscOverflow;
    private char? _heldHighSurrogate;

    private readonly List<EmulatorRow> _scrollback = [];

    public TerminalEmulator(int columns, int rows)
    {
        Columns = Math.Max(1, columns);
        Rows = Math.Max(1, rows);
        _primary = new EmulatorBuffer(Columns, Rows);
        _alternate = new EmulatorBuffer(Columns, Rows);
        _active = _primary;
    }

    public int Columns { get; private set; }

    public int Rows { get; private set; }

    /// <summary>The active buffer's rows, a live view that is valid only until the next <see cref="Feed"/> or <see cref="Resize"/>.</summary>
    public IReadOnlyList<EmulatorCell[]> Screen => _active.Grid;

    /// <summary>The scrollback, oldest first. It holds at most 5,000 rows.</summary>
    public IReadOnlyList<EmulatorRow> Scrollback => _scrollback;

    /// <summary>The cursor's row, counted from the top of the screen, from 0.</summary>
    public int CursorRow => _row;

    /// <summary>The cursor's column, from 0.</summary>
    public int CursorColumn => _column;

    /// <summary>Whether the cursor is shown (DECTCEM).</summary>
    public bool IsCursorVisible => _cursorVisible;

    /// <summary>True when the program asked for application cursor keys (DECCKM, <c>?1</c>): the arrows and Home and End are sent as SS3.</summary>
    public bool ApplicationCursorKeys => _applicationCursorKeys;

    /// <summary>Feeds decoded text into the emulator. Any length is accepted; the caller keeps large calls off the render path.</summary>
    public void Feed(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var character in text)
        {
            Process(character);
        }
    }

    private void Process(char character)
    {
        if (_heldHighSurrogate is char high)
        {
            _heldHighSurrogate = null;
            if (_state == ParserState.Ground && char.IsLowSurrogate(character))
            {
                PrintRune(new Rune(high, character));
                return;
            }

            // The held high surrogate had no partner: it prints as a replacement, and this character is processed normally.
            PrintRune(new Rune(TextWidth.Replacement));
        }

        switch (_state)
        {
            case ParserState.Ground:
                ProcessGround(character);
                break;
            case ParserState.Escape:
                ProcessEscape(character);
                break;
            case ParserState.EscapeIntermediate:
                // An escape sequence with intermediate bytes (ESC # 8, ESC SP F) ends at its final byte, which is ignored.
                if (character is < ' ' or > '/')
                {
                    _state = character == '\u001b' ? ParserState.Escape : ParserState.Ground;
                    if (_state == ParserState.Escape) ProcessEscape(character);
                }
                break;
            case ParserState.EscapeDesignateG0:
                DesignateCharset(character, isG1: false);
                _state = ParserState.Ground;
                break;
            case ParserState.EscapeDesignateG1:
                DesignateCharset(character, isG1: true);
                _state = ParserState.Ground;
                break;
            case ParserState.CsiEntry:
            case ParserState.CsiParameter:
                ProcessCsi(character);
                break;
            case ParserState.Osc:
                ProcessOsc(character);
                break;
            case ParserState.OscEscape:
                if (character == '\\')
                {
                    _state = ParserState.Ground;
                }
                else
                {
                    // ESC inside an OSC ends it, and the ESC starts a new sequence.
                    _state = ParserState.Escape;
                    ProcessEscape(character);
                }
                break;
            case ParserState.SkipString:
                ProcessSkipString(character);
                break;
            case ParserState.SkipStringEscape:
                if (character == '\\')
                {
                    _state = ParserState.Ground;
                }
                else
                {
                    _state = ParserState.Escape;
                    ProcessEscape(character);
                }
                break;
        }
    }

    private void ProcessGround(char character)
    {
        switch (character)
        {
            case '\u001b':
                _state = ParserState.Escape;
                return;
            case < ' ':
            case '\u007f':
                Execute(character);
                return;
            case >= '\u0080' and <= '\u009f':
                ExecuteC1(character);
                return;
        }

        if (char.IsHighSurrogate(character))
        {
            _heldHighSurrogate = character;
            return;
        }

        if (char.IsLowSurrogate(character))
        {
            PrintRune(new Rune(TextWidth.Replacement));
            return;
        }

        PrintRune(new Rune(character));
    }

    private void ProcessEscape(char character)
    {
        switch (character)
        {
            case '\u001b':
                return;
            case '\u0018':
            case '\u001a':
                _state = ParserState.Ground;
                return;
            case < ' ':
                // A C0 control inside an escape sequence is executed, and the sequence goes on.
                Execute(character);
                return;
            case '[':
                ClearCsi();
                _state = ParserState.CsiEntry;
                return;
            case ']':
                _oscText.Clear();
                _oscOverflow = false;
                _state = ParserState.Osc;
                return;
            case 'P' or 'X' or '^' or '_':
                _state = ParserState.SkipString;
                return;
            case '(':
                _state = ParserState.EscapeDesignateG0;
                return;
            case ')':
                _state = ParserState.EscapeDesignateG1;
                return;
            case >= ' ' and <= '/':
                _state = ParserState.EscapeIntermediate;
                return;
            case 'D':
                LineFeed();
                break;
            case 'E':
                LineFeed();
                _column = 0;
                break;
            case 'M':
                ReverseIndex();
                break;
            case '7':
                SaveCursor();
                break;
            case '8':
                RestoreCursor();
                break;
            default:
                // Anything else (ST, keypad modes, unknown escapes) has no state to change.
                break;
        }

        _state = ParserState.Ground;
    }

    private void ProcessCsi(char character)
    {
        switch (character)
        {
            case '\u001b':
                _state = ParserState.Escape;
                return;
            case '\u0018':
            case '\u001a':
                _state = ParserState.Ground;
                return;
            case < ' ':
                Execute(character);
                return;
            case >= '0' and <= '9' or ':' or ';' when _state == ParserState.CsiEntry || _state == ParserState.CsiParameter:
                if (_state == ParserState.CsiEntry) _state = ParserState.CsiParameter;
                if (character == ';' && ++_parameterSeparators >= MaxCsiParameters)
                {
                    _csiIgnored = true;
                }
                _csiParameters.Append(character);
                return;
            case >= '<' and <= '?' when _state == ParserState.CsiEntry:
                _csiPrivate = character;
                _state = ParserState.CsiParameter;
                return;
            case >= '<' and <= '?':
                _csiIgnored = true;
                _state = ParserState.CsiParameter;
                return;
            case >= ' ' and <= '/':
                _csiIgnored = true;
                _state = ParserState.CsiParameter;
                return;
            case >= '@' and <= '~':
                _state = ParserState.Ground;
                DispatchCsi(character);
                return;
            default:
                _state = ParserState.Ground;
                return;
        }
    }

    private int _parameterSeparators;

    private void ClearCsi()
    {
        _csiParameters.Clear();
        _csiPrivate = '\0';
        _csiIgnored = false;
        _parameterSeparators = 0;
    }

    private void ProcessOsc(char character)
    {
        switch (character)
        {
            case '\u0007':
            case '\u009c':
            case '\u0018':
            case '\u001a':
                _state = ParserState.Ground;
                return;
            case '\u001b':
                _state = ParserState.OscEscape;
                return;
        }

        // The title is parsed and discarded, so the text is only kept to stop it at the length limit.
        if (_oscOverflow) return;
        if (_oscText.Length >= MaxOscLength)
        {
            _oscOverflow = true;
            _oscText.Clear();
            return;
        }

        _oscText.Append(character);
    }

    private void ProcessSkipString(char character)
    {
        switch (character)
        {
            case '\u001b':
                _state = ParserState.SkipStringEscape;
                return;
            case '\u009c':
            case '\u0018':
            case '\u001a':
                _state = ParserState.Ground;
                return;
        }
    }

    private void ExecuteC1(char character)
    {
        switch (character)
        {
            case '\u0084':
                LineFeed();
                break;
            case '\u0085':
                LineFeed();
                _column = 0;
                break;
            case '\u008d':
                ReverseIndex();
                break;
            case '\u009b':
                ClearCsi();
                _state = ParserState.CsiEntry;
                break;
            case '\u009d':
                _oscText.Clear();
                _oscOverflow = false;
                _state = ParserState.Osc;
                break;
        }
    }

    /// <summary>The C0 controls. ESC, CAN and SUB are handled by the states that call this.</summary>
    private void Execute(char character)
    {
        switch (character)
        {
            case '\b':
                _pendingWrap = false;
                if (_column > 0) _column--;
                break;
            case '\t':
                _pendingWrap = false;
                _column = Math.Min(Columns - 1, (_column / 8 + 1) * 8);
                break;
            case '\n' or '\v' or '\f':
                LineFeed();
                break;
            case '\r':
                _pendingWrap = false;
                _column = 0;
                break;
            case '\u000e':
                _shiftOut = true;
                break;
            case '\u000f':
                _shiftOut = false;
                break;
            default:
                // BEL, DEL and the other C0 controls have no effect.
                break;
        }
    }
}

using iConsole.Helper;

namespace iConsole.Emulation;

/// <summary>The character set designated to G0 or G1.</summary>
public enum EmulatorCharset
{
    Ascii,

    /// <summary>DEC special graphics: line-drawing characters at 0x5F to 0x7E.</summary>
    Graphics,
}

/// <summary>The pen: the attributes and colours that new characters are printed with.</summary>
public readonly record struct EmulatorPen(SgrAttribute Attributes, EmulatorColor Foreground, EmulatorColor Background);

/// <summary>The cursor, pen, origin mode and charset state that DECSC saves and DECRC restores.</summary>
public readonly record struct EmulatorSavedCursor(
    int Row,
    int Column,
    bool PendingWrap,
    EmulatorPen Pen,
    bool OriginMode,
    EmulatorCharset G0,
    EmulatorCharset G1,
    bool ShiftOut);

using iConsole.Helper;

namespace iConsole.Emulation;

/// <summary>
/// One cell of the screen: a character, its attributes and its two colours. Its size is about 20 bytes, and a test
/// keeps it at 24 or less.
/// </summary>
public readonly record struct EmulatorCell(char Character, SgrAttribute Attributes, EmulatorColor Foreground, EmulatorColor Background)
{
    /// <summary>A blank cell in the default colours.</summary>
    public static EmulatorCell Blank { get; } = new(' ', SgrAttribute.None, EmulatorColor.Default, EmulatorColor.Default);

    /// <summary>A blank cell that keeps the given background: the erase colour of the current pen.</summary>
    public static EmulatorCell BlankWith(EmulatorColor background) => new(' ', SgrAttribute.None, EmulatorColor.Default, background);
}

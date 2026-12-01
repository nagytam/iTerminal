namespace iConsole.Emulation;

public enum EmulatorColorKind : byte
{
    /// <summary>The terminal's own foreground or background.</summary>
    Default,

    /// <summary>An index into the 256-colour palette.</summary>
    Palette,

    /// <summary>A 24-bit colour.</summary>
    Rgb,
}

/// <summary>A colour as the program asked for it, before any mapping to the console's 16 colours.</summary>
public readonly record struct EmulatorColor(EmulatorColorKind Kind, int Value)
{
    public static EmulatorColor Default { get; } = new(EmulatorColorKind.Default, 0);

    public static EmulatorColor Palette(int index) => new(EmulatorColorKind.Palette, Math.Clamp(index, 0, 255));

    public static EmulatorColor FromRgb(int red, int green, int blue) =>
        new(EmulatorColorKind.Rgb, (Math.Clamp(red, 0, 255) << 16) | (Math.Clamp(green, 0, 255) << 8) | Math.Clamp(blue, 0, 255));

    /// <summary>The palette index, for a <see cref="EmulatorColorKind.Palette"/> colour.</summary>
    public int Index => Value;

    public int Red => (Value >> 16) & 0xFF;
    public int Green => (Value >> 8) & 0xFF;
    public int Blue => Value & 0xFF;
}

namespace iConsole.Helper;

/// <summary>The text attributes an SGR sequence can set or clear.</summary>
[Flags]
public enum SgrAttribute : byte
{
    None = 0,
    Bold = 1,
    Dim = 2,
    Italic = 4,
    Underline = 8,
    Blink = 16,
    Reverse = 32,
    Hidden = 64,
    Strikethrough = 128,
}

public enum SgrKind : byte
{
    Reset,
    Attribute,
    ForegroundPalette,
    BackgroundPalette,
    ForegroundDefault,
    BackgroundDefault,
    ForegroundRgb,
    BackgroundRgb,
}

/// <summary>
/// One change an SGR sequence makes to the pen. Only the fields of its <see cref="Kind"/> are meaningful: <see cref="Flag"/>
/// and <see cref="On"/> for <see cref="SgrKind.Attribute"/>, <see cref="Index"/> for the palette kinds, and
/// <see cref="Red"/>, <see cref="Green"/> and <see cref="Blue"/> for the RGB kinds.
/// </summary>
public readonly record struct SgrChange(SgrKind Kind, SgrAttribute Flag = SgrAttribute.None, bool On = false, int Index = 0, int Red = 0, int Green = 0, int Blue = 0);

/// <summary>
/// The one parser for SGR parameters (the part of a CSI sequence between <c>ESC [</c> and <c>m</c>), shared by
/// <see cref="AnsiText"/> and the terminal emulator. It owns no state: it turns parameters into changes, and the
/// caller applies them to its own pen.
/// </summary>
public static class AnsiSgr
{
    /// <summary>
    /// Parses an SGR parameter string such as <c>1;38;5;196</c> or <c>38:2::255:0:0</c>. Both the semicolon and the
    /// colon forms of the extended colours are accepted. An empty string means reset. An unknown code and a truncated
    /// extended colour produce no change. Palette indexes and RGB components are clamped to 0 to 255.
    /// </summary>
    public static IReadOnlyList<SgrChange> Parse(string parameters)
    {
        var changes = new List<SgrChange>();
        if (parameters.Length == 0)
        {
            changes.Add(new SgrChange(SgrKind.Reset));
            return changes;
        }

        var groups = parameters.Split(';');
        var i = 0;
        while (i < groups.Length)
        {
            var subs = groups[i].Split(':');
            var code = Number(subs[0]);

            if (code is 38 or 48 && subs.Length > 1)
            {
                // The colon form keeps its arguments in the same group: 38:5:n, 38:2:r:g:b or 38:2::r:g:b.
                AddExtended(code, subs.Skip(1).Select(Number).ToArray(), changes);
                i++;
                continue;
            }

            if (code is 38 or 48)
            {
                // The semicolon form spreads its arguments over the following groups: 38;5;n or 38;2;r;g;b.
                var rest = groups.Skip(i + 1).Select(Number).ToArray();
                var consumed = ExtendedLength(rest);
                AddExtended(code, rest.Take(consumed).ToArray(), changes);
                i += consumed + 1;
                continue;
            }

            AddSimple(code, changes);
            i++;
        }

        return changes;
    }

    /// <summary>How many of the following semicolon groups an extended colour uses, or 0 when it is not one.</summary>
    private static int ExtendedLength(int[] rest)
    {
        if (rest.Length == 0) return 0;
        return rest[0] switch
        {
            5 => Math.Min(2, rest.Length),
            2 => Math.Min(4, rest.Length),
            _ => 0,
        };
    }

    private static void AddExtended(int code, int[] args, List<SgrChange> changes)
    {
        // args[0] is the colour space or colour model; the arguments of the 2 model follow it.
        if (args.Length >= 2 && args[0] == 5)
        {
            var index = Math.Clamp(args[1], 0, 255);
            changes.Add(code == 38
                ? new SgrChange(SgrKind.ForegroundPalette, Index: index)
                : new SgrChange(SgrKind.BackgroundPalette, Index: index));
            return;
        }

        if (args.Length >= 4 && args[0] == 2)
        {
            // 38;2;r;g;b has three values after the model. The colon form 38:2::r:g:b carries an empty colour space
            // before them, which makes five arguments in all.
            var rgb = args.Length >= 5 ? args[2..5] : args[1..4];
            var red = Math.Clamp(rgb[0], 0, 255);
            var green = Math.Clamp(rgb[1], 0, 255);
            var blue = Math.Clamp(rgb[2], 0, 255);
            changes.Add(code == 38
                ? new SgrChange(SgrKind.ForegroundRgb, Red: red, Green: green, Blue: blue)
                : new SgrChange(SgrKind.BackgroundRgb, Red: red, Green: green, Blue: blue));
        }
    }

    private static void AddSimple(int code, List<SgrChange> changes)
    {
        switch (code)
        {
            case 0:
                changes.Add(new SgrChange(SgrKind.Reset));
                break;
            case 1: Attribute(changes, SgrAttribute.Bold, true); break;
            case 2: Attribute(changes, SgrAttribute.Dim, true); break;
            case 3: Attribute(changes, SgrAttribute.Italic, true); break;
            case 4: Attribute(changes, SgrAttribute.Underline, true); break;
            case 5: Attribute(changes, SgrAttribute.Blink, true); break;
            case 7: Attribute(changes, SgrAttribute.Reverse, true); break;
            case 8: Attribute(changes, SgrAttribute.Hidden, true); break;
            case 9: Attribute(changes, SgrAttribute.Strikethrough, true); break;
            case 21: Attribute(changes, SgrAttribute.Underline, true); break;
            case 22:
                Attribute(changes, SgrAttribute.Bold, false);
                Attribute(changes, SgrAttribute.Dim, false);
                break;
            case 23: Attribute(changes, SgrAttribute.Italic, false); break;
            case 24: Attribute(changes, SgrAttribute.Underline, false); break;
            case 25: Attribute(changes, SgrAttribute.Blink, false); break;
            case 27: Attribute(changes, SgrAttribute.Reverse, false); break;
            case 28: Attribute(changes, SgrAttribute.Hidden, false); break;
            case 29: Attribute(changes, SgrAttribute.Strikethrough, false); break;
            case >= 30 and <= 37: changes.Add(new SgrChange(SgrKind.ForegroundPalette, Index: code - 30)); break;
            case >= 90 and <= 97: changes.Add(new SgrChange(SgrKind.ForegroundPalette, Index: code - 90 + 8)); break;
            case >= 40 and <= 47: changes.Add(new SgrChange(SgrKind.BackgroundPalette, Index: code - 40)); break;
            case >= 100 and <= 107: changes.Add(new SgrChange(SgrKind.BackgroundPalette, Index: code - 100 + 8)); break;
            case 39: changes.Add(new SgrChange(SgrKind.ForegroundDefault)); break;
            case 49: changes.Add(new SgrChange(SgrKind.BackgroundDefault)); break;
            default: break;
        }
    }

    private static void Attribute(List<SgrChange> changes, SgrAttribute flag, bool on) =>
        changes.Add(new SgrChange(SgrKind.Attribute, Flag: flag, On: on));

    /// <summary>An empty or unreadable parameter is 0, as the SGR rules say for an omitted one.</summary>
    private static int Number(string text) => int.TryParse(text, out var value) ? value : 0;
}

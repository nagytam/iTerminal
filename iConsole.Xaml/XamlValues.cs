using System.Globalization;
using iConsole.Data;
using iConsole.Layouts;

namespace iConsole.Xaml;

/// <summary>Turns the text of an attribute into the type of the property it sets.</summary>
public static class XamlValues
{
    /// <summary>
    /// Converts <paramref name="text"/> to <paramref name="type"/>. Supported: string, bool, int, double, any enum (by name,
    /// case ignored), <see cref="Size"/> and <see cref="Position"/> as "a,b", <see cref="SizeRule"/> as "Fixed 3", "Fill 1" or
    /// "Percent 50", and nullable forms of these. Throws <see cref="FormatException"/>, <see cref="ArgumentException"/> or
    /// <see cref="NotSupportedException"/> when the text does not fit.
    /// </summary>
    public static object? Convert(string text, Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (underlying == typeof(string))
        {
            return text;
        }
        if (underlying == typeof(bool))
        {
            return bool.Parse(text);
        }
        if (underlying == typeof(int))
        {
            return int.Parse(text, CultureInfo.InvariantCulture);
        }
        if (underlying == typeof(double))
        {
            return double.Parse(text, CultureInfo.InvariantCulture);
        }
        if (underlying.IsEnum)
        {
            return Enum.Parse(underlying, text, ignoreCase: true);
        }
        if (underlying == typeof(Size))
        {
            var (width, height) = Pair(text);
            return new Size(width, height);
        }
        if (underlying == typeof(Position))
        {
            var (x, y) = Pair(text);
            return new Position(x, y);
        }
        if (underlying == typeof(SizeRule))
        {
            return ParseRule(text);
        }
        if (underlying == typeof(Key))
        {
            return ParseKey(text);
        }
        throw new NotSupportedException($"There is no converter for {type.Name}.");
    }

    private static (long First, long Second) Pair(string text)
    {
        var parts = text.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            throw new FormatException($"'{text}' is not a pair of numbers separated by a comma.");
        }
        return (long.Parse(parts[0], CultureInfo.InvariantCulture), long.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// A key such as "F2", "Delete" or "Ctrl+S" or "Ctrl+Shift+F4": any of Ctrl, Shift or Alt, then a <see cref="ConsoleKey"/> name.
    /// Ctrl+Alt together is not a chord (it is AltGr), so it is written as the key itself.
    /// </summary>
    public static Key ParseKey(string text)
    {
        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var name = parts[^1];
        bool shift = false, alt = false, control = false;
        foreach (var modifier in parts[..^1])
        {
            switch (modifier.ToUpperInvariant())
            {
                case "CTRL" or "CONTROL": control = true; break;
                case "SHIFT": shift = true; break;
                case "ALT": alt = true; break;
                default: throw new FormatException($"'{modifier}' is not a key modifier; use Ctrl, Shift or Alt.");
            }
        }
        if (!Enum.TryParse(name, ignoreCase: true, out ConsoleKey key) || !Enum.IsDefined(key))
        {
            throw new FormatException($"'{name}' is not a key name.");
        }
        return new Key(key, shift, alt, control);
    }

    private static SizeRule ParseRule(string text)
    {
        var parts = text.Split(' ', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            throw new FormatException($"'{text}' is not a size rule such as \"Fixed 3\", \"Fill 1\" or \"Percent 50\".");
        }
        var value = double.Parse(parts[1], CultureInfo.InvariantCulture);
        return parts[0].ToUpperInvariant() switch
        {
            "FIXED" => SizeRule.Fixed((int)value),
            "FILL" => SizeRule.Fill(value),
            "PERCENT" => SizeRule.Percent(value),
            _ => throw new FormatException($"'{parts[0]}' is not a size rule kind; use Fixed, Fill or Percent."),
        };
    }
}

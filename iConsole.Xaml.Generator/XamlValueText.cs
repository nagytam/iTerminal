using System.Globalization;
using Microsoft.CodeAnalysis;

namespace iConsole.Xaml.Generator;

/// <summary>
/// Turns attribute text into C# source for the property it sets. The rules are the runtime's <c>XamlValues</c>, checked
/// against the symbols of the compilation, so a bad value fails the build rather than the start-up.
/// </summary>
internal static class XamlValueText
{
    /// <summary>The C# for <paramref name="text"/> as a value of <paramref name="type"/>, or null with <paramref name="error"/> set.</summary>
    public static string? Emit(Compilation compilation, ITypeSymbol type, string text, out string error)
    {
        error = string.Empty;
        var target = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

        switch (target.SpecialType)
        {
            case SpecialType.System_String:
                return Quote(text);
            case SpecialType.System_Boolean:
                if (bool.TryParse(text, out var flag))
                {
                    return flag ? "true" : "false";
                }
                error = "expected true or false";
                return null;
            case SpecialType.System_Char:
                if (text.Length == 1)
                {
                    return "'" + (text[0] is '\'' or '\\' ? "\\" : string.Empty) + text + "'";
                }
                error = "expected one character";
                return null;
            case SpecialType.System_Int32:
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole))
                {
                    return whole.ToString(CultureInfo.InvariantCulture);
                }
                error = "expected a whole number";
                return null;
            case SpecialType.System_Int64:
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var large))
                {
                    return large.ToString(CultureInfo.InvariantCulture) + "L";
                }
                error = "expected a whole number";
                return null;
            case SpecialType.System_Double:
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var real))
                {
                    return Real(real, out error);
                }
                error = "expected a number";
                return null;
        }

        if (target.TypeKind == TypeKind.Enum)
        {
            return EnumMember(target, text, out error);
        }

        switch (Name(target))
        {
            case "global::iConsole.Data.Size":
                return Pair(text, "global::iConsole.Data.Size", out error);
            case "global::iConsole.Data.Position":
                return Pair(text, "global::iConsole.Data.Position", out error);
            case "global::iConsole.Layouts.SizeRule":
                return EmitRule(text, out error);
            case "global::iConsole.Data.Key":
                return EmitKey(compilation, text, out error);
        }

        error = $"there is no converter for {target.Name}";
        return null;
    }

    /// <summary>A size rule such as "Fixed 3", "Fill 1" or "Percent 50", as a <c>SizeRule</c> expression.</summary>
    public static string? EmitRule(string text, out string error)
    {
        error = string.Empty;
        var parts = text.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            error = "expected a size rule such as Fixed 3, Fill 1 or Percent 50";
            return null;
        }

        const string rule = "global::iConsole.Layouts.SizeRule";
        switch (parts[0].ToUpperInvariant())
        {
            case "FIXED":
                if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var cells))
                {
                    return $"{rule}.Fixed({cells.ToString(CultureInfo.InvariantCulture)})";
                }
                error = "Fixed needs a whole number of cells";
                return null;
            case "FILL":
            case "PERCENT":
                if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var amount))
                {
                    error = "expected a number";
                    return null;
                }
                var literal = Real(amount, out error);
                if (literal is null)
                {
                    return null;
                }
                return $"{rule}.{(parts[0].Equals("Fill", StringComparison.OrdinalIgnoreCase) ? "Fill" : "Percent")}({literal})";
            default:
                error = $"'{parts[0]}' is not a size rule kind; use Fixed, Fill or Percent";
                return null;
        }
    }

    /// <summary>A key such as "F2", "Delete", "Ctrl+S" or "Ctrl+Shift+F4", as a <c>Key</c> expression.</summary>
    public static string? EmitKey(Compilation compilation, string text, out string error)
    {
        error = string.Empty;
        var parts = text.Split('+').Select(part => part.Trim()).ToArray();
        var shift = false;
        var alt = false;
        var control = false;
        foreach (var modifier in parts.Take(parts.Length - 1))
        {
            switch (modifier.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    control = true;
                    break;
                case "SHIFT":
                    shift = true;
                    break;
                case "ALT":
                    alt = true;
                    break;
                default:
                    error = $"'{modifier}' is not a key modifier; use Ctrl, Shift or Alt";
                    return null;
            }
        }

        var consoleKey = compilation.GetTypeByMetadataName("System.ConsoleKey");
        var key = consoleKey is null ? null : EnumMember(consoleKey, parts[parts.Length - 1], out error);
        if (key is null)
        {
            if (consoleKey is null)
            {
                error = "System.ConsoleKey is not available";
            }
            else if (error.Length == 0)
            {
                error = $"'{parts[parts.Length - 1]}' is not a key name";
            }
            return null;
        }
        return $"new global::iConsole.Data.Key({key}, {Bool(shift)}, {Bool(alt)}, {Bool(control)})";
    }

    private static string? Pair(string text, string type, out string error)
    {
        error = string.Empty;
        var parts = text.Split(',').Select(part => part.Trim()).ToArray();
        if (parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var first)
            && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var second))
        {
            return $"new {type}({first.ToString(CultureInfo.InvariantCulture)}, {second.ToString(CultureInfo.InvariantCulture)})";
        }
        error = "expected two whole numbers separated by a comma, such as 40,7";
        return null;
    }

    private static string? EnumMember(ITypeSymbol enumType, string name, out string error)
    {
        error = string.Empty;
        var member = enumType.GetMembers().OfType<IFieldSymbol>()
            .FirstOrDefault(field => field.HasConstantValue && string.Equals(field.Name, name, StringComparison.OrdinalIgnoreCase));
        if (member is null)
        {
            error = $"'{name}' is not a member of {enumType.Name}";
            return null;
        }
        return $"{Name(enumType)}.{member.Name}";
    }

    private static string? Real(double value, out string error)
    {
        error = string.Empty;
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            error = "expected a finite number";
            return null;
        }
        var text = value.ToString("R", CultureInfo.InvariantCulture);
        if (text.IndexOf('.') < 0 && text.IndexOf('E') < 0)
        {
            text += ".0";
        }
        return text;
    }

    private static string Bool(bool value) => value ? "true" : "false";

    /// <summary>The fully qualified C# name of a type, such as <c>global::iConsole.Controls.Label</c>.</summary>
    public static string Name(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>A C# string literal of <paramref name="text"/>.</summary>
    public static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}

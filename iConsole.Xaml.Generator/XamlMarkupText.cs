using System.Text;

namespace iConsole.Xaml.Generator;

/// <summary>
/// A markup extension, in WPF's form: <c>{Binding Greeting}</c>, <c>{Binding Path=Name, Mode=TwoWay, StringFormat='{0} files'}</c>,
/// <c>{x:Static local:Converters.Upper}</c>, <c>{x:Null}</c> or <c>{Command Greet}</c>. The arguments are the positional ones, then the
/// named ones; a value is plain text, a quoted text (<c>'a, b'</c>, where the braces and commas are kept) or another extension
/// (<c>Converter={x:Static local:Converters.Upper}</c>). <see cref="Argument"/> is the first positional argument or <c>Path=</c>, and
/// <see cref="Mode"/> the <c>Mode=</c> option, or null when the markup does not name one.
/// </summary>
internal sealed class XamlMarkupExtension
{
    private XamlMarkupExtension(string kind, IReadOnlyList<string> positional, IReadOnlyList<KeyValuePair<string, string>> named)
    {
        Kind = kind;
        Positional = positional;
        Named = named;
    }

    /// <summary>The extension's name as written, with its prefix: <c>Binding</c>, <c>x:Static</c>.</summary>
    public string Kind { get; }

    /// <summary>The name without the prefix: <c>Static</c> for <c>x:Static</c>.</summary>
    public string LocalKind => Kind.IndexOf(':') is var colon and >= 0 ? Kind.Substring(colon + 1) : Kind;

    /// <summary>The prefix of <see cref="Kind"/>, or an empty string when it has none.</summary>
    public string Prefix => Kind.IndexOf(':') is var colon and >= 0 ? Kind.Substring(0, colon) : string.Empty;

    public IReadOnlyList<string> Positional { get; }

    public IReadOnlyList<KeyValuePair<string, string>> Named { get; }

    /// <summary>The path or the name the extension takes: the first positional argument, else <c>Path=</c>; an empty string when neither is there.</summary>
    public string Argument => Option("Path") ?? (Positional.Count > 0 ? Positional[0] : string.Empty);

    public string? Mode => Option("Mode");

    /// <summary>The value of a named argument, case ignored, or null when the markup does not give it.</summary>
    public string? Option(string name)
    {
        foreach (var pair in Named)
        {
            if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }
        return null;
    }

    /// <summary>True when <paramref name="value"/> is a literal escaped with WPF's <c>{}</c> prefix: <c>{}{0} files</c> is the text <c>{0} files</c>.</summary>
    public static bool IsEscaped(string value) => value.StartsWith("{}", StringComparison.Ordinal);

    /// <summary>The extension in <paramref name="value"/>, or null when the value is plain text (or escaped with <c>{}</c>).</summary>
    public static XamlMarkupExtension? Parse(string value) => TryParse(value, out var extension, out _) ? extension : null;

    /// <summary>
    /// Parses <paramref name="value"/>. Returns false with an empty <paramref name="error"/> for plain text, and false with the reason for a
    /// value that starts with a brace but is not a well-formed extension.
    /// </summary>
    public static bool TryParse(string value, out XamlMarkupExtension? extension, out string error)
    {
        extension = null;
        error = string.Empty;
        var text = value.Trim();
        if (!text.StartsWith("{", StringComparison.Ordinal) || IsEscaped(text))
        {
            return false;
        }
        if (!text.EndsWith("}", StringComparison.Ordinal))
        {
            error = "a markup extension must end with '}'";
            return false;
        }

        var body = text.Substring(1, text.Length - 2).Trim();
        var kindEnd = 0;
        while (kindEnd < body.Length && !char.IsWhiteSpace(body[kindEnd]) && body[kindEnd] != ',')
        {
            kindEnd++;
        }
        var kind = body.Substring(0, kindEnd);
        if (kind.Length == 0)
        {
            error = "the markup extension has no name";
            return false;
        }

        var positional = new List<string>();
        var named = new List<KeyValuePair<string, string>>();
        foreach (var argument in SplitArguments(body.Substring(kindEnd), out error))
        {
            var equals = TopLevelEquals(argument);
            if (equals < 0)
            {
                if (named.Count > 0)
                {
                    error = $"the positional argument '{argument}' must come before the named ones";
                    return false;
                }
                positional.Add(Unquote(argument));
            }
            else
            {
                var key = argument.Substring(0, equals).Trim();
                if (key.Length == 0)
                {
                    error = $"'{argument}' has no name before '='";
                    return false;
                }
                named.Add(new KeyValuePair<string, string>(key, Unquote(argument.Substring(equals + 1).Trim())));
            }
        }
        if (error.Length > 0)
        {
            return false;
        }

        extension = new XamlMarkupExtension(kind, positional, named);
        return true;
    }

    /// <summary>The arguments, split at the commas that are outside quotes and nested braces.</summary>
    private static List<string> SplitArguments(string text, out string error)
    {
        error = string.Empty;
        var arguments = new List<string>();
        var current = new StringBuilder();
        var depth = 0;
        char quote = '\0';
        foreach (var c in text)
        {
            if (quote != '\0')
            {
                current.Append(c);
                if (c == quote)
                {
                    quote = '\0';
                }
                continue;
            }
            switch (c)
            {
                case '\'':
                case '"':
                    quote = c;
                    current.Append(c);
                    break;
                case '{':
                    depth++;
                    current.Append(c);
                    break;
                case '}':
                    depth--;
                    current.Append(c);
                    break;
                case ',' when depth == 0:
                    arguments.Add(current.ToString().Trim());
                    current.Clear();
                    break;
                default:
                    current.Append(c);
                    break;
            }
        }
        if (quote != '\0')
        {
            error = "a quoted value is not closed";
        }
        else if (depth != 0)
        {
            error = "the braces of a nested markup extension do not match";
        }
        var last = current.ToString().Trim();
        if (last.Length > 0 || arguments.Count > 0)
        {
            arguments.Add(last);
        }
        arguments.RemoveAll(argument => argument.Length == 0);
        return arguments;
    }

    /// <summary>The position of the '=' of a named argument, outside quotes and braces; -1 for a positional argument.</summary>
    private static int TopLevelEquals(string argument)
    {
        for (var index = 0; index < argument.Length; index++)
        {
            var c = argument[index];
            if (c is '{' or '\'' or '"')
            {
                return -1;
            }
            if (c == '=')
            {
                return index;
            }
        }
        return -1;
    }

    /// <summary>A value without its quotes; a value written <c>{}...</c> keeps its text after the escape.</summary>
    private static string Unquote(string value)
    {
        if (value.Length >= 2 && (value[0] == '\'' || value[0] == '"') && value[value.Length - 1] == value[0])
        {
            return value.Substring(1, value.Length - 2);
        }
        return IsEscaped(value) ? value.Substring(2) : value;
    }
}

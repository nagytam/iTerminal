using System.Text;
using System.Text.RegularExpressions;
using iTerminal.Application.DevelopmentStudio.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

/// <summary>
/// Finds the step definition a step runs with. A pattern is a Cucumber expression (<c>I press {string}</c>, where <c>{string}</c>,
/// <c>{int}</c>, <c>{float}</c>, <c>{word}</c> and <c>{}</c> take a value, and <c>(s)</c> is optional text), or, when it starts
/// with <c>^</c>, a regular expression that has to match the whole step. A step matches a binding of its own kind (Given,
/// When or Then) or of <c>StepDefinition</c>, when one matches; a binding of another kind still matches a step whose text it
/// matches, as Cucumber matches on the text and the keyword is only a label. Among the matches, the first of the step's kind wins.
/// </summary>
public sealed partial class StepBindingMatcher
{
    /// <summary>
    /// How long one match may run. A pattern comes from a source file, so a pattern that backtracks badly on a step gives up as no match.
    /// </summary>
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(200);

    private readonly List<(SpecBinding Binding, Regex Regex)> _entries = [];

    public StepBindingMatcher(IEnumerable<SpecBinding> bindings)
    {
        foreach (var binding in bindings)
        {
            if (Compile(binding.Pattern) is { } regex) _entries.Add((binding, regex));
        }
    }

    /// <summary>
    /// The binding that runs <paramref name="text"/>: the first whose pattern matches and whose kind is <paramref name="keyword"/> (Given,
    /// When or Then) or StepDefinition, else the first whose pattern matches of any kind; null when none matches.
    /// </summary>
    public SpecBinding? Find(string keyword, string text)
    {
        SpecBinding? otherKind = null;
        foreach (var (binding, regex) in _entries)
        {
            if (!Matches(regex, text)) continue;
            if (binding.Keyword == keyword || binding.Keyword == "StepDefinition") return binding;
            otherKind ??= binding;
        }

        return otherKind;
    }

    private static bool Matches(Regex regex, string text)
    {
        try
        {
            return regex.IsMatch(text);
        }
        catch (RegexMatchTimeoutException)
        {
            // A pattern that runs out of time matches nothing, so the step is looked up against the next binding.
            return false;
        }
    }

    /// <summary>The whole-text regex of a pattern, or null when the pattern is not valid.</summary>
    public static Regex? Compile(string pattern)
    {
        try
        {
            string source = pattern.StartsWith('^') ? AnchoredRegex(pattern) : CucumberRegex(pattern);
            return new Regex(source, RegexOptions.CultureInvariant, MatchTimeout);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>A <c>^...$</c> pattern as a regex that must match all of the text.</summary>
    private static string AnchoredRegex(string pattern)
    {
        string body = pattern[1..];
        if (body.EndsWith('$') && !body.EndsWith(@"\$", StringComparison.Ordinal)) body = body[..^1];
        return $@"\A(?:{body})\z";
    }

    private static string CucumberRegex(string expression)
    {
        var builder = new StringBuilder(@"\A");
        int last = 0;
        foreach (Match placeholder in PlaceholderPattern().Matches(expression))
        {
            builder.Append(LiteralRegex(expression[last..placeholder.Index]));
            builder.Append(PlaceholderRegex(placeholder.Value));
            last = placeholder.Index + placeholder.Length;
        }

        builder.Append(LiteralRegex(expression[last..]));
        return builder.Append(@"\z").ToString();
    }

    /// <summary>
    /// Literal text, with the optional <c>(s)</c> parts of a Cucumber expression made optional. A backslash before one of the
    /// characters a Cucumber expression reserves (<c>\/</c> in <c>ssh:\/\/</c>, for one) makes that character literal text.
    /// </summary>
    private static string LiteralRegex(string text) =>
        OptionalPartPattern().Replace(Regex.Escape(ReservedEscape().Replace(text, "$1")), "(?:$1)?");

    private static string PlaceholderRegex(string placeholder) => placeholder switch
    {
        "{string}" => @"(?:""[^""]*""|'[^']*')",
        "{int}" or "{long}" or "{short}" or "{byte}" or "{biginteger}" => @"[-+]?\d+",
        "{float}" or "{double}" or "{decimal}" or "{bigdecimal}" => @"[-+]?\d*\.?\d+(?:[eE][-+]?\d+)?",
        "{word}" => @"\S+",
        _ => ".*?",
    };

    [GeneratedRegex(@"\{[a-zA-Z]*\}")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"\\([/(){}\\])")]
    private static partial Regex ReservedEscape();

    [GeneratedRegex(@"\\\((\w*)\\\)")]
    private static partial Regex OptionalPartPattern();
}

using System.Text.RegularExpressions;
using iTerminal.Application.DevelopmentStudio.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

/// <summary>
/// Reads the step definitions of a C# file: the methods under a <c>[Given("...")]</c>, <c>[When("...")]</c>,
/// <c>[Then("...")]</c> or <c>[StepDefinition("...")]</c> attribute, in the Reqnroll and SpecFlow spelling (with or without the
/// <c>Reqnroll.</c> prefix, verbatim or ordinary string). The line is the attribute's, which is where the Spec Explorer goes.
/// </summary>
public static partial class StepBindingScanner
{
    /// <summary>How far past an attribute the method's name is looked for.</summary>
    private const int MethodSearchLength = 400;

    public static IReadOnlyList<SpecBinding> Scan(string path, string text)
    {
        var bindings = new List<SpecBinding>();
        int line = 1;
        int position = 0;
        foreach (Match attribute in AttributeStart().Matches(text))
        {
            for (; position < attribute.Index; position++)
            {
                if (text[position] == '\n') line++;
            }

            string keyword = attribute.Groups[1].Value;
            string pattern = attribute.Groups[2].Success
                ? attribute.Groups[2].Value.Replace("\"\"", "\"", StringComparison.Ordinal)
                : Unescape(attribute.Groups[3].Value);
            bindings.Add(new SpecBinding(path, line, keyword, pattern, MethodAfter(text, attribute.Index + attribute.Length)));
        }

        return bindings;
    }

    /// <summary>The name of the method the attribute ends at: the first call-shaped name past the closing bracket and any attributes stacked above it.</summary>
    private static string MethodAfter(string text, int start)
    {
        int length = Math.Min(MethodSearchLength, text.Length - start);
        string rest = text.Substring(start, length);
        int close = rest.IndexOf(']', StringComparison.Ordinal);
        if (close < 0) return string.Empty;

        string declaration = AttributeBody().Replace(rest[(close + 1)..], " ");
        return MethodName().Match(declaration) is { Success: true } method ? method.Groups[1].Value : string.Empty;
    }

    /// <summary>An ordinary C# string's escapes, read as the pattern it stands for (<c>\"</c> is a quote, <c>\\</c> a backslash).</summary>
    private static string Unescape(string body) => EscapedCharacter().Replace(body, "$1");

    [GeneratedRegex("""\[\s*(?:Reqnroll\.)?(Given|When|Then|StepDefinition)\s*\(\s*(?:@"((?:[^"]|"")*)"|"((?:[^"\\]|\\.)*)")""")]
    private static partial Regex AttributeStart();

    [GeneratedRegex(@"\[[^\]]*\]")]
    private static partial Regex AttributeBody();

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex EscapedCharacter();

    [GeneratedRegex(@"(\w+)\s*\(")]
    private static partial Regex MethodName();
}

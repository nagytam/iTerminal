using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

public enum MathTokenKind
{
    Number,
    Identifier,
    Operator,

    /// <summary>A line break. It separates statements in Octave and is a space in the Wolfram Language.</summary>
    Newline,
    EndOfInput,
}

/// <summary>A token with its column and whether white space came before it (the matrix syntax of Octave depends on it).</summary>
public sealed record MathToken(MathTokenKind Kind, string Text, int Position, bool SpaceBefore);

public static class MathLexer
{
    // Longest first, so that ".*" is read before "." and "==" before "=".
    private static readonly string[] MathematicaOperators =
        [":=", "==", "!=", "<=", ">=", "&&", "||", "->", "/.", "^", "+", "-", "*", "/", "<", ">", "=", "!", ".", "(", ")", "[", "]", "{", "}", ",", ";", "%", "_"];

    private static readonly string[] OctaveOperators =
        [".^", ".*", "./", "==", "~=", "!=", "<=", ">=", "&&", "||", "+", "-", "*", "/", "^", "<", ">", "=", "&", "|", "!", "~", "'", "@", ":", "(", ")", "[", "]", "{", "}", ",", ";"];

    public static IReadOnlyList<MathToken> Tokenize(string text, MathDialect dialect)
    {
        var tokens = new List<MathToken>();
        string[] operators = dialect == MathDialect.Octave ? OctaveOperators : MathematicaOperators;
        bool space = false;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c is ' ' or '\t' or '\r')
            {
                space = true;
                i++;
                continue;
            }

            if (c == '\n')
            {
                if (dialect == MathDialect.Octave) tokens.Add(new MathToken(MathTokenKind.Newline, "\n", i, space));
                space = true;
                i++;
                continue;
            }

            if (dialect == MathDialect.Octave && c is '%' or '#')
            {
                i = SkipLine(text, i);
                space = true;
                continue;
            }

            if (dialect == MathDialect.Mathematica && c == '(' && i + 1 < text.Length && text[i + 1] == '*')
            {
                int end = text.IndexOf("*)", i + 2, StringComparison.Ordinal);
                i = end < 0 ? text.Length : end + 2;
                space = true;
                continue;
            }

            if (char.IsDigit(c) || (c == '.' && i + 1 < text.Length && char.IsDigit(text[i + 1])))
            {
                int start = i;
                i = ScanNumber(text, i, dialect);
                tokens.Add(new MathToken(MathTokenKind.Number, text[start..i], start, space));
            }
            else if (char.IsLetter(c) || c == '$')
            {
                int start = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '$')) i++;
                tokens.Add(new MathToken(MathTokenKind.Identifier, text[start..i], start, space));
            }
            else
            {
                string? op = operators.FirstOrDefault(candidate => string.CompareOrdinal(text, i, candidate, 0, candidate.Length) == 0);
                if (op is null)
                {
                    throw new MathException($"Unexpected character '{c}' at column {i + 1}.");
                }

                tokens.Add(new MathToken(MathTokenKind.Operator, op, i, space));
                i += op.Length;
            }

            space = false;
        }

        tokens.Add(new MathToken(MathTokenKind.EndOfInput, string.Empty, text.Length, true));
        return tokens;
    }

    private static int SkipLine(string text, int i)
    {
        int end = text.IndexOf('\n', i);
        return end < 0 ? text.Length : end;
    }

    /// <summary>The end of a number: digits, a decimal point that is not a dot operator, and an exponent.</summary>
    private static int ScanNumber(string text, int i, MathDialect dialect)
    {
        while (i < text.Length && char.IsDigit(text[i])) i++;
        if (i < text.Length && text[i] == '.')
        {
            char next = i + 1 < text.Length ? text[i + 1] : '\0';
            bool dotOperator = dialect == MathDialect.Octave && next is '^' or '*' or '/' or '\'';
            if (!dotOperator && !char.IsLetter(next))
            {
                i++;
                while (i < text.Length && char.IsDigit(text[i])) i++;
            }
        }

        if (i < text.Length && text[i] is 'e' or 'E')
        {
            int j = i + 1;
            if (j < text.Length && text[j] is '+' or '-') j++;
            if (j < text.Length && char.IsDigit(text[j]))
            {
                i = j;
                while (i < text.Length && char.IsDigit(text[i])) i++;
            }
        }

        return i;
    }
}

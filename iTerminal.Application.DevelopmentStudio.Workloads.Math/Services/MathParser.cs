using System.Globalization;
using System.Numerics;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>
/// Reads an input line in one dialect into statements. The expressions it builds are raw: the evaluator gives them their
/// meaning, so the two dialects meet in the same tree. Octave's <c>*</c>, <c>/</c> and <c>^</c> are matrix operators and are
/// built as <c>OctaveTimes</c>, <c>OctaveDivide</c> and <c>OctavePower</c>, which the evaluator resolves by the operands.
/// </summary>
public sealed class MathParser
{
    private const int ColonPrecedence = 35;
    private const int TimesPrecedence = 50;
    private const int UnaryPrecedence = 55;

    private readonly IReadOnlyList<MathToken> _tokens;
    private readonly MathDialect _dialect;
    private int _position;

    /// <summary>True while an Octave matrix literal is read: white space then separates its elements.</summary>
    private bool _inMatrix;

    private MathParser(string text, MathDialect dialect)
    {
        _dialect = dialect;
        _tokens = MathLexer.Tokenize(text, dialect);
    }

    public static IReadOnlyList<MathStatement> Parse(string text, MathDialect dialect) => new MathParser(text, dialect).ParseProgram();

    private bool IsOctave => _dialect == MathDialect.Octave;

    private MathToken Current => _tokens[_position];

    private MathToken Peek(int offset = 1) => _tokens[System.Math.Min(_position + offset, _tokens.Count - 1)];

    private List<MathStatement> ParseProgram()
    {
        var statements = new List<MathStatement>();
        while (true)
        {
            while (IsStatementSeparator(Current)) _position++;
            if (Current.Kind == MathTokenKind.EndOfInput) break;

            MathStatement statement = ParseStatement();
            bool suppress = false;
            if (IsOperator(";"))
            {
                suppress = true;
                _position++;
            }
            else if (IsOctave && IsOperator(",") || Current.Kind == MathTokenKind.Newline)
            {
                _position++;
            }
            else if (Current.Kind != MathTokenKind.EndOfInput)
            {
                throw Unexpected(Current);
            }

            statements.Add(statement with { Suppress = suppress });
        }

        return statements;
    }

    private bool IsStatementSeparator(MathToken token) =>
        token.Kind == MathTokenKind.Newline || (IsOctave && token.Kind == MathTokenKind.Operator && token.Text == ",") || IsOperator(token, ";");

    private MathStatement ParseStatement()
    {
        MathExpr left = ParseExpression(0);
        if (IsOperator(":="))
        {
            _position++;
            MathExpr body = ParseExpression(0);
            return DefinitionOf(left, body, delayed: true);
        }

        if (IsOperator("="))
        {
            _position++;
            MathExpr value = ParseExpression(0);
            return AssignmentOf(left, value);
        }

        return new MathStatement(MathStatementKind.Expression, null, [], [], left, false);
    }

    /// <summary>The left side of <c>:=</c>: a symbol is a delayed value; a call with parameters is a function.</summary>
    private static MathStatement DefinitionOf(MathExpr target, MathExpr body, bool delayed)
    {
        if (target is MathSymbol symbol)
        {
            return new MathStatement(delayed ? MathStatementKind.Delayed : MathStatementKind.Assign, symbol.Name, [], [], body, false);
        }

        if (target is MathApply { Head: var name } call && TryParameters(call.Args, out IReadOnlyList<string> parameters))
        {
            return new MathStatement(MathStatementKind.FunctionDefine, name, parameters, [], body, false);
        }

        throw new MathException("The left side of a definition must be a name or a function of parameters.");
    }

    /// <summary>The left side of <c>=</c>: a name, an element of a list, or (Octave) a function with anonymous body.</summary>
    private MathStatement AssignmentOf(MathExpr target, MathExpr value)
    {
        if (value is MathApply { Head: "Lambda", Args: [MathApply parameterList, var body] } && target is MathSymbol lambdaName)
        {
            var names = parameterList.Args.Select(arg => ((MathSymbol)arg).Name).ToArray();
            return new MathStatement(MathStatementKind.FunctionDefine, lambdaName.Name, names, [], body, false);
        }

        switch (target)
        {
            case MathSymbol symbol:
                return new MathStatement(MathStatementKind.Assign, symbol.Name, [], [], value, false);
            case MathApply { Head: "Part", Args: [MathSymbol partName, ..] } part:
                return new MathStatement(MathStatementKind.IndexAssign, partName.Name, [], part.Args.Skip(1).ToArray(), value, false);
            case MathApply { Head: var name } call when IsOctave && TryParameters(call.Args, out IReadOnlyList<string> parameters) && value is not MathApply { Head: "Lambda" }:
                return new MathStatement(MathStatementKind.FunctionDefine, name, parameters, [], value, false);
            case MathApply { Head: var name } call when IsOctave:
                return new MathStatement(MathStatementKind.IndexAssign, name, [], call.Args, value, false);
            default:
                throw new MathException("The left side of an assignment must be a name or an element of a list.");
        }
    }

    private static bool TryParameters(IReadOnlyList<MathExpr> args, out IReadOnlyList<string> names)
    {
        var list = new List<string>();
        foreach (MathExpr arg in args)
        {
            string? name = arg switch
            {
                MathSymbol symbol => symbol.Name,
                MathApply { Head: "Pattern", Args: [MathSymbol patternName] } => patternName.Name,
                _ => null,
            };
            if (name is null)
            {
                names = [];
                return false;
            }

            list.Add(name);
        }

        names = list;
        return list.Count > 0;
    }

    private MathExpr ParseExpression(int minPrecedence)
    {
        MathExpr left = ParsePrefix();
        while (true)
        {
            MathToken token = Current;
            if (_inMatrix && IsMatrixBoundary(token)) break;

            if (IsOctave && IsOperator("'"))
            {
                _position++;
                left = Apply("Transpose", left);
                continue;
            }

            if (!IsOctave && StartsPrimary(token))
            {
                if (TimesPrecedence < minPrecedence) break;
                MathExpr right = ParseExpression(TimesPrecedence + 1);
                left = Apply("Times", left, right);
                continue;
            }

            int precedence = InfixPrecedence(token);
            if (precedence < 0 || precedence < minPrecedence) break;

            _position++;
            if (token.Text == ":")
            {
                left = ParseRange(left);
                continue;
            }

            bool rightAssociative = token.Text is "^" or ".^" or "->";
            MathExpr rhs = ParseExpression(rightAssociative ? precedence : precedence + 1);
            left = Combine(token.Text, left, rhs);
        }

        return left;
    }

    /// <summary>Octave's <c>start:stop</c> or <c>start:step:stop</c>, built as <c>Range[start, stop]</c> or <c>Range[start, stop, step]</c>.</summary>
    private MathExpr ParseRange(MathExpr start)
    {
        MathExpr second = ParseExpression(ColonPrecedence + 1);
        if (!IsOperator(":")) return Apply("Range", start, second);

        _position++;
        MathExpr stop = ParseExpression(ColonPrecedence + 1);
        return Apply("Range", start, stop, second);
    }

    private MathExpr Combine(string op, MathExpr left, MathExpr right) => (_dialect, op) switch
    {
        (_, "+") => Apply("Plus", left, right),
        (_, "-") => Apply("Plus", left, Apply("Times", Int(-1), right)),
        (_, "==") => Apply("Equal", left, right),
        (_, "!=") or (MathDialect.Octave, "~=") => Apply("Unequal", left, right),
        (_, "<") => Apply("Less", left, right),
        (_, ">") => Apply("Greater", left, right),
        (_, "<=") => Apply("LessEqual", left, right),
        (_, ">=") => Apply("GreaterEqual", left, right),
        (_, "&&") or (MathDialect.Octave, "&") => Apply("And", left, right),
        (_, "||") or (MathDialect.Octave, "|") => Apply("Or", left, right),
        (_, "->") => Apply("Rule", left, right),
        (MathDialect.Mathematica, "/.") => Apply("ReplaceAll", left, right),
        (MathDialect.Mathematica, "*") => Apply("Times", left, right),
        (MathDialect.Mathematica, "/") => Apply("Times", left, Apply("Power", right, Int(-1))),
        (MathDialect.Mathematica, "^") => Apply("Power", left, right),
        (MathDialect.Mathematica, ".") => Apply("Dot", left, right),
        (MathDialect.Octave, "*") => Apply("OctaveTimes", left, right),
        (MathDialect.Octave, "/") => Apply("OctaveDivide", left, right),
        (MathDialect.Octave, "^") => Apply("OctavePower", left, right),
        (MathDialect.Octave, ".*") => Apply("Times", left, right),
        (MathDialect.Octave, "./") => Apply("Times", left, Apply("Power", right, Int(-1))),
        (MathDialect.Octave, ".^") => Apply("Power", left, right),
        _ => throw new MathException($"Unknown operator '{op}'."),
    };

    private int InfixPrecedence(MathToken token)
    {
        if (token.Kind != MathTokenKind.Operator) return -1;
        return _dialect == MathDialect.Octave ? token.Text switch
        {
            "||" => 10,
            "&&" => 20,
            "|" => 22,
            "&" => 24,
            "==" or "~=" or "!=" or "<" or ">" or "<=" or ">=" => 30,
            ":" => ColonPrecedence,
            "+" or "-" => 40,
            "*" or "/" or ".*" or "./" => TimesPrecedence,
            "^" or ".^" => 60,
            _ => -1,
        } : token.Text switch
        {
            "/." => 10,
            "->" => 12,
            "||" => 20,
            "&&" => 25,
            "==" or "!=" or "<" or ">" or "<=" or ">=" => 30,
            "+" or "-" => 40,
            "*" or "/" or "." => TimesPrecedence,
            "^" => 60,
            _ => -1,
        };
    }

    private bool IsMatrixBoundary(MathToken token)
    {
        if (!token.SpaceBefore) return false;
        if (StartsPrimary(token) || IsOperator(token, "[")) return true;
        return (IsOperator(token, "+") || IsOperator(token, "-")) && !Peek().SpaceBefore;
    }

    /// <summary>A token that can begin an operand: a number, a name, a parenthesised or brace group.</summary>
    private static bool StartsPrimary(MathToken token) =>
        token.Kind is MathTokenKind.Number or MathTokenKind.Identifier || token.Kind == MathTokenKind.Operator && token.Text is "(" or "{";

    private MathExpr ParsePrefix()
    {
        MathToken token = Current;
        if (token.Kind == MathTokenKind.Operator)
        {
            switch (token.Text)
            {
                case "-":
                    _position++;
                    return Apply("Times", Int(-1), ParseExpression(UnaryPrecedence));
                case "+":
                    _position++;
                    return ParseExpression(UnaryPrecedence);
                case "!" or "~":
                    _position++;
                    return Apply("Not", ParseExpression(UnaryPrecedence));
                case "@" when IsOctave:
                    return ParseLambda();
            }
        }

        return ParsePrimary();
    }

    private MathExpr ParseLambda()
    {
        _position++;
        Expect("(");
        var parameters = new List<MathExpr>();
        while (!IsOperator(")"))
        {
            MathToken name = Current;
            if (name.Kind != MathTokenKind.Identifier) throw Unexpected(name);
            parameters.Add(Symbol(name.Text));
            _position++;
            if (IsOperator(",")) _position++;
        }

        _position++;
        MathExpr body = ParseExpression(0);
        return Apply("Lambda", List(parameters), body);
    }

    private MathExpr ParsePrimary()
    {
        MathToken token = Current;
        switch (token.Kind)
        {
            case MathTokenKind.Number:
                _position++;
                return ParseNumber(token.Text);
            case MathTokenKind.Identifier:
                return ParseName();
            case MathTokenKind.Operator when token.Text == "(":
            {
                _position++;
                bool saved = _inMatrix;
                _inMatrix = false;
                MathExpr inner = ParseExpression(0);
                _inMatrix = saved;
                Expect(")");
                return inner;
            }
            case MathTokenKind.Operator when token.Text == "{":
                _position++;
                return List(ParseArguments("}"));
            case MathTokenKind.Operator when token.Text == "[" && IsOctave:
                _position++;
                return ParseMatrix();
            case MathTokenKind.Operator when token.Text == "%" && !IsOctave:
                _position++;
                return Symbol("ans");
            case MathTokenKind.Operator when token.Text == ":" && IsOctave && Peek().Text is "," or ")":
                _position++;
                return Symbol("All");
        }

        throw Unexpected(token);
    }

    private MathExpr ParseName()
    {
        MathToken token = Current;
        _position++;
        string name = token.Text;

        if (!IsOctave && IsOperator("_") && !Current.SpaceBefore)
        {
            _position++;
            return Apply("Pattern", Symbol(name));
        }

        if (IsOctave && name == "end") return Symbol("end");
        if (IsOctave && name == "pi") return Symbol("Pi");
        if (IsOctave && name == "e") return Symbol("E");

        if (IsOctave && IsOperator("(") && !(_inMatrix && Current.SpaceBefore))
        {
            _position++;
            return new MathApply(MathNames.FromOctave(name), ParseArguments(")"));
        }

        if (!IsOctave && IsOperator("[") && Peek().Text == "[" && Peek().Kind == MathTokenKind.Operator)
        {
            _position += 2;
            IReadOnlyList<MathExpr> indices = ParseArguments("]");
            Expect("]");
            return Apply("Part", [Symbol(name), .. indices]);
        }

        if (!IsOctave && IsOperator("["))
        {
            _position++;
            return new MathApply(name, ParseArguments("]"));
        }

        return Symbol(name);
    }

    /// <summary>The arguments up to the closing token, separated by commas. The closing token is consumed.</summary>
    private List<MathExpr> ParseArguments(string closing)
    {
        var args = new List<MathExpr>();
        bool saved = _inMatrix;
        _inMatrix = false;
        while (!IsOperator(closing))
        {
            if (Current.Kind == MathTokenKind.EndOfInput) throw Unexpected(Current);
            args.Add(ParseExpression(0));
            if (IsOperator(",")) _position++;
            else if (!IsOperator(closing)) throw Unexpected(Current);
        }

        _position++;
        _inMatrix = saved;
        return args;
    }

        /// <summary>An Octave matrix: elements separated by commas or white space, rows by semicolons or line breaks.</summary>
    private MathExpr ParseMatrix()
    {
        var rows = new List<MathExpr>();
        var row = new List<MathExpr>();
        bool saved = _inMatrix;
        _inMatrix = true;
        while (!IsOperator("]"))
        {
            if (Current.Kind == MathTokenKind.EndOfInput) throw Unexpected(Current);
            if (IsOperator(";") || Current.Kind == MathTokenKind.Newline)
            {
                _position++;
                if (row.Count > 0) rows.Add(List(row));
                row = [];
                continue;
            }

            if (IsOperator(",")) { _position++; continue; }
            row.Add(ParseExpression(0));
        }

        _position++;
        _inMatrix = saved;
        if (row.Count > 0) rows.Add(List(row));
        // A 1x1 matrix is a scalar, as in Octave; a single row is a vector.
        if (rows.Count == 1 && ((MathApply)rows[0]).Args.Count == 1) return ((MathApply)rows[0]).Args[0];
        if (rows.Count == 1 && ((MathApply)rows[0]).Args.All(arg => arg is not MathApply { Head: "List" })) return rows[0];
        return List(rows);
    }

    private static MathExpr ParseNumber(string text)
    {
        bool real = text.Contains('.') || text.Contains('e') || text.Contains('E');
        if (!real && BigInteger.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out BigInteger whole))
        {
            return new MathInteger(whole);
        }

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
        {
            return new MathReal(value);
        }

        throw new MathException($"Malformed number '{text}'.");
    }

    private bool IsOperator(string text) => IsOperator(Current, text);

    private static bool IsOperator(MathToken token, string text) => token.Kind == MathTokenKind.Operator && token.Text == text;

    private void Expect(string text)
    {
        if (!IsOperator(text)) throw Unexpected(Current);
        _position++;
    }

    private static MathException Unexpected(MathToken token) => token.Kind == MathTokenKind.EndOfInput
        ? new MathException("Syntax error: the input ends unexpectedly.")
        : new MathException($"Syntax error at column {token.Position + 1}: unexpected '{token.Text}'.");
}

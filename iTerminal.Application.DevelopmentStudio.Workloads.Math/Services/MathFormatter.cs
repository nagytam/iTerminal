using System.Globalization;
using System.Numerics;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>
/// Prints an expression in the syntax of a dialect. The Wolfram Language writes <c>Sin[x]</c>, <c>{1, 2}</c>, <c>x^2</c>, <c>2 x</c>,
/// <c>Sqrt[2]</c> and <c>x -> 2</c>; Octave writes <c>sin(x)</c>, <c>[1, 2]</c>, <c>x^2</c>, <c>2*x</c>, <c>sqrt(2)</c> and <c>x = 2</c>.
/// </summary>
public sealed class MathFormatter(MathDialect dialect)
{
    private bool Octave => dialect == MathDialect.Octave;

    public string Format(MathExpr expr) => expr switch
    {
        MathInteger i => i.Value.ToString(CultureInfo.InvariantCulture),
        MathRational r => $"{r.Numerator}/{r.Denominator}",
        MathReal r => FormatReal(r.Value),
        MathSymbol s => FormatSymbol(s.Name),
        MathText t => t.Text,
        MathApply a => FormatApply(a),
        _ => string.Empty,
    };

    private string FormatReal(double value)
    {
        if (Octave) return value.ToString("G5", CultureInfo.InvariantCulture);
        if (double.IsInteger(value) && System.Math.Abs(value) < 1e15) return value.ToString("F0", CultureInfo.InvariantCulture) + ".";
        return value.ToString("G6", CultureInfo.InvariantCulture);
    }

    private string FormatSymbol(string name) => (name, Octave) switch
    {
        ("Pi", true) => "pi",
        ("E", true) => "e",
        ("True", true) => "true",
        ("False", true) => "false",
        ("All", true) => ":",
        _ => name,
    };

    private string FormatApply(MathApply a)
    {
        switch (a.Head)
        {
            case "List":
                return FormatList(a);
            case "Plus":
                return FormatSum(a.Args);
            case "Times":
                return FormatProduct(a.Args);
            case "Power":
                return FormatProduct([a]);
            case "Rule":
                return Octave ? $"{Format(a.Args[0])} = {Format(a.Args[1])}" : $"{Format(a.Args[0])} -> {Format(a.Args[1])}";
            case "Equal":
                return Binary("==", a);
            case "Unequal":
                return Binary("!=", a);
            case "Less":
                return Binary("<", a);
            case "Greater":
                return Binary(">", a);
            case "LessEqual":
                return Binary("<=", a);
            case "GreaterEqual":
                return Binary(">=", a);
            case "And":
                return Binary("&&", a);
            case "Or":
                return Binary("||", a);
            case "Not":
                return "!" + FormatFactor(a.Args[0]);
            case "ReplaceAll":
                return Binary("/.", a);
            case "Dot":
                return Binary(Octave ? "*" : ".", a);
            case "Transpose":
                return Octave ? FormatFactor(a.Args[0]) + "'" : $"Transpose[{Format(a.Args[0])}]";
            case "Part":
                return Octave
                    ? $"{Format(a.Args[0])}({string.Join(", ", a.Args.Skip(1).Select(Format))})"
                    : $"{Format(a.Args[0])}[[{string.Join(", ", a.Args.Skip(1).Select(Format))}]]";
            case "Range":
                return FormatRange(a.Args);
            case "Lambda":
                return Octave
                    ? $"@({string.Join(", ", ArgsOf(a.Args[0]).Select(Format))}) {Format(a.Args[1])}"
                    : $"Function[{{{string.Join(", ", ArgsOf(a.Args[0]).Select(Format))}}}, {Format(a.Args[1])}]";
            case "Pattern":
                return Format(a.Args[0]) + "_";
            default:
                string name = Octave ? MathNames.ToOctave(a.Head) : a.Head;
                return Octave
                    ? $"{name}({string.Join(", ", a.Args.Select(Format))})"
                    : $"{name}[{string.Join(", ", a.Args.Select(Format))}]";
        }
    }

    private string Binary(string op, MathApply a)
    {
        string text = op == "!=" && Octave ? "!=" : op;
        return $"{Format(a.Args[0])} {text} {Format(a.Args[1])}";
    }

    private string FormatRange(IReadOnlyList<MathExpr> args)
    {
        if (!Octave) return $"Range[{string.Join(", ", args.Select(Format))}]";
        // The internal order is start, stop, step; Octave writes start:step:stop.
        return args.Count == 2
            ? $"{Format(args[0])}:{Format(args[1])}"
            : $"{Format(args[0])}:{Format(args[2])}:{Format(args[1])}";
    }

    private string FormatList(MathApply list)
    {
        if (!Octave) return "{" + string.Join(", ", list.Args.Select(Format)) + "}";
        if (list.Args.Count == 0) return "[]";
        if (list.Args.All(row => row is MathApply { Head: "List" }))
        {
            return "[" + string.Join("; ", list.Args.Select(row => string.Join(", ", ArgsOf(row).Select(Format)))) + "]";
        }

        return "[" + string.Join(", ", list.Args.Select(Format)) + "]";
    }

    /// <summary>A sum: the first term as it is, the rest joined with plus or minus, a negative term written as a subtraction.</summary>
    private string FormatSum(IReadOnlyList<MathExpr> terms)
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < terms.Count; i++)
        {
            MathExpr term = terms[i];
            if (IsNegative(term))
            {
                text.Append(i == 0 ? "-" : " - ").Append(FormatTerm(MathAlgebra.Negate(term)));
            }
            else
            {
                if (i > 0) text.Append(" + ");
                text.Append(FormatTerm(term));
            }
        }

        return text.ToString();
    }

    private string FormatTerm(MathExpr term) => term is MathApply { Head: "Times" or "Power" } ? FormatProduct(FactorsOf(term)) : Format(term);

    private static IReadOnlyList<MathExpr> FactorsOf(MathExpr term) => term is MathApply { Head: "Times" } product ? product.Args : [term];

    private static bool IsNegative(MathExpr term) => term switch
    {
        MathInteger i => i.Value.Sign < 0,
        MathRational r => r.Numerator.Sign < 0,
        MathReal r => r.Value < 0,
        MathApply { Head: "Times", Args: [var first, ..] } => IsNegative(first),
        _ => false,
    };

    /// <summary>A product: the numerator factors, then the denominator factors after a slash. Negative powers go to the denominator.</summary>
    private string FormatProduct(IReadOnlyList<MathExpr> factors)
    {
        string sign = "";
        var numerator = new List<string>();
        var denominator = new List<string>();
        foreach (MathExpr factor in factors)
        {
            switch (factor)
            {
                case MathInteger or MathReal when IsNegative(factor):
                    sign = "-";
                    AddNumber(numerator, MathAlgebra.Negate(factor));
                    break;
                case MathInteger or MathReal:
                    AddNumber(numerator, factor);
                    break;
                case MathRational r:
                    if (r.Numerator.Sign < 0)
                    {
                        sign = "-";
                    }

                    if (BigInteger.Abs(r.Numerator) != 1) numerator.Add(BigInteger.Abs(r.Numerator).ToString(CultureInfo.InvariantCulture));
                    denominator.Add(r.Denominator.ToString(CultureInfo.InvariantCulture));
                    break;
                case MathApply { Head: "Power", Args: [var powerBase, var exponent] } when IsNegative(exponent):
                    MathExpr positive = MathAlgebra.Negate(exponent);
                    denominator.Add(IsOne(positive) ? FormatFactor(powerBase) : FormatPower(powerBase, positive));
                    break;
                case MathApply { Head: "Power", Args: [var powerBase, var exponent] }:
                    numerator.Add(FormatPower(powerBase, exponent));
                    break;
                default:
                    numerator.Add(FormatFactor(factor));
                    break;
            }
        }

        string factorSeparator = Octave ? "*" : " ";
        string top = numerator.Count == 0 ? "1" : string.Join(factorSeparator, numerator);
        if (denominator.Count == 0) return sign + top;
        string bottom = denominator.Count == 1 ? denominator[0] : "(" + string.Join(factorSeparator, denominator) + ")";
        return sign + top + "/" + bottom;
    }

    private static void AddNumber(List<string> numerator, MathExpr number)
    {
        if (!IsOne(number)) numerator.Add(new MathFormatter(MathDialect.Mathematica).Format(number));
    }

    private string FormatPower(MathExpr powerBase, MathExpr exponent)
    {
        if (exponent is MathRational { Numerator.IsOne: true, Denominator: var two } && two == 2)
        {
            return Octave ? $"sqrt({Format(powerBase)})" : $"Sqrt[{Format(powerBase)}]";
        }

        string baseText = IsAtomic(powerBase) ? Format(powerBase) : "(" + Format(powerBase) + ")";
        string exponentText = IsAtomic(exponent) ? Format(exponent) : "(" + Format(exponent) + ")";
        return baseText + "^" + exponentText;
    }

    private string FormatFactor(MathExpr factor) => factor is MathApply { Head: "Plus" } sum ? "(" + FormatSum(sum.Args) + ")" : Format(factor);

    private static bool IsAtomic(MathExpr expr) => expr switch
    {
        MathInteger i => i.Value.Sign >= 0,
        MathSymbol => true,
        MathApply { Head: not ("Plus" or "Times" or "Power") } => true,
        _ => false,
    };
}

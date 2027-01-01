using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>Symbolic differentiation by the rules of the elementary functions, and indefinite integration from a table.</summary>
public static class MathCalculus
{
    public static MathExpr Derivative(MathExpr f, string x)
    {
        if (!Contains(f, x)) return Zero;
        switch (f)
        {
            case MathSymbol:
                return One;
            case MathApply { Head: "Plus" } sum:
                return MathAlgebra.Plus(sum.Args.Select(term => Derivative(term, x)));
            case MathApply { Head: "Times" } product:
            {
                var terms = new List<MathExpr>();
                for (int i = 0; i < product.Args.Count; i++)
                {
                    var factors = product.Args.ToList();
                    factors[i] = Derivative(product.Args[i], x);
                    terms.Add(MathAlgebra.Times(factors));
                }

                return MathAlgebra.Plus(terms);
            }
            case MathApply { Head: "Power", Args: [var b, var e] }:
                if (!Contains(e, x))
                {
                    return MathAlgebra.Times([e, MathAlgebra.Power(b, MathAlgebra.Plus([e, Int(-1)])), Derivative(b, x)]);
                }

                if (!Contains(b, x))
                {
                    return MathAlgebra.Times([f, Apply("Log", b), Derivative(e, x)]);
                }

                return MathAlgebra.Times([f, MathAlgebra.Plus([
                    MathAlgebra.Times([Derivative(e, x), Apply("Log", b)]),
                    MathAlgebra.Times([e, Derivative(b, x), MathAlgebra.Power(b, Int(-1))]),
                ])]);
            case MathApply { Head: var head, Args: [var u] }:
                return Chain(head, u, x);
            default:
                throw new MathException($"Cannot differentiate this expression in {x}.");
        }
    }

    /// <summary>The indefinite integral, without its constant. Polynomials, powers, and the sine, cosine and exponential of a linear argument.</summary>
    public static MathExpr Indefinite(MathExpr f, string x)
    {
        if (!Contains(f, x)) return MathAlgebra.Times([f, Symbol(x)]);
        switch (f)
        {
            case MathApply { Head: "Plus" } sum:
                return MathAlgebra.Plus(sum.Args.Select(term => Indefinite(term, x)));
            case MathApply { Head: "Times" } product when product.Args.Any(arg => !Contains(arg, x)):
            {
                List<MathExpr> constants = product.Args.Where(arg => !Contains(arg, x)).ToList();
                List<MathExpr> varying = product.Args.Where(arg => Contains(arg, x)).ToList();
                return MathAlgebra.Times([MathAlgebra.Times(constants), Indefinite(MathAlgebra.Times(varying), x)]);
            }
        }

        if (TryPolynomial(f, x, out MathExpr? polynomial)) return polynomial;

        switch (f)
        {
            case MathApply { Head: "Power", Args: [var b, var e] } when !Contains(e, x):
            {
                if (Linear(b, x, out MathExpr slope, out _))
                {
                    if (IsNumberValue(e, -1)) return MathAlgebra.Times([MathAlgebra.Power(slope, Int(-1)), Apply("Log", b)]);
                    MathExpr next = MathAlgebra.Plus([e, Int(1)]);
                    return MathAlgebra.Times([MathAlgebra.Power(b, next), MathAlgebra.Power(MathAlgebra.Times([slope, next]), Int(-1))]);
                }

                break;
            }
            case MathApply { Head: "Log", Args: [var logArgument] } when logArgument is MathSymbol log && log.Name == x:
                return MathAlgebra.Plus([MathAlgebra.Times([f, Symbol(x)]), MathAlgebra.Times([Int(-1), Symbol(x)])]);
            case MathApply { Head: var head, Args: [var u] } when head is "Sin" or "Cos" or "Exp" && Linear(u, x, out MathExpr a, out _):
                return head switch
                {
                    "Sin" => MathAlgebra.Times([Int(-1), MathAlgebra.Power(a, Int(-1)), Apply("Cos", u)]),
                    "Cos" => MathAlgebra.Times([MathAlgebra.Power(a, Int(-1)), Apply("Sin", u)]),
                    _ => MathAlgebra.Times([MathAlgebra.Power(a, Int(-1)), Apply("Exp", u)]),
                };
        }

        throw new MathException("No closed form for this integral in the integration table.");
    }

    private static MathExpr Chain(string head, MathExpr u, string x)
    {
        MathExpr du = Derivative(u, x);
        return head switch
        {
            "Sin" => MathAlgebra.Times([Apply("Cos", u), du]),
            "Cos" => MathAlgebra.Times([Int(-1), Apply("Sin", u), du]),
            "Tan" => MathAlgebra.Times([MathAlgebra.Power(Apply("Cos", u), Int(-2)), du]),
            "Exp" => MathAlgebra.Times([Apply("Exp", u), du]),
            "Log" => MathAlgebra.Times([du, MathAlgebra.Power(u, Int(-1))]),
            "Sinh" => MathAlgebra.Times([Apply("Cosh", u), du]),
            "Cosh" => MathAlgebra.Times([Apply("Sinh", u), du]),
            "Tanh" => MathAlgebra.Times([MathAlgebra.Power(Apply("Cosh", u), Int(-2)), du]),
            "ArcTan" => MathAlgebra.Times([du, MathAlgebra.Power(MathAlgebra.Plus([Int(1), MathAlgebra.Power(u, Int(2))]), Int(-1))]),
            _ => throw new MathException($"Cannot differentiate {MathNames.ToOctave(head)}."),
        };
    }

    private static bool TryPolynomial(MathExpr f, string x, out MathExpr result)
    {
        try
        {
            Dictionary<int, MathExpr> coefficients = MathPolynomial.Coefficients(f, x);
            var terms = new List<MathExpr>();
            foreach ((int degree, MathExpr coefficient) in coefficients)
            {
                MathExpr next = Int(degree + 1);
                terms.Add(MathAlgebra.Times([coefficient, MathAlgebra.Power(Symbol(x), next), MathAlgebra.Power(next, Int(-1))]));
            }

            result = MathAlgebra.Plus(terms);
            return true;
        }
        catch (MathException)
        {
            result = Zero;
            return false;
        }
    }

    /// <summary>True when <paramref name="u"/> is <c>slope x + offset</c> with both free of x.</summary>
    private static bool Linear(MathExpr u, string x, out MathExpr slope, out MathExpr offset)
    {
        slope = Zero;
        offset = Zero;
        if (!Contains(u, x)) return false;
        try
        {
            Dictionary<int, MathExpr> coefficients = MathPolynomial.Coefficients(u, x);
            if (coefficients.Keys.Any(degree => degree > 1) || !coefficients.TryGetValue(1, out MathExpr? a) || IsZero(a)) return false;
            slope = a;
            offset = coefficients.TryGetValue(0, out MathExpr? c) ? c : Zero;
            return true;
        }
        catch (MathException)
        {
            return false;
        }
    }

    private static bool IsNumberValue(MathExpr expr, long value) => expr is MathInteger i && i.Value == value;
}

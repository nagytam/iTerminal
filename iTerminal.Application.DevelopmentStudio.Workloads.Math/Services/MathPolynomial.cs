using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>Expansion of products and powers of sums, and the coefficients of a polynomial in one symbol.</summary>
public static class MathPolynomial
{
    private const int MaxPower = 64;

    public static MathExpr Expand(MathExpr expr) => expr switch
    {
        MathApply { Head: "Plus" } sum => MathAlgebra.Plus(sum.Args.Select(Expand)),
        MathApply { Head: "Times" } product => ExpandProduct(product.Args.Select(Expand).ToList()),
        MathApply { Head: "Power", Args: [var powerBase, MathInteger k] } when k.Value > 1 && k.Value <= MaxPower && Expand(powerBase) is MathApply { Head: "Plus" } sum =>
            ExpandProduct(Enumerable.Repeat<MathExpr>(sum, (int)k.Value).ToList()),
        MathApply apply => new MathApply(apply.Head, apply.Args.Select(Expand).ToArray()),
        _ => expr,
    };

    /// <summary>The coefficient of each power of the variable, by degree. Throws when the expression is not a polynomial in it.</summary>
    public static Dictionary<int, MathExpr> Coefficients(MathExpr expr, string variable)
    {
        var coefficients = new Dictionary<int, MathExpr>();
        foreach (MathExpr term in TermsOf(Expand(expr)))
        {
            int degree = 0;
            var others = new List<MathExpr>();
            foreach (MathExpr factor in FactorsOf(term))
            {
                switch (factor)
                {
                    case MathSymbol symbol when symbol.Name == variable:
                        degree++;
                        break;
                    case MathApply { Head: "Power", Args: [MathSymbol power, MathInteger exponent] } when power.Name == variable && exponent.Value.Sign >= 0 && exponent.Value < MaxPower:
                        degree += (int)exponent.Value;
                        break;
                    default:
                        if (Contains(factor, variable)) throw new MathException($"The expression is not a polynomial in {variable}.");
                        others.Add(factor);
                        break;
                }
            }

            MathExpr coefficient = MathAlgebra.Times(others);
            coefficients[degree] = coefficients.TryGetValue(degree, out MathExpr? previous) ? MathAlgebra.Plus([previous, coefficient]) : coefficient;
        }

        return coefficients;
    }

    /// <summary>The terms of a sum, or the expression itself.</summary>
    public static IReadOnlyList<MathExpr> TermsOf(MathExpr expr) => expr is MathApply { Head: "Plus" } sum ? sum.Args : [expr];

    /// <summary>The factors of a product, or the expression itself.</summary>
    public static IReadOnlyList<MathExpr> FactorsOf(MathExpr expr) => expr is MathApply { Head: "Times" } product ? product.Args : [expr];

    private static MathExpr ExpandProduct(List<MathExpr> factors)
    {
        List<MathExpr> terms = [One];
        foreach (MathExpr factor in factors)
        {
            IReadOnlyList<MathExpr> parts = TermsOf(factor);
            terms = [.. terms.SelectMany(term => parts.Select(part => MathAlgebra.Times([term, part])))];
        }

        return MathAlgebra.Plus(terms);
    }
}

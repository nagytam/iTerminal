using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>
/// Solves equations. One polynomial of degree one or two in one variable is solved in closed form; a square system of linear
/// equations is solved by Cramer's rule. Each equation is given as the polynomial that equals zero.
/// </summary>
public static class MathSolver
{
    /// <summary>The solutions, each a row of values in the order of the variables.</summary>
    public static IReadOnlyList<IReadOnlyList<MathExpr>> Solve(IReadOnlyList<MathExpr> polynomials, IReadOnlyList<string> variables, Func<MathExpr, MathExpr> evaluate)
    {
        if (polynomials.Count == 1 && variables.Count == 1)
        {
            return Quadratic(polynomials[0], variables[0], evaluate).Select(root => (IReadOnlyList<MathExpr>)[root]).ToList();
        }

        if (polynomials.Count == variables.Count)
        {
            return [LinearSystem(polynomials, variables, evaluate)];
        }

        throw new MathException("Only one equation in one variable, or a square system of linear equations, is solved.");
    }

    private static IReadOnlyList<MathExpr> Quadratic(MathExpr polynomial, string variable, Func<MathExpr, MathExpr> evaluate)
    {
        Dictionary<int, MathExpr> coefficients = MathPolynomial.Coefficients(polynomial, variable);
        int degree = coefficients.Where(pair => !IsZero(pair.Value)).Select(pair => pair.Key).DefaultIfEmpty(-1).Max();
        if (degree < 0) throw new MathException("Every value is a solution of this equation.");
        if (degree == 0) return [];
        MathExpr Get(int k) => coefficients.TryGetValue(k, out MathExpr? value) ? value : Zero;

        if (degree == 1)
        {
            return [evaluate(MathAlgebra.Times([Int(-1), Get(0), MathAlgebra.Power(Get(1), Int(-1))]))];
        }

        if (degree > 2)
        {
            throw new MathException("Equations of degree above two are not solved in closed form.");
        }

        MathExpr a = Get(2);
        MathExpr b = Get(1);
        MathExpr c = Get(0);
        MathExpr discriminant = evaluate(MathAlgebra.Plus([MathAlgebra.Power(b, Int(2)), MathAlgebra.Times([Int(-4), a, c])]));
        MathExpr denominator = MathAlgebra.Power(MathAlgebra.Times([Int(2), a]), Int(-1));
        MathExpr minusB = MathAlgebra.Negate(b);
        if (IsZero(discriminant))
        {
            return [evaluate(MathAlgebra.Times([minusB, denominator]))];
        }

        MathExpr root = MathAlgebra.Power(discriminant, new MathRational(1, 2));
        MathExpr low = evaluate(MathAlgebra.Times([MathAlgebra.Plus([minusB, MathAlgebra.Negate(root)]), denominator]));
        MathExpr high = evaluate(MathAlgebra.Times([MathAlgebra.Plus([minusB, root]), denominator]));
        double? lowValue = MathNumeric.TryEvaluate(low);
        double? highValue = MathNumeric.TryEvaluate(high);
        return lowValue is not null && highValue is not null && highValue < lowValue ? [high, low] : [low, high];
    }

    private static IReadOnlyList<MathExpr> LinearSystem(IReadOnlyList<MathExpr> polynomials, IReadOnlyList<string> variables, Func<MathExpr, MathExpr> evaluate)
    {
        int n = variables.Count;
        var zeros = variables.ToDictionary(name => name, _ => Zero, StringComparer.Ordinal);
        var coefficients = new MathExpr[n, n];
        var constants = new MathExpr[n];
        for (int i = 0; i < n; i++)
        {
            MathExpr expanded = MathPolynomial.Expand(polynomials[i]);
            foreach (string variable in variables)
            {
                Dictionary<int, MathExpr> byDegree = MathPolynomial.Coefficients(expanded, variable);
                if (byDegree.Keys.Any(degree => degree > 1)) throw new MathException("The system is not linear.");
                if (byDegree.TryGetValue(1, out MathExpr? slope) && variables.Any(other => other != variable && Contains(slope, other)))
                {
                    throw new MathException("The system is not linear.");
                }
            }

            constants[i] = evaluate(MathAlgebra.Negate(MathExprs.Substitute(expanded, zeros)));
            for (int j = 0; j < n; j++)
            {
                coefficients[i, j] = evaluate(MathExprs.Substitute(MathCalculus.Derivative(expanded, variables[j]), zeros));
            }
        }

        return MathMatrix.SolveCramer(coefficients, constants);
    }
}

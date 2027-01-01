using System.Numerics;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>
/// The canonical forms of sums, products and powers, the same for both dialects: exact numbers stay exact, like terms are
/// collected, equal factors become powers, numbers come first, and the terms are ordered by degree then by their text.
/// </summary>
public static class MathAlgebra
{
    private const int MaxExponent = 10000;

    public static MathExpr Rational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new MathException("Division by zero.");
        if (denominator.Sign < 0)
        {
            numerator = -numerator;
            denominator = -denominator;
        }

        BigInteger gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        if (!gcd.IsOne)
        {
            numerator /= gcd;
            denominator /= gcd;
        }

        return denominator.IsOne ? new MathInteger(numerator) : new MathRational(numerator, denominator);
    }

    /// <summary>The numerator and denominator of an exact number; an integer has denominator one.</summary>
    public static (BigInteger Numerator, BigInteger Denominator) Fraction(MathExpr number) => number switch
    {
        MathInteger i => (i.Value, BigInteger.One),
        MathRational r => (r.Numerator, r.Denominator),
        _ => throw new InvalidOperationException("Not an exact number."),
    };

    public static double ToDouble(MathExpr number) => number switch
    {
        MathInteger i => (double)i.Value,
        MathRational r => (double)r.Numerator / (double)r.Denominator,
        MathReal r => r.Value,
        _ => throw new InvalidOperationException("Not a number."),
    };

    public static MathExpr AddNumbers(MathExpr a, MathExpr b)
    {
        if (IsExact(a) && IsExact(b))
        {
            (BigInteger an, BigInteger ad) = Fraction(a);
            (BigInteger bn, BigInteger bd) = Fraction(b);
            return Rational(an * bd + bn * ad, ad * bd);
        }

        return new MathReal(ToDouble(a) + ToDouble(b));
    }

    public static MathExpr MultiplyNumbers(MathExpr a, MathExpr b)
    {
        if (IsExact(a) && IsExact(b))
        {
            (BigInteger an, BigInteger ad) = Fraction(a);
            (BigInteger bn, BigInteger bd) = Fraction(b);
            return Rational(an * bn, ad * bd);
        }

        return new MathReal(ToDouble(a) * ToDouble(b));
    }

    /// <summary>A power in canonical form. An exact base with an integer exponent stays exact; <c>Sqrt</c> of a perfect square is exact.</summary>
    public static MathExpr Power(MathExpr expr, MathExpr exponent)
    {
        if (IsZero(exponent)) return One;
        if (IsOne(exponent)) return expr;
        if (IsOne(expr)) return One;

        if (IsExact(expr) && exponent is MathInteger exact)
        {
            if (IsZero(expr))
            {
                if (exact.Value.Sign < 0) throw new MathException("Division by zero.");
                return Zero;
            }

            if (BigInteger.Abs(exact.Value) > MaxExponent) throw new MathException("The exponent is too large.");
            (BigInteger numerator, BigInteger denominator) = Fraction(expr);
            int power = (int)BigInteger.Abs(exact.Value);
            BigInteger top = BigInteger.Pow(numerator, power);
            BigInteger bottom = BigInteger.Pow(denominator, power);
            return exact.Value.Sign >= 0 ? Rational(top, bottom) : Rational(bottom, top);
        }

        if (expr is MathInteger { Value.Sign: >= 0 } square && exponent is MathRational { Numerator.IsOne: true, Denominator: var half } && half == 2)
        {
            return SquareRoot(square.Value);
        }

        if ((expr is MathReal || exponent is MathReal) && IsNumber(expr) && IsNumber(exponent))
        {
            double result = System.Math.Pow(ToDouble(expr), ToDouble(exponent));
            if (double.IsNaN(result)) throw new MathException("Complex results are not supported.");
            return new MathReal(result);
        }

        if (expr is MathApply { Head: "Power", Args: [var innerBase, var innerExponent] } && exponent is MathInteger)
        {
            return Power(innerBase, Times([innerExponent, exponent]));
        }

        return Apply("Power", expr, exponent);
    }

    /// <summary>A product in canonical form: flattened, numbers multiplied, equal factors combined, and a number times a sum distributed.</summary>
    public static MathExpr Times(IEnumerable<MathExpr> factors)
    {
        var flat = new List<MathExpr>();
        foreach (MathExpr factor in factors) Flatten(factor, "Times", flat);

        MathExpr coefficient = One;
        var bases = new Dictionary<string, (MathExpr Base, MathExpr Exponent)>();
        var order = new List<string>();
        foreach (MathExpr factor in flat)
        {
            if (IsNumber(factor))
            {
                coefficient = MultiplyNumbers(coefficient, factor);
                continue;
            }

            MathExpr baseExpr = factor;
            MathExpr exponent = One;
            if (factor is MathApply { Head: "Power", Args: [var powerBase, var powerExponent] })
            {
                baseExpr = powerBase;
                exponent = powerExponent;
            }

            string key = FullForm(baseExpr);
            if (bases.TryGetValue(key, out var entry))
            {
                bases[key] = (entry.Base, Plus([entry.Exponent, exponent]));
            }
            else
            {
                bases[key] = (baseExpr, exponent);
                order.Add(key);
            }
        }

        if (IsZero(coefficient)) return Zero;

        var items = new List<MathExpr>();
        foreach (string key in order)
        {
            (MathExpr baseExpr, MathExpr exponent) = bases[key];
            if (IsZero(exponent)) continue;
            items.Add(Power(baseExpr, exponent));
        }

        if (!IsOne(coefficient) && items.Count == 1 && items[0] is MathApply { Head: "Plus" } sum)
        {
            return Plus(sum.Args.Select(term => Times([coefficient, term])));
        }

        items.Sort(Compare);
        if (!IsOne(coefficient)) items.Insert(0, coefficient);
        return items.Count switch
        {
            0 => One,
            1 => items[0],
            _ => Apply("Times", items.ToArray()),
        };
    }

    /// <summary>A sum in canonical form: flattened, numbers added, like terms collected, zero terms dropped, terms ordered.</summary>
    public static MathExpr Plus(IEnumerable<MathExpr> terms)
    {
        var flat = new List<MathExpr>();
        foreach (MathExpr term in terms) Flatten(term, "Plus", flat);

        MathExpr constant = Zero;
        var sums = new Dictionary<string, (MathExpr Base, MathExpr Coefficient)>();
        var order = new List<string>();
        foreach (MathExpr term in flat)
        {
            if (IsNumber(term))
            {
                constant = AddNumbers(constant, term);
                continue;
            }

            (MathExpr coefficient, MathExpr remainder) = SplitCoefficient(term);
            string key = FullForm(remainder);
            if (sums.TryGetValue(key, out var entry))
            {
                sums[key] = (entry.Base, AddNumbers(entry.Coefficient, coefficient));
            }
            else
            {
                sums[key] = (remainder, coefficient);
                order.Add(key);
            }
        }

        var items = new List<MathExpr>();
        if (!IsZero(constant)) items.Add(constant);
        foreach (string key in order)
        {
            (MathExpr baseExpr, MathExpr coefficient) = sums[key];
            if (IsZero(coefficient)) continue;
            items.Add(IsOne(coefficient) ? baseExpr : Times([coefficient, baseExpr]));
        }

        items.Sort(Compare);
        return items.Count switch
        {
            0 => Zero,
            1 => items[0],
            _ => Apply("Plus", items.ToArray()),
        };
    }

    /// <summary>The negation of an expression: <c>-1</c> times it.</summary>
    public static MathExpr Negate(MathExpr expr) => Times([Int(-1), expr]);

    /// <summary>The number that multiplies a term, and the term without it: <c>3 x y</c> is <c>3</c> and <c>x y</c>.</summary>
    public static (MathExpr Coefficient, MathExpr Remainder) SplitCoefficient(MathExpr term)
    {
        if (term is not MathApply { Head: "Times" } product) return (One, term);

        MathExpr coefficient = One;
        var rest = new List<MathExpr>();
        foreach (MathExpr factor in product.Args)
        {
            if (IsNumber(factor)) coefficient = MultiplyNumbers(coefficient, factor);
            else rest.Add(factor);
        }

        if (rest.Count == 0) return (coefficient, One);
        return (coefficient, rest.Count == 1 ? rest[0] : Apply("Times", rest.ToArray()));
    }

    /// <summary>The degree of a term in its symbols: a number is 0, a symbol 1, a power multiplies, a sum takes its largest.</summary>
    public static int Degree(MathExpr expr) => expr switch
    {
        MathInteger or MathRational or MathReal => 0,
        MathApply { Head: "Times" } product => product.Args.Sum(Degree),
        MathApply { Head: "Plus" } sum => sum.Args.Max(Degree),
        MathApply { Head: "Power", Args: [var powerBase, MathInteger k] } when k.Value.Sign > 0 && k.Value < 1000 => Degree(powerBase) * (int)k.Value,
        _ => 1,
    };

    private static int Compare(MathExpr a, MathExpr b)
    {
        int byDegree = Degree(a).CompareTo(Degree(b));
        return byDegree != 0 ? byDegree : string.Compare(FullForm(a), FullForm(b), StringComparison.OrdinalIgnoreCase);
    }

    private static void Flatten(MathExpr expr, string head, List<MathExpr> into)
    {
        if (expr is MathApply apply && apply.Head == head)
        {
            foreach (MathExpr arg in apply.Args) into.Add(arg);
        }
        else
        {
            into.Add(expr);
        }
    }

    /// <summary>The square root of an integer: exact when it is a square, else the square factor taken out, as in <c>2 Sqrt[2]</c> for <c>Sqrt[8]</c>.</summary>
    private static MathExpr SquareRoot(BigInteger n)
    {
        BigInteger root = IntegerSqrt(n);
        if (root * root == n) return new MathInteger(root);
        BigInteger outside = BigInteger.One;
        BigInteger inside = n;
        for (BigInteger d = 2; d * d <= inside && d < 1_000_000; d++)
        {
            BigInteger square = d * d;
            while (inside % square == 0)
            {
                inside /= square;
                outside *= d;
            }
        }

        MathExpr rest = Apply("Power", new MathInteger(inside), new MathRational(1, 2));
        return outside.IsOne ? rest : Apply("Times", new MathInteger(outside), rest);
    }

    private static BigInteger IntegerSqrt(BigInteger n)
    {
        if (n < 2) return n;
        BigInteger x = BigInteger.One << (int)((n.GetBitLength() + 1) / 2);
        while (true)
        {
            BigInteger y = (x + n / x) >> 1;
            if (y >= x) return x;
            x = y;
        }
    }
}

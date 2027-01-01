using System.Globalization;
using System.Numerics;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>The built-in functions: arithmetic with threading over lists, the elementary functions, calculus, solving, matrices and plots.</summary>
public sealed partial class MathEvaluator
{
    private const int MaxRangeLength = 1_000_000;

    private bool TryBuiltin(string head, IReadOnlyList<MathExpr> args, out MathExpr result)
    {
        result = Zero;
        switch (head)
        {
            case "Plus" or "Times" or "Power" when args.Any(IsList):
                result = Thread(head, args);
                return true;
            case "Plus":
                result = MathAlgebra.Plus(args);
                return true;
            case "Times":
                result = MathAlgebra.Times(args);
                return true;
            case "Power":
                Require(head, args, 2);
                result = MathAlgebra.Power(args[0], args[1]);
                return true;
            case "OctaveTimes":
                Require(head, args, 2);
                result = IsMatrix(args[0], out _, out _) && IsMatrix(args[1], out _, out _)
                    ? MathMatrix.Multiply(args[0], args[1])
                    : Elementwise("Times", args[0], args[1]);
                return true;
            case "OctaveDivide":
                Require(head, args, 2);
                result = IsMatrix(args[1], out _, out _)
                    ? MathMatrix.Multiply(args[0], MathMatrix.Inverse(args[1]))
                    : Elementwise("Times", args[0], Elementwise("Power", args[1], Int(-1)));
                return true;
            case "OctavePower":
                Require(head, args, 2);
                result = IsMatrix(args[0], out _, out _) && args[1] is MathInteger power
                    ? MatrixPower(args[0], power.Value)
                    : Elementwise("Power", args[0], args[1]);
                return true;
            case "Dot":
                Require(head, args, 2);
                result = MathMatrix.Multiply(args[0], args[1]);
                return true;
            case "Transpose":
                Require(head, args, 1);
                result = IsList(args[0]) ? MathMatrix.Transpose(args[0]) : args[0];
                return true;
            case "Det":
                Require(head, args, 1);
                result = MathMatrix.Determinant(args[0]);
                return true;
            case "Inverse":
                Require(head, args, 1);
                result = MathMatrix.Inverse(args[0]);
                return true;
            case "Tr":
                Require(head, args, 1);
                result = MathMatrix.Trace(args[0]);
                return true;
            case "Sin" or "Cos" or "Tan" or "ArcSin" or "ArcCos" or "ArcTan" or "Sinh" or "Cosh" or "Tanh" or "Exp" or "Log" or "Abs":
                Require(head, args, 1);
                result = MapList(args[0], value => Elementary(head, value));
                return true;
            case "Sqrt":
                Require(head, args, 1);
                result = MapList(args[0], value => MathAlgebra.Power(value, new MathRational(1, 2)));
                return true;
            case "Equal" or "Unequal" or "Less" or "Greater" or "LessEqual" or "GreaterEqual":
                Require(head, args, 2);
                result = Compare(head, args[0], args[1]);
                return true;
            case "And" or "Or" or "Not":
                result = Logical(head, args);
                return true;
            case "Range":
                result = Range(args);
                return true;
            case "Length":
                Require(head, args, 1);
                result = IsList(args[0]) ? Int(ArgsOf(args[0]).Count) : Apply("Length", args[0]);
                return true;
            case "D":
                Require(head, args, 2);
                result = Derivative(args[0], args[1]);
                return true;
            case "Integrate":
                Require(head, args, 2, 4);
                result = args.Count == 4
                    ? Integrate(args[0], List([args[1], args[2], args[3]]))
                    : Integrate(args[0], args[1]);
                return true;
            case "Expand":
                Require(head, args, 1);
                result = MathPolynomial.Expand(args[0]);
                return true;
            case "Simplify":
                Require(head, args, 1);
                result = Simplify(args[0]);
                return true;
            case "Solve":
                Require(head, args, 2);
                result = Solve(args[0], args[1]);
                return true;
            case "N":
                Require(head, args, 1, 2);
                int digits = args.Count == 2 && args[1] is MathInteger count ? (int)count.Value : 0;
                result = MapList(args[0], value => MathNumeric.TryEvaluate(value) is { } number ? new MathReal(MathNumeric.Round(number, digits)) : value);
                return true;
            case "ReplaceAll":
                Require(head, args, 2);
                result = Evaluate(MathExprs.Substitute(args[0], RuleValues(args[1])));
                return true;
            case "Substitute":
                Require(head, args, 3);
                result = Evaluate(MathExprs.Substitute(args[0], new Dictionary<string, MathExpr>(StringComparer.Ordinal) { [NameOf(args[1])] = args[2] }));
                return true;
            case "Plot":
                Require(head, args, 2);
                result = Plot(args[0], args[1]);
                return true;
            default:
                return false;
        }
    }

    private void Require(string head, IReadOnlyList<MathExpr> args, int count) => Require(head, args, count, count);

    private void Require(string head, IReadOnlyList<MathExpr> args, int min, int max)
    {
        if (args.Count < min || args.Count > max)
        {
            string expected = min == max ? $"{min}" : $"{min} to {max}";
            throw new MathException($"{DisplayName(head)} takes {expected} argument(s), not {args.Count}.");
        }
    }

    private string DisplayName(string head) => dialect == MathDialect.Octave ? MathNames.ToOctave(head) : head;

    private static bool IsList(MathExpr expr) => expr is MathApply { Head: "List" };

    private static string NameOf(MathExpr expr) => expr is MathSymbol symbol
        ? symbol.Name
        : throw new MathException("A variable is expected.");

    /// <summary>Applies a function to each element of a list, and to the expression itself when it is not a list.</summary>
    private static MathExpr MapList(MathExpr expr, Func<MathExpr, MathExpr> function) =>
        IsList(expr) ? List(ArgsOf(expr).Select(item => MapList(item, function))) : function(expr);

    /// <summary>Applies a head element by element over lists of the same length; a scalar is repeated.</summary>
    private MathExpr Thread(string head, IReadOnlyList<MathExpr> args)
    {
        List<int> lengths = args.Where(IsList).Select(arg => ArgsOf(arg).Count).ToList();
        if (lengths.Any(length => length != lengths[0])) throw new MathException("The lists have different lengths.");
        return List(Enumerable.Range(0, lengths[0]).Select(i =>
            Evaluate(Apply(head, args.Select(arg => IsList(arg) ? ArgsOf(arg)[i] : arg).ToArray()))));
    }

    private MathExpr Elementwise(string head, params MathExpr[] args)
    {
        if (args.Any(IsList)) return Thread(head, args);
        return head switch
        {
            "Times" => MathAlgebra.Times(args),
            "Power" => MathAlgebra.Power(args[0], args[1]),
            _ => throw new MathException($"{head} is not an element-wise operator."),
        };
    }

    private static MathExpr MatrixPower(MathExpr matrix, BigInteger power)
    {
        if (!IsMatrix(matrix, out int n, out int columns) || n != columns) throw new MathException("The matrix power needs a square matrix.");
        if (BigInteger.Abs(power) > 1000) throw new MathException("The matrix power is computed up to 1000.");
        MathExpr baseMatrix = power.Sign < 0 ? MathMatrix.Inverse(matrix) : matrix;
        var identity = new MathExpr[n, n];
        for (int r = 0; r < n; r++)
        {
            for (int c = 0; c < n; c++) identity[r, c] = r == c ? One : Zero;
        }

        MathExpr result = MathMatrix.FromArray(identity, vector: false);
        for (int i = 0; i < (int)BigInteger.Abs(power); i++)
        {
            result = MathMatrix.Multiply(result, baseMatrix);
        }

        return result;
    }

    private static MathExpr Elementary(string head, MathExpr u)
    {
        if (IsZero(u))
        {
            return head switch
            {
                "Cos" or "Cosh" or "Exp" => One,
                "Log" => throw new MathException("The logarithm of zero is not defined."),
                "Abs" => Zero,
                _ => Zero,
            };
        }

        if (head == "Log" && IsOne(u)) return Zero;
        if (head == "Log" && IsSymbol(u, "E")) return One;
        if (IsSymbol(u, "Pi"))
        {
            if (head == "Sin" || head == "Tan") return Zero;
            if (head == "Cos") return Int(-1);
        }

        if (head == "Abs")
        {
            if (u is MathInteger or MathRational) return MathAlgebra.Rational(BigInteger.Abs(MathAlgebra.Fraction(u).Numerator), MathAlgebra.Fraction(u).Denominator);
            if (u is MathReal real) return new MathReal(System.Math.Abs(real.Value));
            return Apply(head, u);
        }

        if (u is MathReal)
        {
            double value = MathNumeric.TryEvaluate(Apply(head, u)) ?? double.NaN;
            if (double.IsNaN(value)) throw new MathException("Complex results are not supported.");
            return new MathReal(value);
        }

        return Apply(head, u);
    }

    private static MathExpr Compare(string head, MathExpr left, MathExpr right)
    {
        if (head == "Equal" && FullForm(left) == FullForm(right)) return Symbol("True");
        double? a = MathNumeric.TryEvaluate(left);
        double? b = MathNumeric.TryEvaluate(right);
        if (a is null || b is null) return Apply(head, left, right);
        bool truth = head switch
        {
            "Equal" => a.Value.CompareTo(b.Value) == 0,
            "Unequal" => a.Value.CompareTo(b.Value) != 0,
            "Less" => a < b,
            "Greater" => a > b,
            "LessEqual" => a <= b,
            _ => a >= b,
        };
        return Symbol(truth ? "True" : "False");
    }

    private static MathExpr Logical(string head, IReadOnlyList<MathExpr> args)
    {
        static bool Is(MathExpr e, string name) => IsSymbol(e, name);
        switch (head)
        {
            case "Not" when args.Count == 1 && (Is(args[0], "True") || Is(args[0], "False")):
                return Symbol(Is(args[0], "True") ? "False" : "True");
            case "And" when args.Any(arg => Is(arg, "False")):
                return Symbol("False");
            case "And" when args.All(arg => Is(arg, "True")):
                return Symbol("True");
            case "Or" when args.Any(arg => Is(arg, "True")):
                return Symbol("True");
            case "Or" when args.All(arg => Is(arg, "False")):
                return Symbol("False");
            default:
                return Apply(head, args.ToArray());
        }
    }

    private static MathExpr Range(IReadOnlyList<MathExpr> args)
    {
        if (args.Count is < 2 or > 3) throw new MathException("A range takes a start, a stop and an optional step.");
        MathExpr start = args[0];
        MathExpr stop = args[1];
        MathExpr step = args.Count == 3 ? args[2] : Int(1);
        if (!IsNumber(start) || !IsNumber(stop) || !IsNumber(step)) throw new MathException("A range needs numbers.");
        if (IsZero(step)) throw new MathException("The step of a range cannot be zero.");

        bool ascending = MathAlgebra.ToDouble(step) > 0;
        var items = new List<MathExpr>();
        if (IsExact(start) && IsExact(stop) && IsExact(step))
        {
            for (MathExpr value = start; ascending ? MathAlgebra.ToDouble(value) <= MathAlgebra.ToDouble(stop) : MathAlgebra.ToDouble(value) >= MathAlgebra.ToDouble(stop); value = MathAlgebra.AddNumbers(value, step))
            {
                items.Add(value);
                if (items.Count > MaxRangeLength) throw new MathException("The range is too long.");
            }
        }
        else
        {
            double from = MathAlgebra.ToDouble(start);
            double by = MathAlgebra.ToDouble(step);
            int count = (int)System.Math.Floor((MathAlgebra.ToDouble(stop) - from) / by + 1e-9) + 1;
            if (count > MaxRangeLength) throw new MathException("The range is too long.");
            for (int k = 0; k < count; k++) items.Add(new MathReal(from + k * by));
        }

        return List(items);
    }

    private MathExpr Derivative(MathExpr f, MathExpr variable)
    {
        if (variable is MathApply { Head: "List" } spec && spec.Args.Count == 2 && spec.Args[0] is MathSymbol named && spec.Args[1] is MathInteger order)
        {
            MathExpr result = f;
            for (int i = 0; i < order.Value; i++) result = Evaluate(MathCalculus.Derivative(result, named.Name));
            return result;
        }

        return Evaluate(MathCalculus.Derivative(f, NameOf(variable)));
    }

    private MathExpr Integrate(MathExpr f, MathExpr variable)
    {
        if (variable is MathSymbol symbol) return Evaluate(MathCalculus.Indefinite(f, symbol.Name));
        if (variable is MathApply { Head: "List" } bounds && bounds.Args.Count == 3)
        {
            string name = NameOf(bounds.Args[0]);
            MathExpr antiderivative = MathCalculus.Indefinite(f, name);
            MathExpr upper = Evaluate(MathExprs.Substitute(antiderivative, new Dictionary<string, MathExpr>(StringComparer.Ordinal) { [name] = Evaluate(bounds.Args[2]) }));
            MathExpr lower = Evaluate(MathExprs.Substitute(antiderivative, new Dictionary<string, MathExpr>(StringComparer.Ordinal) { [name] = Evaluate(bounds.Args[1]) }));
            return Evaluate(MathAlgebra.Plus([upper, MathAlgebra.Negate(lower)]));
        }

        throw new MathException("Integrate takes a variable, or a variable with its bounds {x, a, b}.");
    }

    private MathExpr Solve(MathExpr equations, MathExpr variables)
    {
        List<MathExpr> items = IsList(equations) ? ArgsOf(equations).ToList() : [equations];
        List<string> names = IsList(variables) ? ArgsOf(variables).Select(NameOf).ToList() : [NameOf(variables)];
        List<MathExpr> polynomials = items.Select(EquationPolynomial).ToList();
        IReadOnlyList<IReadOnlyList<MathExpr>> solutions = MathSolver.Solve(polynomials, names, Evaluate);

        if (dialect == MathDialect.Octave && names.Count == 1)
        {
            return List(solutions.Select(solution => solution[0]));
        }

        return List(solutions.Select(solution => List(names.Select((name, i) => Apply("Rule", Symbol(name), solution[i])))));
    }

    /// <summary>The polynomial that an equation sets to zero: <c>l == r</c> is <c>l - r</c>, and a bare expression is itself.</summary>
    private static MathExpr EquationPolynomial(MathExpr equation) => equation is MathApply { Head: "Equal", Args: [var left, var right] }
        ? MathAlgebra.Plus([left, MathAlgebra.Negate(right)])
        : equation;

    private Dictionary<string, MathExpr> RuleValues(MathExpr rules)
    {
        var values = new Dictionary<string, MathExpr>(StringComparer.Ordinal);
        IEnumerable<MathExpr> list = IsList(rules) ? ArgsOf(rules) : [rules];
        foreach (MathExpr rule in list)
        {
            if (rule is not MathApply { Head: "Rule", Args: [var lhs, var rhs] }) throw new MathException("A replacement takes rules of the form x -> value.");
            values[NameOf(lhs)] = Evaluate(rhs);
        }

        return values;
    }

    private MathExpr Plot(MathExpr f, MathExpr range)
    {
        string variable = "x";
        MathExpr lowerExpr;
        MathExpr upperExpr;
        if (IsList(range) && ArgsOf(range) is [MathSymbol named, var fromBound, var toBound])
        {
            variable = named.Name;
            lowerExpr = fromBound;
            upperExpr = toBound;
        }
        else if (IsList(range) && ArgsOf(range) is [var bareFrom, var bareTo])
        {
            lowerExpr = bareFrom;
            upperExpr = bareTo;
        }
        else
        {
            throw new MathException("A plot takes a range {x, from, to}.");
        }

        MathExpr expression = f;
        if (f is MathApply { Head: "Lambda", Args: [MathApply parameters, var body] } && ArgsOf(parameters) is [MathSymbol parameter])
        {
            variable = parameter.Name;
            expression = body;
        }
        else if (f is MathSymbol function && environment.Functions.ContainsKey(function.Name))
        {
            expression = Apply(function.Name, Symbol(variable));
        }

        double lower = MathAlgebra.ToDouble(Evaluate(lowerExpr) is var l && IsNumber(l) ? l : throw new MathException("The plot bounds must be numbers."));
        double upper = MathAlgebra.ToDouble(Evaluate(upperExpr) is var u && IsNumber(u) ? u : throw new MathException("The plot bounds must be numbers."));
        string name = variable;
        double? Sample(double t) => MathNumeric.TryEvaluate(Evaluate(MathExprs.Substitute(expression, new Dictionary<string, MathExpr>(StringComparer.Ordinal) { [name] = new MathReal(t) })));
        return new MathText(MathPlot.Render(Sample, lower, upper, variable));
    }

    private static MathExpr Simplify(MathExpr expr)
    {
        MathExpr expanded = MathPolynomial.Expand(expr);
        MathExpr identities = Pythagorean(expanded);
        MathExpr best = expr;
        foreach (MathExpr candidate in new[] { expanded, identities }.Where(candidate => LeafCount(candidate) < LeafCount(best)))
        {
            best = candidate;
        }

        return best;
    }

    /// <summary>Replaces <c>c Sin[u]^2 + c Cos[u]^2</c> in a sum by <c>c</c>.</summary>
    private static MathExpr Pythagorean(MathExpr expr)
    {
        if (expr is not MathApply { Head: "Plus" } sum) return expr;
        var terms = sum.Args.ToList();
        bool changed = true;
        while (changed)
        {
            changed = false;
            for (int i = 0; i < terms.Count && !changed; i++)
            {
                (MathExpr ci, MathExpr bi) = MathAlgebra.SplitCoefficient(terms[i]);
                MathExpr? sinArgument = SquareOf(bi, "Sin");
                if (sinArgument is null) continue;
                for (int j = 0; j < terms.Count; j++)
                {
                    if (j == i) continue;
                    (MathExpr cj, MathExpr bj) = MathAlgebra.SplitCoefficient(terms[j]);
                    if (FullForm(cj) != FullForm(ci) || SquareOf(bj, "Cos") is not { } cosArgument || FullForm(cosArgument) != FullForm(sinArgument)) continue;
                    int first = System.Math.Min(i, j);
                    int second = System.Math.Max(i, j);
                    terms.RemoveAt(second);
                    terms.RemoveAt(first);
                    terms.Add(ci);
                    changed = true;
                    break;
                }
            }
        }

        return MathAlgebra.Plus(terms);
    }

    private static MathExpr? SquareOf(MathExpr expr, string head) =>
        expr is MathApply { Head: "Power", Args: [MathApply { Head: var h, Args: [var argument] }, MathInteger exponent] } && h == head && exponent.Value == 2 ? argument : null;

    private static int LeafCount(MathExpr expr) => expr is MathApply apply ? 1 + apply.Args.Sum(LeafCount) : 1;
}

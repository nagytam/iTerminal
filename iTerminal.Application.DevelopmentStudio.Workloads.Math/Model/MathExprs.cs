using System.Numerics;
using System.Text;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;

/// <summary>Constructors, tests and the FullForm text of the expression model.</summary>
public static class MathExprs
{
    public static MathExpr Zero { get; } = new MathInteger(BigInteger.Zero);

    public static MathExpr One { get; } = new MathInteger(BigInteger.One);

    public static MathExpr Int(long value) => new MathInteger(value);

    public static MathSymbol Symbol(string name) => new(name);

    public static MathApply Apply(string head, params MathExpr[] args) => new(head, args);

    public static MathApply List(IEnumerable<MathExpr> items) => new("List", items.ToArray());

    public static bool IsHead(MathExpr expr, string head) => expr is MathApply apply && apply.Head == head;

    public static IReadOnlyList<MathExpr> ArgsOf(MathExpr expr) => expr is MathApply apply ? apply.Args : [];

    public static bool IsNumber(MathExpr expr) => expr is MathInteger or MathRational or MathReal;

    public static bool IsExact(MathExpr expr) => expr is MathInteger or MathRational;

    public static bool IsZero(MathExpr expr) => expr switch
    {
        MathInteger i => i.Value.IsZero,
        MathReal r => r.Value == 0,
        _ => false,
    };

    public static bool IsOne(MathExpr expr) => expr is MathInteger { Value.IsOne: true } || expr is MathReal { Value: 1 };

    public static bool IsSymbol(MathExpr expr, string name) => expr is MathSymbol symbol && symbol.Name == name;

    /// <summary>True when a matrix: a list of at least one list, all of the same length.</summary>
    public static bool IsMatrix(MathExpr expr, out int rows, out int columns)
    {
        rows = 0;
        columns = 0;
        if (expr is not MathApply { Head: "List" } list || list.Args.Count == 0) return false;
        if (list.Args.Any(row => row is not MathApply { Head: "List" })) return false;
        int width = ((MathApply)list.Args[0]).Args.Count;
        rows = list.Args.Count;
        columns = width;
        return list.Args.All(row => ((MathApply)row).Args.Count == width);
    }

    /// <summary>True when the symbol occurs anywhere in the expression.</summary>
    public static bool Contains(MathExpr expr, string symbol) => expr switch
    {
        MathSymbol s => s.Name == symbol,
        MathApply a => a.Args.Any(arg => Contains(arg, symbol)),
        _ => false,
    };

    /// <summary>The expression with every symbol of the map replaced by its value. The result is not evaluated.</summary>
    public static MathExpr Substitute(MathExpr expr, IReadOnlyDictionary<string, MathExpr> values) => expr switch
    {
        MathSymbol s when values.TryGetValue(s.Name, out MathExpr? value) => value,
        MathApply a => new MathApply(a.Head, a.Args.Select(arg => Substitute(arg, values)).ToArray()),
        _ => expr,
    };

    /// <summary>The expression in FullForm, for comparisons and canonical ordering: <c>Plus[Power[x,2],Times[2,x]]</c>.</summary>
    public static string FullForm(MathExpr expr)
    {
        var text = new StringBuilder();
        Append(text, expr);
        return text.ToString();
    }

    private static void Append(StringBuilder text, MathExpr expr)
    {
        switch (expr)
        {
            case MathInteger i:
                text.Append(i.Value);
                break;
            case MathRational r:
                text.Append("Rational[").Append(r.Numerator).Append(',').Append(r.Denominator).Append(']');
                break;
            case MathReal r:
                text.Append('R').Append(r.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                break;
            case MathSymbol s:
                text.Append(s.Name);
                break;
            case MathText t:
                text.Append("Text[").Append(t.Text.Length).Append(']');
                break;
            case MathApply a:
                text.Append(a.Head).Append('[');
                for (int i = 0; i < a.Args.Count; i++)
                {
                    if (i > 0) text.Append(',');
                    Append(text, a.Args[i]);
                }

                text.Append(']');
                break;
        }
    }
}

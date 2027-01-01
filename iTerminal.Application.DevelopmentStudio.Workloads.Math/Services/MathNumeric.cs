using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>The numeric value of an expression in double precision, for <c>N</c>, the plot and the comparisons.</summary>
public static class MathNumeric
{
    /// <summary>The value, or null when the expression has a symbol that is not a known constant, or an unknown head.</summary>
    public static double? TryEvaluate(MathExpr expr)
    {
        switch (expr)
        {
            case MathInteger or MathRational or MathReal:
                return MathAlgebra.ToDouble(expr);
            case MathSymbol { Name: "Pi" }:
                return System.Math.PI;
            case MathSymbol { Name: "E" }:
                return System.Math.E;
            case MathApply { Head: "Plus" or "Times" } product:
            {
                double? total = product.Head == "Plus" ? 0 : 1;
                foreach (MathExpr arg in product.Args)
                {
                    double? value = TryEvaluate(arg);
                    if (value is null) return null;
                    total = product.Head == "Plus" ? total + value : total * value;
                }

                return total;
            }
            case MathApply { Head: "Power", Args: [var b, var e] }:
            {
                double? baseValue = TryEvaluate(b);
                double? exponent = TryEvaluate(e);
                return baseValue is null || exponent is null ? null : System.Math.Pow(baseValue.Value, exponent.Value);
            }
            case MathApply { Head: var head, Args: [var u] }:
            {
                double? value = TryEvaluate(u);
                return value is null ? null : ApplyFunction(head, value.Value);
            }
            default:
                return null;
        }
    }

    private static double? ApplyFunction(string head, double value) => head switch
    {
        "Sin" => System.Math.Sin(value),
        "Cos" => System.Math.Cos(value),
        "Tan" => System.Math.Tan(value),
        "ArcSin" => System.Math.Asin(value),
        "ArcCos" => System.Math.Acos(value),
        "ArcTan" => System.Math.Atan(value),
        "Sinh" => System.Math.Sinh(value),
        "Cosh" => System.Math.Cosh(value),
        "Tanh" => System.Math.Tanh(value),
        "Exp" => System.Math.Exp(value),
        "Log" => System.Math.Log(value),
        "Abs" => System.Math.Abs(value),
        _ => null,
    };

    /// <summary>The number rounded to the given count of significant digits.</summary>
    public static double Round(double value, int digits) =>
        digits <= 0 || double.IsNaN(value) || double.IsInfinity(value) ? value : double.Parse(value.ToString("G" + System.Math.Min(digits, 15), System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
}

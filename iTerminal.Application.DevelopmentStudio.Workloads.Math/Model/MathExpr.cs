using System.Numerics;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;

/// <summary>
/// An expression of the Math workload, in the one form both dialects share: an exact integer or rational, a real, a symbol, or a
/// head applied to arguments (the FullForm of the Wolfram Language). Lists are <c>List</c>, sums <c>Plus</c>, products
/// <c>Times</c>, powers <c>Power</c>, and rules <c>Rule</c>.
/// </summary>
public abstract record MathExpr
{
    public override string ToString() => MathExprs.FullForm(this);
}

public sealed record MathInteger(BigInteger Value) : MathExpr;

/// <summary>An exact fraction in lowest terms, with a denominator above one.</summary>
public sealed record MathRational(BigInteger Numerator, BigInteger Denominator) : MathExpr;

public sealed record MathReal(double Value) : MathExpr;

public sealed record MathSymbol(string Name) : MathExpr;

/// <summary>A result that is text rather than an expression: the ASCII plot of a function.</summary>
public sealed record MathText(string Text) : MathExpr;

/// <summary>A head applied to arguments. Equality compares the head and the arguments, whatever the list instance.</summary>
public sealed record MathApply(string Head, IReadOnlyList<MathExpr> Args) : MathExpr
{
    public bool Equals(MathApply? other) =>
        other is not null && Head == other.Head && Args.SequenceEqual(other.Args);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Head);
        foreach (MathExpr arg in Args)
        {
            hash.Add(arg);
        }

        return hash.ToHashCode();
    }
}

/// <summary>An error of the Math workload: a syntax error, a division by zero, an index out of range, an unsupported operation.</summary>
public sealed class MathException(string message) : Exception(message);

/// <summary>The syntax a session reads and prints. The evaluation is the same in both; the names, operators and output differ.</summary>
public enum MathDialect
{
    /// <summary>Wolfram Language: <c>f[x]</c> calls, <c>{...}</c> lists, <c>[[i]]</c> parts, <c>x_</c> parameters, <c>:=</c> definitions, <c>/.</c> replacements, <c>%</c> the last result.</summary>
    Mathematica,

    /// <summary>GNU Octave: <c>f(x)</c> calls, <c>[...]</c> matrices, <c>A(i,j)</c> indices, <c>'</c> transpose, <c>.*</c> <c>./</c> <c>.^</c> element-wise operators, <c>@(x)</c> anonymous functions, <c>ans</c> the last result.</summary>
    Octave,
}

public enum MathStatementKind
{
    /// <summary>An expression to evaluate and print.</summary>
    Expression,

    /// <summary><c>name = value</c>: the value is evaluated now.</summary>
    Assign,

    /// <summary><c>name := value</c>: the value is kept unevaluated and evaluated when the name is used.</summary>
    Delayed,

    /// <summary><c>name[x_] := body</c> or <c>name = @(x) body</c>: a function of the parameters.</summary>
    FunctionDefine,

    /// <summary><c>name[[i, j]] = value</c> or <c>name(i, j) = value</c>: one element of a list or matrix is replaced.</summary>
    IndexAssign,
}

/// <summary>One statement of an input line. <see cref="Suppress"/> is set when the statement ends with a semicolon.</summary>
public sealed record MathStatement(
    MathStatementKind Kind,
    string? Name,
    IReadOnlyList<string> Parameters,
    IReadOnlyList<MathExpr> Indices,
    MathExpr Value,
    bool Suppress);

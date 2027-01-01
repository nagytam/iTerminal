using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>A function of the session: its parameter names and its body, which is evaluated with the arguments in place of the parameters.</summary>
public sealed record MathFunction(IReadOnlyList<string> Parameters, MathExpr Body);

/// <summary>The names of a session: the values (evaluated or delayed) and the functions. It lives as long as the session.</summary>
public sealed class MathEnvironment
{
    public Dictionary<string, MathExpr> Values { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, MathFunction> Functions { get; } = new(StringComparer.Ordinal);
}

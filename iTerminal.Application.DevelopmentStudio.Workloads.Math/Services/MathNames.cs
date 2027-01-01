namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>
/// The names the two dialects share a function under. The evaluator works on the Wolfram Language names (<c>Sin</c>, <c>D</c>,
/// <c>Integrate</c>); an Octave call is read under its Octave name (<c>sin</c>, <c>diff</c>, <c>int</c>) and printed under it.
/// </summary>
public static class MathNames
{
    private static readonly (string Canonical, string Octave)[] Pairs =
    [
        ("Sin", "sin"), ("Cos", "cos"), ("Tan", "tan"),
        ("ArcSin", "asin"), ("ArcCos", "acos"), ("ArcTan", "atan"),
        ("Sinh", "sinh"), ("Cosh", "cosh"), ("Tanh", "tanh"),
        ("Exp", "exp"), ("Log", "log"), ("Sqrt", "sqrt"), ("Abs", "abs"),
        ("D", "diff"), ("Integrate", "int"), ("Solve", "solve"), ("Simplify", "simplify"), ("Expand", "expand"),
        ("Det", "det"), ("Inverse", "inv"), ("Transpose", "transpose"), ("Tr", "trace"),
        ("N", "vpa"), ("Plot", "ezplot"), ("Plot", "fplot"), ("Substitute", "subs"),
        ("Length", "numel"), ("Length", "length"),
        ("Pi", "pi"), ("E", "e"),
    ];

    private static readonly Dictionary<string, string> ToCanonical = Build(pair => (pair.Octave, pair.Canonical));

    private static readonly Dictionary<string, string> ToOctaveName = Build(pair => (pair.Canonical, pair.Octave));

    /// <summary>The Wolfram Language name of an Octave function name; a name with no Octave counterpart is kept.</summary>
    public static string FromOctave(string name) => ToCanonical.TryGetValue(name, out string? canonical) ? canonical : name;

    /// <summary>The Octave name of a Wolfram Language function name; a name with no Octave counterpart is kept.</summary>
    public static string ToOctave(string name) => ToOctaveName.TryGetValue(name, out string? octave) ? octave : name;

    private static Dictionary<string, string> Build(Func<(string Canonical, string Octave), (string Key, string Value)> select)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string Canonical, string Octave) pair in Pairs)
        {
            (string key, string value) = select(pair);
            map.TryAdd(key, value);
        }

        return map;
    }
}

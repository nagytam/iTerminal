using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>
/// Evaluates expressions of either dialect in one environment: names, user functions, indexing of lists and matrices, the
/// element-wise and matrix operators, and the built-in functions (in <c>MathEvaluator.Builtins.cs</c>).
/// </summary>
public sealed partial class MathEvaluator(MathEnvironment environment, MathDialect dialect)
{
    private const int MaxDepth = 256;
    private int _depth;

    public MathEnvironment Environment => environment;

    public MathDialect Dialect => dialect;

    public MathExpr Evaluate(MathExpr expr)
    {
        _depth++;
        try
        {
            if (_depth > MaxDepth) throw new MathException("Recursion limit reached.");
            return expr switch
            {
                MathSymbol symbol => EvaluateSymbol(symbol),
                MathApply apply => EvaluateApply(apply),
                _ => expr,
            };
        }
        finally
        {
            _depth--;
        }
    }

    /// <summary>Assigns one element of a list or matrix: <c>A(i, j) = value</c> in Octave, <c>A[[i, j]] = value</c> in the Wolfram Language.</summary>
    public MathExpr AssignIndex(string name, IReadOnlyList<MathExpr> rawIndices, MathExpr value)
    {
        if (!environment.Values.TryGetValue(name, out MathExpr? stored)) throw new MathException($"'{name}' is not defined.");
        MathExpr target = Evaluate(stored);
        if (target is not MathApply { Head: "List" }) throw new MathException($"'{name}' is not a list or a matrix.");

        MathExpr[,] data = MathMatrix.ToArray(target, out int rows, out int columns);
        bool vector = MathMatrix.IsVector(target);
        MathExpr newValue = Evaluate(value);
        int row;
        int column;
        if (rawIndices.Count == 1)
        {
            int position = SingleIndex(rawIndices[0], rows * columns) - 1;
            row = vector ? 0 : position % rows;
            column = vector ? position : position / rows;
        }
        else if (rawIndices.Count == 2)
        {
            row = SingleIndex(rawIndices[0], rows) - 1;
            column = SingleIndex(rawIndices[1], columns) - 1;
        }
        else
        {
            throw new MathException("An element of a list or matrix takes one or two indices.");
        }

        data[row, column] = newValue;
        MathExpr result = MathMatrix.FromArray(data, vector);
        environment.Values[name] = result;
        return result;
    }

    private MathExpr EvaluateSymbol(MathSymbol symbol)
    {
        if (symbol.Name == "end") throw new MathException("'end' is only valid inside an index.");
        return environment.Values.TryGetValue(symbol.Name, out MathExpr? value) ? Evaluate(value) : symbol;
    }

    private MathExpr EvaluateApply(MathApply apply)
    {
        string head = apply.Head;
        switch (head)
        {
            case "List":
                return List(apply.Args.Select(Evaluate));
            case "Lambda" or "Pattern":
                return apply;
            case "Part":
                return IndexValue(Evaluate(apply.Args[0]), apply.Args.Skip(1).ToArray());
        }

        if (environment.Functions.TryGetValue(head, out MathFunction? function))
        {
            return CallFunction(head, function, apply.Args.Select(Evaluate).ToArray());
        }

        if (environment.Values.TryGetValue(head, out MathExpr? stored))
        {
            return IndexValue(Evaluate(stored), apply.Args);
        }

        MathExpr[] args = apply.Args.Select((arg, i) => IsHeldArgument(head, i) ? arg : Evaluate(arg)).ToArray();
        return TryBuiltin(head, args, out MathExpr result) ? result : new MathApply(head, args);
    }

    /// <summary>The arguments the evaluator passes on unevaluated: the variable of a derivative, integral, solve or plot, and the left side of a rule.</summary>
    private static bool IsHeldArgument(string head, int index) => head switch
    {
        "D" or "Integrate" or "Solve" or "Plot" or "Substitute" => index == 1,
        "Rule" => index == 0,
        _ => false,
    };

    private MathExpr CallFunction(string name, MathFunction function, IReadOnlyList<MathExpr> args)
    {
        if (args.Count != function.Parameters.Count)
        {
            throw new MathException($"{MathNames.ToOctave(name)} takes {function.Parameters.Count} argument(s), not {args.Count}.");
        }

        var values = new Dictionary<string, MathExpr>(StringComparer.Ordinal);
        for (int i = 0; i < args.Count; i++) values[function.Parameters[i]] = args[i];
        return Evaluate(Substitute(function.Body, values));
    }

    private static MathExpr Substitute(MathExpr expr, IReadOnlyDictionary<string, MathExpr> values) => MathExprs.Substitute(expr, values);

    /// <summary>
    /// Indexes a list or matrix. One index is an element (a matrix is indexed down its columns, as Octave does); two indices are a
    /// row and a column. <c>All</c> (Octave's <c>:</c>) takes the whole dimension and <c>end</c> its size.
    /// </summary>
    private MathExpr IndexValue(MathExpr target, IReadOnlyList<MathExpr> rawIndices)
    {
        if (target is not MathApply { Head: "List" }) throw new MathException("Only a list or a matrix can be indexed.");
        MathExpr[,] data = MathMatrix.ToArray(target, out int rows, out int columns);
        bool vector = MathMatrix.IsVector(target);

        if (rawIndices.Count == 1)
        {
            (bool scalar, List<int> positions) = ResolveIndex(rawIndices[0], rows * columns, rows * columns);
            var elements = positions.Select(position =>
            {
                int index = position - 1;
                return vector ? data[0, index] : data[index % rows, index / rows];
            }).ToList();
            return scalar ? elements[0] : List(elements);
        }

        if (rawIndices.Count == 2)
        {
            (bool rowScalar, List<int> rowPositions) = ResolveIndex(rawIndices[0], rows, rows);
            (bool columnScalar, List<int> columnPositions) = ResolveIndex(rawIndices[1], columns, columns);
            if (rowScalar && columnScalar) return data[rowPositions[0] - 1, columnPositions[0] - 1];
            if (rowScalar) return List(columnPositions.Select(c => data[rowPositions[0] - 1, c - 1]));
            if (columnScalar) return List(rowPositions.Select(r => data[r - 1, columnPositions[0] - 1]));
            return List(rowPositions.Select(r => List(columnPositions.Select(c => data[r - 1, c - 1]))));
        }

        throw new MathException("An element of a list or matrix takes one or two indices.");
    }

    private int SingleIndex(MathExpr raw, int extent)
    {
        (bool scalar, List<int> positions) = ResolveIndex(raw, extent, extent);
        if (!scalar) throw new MathException("An assignment takes one element, not several.");
        return positions[0];
    }

    /// <summary>The 1-based positions an index selects, and whether it is a single position.</summary>
    private (bool Scalar, List<int> Positions) ResolveIndex(MathExpr raw, int extent, int endValue)
    {
        if (IsSymbol(raw, "All")) return (false, Enumerable.Range(1, extent).ToList());

        MathExpr value = Evaluate(Substitute(raw, new Dictionary<string, MathExpr>(StringComparer.Ordinal) { ["end"] = Int(endValue) }));
        if (value is MathInteger single)
        {
            return (true, [CheckPosition((int)single.Value, extent)]);
        }

        if (value is MathApply { Head: "List" } many && many.Args.All(arg => arg is MathInteger))
        {
            return (false, many.Args.Select(arg => CheckPosition((int)((MathInteger)arg).Value, extent)).ToList());
        }

        throw new MathException("An index must be an integer or a list of integers.");
    }

    private static int CheckPosition(int position, int extent)
    {
        int resolved = position < 0 ? extent + 1 + position : position;
        if (resolved < 1 || resolved > extent)
        {
            throw new MathException($"Index {position} is out of bounds (the size is {extent}).");
        }

        return resolved;
    }
}

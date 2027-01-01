using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

public enum MathOutputKind
{
    Result,
    Error,
}

/// <summary>One line of the output: a result in the dialect's form, or an error.</summary>
public sealed record MathOutput(MathOutputKind Kind, string Text);

/// <summary>
/// An interactive session: the names and functions it has defined, the results so far, and the dialect it reads and prints. The
/// names outlive a change of dialect, so a session can be read in Octave after a Mathematica line, or the reverse.
/// </summary>
public sealed class MathSession
{
    private readonly MathEnvironment _environment = new();
    private int _outputNumber;

    public MathSession(MathDialect dialect = MathDialect.Mathematica)
    {
        Dialect = dialect;
    }

    public MathDialect Dialect { get; set; }

    public IReadOnlyDictionary<string, MathExpr> Values => _environment.Values;

    /// <summary>Reads and evaluates one input, which may hold several statements. The first error ends the input.</summary>
    public IReadOnlyList<MathOutput> Execute(string input)
    {
        var outputs = new List<MathOutput>();
        IReadOnlyList<MathStatement> statements;
        try
        {
            statements = MathParser.Parse(input, Dialect);
        }
        catch (MathException error)
        {
            outputs.Add(new MathOutput(MathOutputKind.Error, error.Message));
            return outputs;
        }

        var evaluator = new MathEvaluator(_environment, Dialect);
        var formatter = new MathFormatter(Dialect);
        foreach (MathStatement statement in statements)
        {
            try
            {
                Run(statement, evaluator, formatter, outputs);
            }
            catch (MathException error)
            {
                outputs.Add(new MathOutput(MathOutputKind.Error, error.Message));
                break;
            }
        }

        return outputs;
    }

    /// <summary>Forgets every name and the result count.</summary>
    public void Clear()
    {
        _environment.Values.Clear();
        _environment.Functions.Clear();
        _outputNumber = 0;
    }

    private void Run(MathStatement statement, MathEvaluator evaluator, MathFormatter formatter, List<MathOutput> outputs)
    {
        switch (statement.Kind)
        {
            case MathStatementKind.Expression:
            {
                MathExpr value = evaluator.Evaluate(statement.Value);
                _environment.Values["ans"] = value;
                if (!statement.Suppress) Print(value, formatter, outputs);
                break;
            }
            case MathStatementKind.Assign:
            {
                MathExpr value = evaluator.Evaluate(statement.Value);
                _environment.Values[statement.Name!] = value;
                _environment.Functions.Remove(statement.Name!);
                if (!statement.Suppress) PrintAssignment(statement.Name!, value, formatter, outputs);
                break;
            }
            case MathStatementKind.Delayed:
                _environment.Values[statement.Name!] = statement.Value;
                break;
            case MathStatementKind.FunctionDefine:
                _environment.Functions[statement.Name!] = new MathFunction(statement.Parameters, statement.Value);
                _environment.Values.Remove(statement.Name!);
                if (!statement.Suppress && Dialect == MathDialect.Octave)
                {
                    outputs.Add(new MathOutput(MathOutputKind.Result, $"{statement.Name} = {formatter.Format(new MathApply("Lambda", [MathExprs.List(statement.Parameters.Select(MathExprs.Symbol)), statement.Value]))}"));
                }

                break;
            case MathStatementKind.IndexAssign:
            {
                MathExpr value = evaluator.AssignIndex(statement.Name!, statement.Indices, statement.Value);
                if (!statement.Suppress) PrintAssignment(statement.Name!, value, formatter, outputs);
                break;
            }
        }
    }

    private void Print(MathExpr value, MathFormatter formatter, List<MathOutput> outputs)
    {
        string text = formatter.Format(value);
        if (Dialect == MathDialect.Octave)
        {
            outputs.Add(new MathOutput(MathOutputKind.Result, $"ans = {text}"));
            return;
        }

        outputs.Add(new MathOutput(MathOutputKind.Result, $"Out[{++_outputNumber}]= {text}"));
    }

    private void PrintAssignment(string name, MathExpr value, MathFormatter formatter, List<MathOutput> outputs)
    {
        string text = formatter.Format(value);
        if (Dialect == MathDialect.Octave)
        {
            outputs.Add(new MathOutput(MathOutputKind.Result, $"{name} = {text}"));
            return;
        }

        outputs.Add(new MathOutput(MathOutputKind.Result, $"Out[{++_outputNumber}]= {text}"));
    }
}

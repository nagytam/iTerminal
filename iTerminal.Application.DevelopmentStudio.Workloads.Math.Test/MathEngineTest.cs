using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Test;

/// <summary>The calculus, the solver, the matrices, the errors, and a session that changes its dialect.</summary>
[TestClass]
public class MathEngineTest
{
    private static IReadOnlyList<MathOutput> Run(MathSession session, string input) => session.Execute(input);

    private static string Last(MathSession session, string input)
    {
        IReadOnlyList<MathOutput> outputs = session.Execute(input);
        Assert.IsTrue(outputs.Count > 0, "No output.");
        Assert.AreEqual(MathOutputKind.Result, outputs[^1].Kind, outputs[^1].Text);
        return outputs[^1].Text;
    }

    [TestMethod]
    public void Determinant_Inverse_Transpose_Trace()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= -2", Last(session, "Det[{{1, 2}, {3, 4}}]"));
        Assert.AreEqual("Out[2]= {{-2, 1}, {3/2, -1/2}}", Last(session, "Inverse[{{1, 2}, {3, 4}}]"));
        Assert.AreEqual("Out[3]= {{1, 3}, {2, 4}}", Last(session, "Transpose[{{1, 2}, {3, 4}}]"));
        Assert.AreEqual("Out[4]= 5", Last(session, "Tr[{{1, 2}, {3, 4}}]"));
    }

    [TestMethod]
    public void SingularMatrix_IsAnError()
    {
        var session = new MathSession(MathDialect.Mathematica);

        IReadOnlyList<MathOutput> outputs = Run(session, "Inverse[{{1, 2}, {2, 4}}]");

        Assert.AreEqual(MathOutputKind.Error, outputs[^1].Kind);
        Assert.AreEqual("The matrix is singular.", outputs[^1].Text);
    }

    [TestMethod]
    public void LinearSystem_IsSolvedByCramersRule()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= {{x -> 2, y -> 1}}", Last(session, "Solve[{x + y == 3, x - y == 1}, {x, y}]"));
    }

    [TestMethod]
    public void Derivatives_FollowTheRules()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 3 + 2 x", Last(session, "D[x^2 + 3 x, x]"));
        Assert.AreEqual("Out[2]= Cos[x]", Last(session, "D[Sin[x], x]"));
        Assert.AreEqual("Out[3]= -Sin[x]", Last(session, "D[Cos[x], x]"));
        Assert.AreEqual("Out[4]= Exp[x]", Last(session, "D[Exp[x], x]"));
    }

    [TestMethod]
    public void Integrals_ByTheTable()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= -Cos[x]", Last(session, "Integrate[Sin[x], x]"));
        Assert.AreEqual("Out[2]= Exp[2 x]/2", Last(session, "Integrate[Exp[2 x], x]"));
        Assert.AreEqual("Out[3]= Log[x]", Last(session, "Integrate[1/x, x]"));
    }

    [TestMethod]
    public void Integrals_WithoutAClosedForm_AreErrors()
    {
        var session = new MathSession(MathDialect.Mathematica);

        IReadOnlyList<MathOutput> outputs = Run(session, "Integrate[Sin[x]/x, x]");

        Assert.AreEqual(MathOutputKind.Error, outputs[^1].Kind);
    }

    [TestMethod]
    public void Simplify_UsesThePythagoreanIdentity()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 1", Last(session, "Simplify[Sin[x]^2 + Cos[x]^2]"));
    }

    [TestMethod]
    public void Numeric_Rounds_AndPatternFunctionsTakeSeveralArguments()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 0.333333", Last(session, "N[1/3]"));
        Assert.AreEqual("Out[2]= 5", Last(session, "g[x_, y_] := x + y; g[2, 3]"));
    }

    [TestMethod]
    public void DivisionByZero_IsAnError_AndEndsTheInput()
    {
        var session = new MathSession(MathDialect.Mathematica);

        IReadOnlyList<MathOutput> outputs = Run(session, "1/0; 2");

        Assert.AreEqual(1, outputs.Count);
        Assert.AreEqual(MathOutputKind.Error, outputs[0].Kind);
        Assert.AreEqual("Division by zero.", outputs[0].Text);
    }

    [TestMethod]
    public void SyntaxError_IsReportedWithoutEvaluating()
    {
        var session = new MathSession(MathDialect.Mathematica);

        IReadOnlyList<MathOutput> outputs = Run(session, "2 +");

        Assert.AreEqual(MathOutputKind.Error, outputs[0].Kind);
        Assert.AreEqual("Syntax error: the input ends unexpectedly.", outputs[0].Text);
    }

    [TestMethod]
    public void Names_SurviveAChangeOfDialect()
    {
        var session = new MathSession(MathDialect.Mathematica);
        Last(session, "a = 4");

        session.Dialect = MathDialect.Octave;

        Assert.AreEqual("ans = 16", Last(session, "a^2"));
    }

    [TestMethod]
    public void Octave_Division_ByAScalar_AndMatrixPower()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = 2", Last(session, "sqrt(2)^2"));
        Assert.AreEqual("ans = [2, 4]", Last(session, "[4 8] / 2"));
        Assert.AreEqual("ans = [1, 0; 0, 1]", Last(session, "[1 1; 0 1]^0"));
    }

    [TestMethod]
    public void Octave_MatrixLiterals_SplitOnASignedElement()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = [1, -2]", Last(session, "[1 -2]"));
        Assert.AreEqual("ans = -1", Last(session, "[1 - 2]"));
    }

    [TestMethod]
    public void Octave_Ranges_WithAStep()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("r = [0, 0.5, 1]", Last(session, "r = 0:0.5:1"));
    }

    [TestMethod]
    public void Octave_FunctionsCallOtherFunctions()
    {
        var session = new MathSession(MathDialect.Octave);
        session.Execute("f = @(x) x.^2;");

        Assert.AreEqual("ans = 10", Last(session, "g = @(y) f(y) + 1; g(3)"));
    }

    [TestMethod]
    public void Octave_Comparisons_AreLogical()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = true", Last(session, "3 == 3"));
        Assert.AreEqual("ans = true", Last(session, "~(1 == 2)"));
    }

    [TestMethod]
    public void Octave_EzplotDrawsAGraph()
    {
        var session = new MathSession(MathDialect.Octave);

        string plot = Last(session, "ezplot(x^2, [0 1])");

        StringAssert.Contains(plot, "x in [0, 1]");
    }

    [TestMethod]
    public void Octave_IndexingAnElementOutOfBounds_IsAnError()
    {
        var session = new MathSession(MathDialect.Octave);
        session.Execute("v = [1 2 3];");

        IReadOnlyList<MathOutput> outputs = Run(session, "v(4)");

        Assert.AreEqual(MathOutputKind.Error, outputs[^1].Kind);
        Assert.AreEqual("Index 4 is out of bounds (the size is 3).", outputs[^1].Text);
    }

    [TestMethod]
    public void Plot_OfAnUnknownSymbol_IsNotAGraph()
    {
        var session = new MathSession(MathDialect.Mathematica);

        IReadOnlyList<MathOutput> outputs = Run(session, "Plot[x^2, {x, 1, 0}]");

        Assert.AreEqual(MathOutputKind.Error, outputs[^1].Kind);
    }
}

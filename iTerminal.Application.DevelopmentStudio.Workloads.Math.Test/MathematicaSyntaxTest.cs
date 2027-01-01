using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Test;

/// <summary>The Wolfram Language (Mathematica) dialect: bracket calls, braces, rules, definitions and the output form.</summary>
[TestClass]
public class MathematicaSyntaxTest
{
    private static string Result(MathSession session, string input)
    {
        IReadOnlyList<MathOutput> outputs = session.Execute(input);
        Assert.IsTrue(outputs.Count > 0, "No output.");
        Assert.AreEqual(MathOutputKind.Result, outputs[^1].Kind, outputs[^1].Text);
        return outputs[^1].Text;
    }

    [TestMethod]
    public void ExactArithmetic_KeepsFractions()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 5/6", Result(session, "1/2 + 1/3"));
        Assert.AreEqual("Out[2]= 1024", Result(session, "2^10"));
        Assert.AreEqual("Out[3]= 2 Sqrt[2]", Result(session, "Sqrt[8]"));
        Assert.AreEqual("Out[4]= 4", Result(session, "Sqrt[16]"));
    }

    [TestMethod]
    public void Symbols_CollectLikeTermsAndPrintInMathematicaForm()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 2 x", Result(session, "x + x"));
        Assert.AreEqual("Out[2]= 1 + 2 x + x^2", Result(session, "Expand[(x + 1)^2]"));
        Assert.AreEqual("Out[3]= x/2", Result(session, "x/2"));
    }

    [TestMethod]
    public void Calls_UseBrackets_AndListsUseBraces()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= {4, 6}", Result(session, "{1, 2} + {3, 4}"));
        Assert.AreEqual("Out[2]= {1, 2, 3, 4, 5}", Result(session, "Range[1, 5]"));
        Assert.AreEqual("Out[3]= Cos[x]", Result(session, "D[Sin[x], x]"));
    }

    [TestMethod]
    public void Definitions_WithPatterns_AreCalledWithBrackets()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 10", Result(session, "f[x_] := x^2 + 1; f[3]"));
    }

    [TestMethod]
    public void Assignments_AreSuppressedByASemicolon_AndPercentIsTheLastResult()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 25", Result(session, "a = 5; a^2"));
        Assert.AreEqual("Out[2]= 50", Result(session, "% * 2"));
        Assert.AreEqual("Out[3]= 5", Result(session, "a"));
    }

    [TestMethod]
    public void Parts_AndReplacements_WorkWithDoubleBrackets_AndSlashDot()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 2", Result(session, "a = {1, 2, 3}; a[[2]]"));
        Assert.AreEqual("Out[2]= 9", Result(session, "x^2 + 5 /. x -> 2"));
        Assert.AreEqual("Out[3]= {{1, 2}, {3, 9}}", Result(session, "m = {{1, 2}, {3, 4}}; m[[2, 2]] = 9; m"));
    }

    [TestMethod]
    public void Solve_ReturnsListsOfRules()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= {{x -> -2}, {x -> 2}}", Result(session, "Solve[x^2 - 4 == 0, x]"));
    }

    [TestMethod]
    public void Integrate_Definite_AndIndefinite()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= x^3/3", Result(session, "Integrate[x^2, x]"));
        Assert.AreEqual("Out[2]= 1/3", Result(session, "Integrate[x^2, {x, 0, 1}]"));
    }

    [TestMethod]
    public void Plot_IsAnAsciiGraph()
    {
        var session = new MathSession(MathDialect.Mathematica);

        string plot = Result(session, "Plot[x^2, {x, 0, 1}]");

        StringAssert.Contains(plot, "x in [0, 1]");
        StringAssert.Contains(plot, "*");
    }

    [TestMethod]
    public void Numeric_WithDigits_RoundsTheValue()
    {
        var session = new MathSession(MathDialect.Mathematica);

        Assert.AreEqual("Out[1]= 3.14159", Result(session, "N[Pi, 6]"));
    }
}

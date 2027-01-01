using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Test;

/// <summary>The GNU Octave dialect: parenthesised calls, matrices, element-wise operators, anonymous functions and the ans output.</summary>
[TestClass]
public class OctaveSyntaxTest
{
    private static string Result(MathSession session, string input)
    {
        IReadOnlyList<MathOutput> outputs = session.Execute(input);
        Assert.IsTrue(outputs.Count > 0, "No output.");
        Assert.AreEqual(MathOutputKind.Result, outputs[^1].Kind, outputs[^1].Text);
        return outputs[^1].Text;
    }

    [TestMethod]
    public void ExactArithmetic_AndTheAnsOutput()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = 5/6", Result(session, "1/2 + 1/3"));
        Assert.AreEqual("ans = 1024", Result(session, "2^10"));
        Assert.AreEqual("ans = 2*sqrt(2)", Result(session, "sqrt(8)"));
        Assert.AreEqual("ans = 2*x", Result(session, "x + x"));
    }

    [TestMethod]
    public void Calls_UseParentheses_AndTheFunctionsHaveOctaveNames()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = 1 + 2*x + x^2", Result(session, "expand((x + 1)^2)"));
        Assert.AreEqual("ans = 3*x^2", Result(session, "diff(x^3, x)"));
        Assert.AreEqual("ans = cos(x)", Result(session, "diff(sin(x), x)"));
    }

    [TestMethod]
    public void Matrices_AreBracketedWithSemicolonRows_AndMultiplyAsMatrices()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("A = [1, 2; 3, 4]", Result(session, "A = [1 2; 3 4]"));
        Assert.AreEqual("ans = -2", Result(session, "det(A)"));
        Assert.AreEqual("ans = [-2, 1; 3/2, -1/2]", Result(session, "inv(A)"));
        Assert.AreEqual("ans = [3; 7]", Result(session, "A * [1; 1]"));
        Assert.AreEqual("ans = [2, 4]", Result(session, "[1 2] .* [2 2]"));
    }

    [TestMethod]
    public void Indexing_IsOneBased_AndEndAndColonWork()
    {
        var session = new MathSession(MathDialect.Octave);
        session.Execute("A = [1 2; 3 4];");

        Assert.AreEqual("ans = 4", Result(session, "A(2, 2)"));
        Assert.AreEqual("ans = [2; 4]", Result(session, "A(:, 2)'"));
        Assert.AreEqual("ans = 4", Result(session, "A(end)"));
        Assert.AreEqual("A = [1, 2; 3, 9]", Result(session, "A(2, 2) = 9"));
    }

    [TestMethod]
    public void Ranges_AreColonsAndSolveGivesAColumn()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("r = [1, 2, 3]", Result(session, "r = 1:3"));
        Assert.AreEqual("ans = [-2, 2]", Result(session, "solve(x^2 - 4, x)"));
    }

    [TestMethod]
    public void AnonymousFunctions_AreCalledWithParentheses()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("f = @(t) t^2 + 1", Result(session, "f = @(t) t.^2 + 1"));
        Assert.AreEqual("ans = 5", Result(session, "f(2)"));
    }

    [TestMethod]
    public void Integrate_WithFourArguments_IsTheDefiniteIntegral()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = 1/3", Result(session, "int(x^2, x, 0, 1)"));
    }

    [TestMethod]
    public void CommentsWithPercentOrHash_AreIgnored()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = 7", Result(session, "3 + 4 % a comment\n# another\n"));
    }

    [TestMethod]
    public void Transpose_IsAPostfixQuote()
    {
        var session = new MathSession(MathDialect.Octave);

        Assert.AreEqual("ans = [1; 2]", Result(session, "[1 2]'"));
    }
}

using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Test;

[TestClass]
public class MathStudioModelTest
{
    [TestMethod]
    public void Execute_AppendsTheInputAndTheResult_AndClearsTheInputLine()
    {
        var model = new MathStudioModel(new MathSession(MathDialect.Mathematica));
        model.Input = "1/2 + 1/3";

        model.Execute(model.Input);

        Assert.AreEqual(2, model.Lines.Count);
        Assert.AreEqual("In:= 1/2 + 1/3", model.Lines[0].Text);
        Assert.AreEqual("Out[1]= 5/6", model.Lines[1].Text);
        Assert.AreEqual(string.Empty, model.Input);
    }

    [TestMethod]
    public void PreviousAndNextInput_RecallTheEarlierInputs()
    {
        var model = new MathStudioModel(new MathSession(MathDialect.Mathematica));
        model.Execute("1 + 1");
        model.Execute("2 + 2");

        model.PreviousInput();
        Assert.AreEqual("2 + 2", model.Input);
        model.PreviousInput();
        Assert.AreEqual("1 + 1", model.Input);
        model.NextInput();
        model.NextInput();
        Assert.AreEqual(string.Empty, model.Input);
    }

    [TestMethod]
    public void Dialect_ChangesTheSyntaxOfTheNextInput()
    {
        var model = new MathStudioModel(new MathSession(MathDialect.Mathematica));

        model.Dialect = MathDialect.Octave;
        model.Execute("2^3");

        Assert.AreEqual(">> 2^3", model.Lines[0].Text);
        Assert.AreEqual("ans = 8", model.Lines[1].Text);
    }

    [TestMethod]
    public void AnError_IsATranscriptLineMarkedAsAnError()
    {
        var model = new MathStudioModel(new MathSession(MathDialect.Mathematica));

        model.Execute("1/0");

        MathLine error = model.Lines[^1];
        Assert.IsTrue(error.IsError);
        Assert.AreEqual("Division by zero.", error.Text);
    }

    [TestMethod]
    public void APlot_IsSplitIntoOneLinePerRow()
    {
        var model = new MathStudioModel(new MathSession(MathDialect.Mathematica));

        model.Execute("Plot[x, {x, 0, 1}]");

        Assert.IsTrue(model.Lines.Count > 10);
        Assert.IsTrue(model.Lines.All(line => !line.Text.Contains('\n')));
    }
}

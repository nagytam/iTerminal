using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Test.Specs;

[TestClass]
public class StepBindingScannerTest
{
    private const string Steps = """
        using Reqnroll;

        [Binding]
        public sealed class LoginSteps
        {
            [Given(@"the editor shows {string}")]
            public void GivenTheEditorShows(string value) { }

            [When("I say \"hello\" to {int} people")]
            public void WhenISay(int count) { }

            [Then(@"the list has ""quoted"" values")]
            [Reqnroll.Then(@"and again")]
            public void ThenTheList() { }

            [StepDefinition(@"^any step$")]
            public void AnyStep() { }
        }
        """;

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheExpressionMethodAndLineOfEachAttribute()
    {
        var bindings = StepBindingScanner.Scan("/src/LoginSteps.cs", Steps);

        Assert.AreEqual(5, bindings.Count);
        var given = bindings[0];
        Assert.AreEqual("Given", given.Keyword);
        Assert.AreEqual("the editor shows {string}", given.Pattern);
        Assert.AreEqual("GivenTheEditorShows", given.Method);
        Assert.AreEqual(6, given.Line, "the line of the attribute, not of the method");
        Assert.AreEqual("/src/LoginSteps.cs", given.Path);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnOrdinaryStringUnescapesItsQuotes()
    {
        var when = StepBindingScanner.Scan("/src/LoginSteps.cs", Steps)[1];

        Assert.AreEqual("When", when.Keyword);
        Assert.AreEqual("I say \"hello\" to {int} people", when.Pattern);
        Assert.AreEqual(9, when.Line);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AVerbatimStringTakesDoubledQuotesAsOne()
    {
        var then = StepBindingScanner.Scan("/src/LoginSteps.cs", Steps)[2];

        Assert.AreEqual("the list has \"quoted\" values", then.Pattern);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void StackedAttributesShareTheMethodOfTheDeclarationBelowThem()
    {
        var bindings = StepBindingScanner.Scan("/src/LoginSteps.cs", Steps);

        Assert.AreEqual("ThenTheList", bindings[2].Method);
        Assert.AreEqual("ThenTheList", bindings[3].Method);
        Assert.AreEqual("Then", bindings[3].Keyword, "the Reqnroll. prefix is not part of the keyword");
        Assert.AreEqual(13, bindings[3].Line);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void StepDefinitionIsReadWithItsRegexPattern()
    {
        var any = StepBindingScanner.Scan("/src/LoginSteps.cs", Steps)[4];

        Assert.AreEqual("StepDefinition", any.Keyword);
        Assert.AreEqual("^any step$", any.Pattern);
        Assert.AreEqual("AnyStep", any.Method);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFileWithoutStepAttributesHasNoBindings()
    {
        Assert.AreEqual(0, StepBindingScanner.Scan("/src/Program.cs", "public class Program { public void Main() { } }").Count);
    }
}

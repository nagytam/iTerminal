using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.DotNet.Specs;

[TestClass]
public class StepBindingMatcherTest
{
    private static SpecBinding Binding(string keyword, string pattern, string method = "Method") =>
        new("/src/Steps.cs", 1, keyword, pattern, method);

    [Timeout(60_000)]
    [TestMethod]
    public void AStringPlaceholderTakesAQuotedValue()
    {
        var matcher = new StepBindingMatcher([Binding("When", "I type {string} and press {string}", "Type")]);

        Assert.AreEqual("Type", matcher.Find("When", "I type \"secret\" and press \"Enter\"")?.Method);
        Assert.IsNull(matcher.Find("When", "I type secret and press Enter"), "an unquoted value is not a {string}");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnIntPlaceholderTakesASignedNumber()
    {
        var matcher = new StepBindingMatcher([Binding("Then", "there are {int} files")]);

        Assert.IsNotNull(matcher.Find("Then", "there are -3 files"));
        Assert.IsNull(matcher.Find("Then", "there are many files"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFloatAndAWordPlaceholderTakeTheirValues()
    {
        var matcher = new StepBindingMatcher([Binding("When", "the ratio is {float} for {word}")]);

        Assert.IsNotNull(matcher.Find("When", "the ratio is 0.25 for alpha"));
        Assert.IsNull(matcher.Find("When", "the ratio is 0.25 for two words"), "a {word} is one word");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OptionalTextInParenthesesMayBeLeftOut()
    {
        var matcher = new StepBindingMatcher([Binding("Then", "I see {int} file(s)")]);

        Assert.IsNotNull(matcher.Find("Then", "I see 1 file"));
        Assert.IsNotNull(matcher.Find("Then", "I see 2 files"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void LiteralTextMatchesItselfAndNotAsAPattern()
    {
        var matcher = new StepBindingMatcher([Binding("When", "version 1.0 is shown (Ctrl+F2)")]);

        Assert.IsNotNull(matcher.Find("When", "version 1.0 is shown (Ctrl+F2)"));
        Assert.IsNull(matcher.Find("When", "version 1x0 is shown (Ctrl+F2)"), "the dot is a dot");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ABackslashEscapesACharacterTheExpressionReserves()
    {
        var matcher = new StepBindingMatcher([Binding("Then", @"the focused panel shows the ssh:\/\/ drive")]);

        Assert.IsNotNull(matcher.Find("Then", "the focused panel shows the ssh:// drive"));
        Assert.IsNull(matcher.Find("Then", "the focused panel shows the ssh:\\/\\/ drive"), "the escapes are not part of the text");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ARegexPatternMustMatchTheWholeStep()
    {
        var matcher = new StepBindingMatcher([Binding("Then", "^I have (\\d+) cukes$", "Cukes")]);

        Assert.AreEqual("Cukes", matcher.Find("Then", "I have 12 cukes")?.Method);
        Assert.IsNull(matcher.Find("Then", "I have 12 cukes today"), "the anchors cover the whole step");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AStepPrefersABindingOfItsKindAndTakesAnotherKindByItsText()
    {
        var matcher = new StepBindingMatcher(
        [
            Binding("Given", "the list is empty", "Given"),
            Binding("Then", "the list is empty", "Then"),
            Binding("Given", "the list has {int} items", "GivenCount"),
            Binding("StepDefinition", "the list has {int} items", "Any"),
        ]);

        Assert.AreEqual("Given", matcher.Find("Given", "the list is empty")?.Method, "the first binding of the step's own kind");
        Assert.AreEqual("Then", matcher.Find("Then", "the list is empty")?.Method);
        Assert.AreEqual("Given", matcher.Find("When", "the list is empty")?.Method, "a When step with no When binding matches a Given of the same text");
        Assert.AreEqual("GivenCount", matcher.Find("Given", "the list has 3 items")?.Method, "a binding of the step's own kind comes before StepDefinition");
        Assert.AreEqual("Any", matcher.Find("When", "the list has 3 items")?.Method, "StepDefinition matches a step of any kind");
        Assert.IsNull(matcher.Find("Given", "the list is full"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheFirstMatchingBindingWins()
    {
        var matcher = new StepBindingMatcher([Binding("When", "I wait", "First"), Binding("When", "I {word}", "Second")]);

        Assert.AreEqual("First", matcher.Find("When", "I wait")?.Method);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnInvalidPatternIsLeftOut()
    {
        var matcher = new StepBindingMatcher([Binding("When", "^broken(", "Broken"), Binding("When", "fine", "Fine")]);

        Assert.IsNull(matcher.Find("When", "broken("));
        Assert.AreEqual("Fine", matcher.Find("When", "fine")?.Method);
        Assert.IsNull(StepBindingMatcher.Compile("^broken("));
    }
}

using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.DotNet.Specs;

[TestClass]
public class GherkinParserTest
{
    private static readonly string[] Login =
    [
        "@smoke",                                               // 1
        "Feature: Login",                                       // 2
        "  Users sign in with a password.",                     // 3
        "",                                                     // 4
        "  Background:",                                        // 5
        "    Given the login page is open",                     // 6
        "",                                                     // 7
        "  Scenario: A valid password signs in",                // 8
        "    When I type \"secret\" and press \"Enter\"",       // 9
        "    And I wait",                                       // 10
        "    Then the home page is shown",                      // 11
        "",                                                     // 12
        "  Scenario Outline: Bad passwords are refused",        // 13
        "    When I type \"<password>\"",                       // 14
        "    Then the page says \"refused\"",                   // 15
        "",                                                     // 16
        "    Examples:",                                        // 17
        "      | password |",                                   // 18
        "      | wrong    |",                                   // 19
        "",                                                     // 20
        "  Rule: Locked accounts",                              // 21
        "    Scenario: Three failures lock the account",        // 22
        "      Given three failed sign-ins",                    // 23
        "      But the account is not locked",                  // 24
        "      * the form is still shown",                      // 25
        "",                                                     // 26
        "    Scenario: With a doc string",                      // 27
        "      Given the text",                                 // 28
        "        \"\"\"",                                       // 29
        "        Given this is not a step",                     // 30
        "        \"\"\"",                                       // 31
    ];

    private static SpecFeature Parse(params string[] lines) =>
        GherkinParser.Parse("/src/login.feature", Path.Combine("Features", "login.feature"), lines)
        ?? throw new AssertFailedException("the lines are not a feature file");

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheFeatureNameLineAndRelativePath()
    {
        var feature = Parse(Login);

        Assert.AreEqual("Login", feature.Name);
        Assert.AreEqual(2, feature.Line, "the line of the Feature keyword, after the tag");
        Assert.AreEqual("/src/login.feature", feature.Path);
        Assert.AreEqual(Path.Combine("Features", "login.feature"), feature.RelativePath);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListsTheBackgroundScenariosOutlinesAndRulesInOrder()
    {
        var items = Parse(Login).Items;

        CollectionAssert.AreEqual(
            new[] { "Background", "Scenario", "Scenario Outline", "Rule" },
            items.Select(item => item.Keyword).ToArray());
        CollectionAssert.AreEqual(new[] { 5, 8, 13, 21 }, items.Select(item => item.Line).ToArray());
        Assert.AreEqual("A valid password signs in", items[1].Text);
        Assert.AreEqual("Bad passwords are refused", items[2].Text);
        Assert.AreEqual(string.Empty, items[0].Text, "a background has no name");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListsTheStepsOfEachScenarioWithTheirKeywordsAsWritten()
    {
        var items = Parse(Login).Items;

        var steps = items[1].Children;
        Assert.AreEqual(3, steps.Count);
        Assert.IsTrue(steps.All(step => step.Kind == SpecItemKind.Step));
        CollectionAssert.AreEqual(new[] { "When", "And", "Then" }, steps.Select(step => step.Keyword).ToArray());
        Assert.AreEqual("I wait", steps[1].Text);
        Assert.AreEqual(10, steps[1].Line);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ReadsTheStepsOfTheBackgroundAndSkipsTheExampleTable()
    {
        var items = Parse(Login).Items;

        var background = items[0].Children;
        CollectionAssert.AreEqual(new[] { "the login page is open" }, background.Select(step => step.Text).ToArray());
        Assert.AreEqual(2, items[2].Children.Count, "the Examples table is not a step");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NestsTheScenariosOfARuleUnderIt()
    {
        var rule = Parse(Login).Items[3];

        Assert.AreEqual(SpecItemKind.Rule, rule.Kind);
        CollectionAssert.AreEqual(new[] { 22, 27 }, rule.Children.Select(child => child.Line).ToArray(), "the scenarios after a Rule belong to it");
        CollectionAssert.AreEqual(new[] { "Given", "But", "*" }, rule.Children[0].Children.Select(step => step.Keyword).ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheDocStringsAreNotSteps()
    {
        var scenario = Parse(Login).Items[3].Children[1];

        CollectionAssert.AreEqual(new[] { "the text" }, scenario.Children.Select(step => step.Text).ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ALineThatIsNotAFeatureFileGivesNull()
    {
        var feature = GherkinParser.Parse("/src/notes.feature", "notes.feature", ["Scenario: no feature line here", "  Given a step"]);

        Assert.IsNull(feature);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AndAndButTakeTheKindOfTheStepBeforeThem()
    {
        var bindings = new StepBindingMatcher(
        [
            new SpecBinding("/src/Steps.cs", 4, "When", "I wait", "Wait"),
            new SpecBinding("/src/Steps.cs", 8, "Given", "the account is not locked", "NotLocked"),
            new SpecBinding("/src/Steps.cs", 12, "When", "the account is not locked", "NotLockedWhen"),
        ]);
        string[] lines =
        [
            "Feature: Waiting",
            "  Scenario: x",
            "    When I wait",
            "    And I wait",
            "    But the account is not locked",
        ];

        var steps = GherkinParser.Parse("/src/wait.feature", "wait.feature", lines, bindings)!.Items[0].Children;

        Assert.AreEqual("Wait", steps[0].Binding?.Method, "the When step runs with the When definition");
        Assert.AreEqual("Wait", steps[1].Binding?.Method, "And after a When takes the kind of the When");
        Assert.AreEqual("NotLockedWhen", steps[2].Binding?.Method, "But after a When prefers the When definition over the Given one of the same text");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AStepWithNoStepDefinitionIsUndefined()
    {
        var bindings = new StepBindingMatcher([new SpecBinding("/src/Steps.cs", 4, "Given", "the login page is open", "Open")]);
        var feature = GherkinParser.Parse("/src/login.feature", "login.feature", Login, bindings)!;

        var background = feature.Items[0].Children[0];
        Assert.AreEqual("Open", background.Binding?.Method, "the background step runs with its step definition");
        Assert.IsNull(feature.Items[1].Children[0].Binding, "a When step with no When definition is undefined");
    }
}

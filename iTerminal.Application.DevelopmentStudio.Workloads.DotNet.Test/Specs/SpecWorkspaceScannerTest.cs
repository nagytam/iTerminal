using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.DotNet.Specs;

[TestClass]
public class SpecWorkspaceScannerTest : WorkloadTestBase
{
    private static readonly IReadOnlySet<string> Skipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj" };

    private string NewFolder(string name)
    {
        string folder = CreateFolder(name);
        Directory.CreateDirectory(Path.Combine(folder, "Features"));
        Directory.CreateDirectory(Path.Combine(folder, "bin"));
        File.WriteAllText(Path.Combine(folder, "Features", "login.feature"),
            "Feature: Login\n  Scenario: Opens\n    Given the login page is open\n    Then the page is blank\n");
        File.WriteAllText(Path.Combine(folder, "Features", "LoginSteps.cs"),
            "[Binding]\npublic class LoginSteps\n{\n    [Given(\"the login page is open\")]\n    public void Open() { }\n}\n");
        File.WriteAllText(Path.Combine(folder, "bin", "ignored.feature"), "Feature: Built copy\n");
        File.WriteAllText(Path.Combine(folder, "notes.txt"), "Feature: not a feature file\n");
        return folder;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FindsTheFeatureFilesAndBindsTheirStepsToTheDefinitionsBeside()
    {
        string folder = NewFolder("SpecScan");
        var features = SpecWorkspaceScanner.Scan(folder, Skipped, CancellationToken.None);

        Assert.AreEqual(1, features.Count, "the copy under bin and the .txt file are not feature files");
        var feature = features[0];
        Assert.AreEqual("Login", feature.Name);
        Assert.AreEqual(Path.Combine("Features", "login.feature"), feature.RelativePath);
        Assert.AreEqual(Path.Combine(folder, "Features", "login.feature"), feature.Path);

        var scenario = feature.Items[0];
        Assert.AreEqual(SpecItemKind.Scenario, scenario.Kind);
        var bound = scenario.Children[0].Binding;
        Assert.IsNotNull(bound, "the given step is bound");
        Assert.AreEqual("Open", bound.Method);
        Assert.AreEqual(Path.Combine(folder, "Features", "LoginSteps.cs"), bound.Path);
        Assert.AreEqual(4, bound.Line);
        Assert.IsNull(scenario.Children[1].Binding, "no definition matches the Then step, so it is undefined");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFolderWithNoFeatureFilesGivesNoFeatures()
    {
        string folder = CreateFolder("SpecScanEmpty");
        Assert.AreEqual(0, SpecWorkspaceScanner.Scan(folder, Skipped, CancellationToken.None).Count);
    }
}

using ArchUnitNETArchitecture = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace iTerminal.Architecture.Tests;

/// <summary>
/// Enforces the layer dependencies of the clean architecture between the projects. Each layer may depend only
/// on the layers its entry in <see cref="ArchitectureDefinition"/> names; every other project is a violation.
/// </summary>
[TestClass]
public class LayerDependencyTests
{
    private static readonly ArchUnitNETArchitecture Architecture = ArchitectureDefinition.Load();

    [TestMethod]
    public void EveryProjectInTheTableIsLoaded()
    {
        // A project that is not loaded contributes no types, so a rule about it would pass without checking anything.
        foreach (string assembly in ArchitectureDefinition.AllAssemblies)
        {
            Assert.IsTrue(
                Architecture.Types.Any(type => type.Assembly.Name == assembly),
                $"No types were loaded from {assembly}. Reference its project from iTerminal.Architecture.Tests.");
        }
    }

    [TestMethod]
    public void EveryLayerHasAtLeastOneProject()
    {
        foreach (string layer in ArchitectureDefinition.Layers)
        {
            Assert.IsTrue(
                ArchitectureDefinition.AssembliesIn(layer).Any(),
                $"The layer {layer} has no projects, so its rule would pass vacuously.");
        }
    }

    [TestMethod]
    public void TheRulesDetectAViolation()
    {
        // Harness check: Domain types depend on other Domain types, so forbidding Domain must produce violations.
        // If it did not, every layer rule below would be silently ineffective.
        string domain = ArchitectureDefinition.ExactNames(["iTerminal.Domain"]);
        var probe = Types().That().ResideInAssemblyMatching(domain).Should()
            .NotDependOnAny(Types().That().ResideInAssemblyMatching(domain))
            .Because("this probe is expected to be violated");

        Assert.IsTrue(
            probe.Evaluate(Architecture).Any(result => !result.Passed),
            "The rule engine did not report a violation for a known dependency.");
    }

    [TestMethod]
    [DataRow(ArchitectureDefinition.Framework)]
    [DataRow(ArchitectureDefinition.Library)]
    [DataRow(ArchitectureDefinition.Domain)]
    [DataRow(ArchitectureDefinition.Application)]
    [DataRow(ArchitectureDefinition.Infrastructure)]
    [DataRow(ArchitectureDefinition.Presentation)]
    [DataRow(ArchitectureDefinition.Dialogs)]
    [DataRow(ArchitectureDefinition.Widgets)]
    [DataRow(ArchitectureDefinition.Workloads)]
    [DataRow(ArchitectureDefinition.Copilot)]
    [DataRow(ArchitectureDefinition.DevelopmentStudio)]
    [DataRow(ArchitectureDefinition.Composition)]
    public void LayerDependsOnlyOnTheLayersItMay(string layer)
    {
        string members = ArchitectureDefinition.ExactNames(ArchitectureDefinition.AssembliesIn(layer));
        string forbidden = ArchitectureDefinition.ExactNames(ArchitectureDefinition.ForbiddenFor(layer));

        var rule = Types().That().ResideInAssemblyMatching(members).Should()
            .NotDependOnAny(Types().That().ResideInAssemblyMatching(forbidden))
            .Because($"the {layer} layer may depend only on the layers listed for it in ArchitectureDefinition");

        // Each result is one type that the layer should not depend on; the failing ones are the violations.
        string[] violations = rule.Evaluate(Architecture)
            .Where(result => !result.Passed)
            .Select(result => result.EvaluatedObjectIdentifier.ToString())
            .ToArray();

        Assert.AreEqual(
            0,
            violations.Length,
            $"The {layer} layer depends on a layer it may not use: {string.Join(", ", violations)}");
    }
}

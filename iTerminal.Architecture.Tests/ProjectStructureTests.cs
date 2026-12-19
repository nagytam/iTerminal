using System.Xml.Linq;

namespace iTerminal.Architecture.Tests;

/// <summary>
/// Checks the solution and the project files against <see cref="ArchitectureDefinition"/>. The layer rules in
/// <see cref="LayerDependencyTests"/> check the types, which is what the code uses. These check the declared structure:
/// a production project the table does not name is never checked by any rule, and a project reference that the code
/// does not use still couples the build.
/// </summary>
[TestClass]
public class ProjectStructureTests
{
    private static readonly string Root = ArchitectureDefinition.RepositoryRoot();
    private static readonly IReadOnlyList<string> SolutionProjects = ArchitectureDefinition.SolutionProjects(Root);

    [TestMethod]
    public void EveryProductionProjectOfTheSolutionIsClassified()
    {
        string[] unclassified = SolutionProjects
            .Where(name => !ArchitectureDefinition.IsTestProject(name))
            .Where(name => ArchitectureDefinition.LayerOf(name) is null && !ArchitectureDefinition.Unlayered.ContainsKey(name))
            .Distinct()
            .ToArray();

        Assert.AreEqual(
            0,
            unclassified.Length,
            $"These production projects are in iTerminal.slnx but not in ArchitectureDefinition, so no layer rule checks them: {string.Join(", ", unclassified)}. "
            + "Add each one to the layer table, or to Unlayered with a reason.");
    }

    [TestMethod]
    public void EveryClassifiedProjectIsInTheSolution()
    {
        // A renamed or removed project would otherwise leave a table entry that checks nothing.
        string[] missing = ArchitectureDefinition.AllAssemblies
            .Concat(ArchitectureDefinition.Unlayered.Keys)
            .Where(name => !SolutionProjects.Contains(name))
            .ToArray();

        Assert.AreEqual(
            0,
            missing.Length,
            $"These entries in ArchitectureDefinition are not in iTerminal.slnx: {string.Join(", ", missing)}. Update or remove them.");
    }

    [TestMethod]
    public void ProjectReferencesFollowTheLayers()
    {
        var violations = new List<string>();
        foreach (string project in ArchitectureDefinition.AllAssemblies)
        {
            string layer = ArchitectureDefinition.LayerOf(project)!;
            foreach (string reference in ProjectReferencesOf(project))
            {
                // An unlayered project (the host's tooling, the source generator) is a build-time reference, not a layer dependency.
                if (ArchitectureDefinition.Unlayered.ContainsKey(reference))
                {
                    continue;
                }
                string? referencedLayer = ArchitectureDefinition.LayerOf(reference);
                if (referencedLayer is null)
                {
                    violations.Add($"{project} references {reference}, which is not classified");
                }
                else if (!ArchitectureDefinition.MayDependOnLayer(layer, referencedLayer))
                {
                    violations.Add($"{project} ({layer}) references {reference} ({referencedLayer})");
                }
            }
        }

        Assert.AreEqual(
            0,
            violations.Count,
            "A project file references a project its layer may not use:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [TestMethod]
    public void TheProjectFileReaderFindsTheReferences()
    {
        // Harness check: Presentation references Application in its project file, so the reader must see that reference.
        // If it found nothing, ProjectReferencesFollowTheLayers would pass without checking anything.
        CollectionAssert.Contains(ProjectReferencesOf("iTerminal.Presentation").ToList(), "iTerminal.Application");
    }

    /// <summary>The names of the projects that <paramref name="project"/> references in its project file.</summary>
    private static IEnumerable<string> ProjectReferencesOf(string project)
    {
        string path = Path.Combine(Root, project, project + ".csproj");
        if (!File.Exists(path))
        {
            Assert.Fail($"The project file of {project} was not found at {path}.");
        }

        return XDocument.Load(path).Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Split('\\', '/').Last()))
            .ToList();
    }
}

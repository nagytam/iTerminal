using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Test.Documentation;

[TestClass]
public class XmlDocumentationScannerTest : WorkloadTestBase
{
    private const string AppDocumentation =
        "<?xml version=\"1.0\"?>\n<doc>\n  <assembly><name>App</name></assembly>\n  <members>\n" +
        "    <member name=\"T:App.Program\">\n      <summary>Runs <see cref=\"M:App.Helper.Go\"/> with\n      <paramref name=\"args\"/>.</summary>\n    </member>\n" +
        "  </members>\n</doc>\n";

    private static void WriteFile(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [TestMethod]
    public void AProjectWithNoBinFolderIsShownWithNoChildren()
    {
        string folder = CreateFolder("DocsNoBin");

        DocumentationNode project = XmlDocumentationScanner.ForProject("key", "App", folder);

        Assert.AreEqual(DocumentationNodeKind.Project, project.Kind);
        Assert.AreEqual("App", project.Name);
        Assert.AreEqual(0, project.Children.Count);
    }

    [TestMethod]
    public void ReadsTheDocumentationFileOfTheBuildAndIgnoresOtherXml()
    {
        string folder = CreateFolder("DocsBuilt");
        WriteFile(Path.Combine(folder, "bin", "Debug", "net11.0", "App.xml"), AppDocumentation);
        WriteFile(Path.Combine(folder, "bin", "Debug", "net11.0", "App.deps.json"), "{}");
        WriteFile(Path.Combine(folder, "bin", "Debug", "net11.0", "settings.xml"), "<configuration/>");

        DocumentationNode project = XmlDocumentationScanner.ForProject("key", "App", folder);

        DocumentationNode program = project.Children.Single().Children.Single();
        Assert.AreEqual("Program", program.Name);
        Assert.AreEqual("Runs Go with args.", program.Summary, "a see reference shows the name it points at, and paramref the parameter");
    }

    [TestMethod]
    public void TheNewestDocumentationFileWins()
    {
        string folder = CreateFolder("DocsNewest");
        string older = Path.Combine(folder, "bin", "Release", "net10.0", "App.xml");
        string newer = Path.Combine(folder, "bin", "Debug", "net11.0", "App.xml");
        WriteFile(older, AppDocumentation.Replace("App.Program", "App.Old"));
        WriteFile(newer, AppDocumentation);
        File.SetLastWriteTimeUtc(older, DateTime.UtcNow.AddDays(-2));
        File.SetLastWriteTimeUtc(newer, DateTime.UtcNow);

        DocumentationNode project = XmlDocumentationScanner.ForProject("key", "App", folder);

        Assert.AreEqual("Program", project.Children.Single().Children.Single().Name);
    }

    [TestMethod]
    public void AMalformedDocumentationFileShowsTheProjectWithNoDocumentation()
    {
        string folder = CreateFolder("DocsBroken");
        WriteFile(Path.Combine(folder, "bin", "Debug", "net11.0", "App.xml"), "<doc><members>");

        DocumentationNode project = XmlDocumentationScanner.ForProject("key", "App", folder);

        Assert.AreEqual(0, project.Children.Count);
    }
}

using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using iConsole.Markup;
using iConsole.Xaml;

namespace iTerminal.Xaml.Test;

/// <summary>
/// Every page of the application, validated against the schemas checked in beside it, as Visual Studio's XML editor reads them: a page the
/// editor would underline, or a schema left behind by a new control or property, fails here. What the schemas catch is an attribute a
/// control does not have; values are not checked, since any attribute may hold a <c>{Binding}</c>. The schemas are written by
/// Tools/write-xaml-schemas.cs.
/// </summary>
[TestClass]
public class PageSchemaTest
{
    private static string RepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "iTerminal.slnx")))
            {
                return folder.FullName;
            }
        }
        throw new InvalidOperationException("The repository root, with iTerminal.slnx, was not found above " + AppContext.BaseDirectory);
    }

    /// <summary>The schemas of a project's Schemas folder in one set, as the editor loads them through catalog.xml.</summary>
    private static XmlSchemaSet Compile(string folder)
    {
        var set = new XmlSchemaSet { XmlResolver = null };
        set.Add(XamlNamespaces.Xaml, XmlReader.Create(Path.Combine(folder, XamlSchemaWriter.XamlLanguageFile)));
        foreach (var file in Directory.GetFiles(folder, "*.xsd").Where(file => Path.GetFileName(file) != XamlSchemaWriter.XamlLanguageFile))
        {
            var target = (string?)XDocument.Load(file).Root!.Attribute("targetNamespace");
            set.Add(target, XmlReader.Create(file));
        }
        set.Compile();
        return set;
    }

    [TestMethod]
    [DataRow("iTerminal.Presentation.Xaml")]
    [DataRow("iTerminal.Presentation.Widgets.Xaml")]
    [DataRow("iTerminal.Application.DevelopmentStudio.Xaml")]
    public void EveryPage_ValidatesAgainstTheProjectsSchemas(string project)
    {
        var root = Path.Combine(RepositoryRoot(), project);
        var set = Compile(Path.Combine(root, "Schemas"));
        var pages = Directory.GetFiles(root, "*.xaml", SearchOption.AllDirectories)
            .Where(page => !page.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !page.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();
        Assert.IsNotEmpty(pages, "The project has pages.");

        var errors = new List<string>();
        foreach (var page in pages)
        {
            var settings = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = set };
            settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
            settings.ValidationEventHandler += (_, e) =>
            {
                // A warning is "no schema for this element" in lax content; only an error is underlined in the editor.
                if (e.Severity == XmlSeverityType.Error)
                {
                    errors.Add($"{Path.GetRelativePath(root, page)}({e.Exception.LineNumber},{e.Exception.LinePosition}): {e.Message}");
                }
            };
            using var reader = XmlReader.Create(page, settings);
            while (reader.Read())
            {
            }
        }
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }
}

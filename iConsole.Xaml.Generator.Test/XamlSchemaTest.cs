using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using iConsole.Controls;
using iConsole.Markup;

namespace iConsole.Xaml.Generator.Test
{

/// <summary>
/// The XSDs Visual Studio's XML editor uses for completion in the pages, written by <see cref="XamlSchemaWriter"/>: one per CLR namespace of
/// controls, the presentation namespace, the no-namespace schema, the x: directives, and the catalog. They are written to a directory when the
/// environment variable <c>ITERMINAL_WRITE_SCHEMA</c> names one; by default the tests check that they compile, name every control, and that a
/// page validates against them without errors.
/// </summary>
[TestClass]
public class XamlSchemaTest
{
    private static readonly XNamespace Xs = "http://www.w3.org/2001/XMLSchema";

    private static IReadOnlyDictionary<string, string> Schemas() =>
        XamlSchemaWriter.Write([typeof(Control).Assembly, typeof(XamlScreen).Assembly]);

    /// <summary>Every schema in one set, as the editor loads them: the imports of the x: schema resolve to it.</summary>
    private static XmlSchemaSet Compile(IReadOnlyDictionary<string, string> schemas)
    {
        var set = new XmlSchemaSet { XmlResolver = null };
        set.Add(XamlNamespaces.Xaml, XmlReader.Create(new StringReader(schemas[XamlSchemaWriter.XamlLanguageFile])));
        foreach (var (file, text) in schemas.Where(s => s.Key.EndsWith(".xsd", StringComparison.Ordinal) && s.Key != XamlSchemaWriter.XamlLanguageFile))
        {
            var target = (string?)XDocument.Parse(text).Root!.Attribute("targetNamespace");
            set.Add(target, XmlReader.Create(new StringReader(text), new XmlReaderSettings(), file));
        }
        set.Compile();
        return set;
    }

    private static HashSet<string> ElementNames(string schema) =>
        XDocument.Parse(schema).Root!.Elements(Xs + "element").Select(e => (string)e.Attribute("name")!).ToHashSet(StringComparer.Ordinal);

    [TestMethod]
    public void Schemas_Compile_AndNameEveryControl()
    {
        var schemas = Schemas();
        Compile(schemas);

        var controls = ElementNames(schemas[XamlSchemaWriter.FileName("iConsole.Controls")]);
        Assert.Contains("MenuBar", controls);
        Assert.Contains("StackPanel", controls);
        Assert.Contains("Button", ElementNames(schemas[XamlSchemaWriter.FileName("iConsole.Controls.Buttons")]));
        Assert.Contains("TextEditorControl", ElementNames(schemas[XamlSchemaWriter.FileName("iConsole.Controls.Editors")]));

        // The controls of iConsole.Xaml, and the page base classes for the root element.
        var xaml = ElementNames(schemas["iconsole-xaml.xsd"]);
        Assert.Contains("ItemsListBox", xaml);
        Assert.Contains("XamlPanel", xaml);
        Assert.Contains("XamlScreen", xaml);
        Assert.Contains("XamlDialog", xaml);

        var all = schemas.Where(s => s.Key.StartsWith("iconsole-", StringComparison.Ordinal) && s.Key != XamlSchemaWriter.NoNamespaceFile)
            .SelectMany(s => ElementNames(s.Value)).ToHashSet(StringComparer.Ordinal);
        var expected = typeof(Control).Assembly.GetTypes().Concat(typeof(XamlScreen).Assembly.GetTypes())
            .Where(XamlSchemaWriter.IsElementType)
            .Select(XamlSchemaWriter.ElementName)
            .ToList();
        Assert.IsGreaterThan(100, expected.Count);
        CollectionAssert.IsSubsetOf(expected.Distinct().ToList(), all.ToList());
    }

    [TestMethod]
    public void PresentationNamespace_CoversTheMappedNamespaces_WithoutAmbiguity()
    {
        var schemas = Schemas();
        var presentation = ElementNames(schemas[XamlSchemaWriter.PresentationFile]);
        Assert.Contains("StackPanel", presentation);
        Assert.Contains("Button", presentation);
        Assert.Contains("ItemsListBox", presentation);
        Assert.Contains("TextViewerControl", presentation);
        CollectionAssert.AreEquivalent(presentation.ToList(), ElementNames(schemas[XamlSchemaWriter.NoNamespaceFile]).ToList());

        // No two mapped namespaces declare a control of the same name, so the order of the mapping never decides which one a page gets.
        var mapped = new[] { typeof(Control).Assembly, typeof(XamlScreen).Assembly }
            .SelectMany(a => a.GetCustomAttributes(typeof(XmlnsDefinitionAttribute), false).Cast<XmlnsDefinitionAttribute>())
            .Select(a => a.ClrNamespace)
            .ToHashSet(StringComparer.Ordinal);
        var duplicates = typeof(Control).Assembly.GetTypes().Concat(typeof(XamlScreen).Assembly.GetTypes())
            .Where(t => XamlSchemaWriter.IsElementType(t) && mapped.Contains(t.Namespace!))
            .GroupBy(t => XamlSchemaWriter.ElementName(t) + (t.IsGenericTypeDefinition ? "`" : string.Empty))
            .Where(g => g.Select(t => t.Namespace).Distinct().Count() > 1)
            .Select(g => g.Key)
            .ToList();
        Assert.IsEmpty(duplicates, "Ambiguous in the presentation namespace: " + string.Join(", ", duplicates));
    }

    [TestMethod]
    public void Attributes_ListEnumValues_AndTheDirectives()
    {
        var schema = XDocument.Parse(Schemas()[XamlSchemaWriter.FileName("iConsole.Controls")]);
        var stackPanel = schema.Root!.Elements(Xs + "element").Single(e => (string?)e.Attribute("name") == "StackPanel");
        var orientation = stackPanel.Descendants(Xs + "attribute").Single(a => (string?)a.Attribute("name") == "Orientation");
        var values = orientation.Descendants(Xs + "enumeration").Select(e => (string)e.Attribute("value")!).ToList();
        CollectionAssert.Contains(values, "Vertical");
        CollectionAssert.Contains(values, "Horizontal");

        var references = stackPanel.Descendants(Xs + "attribute").Select(a => (string?)a.Attribute("ref")).Where(r => r is not null).ToList();
        CollectionAssert.IsSubsetOf(new[] { "x:Name", "x:FieldModifier", "x:Class", "x:DataType" }, references);

        var directives = ElementNames(Schemas()[XamlSchemaWriter.XamlLanguageFile]);
        Assert.IsEmpty(directives, "The x: schema declares attributes, not elements.");
    }

    [TestMethod]
    public void Catalog_MapsEveryNamespaceToItsFile()
    {
        var schemas = Schemas();
        var catalog = XDocument.Parse(schemas[XamlSchemaWriter.CatalogFile]);
        XNamespace ns = "http://schemas.microsoft.com/xsd/catalog";
        Assert.AreEqual(ns + "SchemaCatalog", catalog.Root!.Name);

        var entries = catalog.Root.Elements(ns + "Schema")
            .ToDictionary(e => (string)e.Attribute("targetNamespace")!, e => (string)e.Attribute("href")!, StringComparer.Ordinal);
        Assert.AreEqual(XamlSchemaWriter.PresentationFile, entries[XamlNamespaces.Presentation]);
        Assert.AreEqual(XamlSchemaWriter.XamlLanguageFile, entries[XamlNamespaces.Xaml]);
        Assert.AreEqual("iconsole-controls.xsd", entries["clr-namespace:iConsole.Controls"]);
        foreach (var file in entries.Values)
        {
            Assert.IsTrue(schemas.ContainsKey(file), $"The catalog names {file}, which is not written.");
        }
        foreach (var file in schemas.Keys.Where(f => f.EndsWith(".xsd", StringComparison.Ordinal) && f != XamlSchemaWriter.NoNamespaceFile))
        {
            Assert.IsTrue(entries.ContainsValue(file), $"{file} is not in the catalog.");
        }
    }

    /// <summary>A page in every form the compiler accepts validates against the schemas without an error, as the editor will check it.</summary>
    [TestMethod]
    public void Pages_ValidateWithoutFalseErrors()
    {
        var set = Compile(Schemas());
        string[] pages =
        [
            """
            <StackPanel xmlns="https://github.com/nagytam/iTerminal/xaml" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        xmlns:d="http://schemas.microsoft.com/expression/blend/2008" xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
                        mc:Ignorable="d" x:Class="Demo.Page" x:DataType="Demo.Model" Orientation="vertical" Gap="0">
              <MenuBar x:Name="Menu" Size="Fixed 1">
                <MenuItem Header="File"><MenuItem Title="Quit" Command="{Command Quit}" /></MenuItem>
              </MenuBar>
              <Label x:Name="Status" x:FieldModifier="internal" StackPanel.Size="Fill 1" Text="{Binding Status, StringFormat='{0} files'}" d:Text="design" />
              <Button Command="{Binding Go}" Key="F2" IsDestructive="{x:Static Demo.Flags.Danger}" />
              <ItemsListBox x:TypeArguments="x:String" ItemsSource="{Binding Lines}" />
              <Label>Hello</Label>
            </StackPanel>
            """,
            """
            <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Demo.Page" DataType="Demo.Model" Orientation="Vertical">
              <Label Size="Fixed 1" x:Name="Heading" Text="Hi" IsBold="true" />
            </StackPanel>
            """,
            """
            <ix:XamlPanel xmlns:ix="clr-namespace:iConsole.Xaml" xmlns:p="clr-namespace:iConsole.Controls" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                          x:Class="Demo.Panel" Title="Files">
              <p:StackPanel><p:Label Text="x" /></p:StackPanel>
            </ix:XamlPanel>
            """,
        ];
        foreach (var page in pages)
        {
            var errors = new List<string>();
            var settings = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = set };
            settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
            settings.ValidationEventHandler += (_, e) =>
            {
                // A warning is "no schema for this element" in lax content; only errors would be shown as squiggles.
                if (e.Severity == XmlSeverityType.Error)
                {
                    errors.Add($"({e.Exception.LineNumber},{e.Exception.LinePosition}) {e.Message}");
                }
            };
            using var reader = XmlReader.Create(new StringReader(page), settings);
            while (reader.Read())
            {
            }
            Assert.IsEmpty(errors, string.Join("\n", errors) + "\n" + page);
        }
    }

    [TestMethod]
    public void Schemas_AreWrittenWhenAsked()
    {
        var output = Environment.GetEnvironmentVariable("ITERMINAL_WRITE_SCHEMA");
        var directory = string.IsNullOrEmpty(output) ? Path.Combine(Path.GetTempPath(), "xaml-schemas-" + Guid.NewGuid().ToString("N")) : output;
        try
        {
            XamlSchemaWriter.WriteTo(directory, [typeof(Control).Assembly, typeof(XamlScreen).Assembly]);
            Assert.IsTrue(File.Exists(Path.Combine(directory, XamlSchemaWriter.CatalogFile)));
            // A second write changes nothing, so a checked-in folder only moves when a control does.
            Assert.IsEmpty(XamlSchemaWriter.WriteTo(directory, [typeof(Control).Assembly, typeof(XamlScreen).Assembly]));
        }
        finally
        {
            if (string.IsNullOrEmpty(output))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [TestMethod]
    public void FileName_FollowsTheNamespace()
    {
        Assert.AreEqual("iconsole-controls-editors.xsd", XamlSchemaWriter.FileName("iConsole.Controls.Editors"));
        Assert.AreEqual("iconsole-xaml.xsd", XamlSchemaWriter.FileName("iConsole.Xaml"));
        Assert.AreEqual("myapp-controls.xsd", XamlSchemaWriter.FileName("MyApp.Controls"));
    }

    [TestMethod]
    public void Events_AreAttributes_ThatTakeAHandlerOrACommand()
    {
        var schemas = Schemas();
        var set = Compile(schemas);
        var textBox = XDocument.Parse(schemas[XamlSchemaWriter.FileName("iConsole.Controls")]).Root!
            .Elements(Xs + "element").Single(e => (string?)e.Attribute("name") == "TextBox");
        var attributes = textBox.Descendants(Xs + "attribute").Select(a => (string?)a.Attribute("name")).ToList();
        CollectionAssert.Contains(attributes, "ValueChanged");
        CollectionAssert.Contains(attributes, "Submitted");

        AssertValid(set, """
            <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Demo.Page" DataType="Demo.Model">
              <TextBox Text="{Binding Name}" ValueChanged="OnChanged" Submitted="{Command Save}" />
              <CheckBox ValueChanged="{Binding ToggleCommand}" />
            </StackPanel>
            """);
    }

    [TestMethod]
    public void AttachedProperties_AreDeclaredInTheirOwnersSchema_AndValidateInAPage()
    {
        var schemas = XamlSchemaWriter.Write([typeof(Control).Assembly, typeof(XamlScreen).Assembly, typeof(Attached.Dock).Assembly]);
        var owner = XDocument.Parse(schemas[XamlSchemaWriter.FileName(typeof(Attached.Dock).Namespace!)]).Root!;
        var side = owner.Elements(Xs + "attribute").SingleOrDefault(a => (string?)a.Attribute("name") == "Dock.Side");
        Assert.IsNotNull(side, "The owner's schema declares Dock.Side as a global attribute.");
        Assert.IsFalse(owner.Elements(Xs + "attribute").Any(a => (string?)a.Attribute("name") == "Dock.Plain"), "A static field that is not attached is no attached property.");

        AssertValid(Compile(schemas), $"""
            <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:t="clr-namespace:{typeof(Attached.Dock).Namespace}" x:Class="Demo.Page">
              <Label t:Dock.Side="3" Text="docked" />
            </StackPanel>
            """);
    }

    private static void AssertValid(XmlSchemaSet set, string page)
    {
        var errors = new List<string>();
        var settings = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = set };
        settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        settings.ValidationEventHandler += (_, e) =>
        {
            if (e.Severity == XmlSeverityType.Error)
            {
                errors.Add($"({e.Exception.LineNumber},{e.Exception.LinePosition}) {e.Message}");
            }
        };
        using var reader = XmlReader.Create(new StringReader(page), settings);
        while (reader.Read())
        {
        }
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }
}

}

namespace iConsole.Xaml.Generator.Test.Attached
{
    /// <summary>An owner of an attached property, for the schema tests: Side is attached; Plain is a dependency property that is not.</summary>
    public static class Dock
    {
        public static readonly DependencyProperty SideProperty = DependencyProperty.RegisterAttached("Side", typeof(int), typeof(Dock));

        public static readonly DependencyProperty PlainProperty = DependencyProperty.Register("Plain", typeof(int), typeof(Dock));

        public static void SetSide(IControl target, int value) => SideProperty.SetValue(target, value);

        public static int GetSide(IControl target) => (int)SideProperty.GetValue(target)!;

        public static void SetPlain(IControl target, int value) => PlainProperty.SetValue(target, value);
    }
}

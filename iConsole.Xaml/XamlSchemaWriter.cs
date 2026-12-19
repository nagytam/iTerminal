using System.Reflection;
using System.Xml.Linq;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Markup;

namespace iConsole.Xaml;

/// <summary>
/// Writes the XML schemas (XSD) that give Visual Studio's XML editor completion for iConsole markup: one schema per CLR namespace of controls
/// (<c>clr-namespace:iConsole.Controls</c> is <c>iconsole-controls.xsd</c>), one for the presentation namespace (every control an
/// <c>XmlnsDefinition</c> maps to it), one with no target namespace for pages that write their elements without a namespace, one for the
/// <c>x:</c> directives, and a <c>catalog.xml</c> that maps each namespace to its file. The schemas are lax by design: an attribute or a child
/// they do not know is allowed, so the editor never reports an error the markup compiler would not.
/// </summary>
public static class XamlSchemaWriter
{
    private static readonly XNamespace Xs = "http://www.w3.org/2001/XMLSchema";
    private static readonly XNamespace CatalogNamespace = "http://schemas.microsoft.com/xsd/catalog";

    /// <summary>The schema of the <c>x:</c> directives.</summary>
    public const string XamlLanguageFile = "xaml-2006.xsd";

    /// <summary>The schema of the presentation namespace.</summary>
    public const string PresentationFile = "iconsole.xsd";

    /// <summary>The schema for elements written without a namespace, which a page names with <c>xsi:noNamespaceSchemaLocation</c>.</summary>
    public const string NoNamespaceFile = "iconsole-default.xsd";

    /// <summary>The catalog, in the format of Visual Studio's schema catalogs.</summary>
    public const string CatalogFile = "catalog.xml";

    /// <summary>The schema file of a CLR namespace: iConsole.Controls.Editors is iconsole-controls-editors.xsd, MyApp.Controls myapp-controls.xsd.</summary>
    public static string FileName(string clrNamespace)
    {
        ArgumentNullException.ThrowIfNull(clrNamespace);
        var name = clrNamespace.StartsWith("iConsole.", StringComparison.Ordinal)
            ? "iconsole-" + clrNamespace["iConsole.".Length..]
            : clrNamespace;
        return name.Replace('.', '-').ToLowerInvariant() + ".xsd";
    }

    /// <summary>
    /// Every schema file for the controls of <paramref name="assemblies"/>, by file name, with the catalog. Pass iConsole, iConsole.Xaml and
    /// the application's own assemblies to cover all the controls a page can name.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Write(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var list = assemblies.Distinct().ToList();
        var controls = list.SelectMany(ExportedTypes).Where(IsElementType).OrderBy(t => t.FullName, StringComparer.Ordinal).ToList();
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var catalog = new List<(string Namespace, string File)>();
        var attached = list.SelectMany(ExportedTypes).SelectMany(AttachedProperties).ToList();

        // A CLR namespace's schema: its controls, and the attached properties its types own, as global attributes that a prefixed
        // local:Dock.Side validates against through the elements' anyAttribute.
        foreach (var clrNamespace in controls.Select(t => t.Namespace!).Concat(attached.Select(a => a.Owner.Namespace!)).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal))
        {
            var file = FileName(clrNamespace);
            files[file] = Schema(XamlTypesNamespace(clrNamespace), controls.Where(t => t.Namespace == clrNamespace), [],
                attached.Where(a => a.Owner.Namespace == clrNamespace));
            catalog.Add((XamlTypesNamespace(clrNamespace), file));
        }

        // The presentation namespace: the mapped CLR namespaces, in order; the first type of a name wins, as in the markup compiler.
        var mapped = list.SelectMany(a => a.GetCustomAttributes<XmlnsDefinitionAttribute>())
            .Where(a => a.XmlNamespace == XamlNamespaces.Presentation)
            .Select(a => a.ClrNamespace)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var presentation = mapped
            .SelectMany(ns => controls.Where(t => t.Namespace == ns))
            .GroupBy(ElementName, StringComparer.Ordinal)
            .Select(g => g.First())
            .ToList();
        if (presentation.Count > 0)
        {
            // An attached property of a type in the presentation namespace is written unprefixed (Grid.Row), on any element.
            var unprefixed = attached.Where(a => mapped.Contains(a.Owner.Namespace!, StringComparer.Ordinal)).ToList();
            files[PresentationFile] = Schema(XamlNamespaces.Presentation, presentation, unprefixed, []);
            files[NoNamespaceFile] = Schema(string.Empty, presentation, unprefixed, []);
            catalog.Insert(0, (XamlNamespaces.Presentation, PresentationFile));
        }

        files[XamlLanguageFile] = XamlLanguageSchema();
        catalog.Add((XamlNamespaces.Xaml, XamlLanguageFile));
        files[CatalogFile] = Catalog(catalog);
        return files;
    }

    /// <summary>Writes <see cref="Write(IEnumerable{Assembly})"/> into <paramref name="directory"/>, leaving a file that has not changed untouched.</summary>
    public static IReadOnlyList<string> WriteTo(string directory, IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(directory);
        Directory.CreateDirectory(directory);
        var written = new List<string>();
        foreach (var (file, text) in Write(assemblies))
        {
            var path = Path.Combine(directory, file);
            if (!File.Exists(path) || File.ReadAllText(path) != text)
            {
                File.WriteAllText(path, text);
                written.Add(path);
            }
        }
        return written;
    }

    /// <summary>The CLR namespace of a schema as its XML namespace.</summary>
    public static string XamlTypesNamespace(string clrNamespace) => "clr-namespace:" + clrNamespace;

    /// <summary>The element name of a control: its type name, without the arity of a generic one.</summary>
    public static string ElementName(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? name : name[..tick];
    }

    /// <summary>
    /// A type a page can name as an element: a public control that is concrete, or abstract with <c>SetMarkupRoot</c> (a page's base class,
    /// for the root element).
    /// </summary>
    public static bool IsElementType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!type.IsPublic || !type.IsClass || type.Namespace is null || !typeof(Control).IsAssignableFrom(type))
        {
            return false;
        }
        // Looks for a protected method by name only; nothing is invoked.
#pragma warning disable S3011
        return !type.IsAbstract || type.GetMember("SetMarkupRoot", MemberTypes.Method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Length > 0;
#pragma warning restore S3011
    }

    private static IEnumerable<Type> ExportedTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetExportedTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null && t.IsPublic)!;
        }
    }

    /// <summary>An attached property: the type that owns it, its name and the type of its value.</summary>
    private sealed record AttachedProperty(Type Owner, string Name, Type ValueType)
    {
        public string AttributeName => ElementName(Owner) + "." + Name;

        public XElement Declaration() =>
            Attribute(AttributeName, ValueType, $"Attached property of {Owner.Name}, a {TypeDescription(ValueType)}: set through {Owner.Name}.Set{Name}.");
    }

    /// <summary>
    /// The attached properties a type owns: a public static <c>NameProperty</c> field holding a dependency property registered with
    /// <c>RegisterAttached</c>, and the public static <c>SetName(target, value)</c> markup calls.
    /// </summary>
    private static IEnumerable<AttachedProperty> AttachedProperties(Type type)
    {
        if (!type.IsPublic || type.IsGenericTypeDefinition)
        {
            yield break;
        }
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(DependencyProperty)))
        {
            if (field.GetValue(null) is DependencyProperty { IsAttached: true } property
                && type.GetMethod("Set" + property.Name, BindingFlags.Public | BindingFlags.Static) is { } setter
                && setter.GetParameters().Length == 2)
            {
                yield return new AttachedProperty(type, property.Name, setter.GetParameters()[1].ParameterType);
            }
        }
    }

    private static string Schema(string targetNamespace, IEnumerable<Type> types, IReadOnlyList<AttachedProperty> elementAttached, IEnumerable<AttachedProperty> globalAttached)
    {
        XNamespace x = XamlNamespaces.Xaml;
        var schema = new XElement(Xs + "schema",
            new XAttribute("elementFormDefault", "qualified"),
            new XAttribute(XNamespace.Xmlns + "xs", Xs),
            new XAttribute(XNamespace.Xmlns + "x", x),
            new XComment(" Written by iConsole.Xaml.XamlSchemaWriter from the public controls. Do not edit by hand; see Documentation/architecture/xaml.md. "),
            new XElement(Xs + "import", new XAttribute("namespace", XamlNamespaces.Xaml), new XAttribute("schemaLocation", XamlLanguageFile)));
        if (targetNamespace.Length > 0)
        {
            schema.Add(new XAttribute("targetNamespace", targetNamespace));
        }

        // A generic control and a plain one of the same name (ListBox<T> and ListBox) are one element; the plain one describes it.
        foreach (var type in types.GroupBy(ElementName, StringComparer.Ordinal).Select(g => g.OrderBy(t => t.IsGenericTypeDefinition).First()))
        {
            var complex = new XElement(Xs + "complexType",
                new XAttribute("mixed", "true"),
                new XElement(Xs + "sequence",
                    new XElement(Xs + "any",
                        new XAttribute("namespace", "##any"),
                        new XAttribute("minOccurs", "0"),
                        new XAttribute("maxOccurs", "unbounded"),
                        new XAttribute("processContents", "lax"))));
            foreach (var attribute in Attributes(type))
            {
                complex.Add(attribute);
            }
            foreach (var property in elementAttached.Where(a => a.AttributeName != "StackPanel.Size"))
            {
                complex.Add(property.Declaration());
            }
            foreach (var directive in new[] { "Name", "FieldModifier", "Uid", "Class", "ClassModifier", "DataType" }
                .Concat(type.IsGenericTypeDefinition ? ["TypeArguments"] : []))
            {
                complex.Add(new XElement(Xs + "attribute", new XAttribute("ref", "x:" + directive)));
            }
            complex.Add(new XElement(Xs + "anyAttribute", new XAttribute("namespace", "##other"), new XAttribute("processContents", "lax")));

            var element = new XElement(Xs + "element", new XAttribute("name", ElementName(type)), complex);
            element.AddFirst(Documentation($"{type.FullName}{(type.IsAbstract ? ": the root element of a page whose class derives from it." : string.Empty)}"));
            schema.Add(element);
        }
        // A global attribute takes no 'use': that belongs to the attribute where an element declares it.
        foreach (var property in globalAttached)
        {
            var declaration = property.Declaration();
            declaration.Attribute("use")?.Remove();
            schema.Add(declaration);
        }
        return new XDeclaration("1.0", "utf-8", null) + Environment.NewLine + schema;
    }

    /// <summary>The attributes of a control: its settable properties, the constructor values the markup can give, and the layout ones.</summary>
    private static IEnumerable<XElement> Attributes(Type type)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0 && p.SetMethod is { IsPublic: true })
            .GroupBy(p => p.Name, StringComparer.Ordinal)
            .Select(g => g.OrderByDescending(p => Depth(p.DeclaringType)).First())
            .OrderBy(p => p.Name, StringComparer.Ordinal);
        foreach (var property in properties.Where(p => seen.Add(p.Name)))
        {
            yield return Attribute(property.Name, property.PropertyType);
        }

        // The events: a method of the page, {Command Name} or {Binding Name}.
        foreach (var @event in type.GetEvents(BindingFlags.Public | BindingFlags.Instance).Where(e => !seen.Contains(e.Name)).OrderBy(e => e.Name, StringComparer.Ordinal).Where(e => seen.Add(e.Name)))
        {
            yield return Attribute(@event.Name, typeof(string),
                $"Event ({TypeDescription(@event.EventHandlerType!)}): a method of the page, {{Command Name}} or {{Binding Name}}.");
        }

        // The constructor values the fallback reads (IsCursorEnabled="False"), and the captions a constructor takes.
        foreach (var parameter in type.GetConstructors().SelectMany(c => c.GetParameters()))
        {
            var name = parameter.Name is { Length: > 0 } n ? char.ToUpperInvariant(n[0]) + n[1..] : null;
            if (name is null)
            {
                continue;
            }
            if (parameter.ParameterType.IsValueType && seen.Add(name))
            {
                yield return Attribute(name, parameter.ParameterType);
            }
            else if (parameter.ParameterType == typeof(string))
            {
                foreach (var caption in new[] { "Title", "Text" }.Where(seen.Add))
                {
                    yield return Attribute(caption, typeof(string));
                }
            }
            else if (typeof(ICommand).IsAssignableFrom(parameter.ParameterType) && seen.Add("Command"))
            {
                yield return Attribute("Command", typeof(ICommand));
            }
        }

        if (seen.Contains("Command") && seen.Add("Key"))
        {
            yield return Attribute("Key", typeof(string), "The key of the Command: F2, Delete, Ctrl+S, Ctrl+Shift+F4.");
        }
        if (seen.Add("Name"))
        {
            yield return Attribute("Name", typeof(string));
        }
        if (seen.Add("Size"))
        {
            yield return Attribute("Size", typeof(string), "The size rule in the parent StackPanel: Fixed 3, Fill 1 or Percent 50.");
        }
        yield return Attribute("StackPanel.Size", typeof(string), "The attached form of Size.");
        foreach (var root in new[] { "Class", "DataType" }.Where(seen.Add))
        {
            yield return Attribute(root, typeof(string), "On the root: the same as x:" + root + ".");
        }
    }

    private static int Depth(Type? type)
    {
        var depth = 0;
        for (var current = type; current is not null; current = current.BaseType)
        {
            depth++;
        }
        return depth;
    }

    /// <summary>
    /// An attribute. A flag or an enum lists its values for completion; the list is a union with any text, because the markup compiler reads
    /// them case-insensitively and every attribute can hold a markup extension ({Binding ...}), so the editor never flags a valid value.
    /// </summary>
    private static XElement Attribute(string name, Type type, string? documentation = null)
    {
        var attribute = new XElement(Xs + "attribute", new XAttribute("name", name), new XAttribute("use", "optional"));
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        string[]? values = null;
        if (underlying == typeof(bool))
        {
            values = ["True", "False"];
        }
        else if (underlying.IsEnum)
        {
            values = Enum.GetNames(underlying);
        }
        if (documentation is not null || type != typeof(string))
        {
            attribute.Add(Documentation(documentation ?? TypeDescription(type)));
        }
        if (values is null)
        {
            attribute.Add(new XAttribute("type", "xs:string"));
            return attribute;
        }
        attribute.Add(new XElement(Xs + "simpleType",
            new XElement(Xs + "union",
                new XAttribute("memberTypes", "xs:string"),
                new XElement(Xs + "simpleType",
                    new XElement(Xs + "restriction",
                        new XAttribute("base", "xs:string"),
                        values.Select(v => new XElement(Xs + "enumeration", new XAttribute("value", v))))))));
        return attribute;
    }

    private static string TypeDescription(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        var name = underlying.IsGenericType ? ElementName(underlying) + "<" + string.Join(", ", underlying.GetGenericArguments().Select(a => a.Name)) + ">" : underlying.Name;
        return Nullable.GetUnderlyingType(type) is null ? name : name + "?";
    }

    private static XElement Documentation(string text) =>
        new(Xs + "annotation", new XElement(Xs + "documentation", text));

    /// <summary>The <c>x:</c> directives, as global attributes the control schemas refer to.</summary>
    private static string XamlLanguageSchema()
    {
        static XElement Directive(string name, string documentation, params string[] values)
        {
            var attribute = new XElement(Xs + "attribute", new XAttribute("name", name), Documentation(documentation));
            if (values.Length == 0)
            {
                attribute.Add(new XAttribute("type", "xs:string"));
            }
            else
            {
                attribute.Add(new XElement(Xs + "simpleType",
                    new XElement(Xs + "union",
                        new XAttribute("memberTypes", "xs:string"),
                        new XElement(Xs + "simpleType",
                            new XElement(Xs + "restriction",
                                new XAttribute("base", "xs:string"),
                                values.Select(v => new XElement(Xs + "enumeration", new XAttribute("value", v))))))));
            }
            return attribute;
        }

        var schema = new XElement(Xs + "schema",
            new XAttribute("targetNamespace", XamlNamespaces.Xaml),
            new XAttribute("elementFormDefault", "qualified"),
            new XAttribute(XNamespace.Xmlns + "xs", Xs),
            new XComment(" The XAML directives iConsole markup supports. Written by iConsole.Xaml.XamlSchemaWriter. "),
            Directive("Class", "The partial class the page generates, namespace-qualified: MyApp.Screens.MainScreen. On the root only."),
            Directive("ClassModifier", "The accessibility of the class; it must match the declaration. On the root only.", "public", "internal"),
            Directive("DataType", "The view model type the bindings read: MyApp.Models.MainModel or local:MainModel. On the root only."),
            Directive("Name", "Makes the element a member of the page, and sets the control's Name."),
            Directive("FieldModifier", "The accessibility of the x:Name member; public by default.", "public", "internal", "protected", "private", "protected internal", "private protected"),
            Directive("TypeArguments", "The type arguments of a generic control: x:String, local:FileEntry."),
            Directive("Uid", "An identifier for localization tools; the compiler ignores it."),
            Directive("Key", "Not supported: iConsole markup has no resource dictionaries."));
        return new XDeclaration("1.0", "utf-8", null) + Environment.NewLine + schema;
    }

    private static string Catalog(IEnumerable<(string Namespace, string File)> entries)
    {
        var catalog = new XElement(CatalogNamespace + "SchemaCatalog",
            new XComment(" Maps the XML namespaces of iConsole markup to their schemas, for Visual Studio's XML editor. See Documentation/architecture/xaml.md. "),
            entries.Select(e => new XElement(CatalogNamespace + "Schema", new XAttribute("href", e.File), new XAttribute("targetNamespace", e.Namespace))));
        return new XDeclaration("1.0", "utf-8", null) + Environment.NewLine + catalog;
    }
}

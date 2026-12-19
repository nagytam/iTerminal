using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace iConsole.Xaml.Generator;

/// <summary>
/// The types markup names, resolved against the compilation the way WPF's markup compiler resolves them: an element in a
/// <c>clr-namespace:</c> namespace is a type of that CLR namespace; an element in a URI namespace (the presentation namespace,
/// <c>https://github.com/nagytam/iTerminal/xaml</c>) is a type of a CLR namespace an <c>XmlnsDefinition</c> attribute maps to it; an element
/// with no namespace is a type of the iConsole control namespaces, as the first pages wrote them.
/// </summary>
internal sealed class XamlTypes
{
    public const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    public const string PresentationNamespace = "https://github.com/nagytam/iTerminal/xaml";
    public const string ClrPrefix = "clr-namespace:";

    /// <summary>The namespaces of an element with no XML namespace, when no assembly maps the presentation namespace (an older iConsole).</summary>
    private static readonly string[] FallbackNamespaces = ["iConsole.Controls", "iConsole.Controls.Buttons", "iConsole.Xaml"];

    private readonly Compilation _compilation;
    private readonly Dictionary<string, List<string>> _xmlns;

    public XamlTypes(Compilation compilation)
    {
        _compilation = compilation;
        _xmlns = ReadXmlnsDefinitions(compilation);
    }

    /// <summary>The CLR namespaces an XML namespace names, in lookup order; empty for an unknown URI.</summary>
    public IReadOnlyList<string> ClrNamespaces(string xmlNamespace)
    {
        if (xmlNamespace.StartsWith(ClrPrefix, StringComparison.Ordinal))
        {
            var ns = xmlNamespace.Substring(ClrPrefix.Length);
            var assemblyStart = ns.IndexOf(';');
            return [(assemblyStart < 0 ? ns : ns.Substring(0, assemblyStart)).Trim()];
        }
        if (xmlNamespace.Length == 0)
        {
            return _xmlns.TryGetValue(PresentationNamespace, out var presentation) ? presentation : FallbackNamespaces;
        }
        return _xmlns.TryGetValue(xmlNamespace, out var mapped) ? mapped : [];
    }

    /// <summary>True when the XML namespace names CLR types (a clr-namespace, a mapped URI or no namespace at all).</summary>
    public bool IsKnownNamespace(string xmlNamespace) => ClrNamespaces(xmlNamespace).Count > 0;

    /// <summary>
    /// The type an element names. <paramref name="typeArguments"/> close a generic type, as <c>x:TypeArguments</c> does; without them only a
    /// non-generic type is found.
    /// </summary>
    public INamedTypeSymbol? Resolve(XName name, IReadOnlyList<ITypeSymbol>? typeArguments)
    {
        foreach (var ns in ClrNamespaces(name.NamespaceName))
        {
            var fullName = typeArguments is null ? $"{ns}.{name.LocalName}" : $"{ns}.{name.LocalName}`{typeArguments.Count}";
            var definition = _compilation.GetTypeByMetadataName(fullName);
            if (definition is not null)
            {
                return typeArguments is null ? definition : definition.Construct(typeArguments.ToArray());
            }
        }
        return null;
    }

    /// <summary>True when the name is a generic type that needs <c>x:TypeArguments</c>, for a clearer error than "unknown element".</summary>
    public bool IsGenericDefinition(XName name) =>
        ClrNamespaces(name.NamespaceName).Any(ns => Enumerable.Range(1, 4).Any(arity => _compilation.GetTypeByMetadataName($"{ns}.{name.LocalName}`{arity}") is not null));

    /// <summary>
    /// A type named in an attribute value: <c>x:String</c>, <c>local:FileEntry</c> (a prefix of the element's scope), a full CLR name
    /// (<c>MyApp.Models.FileEntry</c>), a <c>System</c> type by its short name (<c>Int32</c>), or a type of the default control namespaces.
    /// </summary>
    public ITypeSymbol? ResolveTypeName(string text, XElement scope)
    {
        var name = text.Trim();
        if (KeywordType(name) is { } keyword)
        {
            return keyword;
        }
        var colon = name.IndexOf(':');
        if (colon >= 0)
        {
            var prefix = name.Substring(0, colon);
            var local = name.Substring(colon + 1);
            var ns = scope.GetNamespaceOfPrefix(prefix);
            if (ns is null)
            {
                return null;
            }
            if (ns.NamespaceName == XamlNamespace)
            {
                return KeywordType(local);
            }
            return Resolve(ns + local, null);
        }
        if (name.IndexOf('.') >= 0)
        {
            return _compilation.GetTypeByMetadataName(name);
        }
        return _compilation.GetTypeByMetadataName("System." + name) ?? Resolve(scope.GetDefaultNamespace() + name, null);
    }

    /// <summary>The XAML language's own type names (<c>x:String</c>, <c>x:Int32</c>, ...) and the C# keywords for them.</summary>
    public ITypeSymbol? KeywordType(string name)
    {
        var special = name switch
        {
            "x:String" or "String" or "string" => SpecialType.System_String,
            "x:Int32" or "Int32" or "int" => SpecialType.System_Int32,
            "x:Int64" or "Int64" or "long" => SpecialType.System_Int64,
            "x:Boolean" or "Boolean" or "bool" => SpecialType.System_Boolean,
            "x:Double" or "Double" or "double" => SpecialType.System_Double,
            "x:Char" or "Char" or "char" => SpecialType.System_Char,
            "x:Object" or "Object" or "object" => SpecialType.System_Object,
            _ => (SpecialType?)null,
        };
        return special is { } value ? _compilation.GetSpecialType(value) : null;
    }

    /// <summary>The <c>XmlnsDefinition</c> attributes of the compilation and its references, by XML namespace, in declaration order.</summary>
    private static Dictionary<string, List<string>> ReadXmlnsDefinitions(Compilation compilation)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var assemblies = new[] { compilation.Assembly }.Concat(compilation.SourceModule.ReferencedAssemblySymbols);
        foreach (var assembly in assemblies)
        {
            foreach (var attribute in assembly.GetAttributes())
            {
                if (attribute.AttributeClass?.Name != "XmlnsDefinitionAttribute"
                    || attribute.ConstructorArguments.Length != 2
                    || attribute.ConstructorArguments[0].Value is not string xml
                    || attribute.ConstructorArguments[1].Value is not string clr)
                {
                    continue;
                }
                if (!map.TryGetValue(xml, out var list))
                {
                    map[xml] = list = [];
                }
                if (!list.Contains(clr))
                {
                    list.Add(clr);
                }
            }
        }
        return map;
    }
}

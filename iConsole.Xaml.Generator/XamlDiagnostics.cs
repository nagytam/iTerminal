using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using System.Xml;
using System.Xml.Linq;

namespace iConsole.Xaml.Generator;

/// <summary>
/// The diagnostics of the markup, the counterpart of WPF's MC errors. Each one points at the line and column of the element or attribute in
/// the .xaml file, so the build prints <c>Views/Page.xaml(3,5): error XAMLG002: ...</c> and Visual Studio's error list opens the markup there.
/// </summary>
internal static class XamlDiagnostics
{
    private const string Category = "iConsole.Xaml";

    public static readonly DiagnosticDescriptor Malformed = Make("XAMLG000", "The markup is not well formed");
    public static readonly DiagnosticDescriptor UnknownElement = Make("XAMLG001", "Unknown element");
    public static readonly DiagnosticDescriptor UnknownProperty = Make("XAMLG002", "Unknown property");
    public static readonly DiagnosticDescriptor InvalidValue = Make("XAMLG003", "Invalid value or binding");
    public static readonly DiagnosticDescriptor BindingSource = Make("XAMLG004", "Binding source is missing");
    public static readonly DiagnosticDescriptor CommandMissing = Make("XAMLG005", "Command is missing");
    public static readonly DiagnosticDescriptor InvalidName = Make("XAMLG006", "Invalid element name");
    public static readonly DiagnosticDescriptor ClassMissing = Make("XAMLG007", "Partial class is missing");
    public static readonly DiagnosticDescriptor NoConstructor = Make("XAMLG008", "No constructor can be filled from the markup");
    public static readonly DiagnosticDescriptor NoChildren = Make("XAMLG009", "Element takes no such child content");
    public static readonly DiagnosticDescriptor Directive = Make("XAMLG010", "Unknown or misplaced XAML directive");
    public static readonly DiagnosticDescriptor StaticMember = Make("XAMLG011", "x:Static member is missing");
    public static readonly DiagnosticDescriptor RootHost = Make("XAMLG012", "The page class cannot host the markup");
    public static readonly DiagnosticDescriptor EventHandler = Make("XAMLG013", "Event handler is missing");

    private static DiagnosticDescriptor Make(string id, string title) =>
        new(id, title, "{0}", Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <summary>A diagnostic at an XML element or attribute, spanning its name. Without line information it points at the first line.</summary>
    public static Diagnostic At(DiagnosticDescriptor descriptor, string path, SourceText text, IXmlLineInfo info, string message) =>
        Diagnostic.Create(descriptor, info.HasLineInfo() ? Locate(path, text, info.LineNumber, info.LinePosition, NameLength(info)) : Locate(path, text, 1, 1, 1), message);

    /// <summary>A diagnostic at a position a parser reported.</summary>
    public static Diagnostic AtPosition(DiagnosticDescriptor descriptor, string path, SourceText text, int line, int column, string message) =>
        Diagnostic.Create(descriptor, Locate(path, text, line, column, 1), message);

    /// <summary>The length of the name the line information points at: the element's or the attribute's, with its prefix.</summary>
    private static int NameLength(IXmlLineInfo info)
    {
        static int Qualified(XElement scope, XName name)
        {
            var prefix = name.NamespaceName.Length == 0 ? null : scope.GetPrefixOfNamespace(name.Namespace);
            return name.LocalName.Length + (string.IsNullOrEmpty(prefix) ? 0 : prefix!.Length + 1);
        }

        return info switch
        {
            XElement element => Qualified(element, element.Name),
            XAttribute { Parent: { } parent } attribute when !attribute.IsNamespaceDeclaration => Qualified(parent, attribute.Name),
            _ => 1,
        };
    }

    private static Location Locate(string path, SourceText text, int line, int column, int length)
    {
        var lineNumber = Math.Min(Math.Max(line, 1), Math.Max(1, text.Lines.Count));
        var columnNumber = Math.Max(1, column);
        var textLine = text.Lines.Count == 0 ? default : text.Lines[lineNumber - 1];
        var start = Math.Min(textLine.Start + columnNumber - 1, text.Length);
        var end = Math.Min(start + Math.Max(1, length), Math.Max(start, textLine.End));
        var lineSpan = new LinePositionSpan(
            new LinePosition(lineNumber - 1, columnNumber - 1),
            new LinePosition(lineNumber - 1, columnNumber - 1 + (end - start)));
        return Location.Create(path, TextSpan.FromBounds(start, end), lineSpan);
    }
}

using System.Collections.Immutable;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace iConsole.Xaml.Generator;

/// <summary>
/// The markup compiler: generates the partial class of every <c>.xaml</c> page of the project (its named elements and
/// <c>InitializeComponent</c>, which builds the controls, sets their properties and wires the bindings), the way WPF's markup compiler does
/// for a <c>Page</c>. The pages reach it as <c>AdditionalFiles</c>; <c>build/iConsole.Xaml.Generator.targets</c> turns every
/// <c>ConsolePage</c> item (by default every <c>**/*.xaml</c> of the project) into one.
/// </summary>
[Generator]
public sealed class XamlSourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var pages = context.AdditionalTextsProvider
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Where(static pair => IsPage(pair.Left, pair.Right))
            .Select(static (pair, _) => pair.Left)
            .Combine(context.CompilationProvider)
            .Select(static (pair, cancellation) => XamlPageCompiler.Compile(pair.Left, pair.Right, cancellation));

        context.RegisterSourceOutput(pages, static (production, page) =>
        {
            foreach (var diagnostic in page.Diagnostics)
            {
                production.ReportDiagnostic(diagnostic);
            }
            if (page.Source is not null)
            {
                production.AddSource(page.HintName, page.Source);
            }
        });
    }

    /// <summary>
    /// A page is a <c>.xaml</c> additional file. The targets mark the ones they add with <c>ConsoleXamlPage</c> metadata; a file marked
    /// <c>false</c> (a <c>.xaml</c> that is not a page) is left alone. A <c>.xaml</c> listed by hand has no metadata and is a page, as before.
    /// </summary>
    private static bool IsPage(AdditionalText file, AnalyzerConfigOptionsProvider options)
    {
        if (!file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return !options.GetOptions(file).TryGetValue("build_metadata.AdditionalFiles.ConsoleXamlPage", out var marked)
            || !string.Equals(marked, "false", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>The result for one page: the file name to add, its source when there is no error, and the diagnostics.</summary>
internal sealed class CompiledPage(string hintName, string? source, ImmutableArray<Diagnostic> diagnostics)
{
    public string HintName { get; } = hintName;
    public string? Source { get; } = source;
    public ImmutableArray<Diagnostic> Diagnostics { get; } = diagnostics;
}

internal static class XamlPageCompiler
{
    public static CompiledPage Compile(AdditionalText file, Compilation compilation, CancellationToken cancellation)
    {
        var fallbackName = SafeHintName(Path.GetFileNameWithoutExtension(file.Path)) + ".xaml.g.cs";
        var text = file.GetText(cancellation);
        if (text is null)
        {
            return new CompiledPage(fallbackName, null, ImmutableArray<Diagnostic>.Empty);
        }

        var diagnostics = new List<Diagnostic>();
        XDocument document;
        try
        {
            document = XDocument.Parse(text.ToString(), LoadOptions.SetLineInfo);
        }
        catch (XmlException ex)
        {
            diagnostics.Add(XamlDiagnostics.AtPosition(XamlDiagnostics.Malformed, file.Path, text, ex.LineNumber, ex.LinePosition, ex.Message));
            return Failed(fallbackName, diagnostics);
        }

        var root = document.Root!;
        var classAttribute = Directive(root, "Class");
        var classFullName = classAttribute?.Value.Trim();
        if (classFullName is null || classFullName.IndexOf('.') < 0)
        {
            diagnostics.Add(XamlDiagnostics.At(XamlDiagnostics.ClassMissing, file.Path, text, (IXmlLineInfo?)classAttribute ?? root,
                "The root needs x:Class with a namespace-qualified class name, such as x:Class=\"MyApp.MainScreen\"."));
            return Failed(fallbackName, diagnostics);
        }

        var page = compilation.GetTypeByMetadataName(classFullName);
        if (page is null)
        {
            diagnostics.Add(XamlDiagnostics.At(XamlDiagnostics.ClassMissing, file.Path, text, classAttribute!,
                $"The class '{classFullName}' is not declared in this project. Declare it as a partial class, as WPF's code-behind is."));
            return Failed(fallbackName, diagnostics);
        }

        INamedTypeSymbol? model = null;
        var dataTypeAttribute = Directive(root, "DataType");
        if (dataTypeAttribute is not null)
        {
            var types = new XamlTypes(compilation);
            model = types.ResolveTypeName(dataTypeAttribute.Value.Trim(), root) as INamedTypeSymbol;
            if (model is null)
            {
                diagnostics.Add(XamlDiagnostics.At(XamlDiagnostics.BindingSource, file.Path, text, dataTypeAttribute,
                    $"The DataType '{dataTypeAttribute.Value}' is not a type in this project or its references."));
                return Failed(fallbackName, diagnostics);
            }
        }

        var hintName = SafeHintName(classFullName) + ".xaml.g.cs";
        var emitter = new PageEmitter(compilation, file.Path, text, page, model, diagnostics);
        var source = emitter.EmitPage(root);
        return source is null || diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error)
            ? Failed(hintName, diagnostics)
            : new CompiledPage(hintName, source, diagnostics.ToImmutableArray());
    }

    /// <summary>
    /// A directive of the root: <c>x:Class</c>, <c>x:DataType</c>. The x: prefix is optional for <c>Class</c> and <c>DataType</c>, which the
    /// first pages wrote without it; an attribute of any other namespace (xsi:, d:) is not a directive.
    /// </summary>
    internal static XAttribute? Directive(XElement element, string name) =>
        element.Attribute(XName.Get(name, XamlTypes.XamlNamespace)) ?? element.Attribute(name);

    /// <summary>A hint name the generator accepts: letters, digits, dots and underscores.</summary>
    private static string SafeHintName(string name) =>
        new(name.Select(c => char.IsLetterOrDigit(c) || c is '.' or '_' ? c : '_').ToArray());

    private static CompiledPage Failed(string hintName, List<Diagnostic> diagnostics) =>
        new(hintName, null, diagnostics.ToImmutableArray());
}

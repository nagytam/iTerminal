using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace iConsole.Xaml.Generator;

/// <summary>
/// Emits the code of one page, the way WPF's markup compiler does: each element is an object created by its parameterless (here:
/// service-injected) constructor, each attribute a property set on it, the child elements go to its content property, and
/// <c>x:Name</c> makes a member of the page. A control that can only be built through constructor arguments falls back to them (see
/// <see cref="FallbackConstructor"/>). Problems go to <see cref="_diagnostics"/>; the caller emits nothing when there is any error.
/// </summary>
internal sealed class PageEmitter
{
    private const string ControlFq = "global::iConsole.Controls.Control";
    private const string IControlFq = "global::iConsole.Controls.IControl";
    private const string TextBoxFq = "global::iConsole.Controls.TextBox";
    private const string CheckBoxFq = "global::iConsole.Controls.CheckBox";
    private const string CommandFq = "global::iConsole.Commands.ICommand";
    private const string ThemeFq = "global::iConsole.Services.IThemeService";
    private const string ServiceProviderFq = "global::System.IServiceProvider";
    private const string SizeRuleFq = "global::iConsole.Layouts.SizeRule";
    private const string NotifyFq = "global::System.ComponentModel.INotifyPropertyChanged";
    private const string ConverterFq = "global::iConsole.Xaml.IValueConverter";
    private const string BindingHelperFq = "global::iConsole.Xaml.XamlBinding";
    private const string DependencyPropertyFq = "global::iConsole.Markup.DependencyProperty";
    private const string ServicesFq = "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions";
    private const string MarkupCompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";
    private const string XamlNamespace = XamlTypes.XamlNamespace;

    private static readonly string[] BindingOptions = ["Path", "Mode", "StringFormat", "Converter", "ConverterParameter"];

    private readonly Compilation _compilation;
    private readonly XamlTypes _types;
    private readonly string _path;
    private readonly SourceText _text;
    private readonly INamedTypeSymbol _page;
    private readonly INamedTypeSymbol? _model;
    private readonly List<Diagnostic> _diagnostics;
    private readonly StringBuilder _fields = new();
    private readonly StringBuilder _body = new();
    private readonly StringBuilder _bindings = new();

    /// <summary>
    /// The pushes of the bindings to <c>IsVisible</c> and <c>IsEnabled</c>, run again after the page is shown: showing a control makes
    /// every child visible and enabled, which would otherwise undo what the bindings set.
    /// </summary>
    private readonly StringBuilder _stateRefresh = new();
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);
    private readonly List<PendingBinding> _pending = [];
    private readonly HashSet<string> _ignorableNamespaces = new(StringComparer.Ordinal);
    private int _counter;
    private int _bodyLine;
    private int _bindingLine;

    public PageEmitter(Compilation compilation, string path, SourceText text, INamedTypeSymbol page, INamedTypeSymbol? model, List<Diagnostic> diagnostics)
    {
        _compilation = compilation;
        _types = new XamlTypes(compilation);
        _path = path;
        _text = text;
        _page = page;
        _model = model;
        _diagnostics = diagnostics;
    }

    /// <summary>A property binding, emitted once the whole tree exists, so the target variables are all in scope.</summary>
    private sealed record PendingBinding(string Variable, INamedTypeSymbol Control, string Property, XamlMarkupExtension Extension, XElement Element, XAttribute Attribute)
    {
        /// <summary>Set for an attached property (<c>Owner.Name="{Binding ...}"</c>): it is set through the owner's static <c>SetName</c>.</summary>
        public AttachedTarget? Attached { get; init; }
    }

    /// <summary>
    /// An attached property: the owner (as C#), its name, the type its <c>SetName(target, value)</c> takes, whether there is a
    /// <c>GetName(target)</c>, and the owner's <c>NameProperty</c> dependency property field, if it has one, to listen to.
    /// </summary>
    private sealed record AttachedTarget(string Owner, string Name, ITypeSymbol ValueType, bool HasGetter, string? DependencyField);

    /// <summary>
    /// How a two-way binding hears that a control's value moved, and reads it: an event of the control (<c>ValueChanged</c>,
    /// <c>CurrentItemChanged</c>), or the value-changed handlers of a dependency property. <see cref="Read"/> holds <c>{0}</c> for the
    /// control's variable.
    /// </summary>
    private sealed record ChangeHook(string? Event, string? DependencyField, string Read)
    {
        public string Subscribe(string variable, string handler) => Event is not null
            ? $"{variable}.{Event} += {handler};"
            : $"{DependencyField}.AddValueChanged({variable}, {handler});";

        public string ReadFrom(string variable) => string.Format(System.Globalization.CultureInfo.InvariantCulture, Read, variable);
    }

    /// <summary>The constructor an element is built with, and what the markup gave it.</summary>
    private sealed class ConstructorPlan(IMethodSymbol constructor)
    {
        public IMethodSymbol Constructor { get; } = constructor;
        public List<string> Arguments { get; } = [];
        public HashSet<XAttribute> ConsumedAttributes { get; } = [];
        // The parameter that takes the child elements, for the fallback of a control that only takes them in its constructor.
        public ITypeSymbol? ChildrenItemType { get; set; }
        public int ChildrenIndex { get; set; } = -1;
    }

    /// <summary>The whole partial class: its named members, and <c>InitializeComponent</c>, which builds the tree. Null on an error.</summary>
    public string? EmitPage(XElement root)
    {
        ReadIgnorableNamespaces(root);
        var classModifier = ClassModifier(root);

        if (!HasMarkupHost())
        {
            Report(XamlDiagnostics.RootHost, root, $"'{_page.Name}' has no SetMarkupRoot method: derive it from XamlScreen, XamlDialog or XamlPanel, which host the markup.");
            return null;
        }

        // The WPF form: the root names the page's own base class (<ix:XamlPanel x:Class="..." Title="...">), its attributes are set on the
        // page, and its one child is the content. Otherwise the root is the first control of the content (<StackPanel x:Class="...">).
        var rootType = ResolveElementType(root, allowAbstract: true, report: false);
        if (rootType is not null && IsOrInherits(_page, Name(rootType)))
        {
            SetLine(root);
            ApplyAttributes(root, rootType, "this", new HashSet<XAttribute>(), isPageRoot: true);
            var content = EmitChildren(root, rootType, "this", pageRoot: true);
            if (content is not null)
            {
                SetLine(root);
                AddBody($"SetMarkupRoot({content});");
            }
        }
        else
        {
            var rootVariable = EmitElement(root, isPageRoot: true);
            if (rootVariable is null)
            {
                return null;
            }
            SetLine(root);
            AddBody($"SetMarkupRoot({rootVariable});");
        }

        EmitBindings();
        if (_diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            return null;
        }

        var ns = _page.ContainingNamespace.ToDisplayString();
        var modelParameter = _model is null ? string.Empty : $", {Name(_model)} model";
        var source = new StringBuilder();
        source.AppendLine("// <auto-generated/> by iConsole.Xaml.Generator from " + _path + ".");
        source.AppendLine("#nullable enable");
        source.AppendLine("#pragma warning disable");
        source.AppendLine($"namespace {ns};");
        source.AppendLine();
        source.AppendLine($"{(classModifier is null ? string.Empty : classModifier + " ")}partial class {_page.Name}");
        source.AppendLine("{");
        source.Append(_fields);
        if (_fields.Length > 0)
        {
            source.AppendLine();
        }
        source.AppendLine("    /// <summary>Builds the controls of the page from its markup, sets their properties and wires the bindings.</summary>");
        source.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCode(\"iConsole.Xaml.Generator\", \"1.0\")]");
        source.AppendLine("    [global::System.Diagnostics.DebuggerNonUserCode]");
        source.AppendLine($"    private void InitializeComponent(global::System.IServiceProvider services{modelParameter})");
        source.AppendLine("    {");
        source.AppendLine($"        var theme = {ServicesFq}.GetRequiredService<{ThemeFq}>(services);");
        source.Append(_body);
        source.Append(_bindings);
        source.AppendLine("#line default");
        if (_stateRefresh.Length > 0 && HasStateRefreshHost())
        {
            source.AppendLine("        SetStateRefresh(() =>");
            source.AppendLine("        {");
            source.Append(_stateRefresh);
            source.AppendLine("        });");
        }
        source.AppendLine("    }");
        source.AppendLine("}");
        return source.ToString();
    }

    /// <summary>True when the page has a <c>SetStateRefresh(Action)</c> to hand the visibility and enabled pushes to, as XamlDialog does.</summary>
    private bool HasStateRefreshHost()
    {
        for (ITypeSymbol? current = _page; current is not null; current = current.BaseType)
        {
            if (current.GetMembers("SetStateRefresh").OfType<IMethodSymbol>().Any(m => m.Parameters.Length == 1 && m.DeclaredAccessibility != Accessibility.Private))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>True when the page has the <c>SetMarkupRoot</c> the generated code calls, as XamlScreen, XamlDialog and XamlPanel do.</summary>
    private bool HasMarkupHost()
    {
        for (ITypeSymbol? current = _page; current is not null; current = current.BaseType)
        {
            if (current.GetMembers("SetMarkupRoot").OfType<IMethodSymbol>().Any(m => m.Parameters.Length == 1 && m.DeclaredAccessibility != Accessibility.Private))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary><c>x:ClassModifier</c>: the accessibility of the generated class, which must be the page's own, as in WPF.</summary>
    private string? ClassModifier(XElement root)
    {
        var attribute = root.Attribute(XName.Get("ClassModifier", XamlNamespace));
        if (attribute is null)
        {
            return null;
        }
        var modifier = attribute.Value.Trim().ToLowerInvariant() switch
        {
            "public" => "public",
            "internal" or "notpublic" or "friend" => "internal",
            _ => null,
        };
        if (modifier is null)
        {
            Report(XamlDiagnostics.Directive, attribute, $"'{attribute.Value}' is not a class modifier; use public or internal.");
            return null;
        }
        var actual = _page.DeclaredAccessibility == Accessibility.Public ? "public" : "internal";
        if (actual != modifier)
        {
            Report(XamlDiagnostics.Directive, attribute, $"x:ClassModifier is '{modifier}', but '{_page.Name}' is declared {actual}.");
            return null;
        }
        return modifier;
    }

    /// <summary>The namespaces <c>mc:Ignorable</c> names (a designer's d:), whose elements and attributes the compiler skips.</summary>
    private void ReadIgnorableNamespaces(XElement root)
    {
        var ignorable = root.Attribute(XName.Get("Ignorable", MarkupCompatibilityNamespace));
        if (ignorable is null)
        {
            return;
        }
        foreach (var prefix in ignorable.Value.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (root.GetNamespaceOfPrefix(prefix) is { } ns)
            {
                _ignorableNamespaces.Add(ns.NamespaceName);
            }
        }
    }

    private bool IsIgnorable(XElement element) => _ignorableNamespaces.Contains(element.Name.NamespaceName);

    // ---------------------------------------------------------------- Elements

    private string? EmitElement(XElement element, bool isPageRoot = false)
    {
        var type = ResolveElementType(element, allowAbstract: false, report: true);
        if (type is null)
        {
            return null;
        }

        var plan = UsesPropertyPath(element, type, out var injectable) ? injectable : FallbackConstructor(element, type);
        if (plan is null)
        {
            if (FindSettable(type, "Command") is null && element.Attribute("Command") is not null && AnyConstructorTakes(type, p => IsCommandType(p.Type)))
            {
                // The only argument such a control can fail on is its command: say which.
                CommandExpression(element, report: true);
            }
            else
            {
                Report(XamlDiagnostics.NoConstructor, element, $"No public constructor of '{type.Name}' can be filled from this element: give it a constructor that takes only services, or the attributes its constructor parameters name.");
            }
            return null;
        }

        // A control that only takes its children in the constructor: they are built first, as WPF builds a child before it adds it.
        var consumedChildren = new HashSet<XElement>();
        if (plan.ChildrenItemType is { } itemType)
        {
            var items = new List<string>();
            foreach (var child in ContentElements(element))
            {
                consumedChildren.Add(child);
                var childVariable = EmitElement(child);
                if (childVariable is null)
                {
                    return null;
                }
                items.Add(childVariable);
            }
            plan.Arguments[plan.ChildrenIndex] = $"new {Name(itemType)}[] {{ {string.Join(", ", items)} }}";
        }

        var variable = NewVariable();
        SetLine(element);
        AddBody($"{Name(type)} {variable} = new {Name(type)}({string.Join(", ", plan.Arguments)});");
        ApplyAttributes(element, type, variable, plan.ConsumedAttributes, isPageRoot);

        if (NameAttribute(element) is { } named)
        {
            RegisterName(element, named, type, variable);
        }
        else if (element.Attribute(XName.Get("FieldModifier", XamlNamespace)) is { } modifier)
        {
            Report(XamlDiagnostics.Directive, modifier, "x:FieldModifier needs x:Name on the same element.");
        }

        EmitChildren(element, type, variable, pageRoot: false, consumedChildren);
        return variable;
    }

    /// <summary>
    /// The type an element names, checked to be a control. A root may name an abstract type (the page's base class); any other element must
    /// name a concrete control.
    /// </summary>
    private INamedTypeSymbol? ResolveElementType(XElement element, bool allowAbstract, bool report)
    {
        var typeName = element.Name.LocalName;
        if (!_types.IsKnownNamespace(element.Name.NamespaceName))
        {
            if (report)
            {
                Report(XamlDiagnostics.UnknownElement, element, element.Name.NamespaceName == XamlNamespace
                    ? $"'x:{typeName}' is not an element iConsole markup supports."
                    : $"Unknown element '{typeName}': the XML namespace '{element.Name.NamespaceName}' maps to no CLR namespace. Use xmlns:p=\"clr-namespace:My.Namespace\".");
            }
            return null;
        }

        var typeArgumentsAttribute = element.Attribute(XName.Get("TypeArguments", XamlNamespace));
        IReadOnlyList<ITypeSymbol>? typeArguments = null;
        if (typeArgumentsAttribute is not null)
        {
            var arguments = new List<ITypeSymbol>();
            foreach (var part in typeArgumentsAttribute.Value.Split(','))
            {
                var argument = _types.ResolveTypeName(part, element);
                if (argument is null)
                {
                    if (report)
                    {
                        Report(XamlDiagnostics.UnknownElement, typeArgumentsAttribute, $"The type argument '{part.Trim()}' is not a type in this project or its references.");
                    }
                    return null;
                }
                arguments.Add(argument);
            }
            typeArguments = arguments;
        }

        var type = _types.Resolve(element.Name, typeArguments);
        if (type is null)
        {
            if (report)
            {
                Report(XamlDiagnostics.UnknownElement, element, typeArguments is null && _types.IsGenericDefinition(element.Name)
                    ? $"'{typeName}' is generic: name its type argument with x:TypeArguments, such as x:TypeArguments=\"x:String\"."
                    : $"Unknown element '{typeName}'.");
            }
            return null;
        }
        if (type.TypeKind != TypeKind.Class || !IsOrInherits(type, ControlFq) || (type.IsAbstract && !allowAbstract))
        {
            if (report)
            {
                Report(XamlDiagnostics.UnknownElement, element, type.IsAbstract
                    ? $"'{typeName}' is abstract; only the root of a page can name it, as the page's base class."
                    : $"'{typeName}' is not a control.");
            }
            return null;
        }
        return type;
    }

    // ---------------------------------------------------------------- Constructors

    /// <summary>
    /// True when the element is built the WPF way: a public constructor that takes only services (the theme, the service provider, other
    /// registered services), then a property per attribute. The fallback is used only when an attribute or the children can go nowhere but
    /// into a constructor parameter.
    /// </summary>
    private bool UsesPropertyPath(XElement element, INamedTypeSymbol type, out ConstructorPlan? plan)
    {
        plan = null;
        var constructor = PublicConstructors(type)
            .Where(c => c.Parameters.All(p => IsInjectable(p.Type) || p.HasExplicitDefaultValue))
            .OrderByDescending(c => c.Parameters.Count(p => !p.HasExplicitDefaultValue))
            .FirstOrDefault();
        if (constructor is null)
        {
            return false;
        }

        foreach (var attribute in PlainAttributes(element))
        {
            var name = attribute.Name.LocalName;
            if (name is "Size" or "Key" or "Name" || name.IndexOf('.') >= 0 || (element.Parent is null && name is "Class" or "DataType"))
            {
                continue;
            }
            if (name == "Command")
            {
                if (FindSettable(type, "Command") is null && AnyConstructorTakes(type, p => IsCommandType(p.Type)))
                {
                    return false;
                }
                continue;
            }
            if (FindSettable(type, name) is null
                && AnyConstructorTakes(type, p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)
                    || (p.Type.SpecialType == SpecialType.System_String && name is "Title" or "Text")))
            {
                return false;
            }
        }

        if (ContentElements(element).Any() && !IsLayoutPanel(type) && ContentPropertyOf(type) is null
            && AnyConstructorTakes(type, p => ControlSequenceItem(p.Type) is not null))
        {
            return false;
        }

        plan = new ConstructorPlan(constructor);
        foreach (var parameter in constructor.Parameters.Where(p => !p.HasExplicitDefaultValue))
        {
            plan.Arguments.Add($"@{parameter.Name}: {ServiceArgument(parameter)}");
        }
        return true;
    }

    /// <summary>
    /// The fallback: the widest public constructor the markup can fill. A string parameter takes the Title or Text attribute; a value
    /// parameter (a flag, a number, an enum) the attribute of its name (<c>isCursorEnabled</c> is <c>IsCursorEnabled="False"</c>); a
    /// command parameter the Command attribute; a sequence of controls the child elements; anything else is a service.
    /// </summary>
    private ConstructorPlan? FallbackConstructor(XElement element, INamedTypeSymbol type)
    {
        foreach (var candidate in PublicConstructors(type).OrderByDescending(c => c.Parameters.Length))
        {
            var plan = new ConstructorPlan(candidate);
            var filled = true;
            foreach (var parameter in candidate.Parameters)
            {
                var argument = FallbackArgument(element, parameter, plan);
                if (argument is null)
                {
                    filled = false;
                    break;
                }
                plan.Arguments.Add(argument);
            }
            if (filled)
            {
                return plan;
            }
        }
        return null;
    }

    private string? FallbackArgument(XElement element, IParameterSymbol parameter, ConstructorPlan plan)
    {
        var type = parameter.Type;
        if (type.IsValueType || type.TypeKind == TypeKind.Enum)
        {
            var attributeName = char.ToUpperInvariant(parameter.Name[0]) + parameter.Name.Substring(1);
            var attribute = element.Attribute(attributeName);
            if (attribute is null)
            {
                return null;
            }
            var value = XamlValueText.Emit(_compilation, type, attribute.Value, out var error);
            if (value is null)
            {
                Report(XamlDiagnostics.InvalidValue, attribute, $"'{attribute.Value}' is not a valid {type.Name} for '{attributeName}': {error}.");
                return null;
            }
            plan.ConsumedAttributes.Add(attribute);
            return value;
        }
        if (type.SpecialType == SpecialType.System_String)
        {
            // A label or a button takes its text as a constructor argument, so the text is there before any property is set. The attribute is
            // set again as a property when the control has one (as before), and is the constructor's alone when it has not.
            var caption = PlainValue(element, "Title") is not null ? element.Attribute("Title") : PlainValue(element, "Text") is not null ? element.Attribute("Text") : null;
            if (caption is not null && FindSettable(parameter.ContainingType, caption.Name.LocalName) is null)
            {
                plan.ConsumedAttributes.Add(caption);
            }
            return XamlValueText.Quote(caption?.Value ?? string.Empty);
        }
        if (ControlSequenceItem(type) is { } itemType)
        {
            plan.ChildrenItemType = itemType;
            plan.ChildrenIndex = plan.Arguments.Count;
            return string.Empty; // replaced once the children are built
        }
        if (IsCommandType(type))
        {
            // An optional command with no Command attribute is passed as null, the way WPF leaves an optional property unset.
            if (type.NullableAnnotation == NullableAnnotation.Annotated && element.Attribute("Command") is null)
            {
                return "null";
            }
            var command = CommandExpression(element, report: false);
            if (command is not null)
            {
                plan.ConsumedAttributes.Add(element.Attribute("Command")!);
                if (element.Attribute("Key") is { } key)
                {
                    plan.ConsumedAttributes.Add(key);
                }
            }
            return command;
        }
        return ServiceArgument(parameter);
    }

    /// <summary>A service argument: the theme, the service provider itself, or a service the provider resolves.</summary>
    private static string ServiceArgument(IParameterSymbol parameter)
    {
        var fq = Name(parameter.Type);
        return fq switch
        {
            ThemeFq => "theme",
            ServiceProviderFq => "services",
            _ when parameter.NullableAnnotation == NullableAnnotation.Annotated => $"{ServicesFq}.GetService<{fq}>(services)",
            _ => $"{ServicesFq}.GetRequiredService<{fq}>(services)",
        };
    }

    private static bool IsInjectable(ITypeSymbol type) =>
        !type.IsValueType
        && type.TypeKind is TypeKind.Interface or TypeKind.Class
        && type.SpecialType != SpecialType.System_String
        && type.SpecialType != SpecialType.System_Object
        && !IsCommandType(type)
        && ControlSequenceItem(type) is null;

    private static IEnumerable<IMethodSymbol> PublicConstructors(INamedTypeSymbol type) =>
        type.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public);

    private static bool AnyConstructorTakes(INamedTypeSymbol type, Func<IParameterSymbol, bool> predicate) =>
        PublicConstructors(type).Any(c => c.Parameters.Any(predicate));

    /// <summary>The item type of a constructor parameter that is a sequence of controls (an <c>IEnumerable&lt;MenuItem&gt;</c> or an array), or null.</summary>
    private static ITypeSymbol? ControlSequenceItem(ITypeSymbol type)
    {
        ITypeSymbol? itemType = type switch
        {
            IArrayTypeSymbol array => array.ElementType,
            INamedTypeSymbol { IsGenericType: true, Name: "IEnumerable" } generic => generic.TypeArguments[0],
            _ => null,
        };
        return itemType is not null && IsOrInherits(itemType, ControlFq) ? itemType : null;
    }

    // ---------------------------------------------------------------- Attributes

    /// <summary>The attributes with no namespace: the properties. xmlns, x: directives and other namespaces (xsi:, d:) are not among them.</summary>
    private static IEnumerable<XAttribute> PlainAttributes(XElement element) =>
        element.Attributes().Where(a => !a.IsNamespaceDeclaration && a.Name.NamespaceName.Length == 0);

    private static XAttribute? NameAttribute(XElement element) =>
        element.Attribute(XName.Get("Name", XamlNamespace)) ?? element.Attribute("Name");

    private void ApplyAttributes(XElement element, INamedTypeSymbol type, string variable, HashSet<XAttribute> consumed, bool isPageRoot)
    {
        foreach (var attribute in element.Attributes().Where(a => !a.IsNamespaceDeclaration))
        {
            if (consumed.Contains(attribute))
            {
                continue;
            }
            var ns = attribute.Name.NamespaceName;
            var name = attribute.Name.LocalName;
            if (ns == XamlNamespace)
            {
                ApplyDirective(element, type, variable, attribute, isPageRoot);
                continue;
            }
            // A prefixed Owner.Name is an attached property of a type in that namespace (local:Dock.Side, as WPF writes them).
            if (ns.Length > 0 && name.IndexOf('.') > 0 && IsTypeNamespace(attribute.Name.Namespace))
            {
                SetAttached(element, attribute, type, variable, name, attribute.Name.Namespace);
                continue;
            }
            // Attributes of other namespaces are for the editor (xsi:schemaLocation) or a designer (d:, mc:), not the control.
            if (ns.Length > 0)
            {
                continue;
            }
            if (isPageRoot && name is "Class" or "DataType")
            {
                continue;
            }
            // The layout of a child is read by its panel: Size="Fill 1", or StackPanel.Size="Fill 1", the attached-property form.
            if (name == "Size" || IsAttachedSize(element, name))
            {
                continue;
            }
            if (name.IndexOf('.') >= 0)
            {
                SetAttached(element, attribute, type, variable, name);
                continue;
            }
            if (FindProperty(type, name) is null && FindEvent(type, name) is { } @event)
            {
                WireEvent(element, attribute, variable, @event);
                continue;
            }
            if (name == "Key" && FindSettable(type, "Key") is null)
            {
                if (element.Attribute("Command") is null)
                {
                    Report(XamlDiagnostics.UnknownProperty, attribute, "Key gives the key of the element's Command, so it needs a Command attribute as well.");
                }
                continue;
            }
            if (name == "Command" && FindSettable(type, "Command") is { } commandProperty && IsCommandType(commandProperty.Type))
            {
                var command = CommandExpression(element, report: true);
                if (command is not null)
                {
                    SetLine(attribute);
                    AddBody($"{variable}.Command = {command};");
                }
                continue;
            }
            SetProperty(element, attribute, type, variable, name, attribute.Value);
        }
    }

    private void ApplyDirective(XElement element, INamedTypeSymbol type, string variable, XAttribute attribute, bool isPageRoot)
    {
        switch (attribute.Name.LocalName)
        {
            case "Name":
                if (isPageRoot && variable == "this")
                {
                    Report(XamlDiagnostics.Directive, attribute, "x:Name on the page's own element is not supported: the page is 'this'.");
                    return;
                }
                // As in WPF, x:Name also sets the control's own Name, when it has one.
                if (FindSettable(type, "Name") is { Type.SpecialType: SpecialType.System_String })
                {
                    SetLine(attribute);
                    AddBody($"{variable}.Name = {XamlValueText.Quote(attribute.Value)};");
                }
                return;
            case "FieldModifier":
            case "TypeArguments":
            case "Uid":
                return; // read where the name and the type are
            case "Class":
            case "ClassModifier":
            case "DataType":
                if (!isPageRoot)
                {
                    Report(XamlDiagnostics.Directive, attribute, $"x:{attribute.Name.LocalName} belongs on the root element of the page.");
                }
                return;
            case "Key":
                Report(XamlDiagnostics.Directive, attribute, "x:Key names a resource, and iConsole markup has no resource dictionaries.");
                return;
            default:
                Report(XamlDiagnostics.Directive, attribute, $"x:{attribute.Name.LocalName} is not a directive iConsole markup supports; the supported ones are x:Class, x:ClassModifier, x:DataType, x:Name, x:FieldModifier, x:TypeArguments and x:Uid.");
                return;
        }
    }

    /// <summary>A namespace that names types (<c>clr-namespace:</c> or the presentation namespace), not a designer's or the editor's.</summary>
    private static bool IsTypeNamespace(XNamespace ns) =>
        ns.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal) || ns.NamespaceName == XamlTypes.PresentationNamespace;

    /// <summary>True for <c>StackPanel.Size</c>, the attached form of <c>Size</c>: the owner is a layout panel.</summary>
    private bool IsAttachedSize(XElement element, string name)
    {
        if (!name.EndsWith(".Size", StringComparison.Ordinal))
        {
            return false;
        }
        var owner = name.Substring(0, name.Length - ".Size".Length);
        var ownerType = _types.ResolveTypeName(owner, element) as INamedTypeSymbol ?? _types.Resolve(element.Name.Namespace + owner, null);
        return ownerType is not null && IsLayoutPanel(ownerType);
    }

    /// <summary>
    /// <c>Owner.Name="value"</c>: an attached property, set through the owner's static <c>SetName(target, value)</c> as WPF's are. The value
    /// is a literal, a binding or another markup extension, as for any property.
    /// </summary>
    private void SetAttached(XElement element, XAttribute attribute, INamedTypeSymbol type, string variable, string name, XNamespace? ownerNamespace = null)
    {
        var dot = name.LastIndexOf('.');
        var ownerName = name.Substring(0, dot);
        var propertyName = name.Substring(dot + 1);
        var owner = ownerNamespace is not null
            ? _types.Resolve(ownerNamespace + ownerName, null)
            : _types.ResolveTypeName(ownerName, element) as INamedTypeSymbol ?? _types.Resolve(element.Name.Namespace + ownerName, null);
        if (owner is null)
        {
            Report(XamlDiagnostics.UnknownProperty, attribute, $"'{ownerName}' of the attached property '{name}' is not a type in this project or its references.");
            return;
        }
        var setter = FindStaticMethod(owner, "Set" + propertyName, 2);
        if (setter is null)
        {
            Report(XamlDiagnostics.UnknownProperty, attribute, $"'{name}' is not an attached property: '{owner.Name}' has no public static Set{propertyName}(target, value), which an attached property needs.");
            return;
        }
        if (!IsAssignable(type, setter.Parameters[0].Type))
        {
            Report(XamlDiagnostics.UnknownProperty, attribute, $"'{name}' attaches to a {setter.Parameters[0].Type.Name}, and '{type.Name}' is not one.");
            return;
        }
        var valueType = setter.Parameters[1].Type;
        var ownerFq = Name(owner);
        var hasGetter = FindStaticMethod(owner, "Get" + propertyName, 1) is not null;
        var field = FindStaticField(owner, propertyName + "Property", DependencyPropertyFq);
        var attached = new AttachedTarget(ownerFq, propertyName, valueType, hasGetter, field is null ? null : $"{Name(field.ContainingType)}.{field.Name}");

        if (!XamlMarkupExtension.TryParse(attribute.Value, out var extension, out var parseError))
        {
            if (parseError.Length > 0)
            {
                Report(XamlDiagnostics.InvalidValue, attribute, $"'{attribute.Value}' is not a valid markup extension: {parseError}.");
                return;
            }
            var text = XamlMarkupExtension.IsEscaped(attribute.Value.TrimStart()) ? attribute.Value.TrimStart().Substring(2) : attribute.Value;
            if (Literal(attribute, valueType, text, name) is { } literal)
            {
                SetLine(attribute);
                AddBody($"{ownerFq}.Set{propertyName}({variable}, {literal});");
            }
            return;
        }
        if (extension!.Kind == "Binding")
        {
            _pending.Add(new PendingBinding(variable, type, name, extension, element, attribute) { Attached = attached });
            return;
        }
        if (ExtensionValue(element, attribute, extension, valueType, name) is { } value)
        {
            SetLine(attribute);
            AddBody($"{ownerFq}.Set{propertyName}({variable}, {value});");
        }
    }

    /// <summary>
    /// An event in markup, as WPF has them, three ways: <c>Click="OnClick"</c> subscribes a method of the page;
    /// <c>ValueChanged="{Command Save}"</c> runs a command of the page and <c>ValueChanged="{Binding SaveCommand}"</c> one of the model,
    /// with the event's arguments as the command's parameter. A command that cannot run is skipped, as a key would be.
    /// </summary>
    private void WireEvent(XElement element, XAttribute attribute, string variable, IEventSymbol @event)
    {
        var invoke = (@event.Type as INamedTypeSymbol)?.DelegateInvokeMethod;
        if (invoke is null)
        {
            Report(XamlDiagnostics.InvalidValue, attribute, $"'{@event.Name}' is not an event markup can subscribe to.");
            return;
        }
        var value = attribute.Value.Trim();
        if (!XamlMarkupExtension.TryParse(value, out var extension, out var parseError))
        {
            if (parseError.Length > 0)
            {
                Report(XamlDiagnostics.InvalidValue, attribute, $"'{value}' is not a valid markup extension: {parseError}.");
                return;
            }
            if (!SyntaxFacts.IsValidIdentifier(value))
            {
                Report(XamlDiagnostics.EventHandler, attribute, $"'{value}' is not a method name; an event takes a method of the page, {{Command Name}} or {{Binding Name}}.");
                return;
            }
            if (!HasMethod(_page, value))
            {
                Report(XamlDiagnostics.EventHandler, attribute, $"'{_page.Name}' has no method '{value}' to handle {@event.Name}.");
                return;
            }
            SetLine(attribute);
            AddBody($"{variable}.{@event.Name} += this.{value};");
            return;
        }

        string command;
        if (extension!.Kind == "Command")
        {
            if (!IsCommandMember(FindMember(_page, extension.Argument)))
            {
                Report(XamlDiagnostics.CommandMissing, attribute, $"'{_page.Name}' has no command named '{extension.Argument}'.");
                return;
            }
            command = $"this.{extension.Argument}";
        }
        else if (extension.Kind == "Binding")
        {
            var path = extension.Argument.Trim();
            if (_model is null)
            {
                Report(XamlDiagnostics.BindingSource, attribute, $"{@event.Name} is bound to '{path}', but the root has no x:DataType.");
                return;
            }
            if (!IsCommandMember(FindMember(_model, path)))
            {
                Report(XamlDiagnostics.CommandMissing, attribute, $"'{_model.Name}' has no command named '{path}' for {@event.Name}.");
                return;
            }
            command = $"model.{path}";
        }
        else
        {
            Report(XamlDiagnostics.InvalidValue, attribute, $"An event takes a method of the page, {{Command Name}} or {{Binding Name}}; '{value}' is none of them.");
            return;
        }
        if (!invoke.ReturnsVoid)
        {
            Report(XamlDiagnostics.InvalidValue, attribute, $"'{@event.Name}' expects a result from its handler, so a command cannot handle it; use a method of the page.");
            return;
        }
        // The lambda takes the delegate's parameters, whatever they are; the last one (the event's arguments) is the command's parameter.
        var parameters = invoke.Parameters.Select((_, index) => "e" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        var argument = parameters.Count == 0 ? "null" : parameters[parameters.Count - 1];
        SetLine(attribute);
        AddBody($"{variable}.{@event.Name} += ({string.Join(", ", parameters)}) => {BindingHelperFq}.RunCommand({command}, {argument});");
    }

    /// <summary>Sets one property from an attribute: a literal, a binding, or one of the other markup extensions.</summary>
    private void SetProperty(XElement element, XAttribute attribute, INamedTypeSymbol type, string variable, string name, string value)
    {
        var property = FindProperty(type, name);
        if (property is null || !IsSettable(property))
        {
            Report(XamlDiagnostics.UnknownProperty, attribute, property is null
                ? $"'{type.Name}' has no property '{name}'."
                : $"'{type.Name}.{name}' has no public setter.");
            return;
        }

        if (!XamlMarkupExtension.TryParse(value, out var extension, out var parseError))
        {
            if (parseError.Length > 0)
            {
                Report(XamlDiagnostics.InvalidValue, attribute, $"'{value}' is not a valid markup extension: {parseError}. Write {{}} first for a text that starts with a brace.");
                return;
            }
            var literalText = XamlMarkupExtension.IsEscaped(value.TrimStart()) ? value.TrimStart().Substring(2) : value;
            var literal = Literal(attribute, property.Type, literalText, name);
            if (literal is not null)
            {
                SetLine(attribute);
                AddBody($"{variable}.{property.Name} = {literal};");
            }
            return;
        }

        if (extension!.Kind == "Binding")
        {
            _pending.Add(new PendingBinding(variable, type, name, extension, element, attribute));
            return;
        }
        if (extension.Kind == "Command")
        {
            // Any command property takes a command of the page, as a WPF ICommand property does: a list's ItemCommand, a menu's.
            if (!IsCommandType(property.Type))
            {
                Report(XamlDiagnostics.InvalidValue, attribute, $"{{Command}} sets a command, and '{type.Name}.{name}' is a {property.Type.Name}.");
            }
            else if (IsCommandMember(FindMember(_page, extension.Argument)))
            {
                SetLine(attribute);
                AddBody($"{variable}.{property.Name} = this.{extension.Argument};");
            }
            else
            {
                Report(XamlDiagnostics.CommandMissing, attribute, $"'{_page.Name}' has no command named '{extension.Argument}'.");
            }
            return;
        }

        var expression = ExtensionValue(element, attribute, extension, property.Type, name);
        if (expression is not null)
        {
            SetLine(attribute);
            AddBody($"{variable}.{property.Name} = {expression};");
        }
    }

    /// <summary>The value of <c>{x:Static}</c>, <c>{x:Null}</c> or <c>{x:Type}</c> for a property of <paramref name="target"/>; null after a report.</summary>
    private string? ExtensionValue(XElement scope, IXmlLineInfo at, XamlMarkupExtension extension, ITypeSymbol target, string propertyName)
    {
        switch (XamlKind(extension, scope))
        {
            case "Null":
                if (target.IsValueType && target.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
                {
                    Report(XamlDiagnostics.InvalidValue, at, $"'{propertyName}' is a {target.Name}, which cannot be null.");
                    return null;
                }
                return "null";
            case "Static":
                var member = StaticMember(scope, at, extension);
                if (member is null)
                {
                    return null;
                }
                if (!IsAssignable(member.Value.Type, target))
                {
                    Report(XamlDiagnostics.InvalidValue, at, $"'{extension.Argument}' is a {member.Value.Type.Name}, which cannot be assigned to '{propertyName}' of type {target.Name}.");
                    return null;
                }
                return member.Value.Expression;
            case "Type":
                var type = _types.ResolveTypeName(extension.Option("TypeName") ?? extension.Argument, scope);
                if (type is null)
                {
                    Report(XamlDiagnostics.StaticMember, at, $"'{extension.Argument}' is not a type in this project or its references.");
                    return null;
                }
                if (Name(target) != "global::System.Type")
                {
                    Report(XamlDiagnostics.InvalidValue, at, $"{{x:Type}} gives a System.Type, and '{propertyName}' is a {target.Name}.");
                    return null;
                }
                return $"typeof({Name(type)})";
        }

        var kind = extension.Kind;
        Report(XamlDiagnostics.InvalidValue, at, kind is "StaticResource" or "DynamicResource"
            ? $"{{{kind}}} needs a resource dictionary, and iConsole markup has none; use {{x:Static}} to share a value."
            : $"'{{{kind}}}' is not a markup extension iConsole markup supports; use Binding, Command, x:Static, x:Null or x:Type.");
        return null;
    }

    /// <summary>The local name of an extension of the XAML namespace (<c>Static</c> for <c>x:Static</c>), or null for any other extension.</summary>
    private static string? XamlKind(XamlMarkupExtension extension, XElement scope)
    {
        if (extension.Prefix.Length == 0)
        {
            return null;
        }
        return scope.GetNamespaceOfPrefix(extension.Prefix)?.NamespaceName == XamlNamespace ? extension.LocalKind : null;
    }

    /// <summary>
    /// The member <c>{x:Static p:Type.Member}</c> names: a public static field, property or constant, or an enum member. The type is a
    /// prefixed name, a full CLR name or a type of the default namespaces.
    /// </summary>
    private (string Expression, ITypeSymbol Type)? StaticMember(XElement scope, IXmlLineInfo at, XamlMarkupExtension extension)
    {
        var reference = extension.Option("Member") ?? extension.Argument;
        var dot = reference.LastIndexOf('.');
        if (dot <= 0 || dot == reference.Length - 1)
        {
            Report(XamlDiagnostics.StaticMember, at, $"'{reference}' is not a static member reference; write {{x:Static p:Type.Member}}.");
            return null;
        }
        var typeName = reference.Substring(0, dot);
        var memberName = reference.Substring(dot + 1);
        if (_types.ResolveTypeName(typeName, scope) is not INamedTypeSymbol type)
        {
            Report(XamlDiagnostics.StaticMember, at, $"'{typeName}' is not a type in this project or its references.");
            return null;
        }
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(memberName))
            {
                if (member.DeclaredAccessibility != Accessibility.Public || !member.IsStatic)
                {
                    continue;
                }
                switch (member)
                {
                    case IFieldSymbol field:
                        return ($"{Name(type)}.{field.Name}", field.Type);
                    case IPropertySymbol { GetMethod: not null } property:
                        return ($"{Name(type)}.{property.Name}", property.Type);
                }
            }
        }
        Report(XamlDiagnostics.StaticMember, at, $"'{type.Name}' has no public static field, property or constant named '{memberName}'.");
        return null;
    }

    /// <summary>A literal attribute value as C#, or null after a report.</summary>
    private string? Literal(IXmlLineInfo at, ITypeSymbol type, string text, string propertyName)
    {
        var value = XamlValueText.Emit(_compilation, type, text, out var error);
        if (value is null)
        {
            Report(XamlDiagnostics.InvalidValue, at, $"'{text}' is not a valid {type.Name} for '{propertyName}': {error}.");
        }
        return value;
    }

    /// <summary>
    /// The command of a <c>Command</c> attribute, as a C# expression. <c>Command="{Binding GreetCommand}"</c> is a command the view model
    /// exposes; <c>Command="{Command Greet}"</c> is a command of the page; <c>{x:Static}</c> a shared one. A <c>Key</c> on the element
    /// wraps it with that key.
    /// </summary>
    private string? CommandExpression(XElement element, bool report)
    {
        var attribute = element.Attribute("Command");
        if (attribute is null)
        {
            if (report)
            {
                Report(XamlDiagnostics.CommandMissing, element, $"A {element.Name.LocalName} needs a Command, such as Command=\"{{Binding GreetCommand}}\".");
            }
            return null;
        }

        var extension = XamlMarkupExtension.Parse(attribute.Value);
        string expression;
        if (extension is { Kind: "Binding" })
        {
            if (_model is null)
            {
                if (report)
                {
                    Report(XamlDiagnostics.BindingSource, attribute, "A command binding needs x:DataType on the root.");
                }
                return null;
            }
            if (!IsCommandMember(FindMember(_model, extension.Argument)))
            {
                if (report)
                {
                    Report(XamlDiagnostics.CommandMissing, attribute, $"'{_model.Name}' has no command property named '{extension.Argument}'.");
                }
                return null;
            }
            expression = $"model.{extension.Argument}";
        }
        else if (extension is { Kind: "Command" })
        {
            if (!IsCommandMember(FindMember(_page, extension.Argument)))
            {
                if (report)
                {
                    Report(XamlDiagnostics.CommandMissing, attribute, $"'{_page.Name}' has no command named '{extension.Argument}'.");
                }
                return null;
            }
            expression = $"this.{extension.Argument}";
        }
        else if (extension is not null && XamlKind(extension, element) is "Static" or "Null")
        {
            if (!report)
            {
                return null;
            }
            var commandType = _compilation.GetTypeByMetadataName("iConsole.Commands.ICommand");
            var value = commandType is null ? null : ExtensionValue(element, attribute, extension, commandType, "Command");
            if (value is null)
            {
                return null;
            }
            expression = value;
            if (value == "null")
            {
                return value;
            }
        }
        else
        {
            if (report)
            {
                Report(XamlDiagnostics.InvalidValue, attribute, $"'{attribute.Value}' is not a command: use {{Binding Name}}, {{Command Name}} or {{x:Static p:Type.Member}}.");
            }
            return null;
        }

        if (element.Attribute("Key") is not { } key)
        {
            return expression;
        }
        var keyExpression = XamlValueText.EmitKey(_compilation, key.Value, out var error);
        if (keyExpression is null)
        {
            if (report)
            {
                Report(XamlDiagnostics.InvalidValue, key, $"'{key.Value}' is not a valid Key: {error}.");
            }
            return null;
        }
        return $"new global::iConsole.Xaml.KeyedCommand({expression}, {keyExpression})";
    }

    // ---------------------------------------------------------------- Children

    /// <summary>The child elements that are content: not property elements (<c>&lt;MenuItem.Items&gt;</c>) and not of an ignorable namespace.</summary>
    private IEnumerable<XElement> ContentElements(XElement element) =>
        element.Elements().Where(child => !IsIgnorable(child) && child.Name.LocalName.IndexOf('.') < 0);

    /// <summary>
    /// The children of an element: property elements set their property; the content goes to a layout panel's <c>Add</c> (with the child's
    /// Size), to the type's <c>[ContentProperty]</c>, or, on the page's own root, becomes the markup root. Returns that root's variable for
    /// the page root, else null.
    /// </summary>
    private string? EmitChildren(XElement element, INamedTypeSymbol type, string variable, bool pageRoot, HashSet<XElement>? consumed = null)
    {
        foreach (var propertyElement in element.Elements().Where(child => !IsIgnorable(child) && child.Name.LocalName.IndexOf('.') >= 0))
        {
            EmitPropertyElement(propertyElement, type, variable);
        }

        var content = ContentElements(element).Where(child => consumed is null || !consumed.Contains(child)).ToList();
        var text = ContentText(element);
        if (pageRoot && variable == "this")
        {
            if (text.Length > 0 || content.Count != 1)
            {
                Report(XamlDiagnostics.NoChildren, element, $"The page's own element takes one child element, the root control of its content; it has {content.Count}{(text.Length > 0 ? " and text" : string.Empty)}.");
                return null;
            }
            return EmitElement(content[0]);
        }
        if (content.Count == 0 && text.Length == 0)
        {
            return null;
        }

        if (IsLayoutPanel(type))
        {
            if (text.Length > 0)
            {
                Report(XamlDiagnostics.NoChildren, element, $"'{type.Name}' takes child elements, not text.");
            }
            foreach (var child in content)
            {
                var childVariable = EmitElement(child);
                if (childVariable is not null)
                {
                    SetLine(child);
                    AddBody($"{variable}.Add({childVariable}, {RuleExpression(child)});");
                }
            }
            return null;
        }

        var contentProperty = ContentPropertyOf(type);
        if (contentProperty is null)
        {
            Report(XamlDiagnostics.NoChildren, element, text.Length > 0 && content.Count == 0
                ? $"'{type.Name}' takes no text content: it has no [ContentProperty]."
                : $"'{type.Name}' takes no child elements: it has no [ContentProperty] and is not a layout panel.");
            return null;
        }
        AssignContent(element, type, variable, contentProperty, content, text);
        return null;
    }

    /// <summary><c>&lt;MenuItem.Items&gt;...&lt;/MenuItem.Items&gt;</c>: the property element form, which sets or fills the named property.</summary>
    private void EmitPropertyElement(XElement propertyElement, INamedTypeSymbol type, string variable)
    {
        var name = propertyElement.Name.LocalName;
        var dot = name.LastIndexOf('.');
        var ownerName = name.Substring(0, dot);
        var propertyName = name.Substring(dot + 1);
        var owner = _types.Resolve(propertyElement.Name.Namespace + ownerName, null);
        if (owner is null || !IsOrInherits(type, Name(owner)))
        {
            Report(XamlDiagnostics.UnknownProperty, propertyElement, $"'{name}' is not a property element of '{type.Name}': name the element's own type, such as <{type.Name}.{propertyName}>.");
            return;
        }
        if (propertyElement.Attributes().Any(a => !a.IsNamespaceDeclaration))
        {
            Report(XamlDiagnostics.UnknownProperty, propertyElement, $"A property element takes no attributes.");
            return;
        }
        var property = FindProperty(type, propertyName);
        if (property is null)
        {
            Report(XamlDiagnostics.UnknownProperty, propertyElement, $"'{type.Name}' has no property '{propertyName}'.");
            return;
        }
        AssignContent(propertyElement, type, variable, property, ContentElements(propertyElement).ToList(), ContentText(propertyElement));
    }

    /// <summary>
    /// Gives children to a property: a collection with a public <c>Add</c> takes every child element in order; a settable property takes its
    /// one child element, or the text, converted as an attribute value is.
    /// </summary>
    private void AssignContent(XElement element, INamedTypeSymbol type, string variable, IPropertySymbol property, List<XElement> content, string text)
    {
        var add = AddMethod(property.Type);
        if (add is not null && property.Type.SpecialType != SpecialType.System_String)
        {
            if (text.Length > 0)
            {
                Report(XamlDiagnostics.NoChildren, element, $"'{type.Name}.{property.Name}' takes child elements, not text.");
            }
            var itemType = add.Parameters[0].Type;
            foreach (var child in content)
            {
                var childVariable = EmitElement(child);
                if (childVariable is null)
                {
                    continue;
                }
                if (ResolveElementType(child, allowAbstract: false, report: false) is { } childType && !IsAssignable(childType, itemType))
                {
                    Report(XamlDiagnostics.NoChildren, child, $"'{child.Name.LocalName}' cannot be added to '{type.Name}.{property.Name}', which takes {itemType.Name} items.");
                    continue;
                }
                SetLine(child);
                AddBody($"{variable}.{property.Name}.Add({childVariable});");
            }
            return;
        }

        if (!IsSettable(property))
        {
            Report(XamlDiagnostics.NoChildren, element, $"'{type.Name}.{property.Name}' has no public setter and no Add method, so it takes no content.");
            return;
        }
        if (content.Count == 0)
        {
            var literal = Literal(element, property.Type, text, property.Name);
            if (literal is not null)
            {
                SetLine(element);
                AddBody($"{variable}.{property.Name} = {literal};");
            }
            return;
        }
        if (content.Count > 1 || text.Length > 0)
        {
            Report(XamlDiagnostics.NoChildren, element, $"'{type.Name}.{property.Name}' takes one child element.");
            return;
        }
        var single = EmitElement(content[0]);
        if (single is null)
        {
            return;
        }
        if (ResolveElementType(content[0], allowAbstract: false, report: false) is { } singleType && !IsAssignable(singleType, property.Type))
        {
            Report(XamlDiagnostics.NoChildren, content[0], $"'{content[0].Name.LocalName}' cannot be assigned to '{type.Name}.{property.Name}' of type {property.Type.Name}.");
            return;
        }
        SetLine(content[0]);
        AddBody($"{variable}.{property.Name} = {single};");
    }

    /// <summary>The text content of an element, with its white space collapsed as WPF does, unless <c>xml:space="preserve"</c> keeps it.</summary>
    private static string ContentText(XElement element)
    {
        var raw = string.Concat(element.Nodes().OfType<XText>().Select(t => t.Value));
        var preserve = element.AncestorsAndSelf().Select(e => (string?)e.Attribute(XNamespace.Xml + "space")).FirstOrDefault(v => v is not null) == "preserve";
        return preserve ? (raw.Trim().Length == 0 ? string.Empty : raw) : Regex.Replace(raw, @"\s+", " ").Trim();
    }

    /// <summary>A panel that lays its children out by a size rule: it has a public <c>Add(IControl, SizeRule? ...)</c>, as StackPanel does.</summary>
    private static bool IsLayoutPanel(INamedTypeSymbol type)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers("Add").OfType<IMethodSymbol>().Any(m =>
                m.DeclaredAccessibility == Accessibility.Public && !m.IsStatic && m.Parameters.Length >= 2
                && Name(m.Parameters[0].Type) == IControlFq
                && Name(UnwrapNullable(m.Parameters[1].Type)) == SizeRuleFq
                && m.Parameters.Skip(2).All(p => p.HasExplicitDefaultValue)))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The property a <c>[ContentProperty("Name")]</c> attribute on the type or a base names, or null.</summary>
    private static IPropertySymbol? ContentPropertyOf(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            var attribute = current.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == "ContentPropertyAttribute");
            if (attribute is { ConstructorArguments.Length: 1 } && attribute.ConstructorArguments[0].Value is string name)
            {
                return FindProperty(type, name);
            }
        }
        return null;
    }

    /// <summary>The public instance <c>Add</c> with one parameter of a collection type, or null.</summary>
    private static IMethodSymbol? AddMethod(ITypeSymbol collection)
    {
        var candidates = new[] { collection }.Concat(collection.AllInterfaces);
        foreach (var candidate in candidates)
        {
            for (ITypeSymbol? current = candidate; current is not null; current = current.BaseType)
            {
                var add = current.GetMembers("Add").OfType<IMethodSymbol>()
                    .FirstOrDefault(m => !m.IsStatic && m.Parameters.Length == 1 && (m.DeclaredAccessibility == Accessibility.Public || current.TypeKind == TypeKind.Interface));
                if (add is not null)
                {
                    return add;
                }
            }
        }
        return null;
    }

    private string RuleExpression(XElement child)
    {
        var size = child.Attribute("Size") ?? child.Attributes().FirstOrDefault(a => a.Name.NamespaceName.Length == 0 && IsAttachedSize(child, a.Name.LocalName));
        if (size is null)
        {
            return "null";
        }
        var rule = XamlValueText.EmitRule(size.Value, out var error);
        if (rule is null)
        {
            Report(XamlDiagnostics.InvalidValue, size, $"'{size.Value}' is not a valid Size: {error}.");
            return "null";
        }
        return rule;
    }

    // ---------------------------------------------------------------- Bindings

    /// <summary>The binding of one property, in the mode WPF would use: OneTime, OneWay, TwoWay or OneWayToSource.</summary>
    private void EmitBindings()
    {
        foreach (var binding in _pending)
        {
            EmitBinding(binding);
        }
    }

    private void EmitBinding(PendingBinding binding)
    {
        var at = binding.Attribute;
        var extension = binding.Extension;
        if (_model is null)
        {
            Report(XamlDiagnostics.BindingSource, at, $"'{binding.Property}' is bound, but the root has no x:DataType.");
            return;
        }
        foreach (var option in extension.Named)
        {
            if (!BindingOptions.Contains(option.Key, StringComparer.OrdinalIgnoreCase))
            {
                Report(XamlDiagnostics.InvalidValue, at, $"'{option.Key}' is not a {{Binding}} option iConsole markup supports; use {string.Join(", ", BindingOptions)}.");
                return;
            }
        }

        var attached = binding.Attached;
        var targetProperty = attached is null ? FindProperty(binding.Control, binding.Property)! : null;
        var targetType = attached?.ValueType ?? targetProperty!.Type;
        var targetLabel = attached is null ? targetProperty!.Name : binding.Property;
        var path = extension.Argument.Trim();
        if (path.IndexOf('.') >= 0 && path != ".")
        {
            Report(XamlDiagnostics.BindingSource, at, $"'{path}' is a nested path; a binding names one property of '{_model.Name}'.");
            return;
        }

        // {Binding} and {Binding .} are the data context itself.
        var isWhole = path.Length == 0 || path == ".";
        IPropertySymbol? source = null;
        if (!isWhole)
        {
            source = FindProperty(_model, path);
            if (source is null)
            {
                Report(XamlDiagnostics.BindingSource, at, $"'{_model.Name}' has no property '{path}'.");
                return;
            }
        }
        var sourceType = source?.Type ?? _model;
        var sourceExpression = source is null ? "model" : $"model.{source.Name}";

        var mode = ModeOf(binding, out var modeError);
        if (mode is null)
        {
            Report(XamlDiagnostics.InvalidValue, at, modeError);
            return;
        }

        var stringFormat = extension.Option("StringFormat");
        string? converter = null;
        if (extension.Option("Converter") is { } converterText)
        {
            converter = ConverterExpression(binding.Element, at, converterText);
            if (converter is null)
            {
                return;
            }
        }
        var parameter = "null";
        if (extension.Option("ConverterParameter") is { } parameterText)
        {
            if (XamlMarkupExtension.Parse(parameterText) is { } parameterExtension)
            {
                var objectType = _compilation.GetSpecialType(SpecialType.System_Object);
                var value = ExtensionValue(binding.Element, at, parameterExtension, objectType, "ConverterParameter");
                if (value is null)
                {
                    return;
                }
                parameter = value;
            }
            else
            {
                parameter = XamlValueText.Quote(parameterText);
            }
        }

        var explicitMode = extension.Mode is not null;
        var reads = mode != "OneWayToSource";
        var writes = mode is "TwoWay" or "OneWayToSource";
        if (stringFormat is not null && writes)
        {
            // A formatted text does not parse back: an explicit two-way mode is an error, the default one reads only.
            if (explicitMode)
            {
                Report(XamlDiagnostics.InvalidValue, at, $"StringFormat binds one way; Mode={mode} cannot write the formatted text back.");
                return;
            }
            writes = false;
        }
        if (isWhole && writes)
        {
            if (explicitMode)
            {
                Report(XamlDiagnostics.InvalidValue, at, $"Mode={mode} needs a property to write to; {{Binding}} without a path is the data context itself.");
                return;
            }
            writes = false;
        }

        var targetName = Name(targetType);
        string readExpression;
        if (stringFormat is not null)
        {
            if (targetType.SpecialType is not (SpecialType.System_String or SpecialType.System_Object))
            {
                Report(XamlDiagnostics.InvalidValue, at, $"StringFormat makes a text, and '{targetLabel}' is a {targetType.Name}.");
                return;
            }
            var value = converter is null ? sourceExpression : $"{BindingHelperFq}.Convert<object?>({converter}, {sourceExpression}, {parameter})";
            readExpression = $"{BindingHelperFq}.Format({XamlValueText.Quote(stringFormat)}, {value})";
        }
        else if (converter is not null)
        {
            readExpression = $"{BindingHelperFq}.Convert<{targetName}>({converter}, {sourceExpression}, {parameter})";
        }
        else
        {
            if (reads && !IsAssignable(sourceType, targetType))
            {
                Report(XamlDiagnostics.InvalidValue, at, $"'{source?.Name ?? _model.Name}' of type {sourceType.Name} cannot be bound to '{targetLabel}' of type {targetType.Name}.");
                return;
            }
            readExpression = sourceExpression;
        }

        // A property is assigned; an attached property is set through its owner.
        string Assign(string value) => attached is null
            ? $"{binding.Variable}.{targetProperty!.Name} = {value};"
            : $"{attached.Owner}.Set{attached.Name}({binding.Variable}, {value});";
        SetBindingLine(at);
        if (reads)
        {
            AddBinding(Assign(readExpression));
            if (attached is null && targetProperty!.Name is "IsVisible" or "IsEnabled")
            {
                _stateRefresh.Append("            ").AppendLine(Assign(readExpression));
            }
        }

        if (!isWhole && mode is "OneWay" or "TwoWay" && IsNotifying(_model))
        {
            AddBinding($"model.PropertyChanged += (sender, args) => {{ if (string.IsNullOrEmpty(args.PropertyName) || args.PropertyName == {XamlValueText.Quote(source!.Name)}) {Assign(readExpression)} }};");
        }

        if (!writes)
        {
            return;
        }

        var change = ChangeEventOf(binding);
        if (change is null)
        {
            Report(XamlDiagnostics.InvalidValue, at, $"Mode={mode} needs a change event on '{binding.Control.Name}.{binding.Property}', which this control does not have: an event named {binding.Property}Changed, or a dependency property.");
            return;
        }
        if (!IsSettable(source!))
        {
            // A mode that was not asked for reads only: a read-only source is no error, as WPF's default modes never are.
            if (explicitMode)
            {
                Report(XamlDiagnostics.InvalidValue, at, $"Mode={mode} needs '{_model.Name}.{source!.Name}' to have a public setter.");
            }
            return;
        }
        string writeExpression;
        if (converter is not null)
        {
            writeExpression = $"{BindingHelperFq}.ConvertBack<{Name(source!.Type)}>({converter}, {change.ReadFrom(binding.Variable)}, {parameter})";
        }
        else
        {
            if (!IsAssignable(targetType, source!.Type))
            {
                Report(XamlDiagnostics.InvalidValue, at, $"'{targetLabel}' cannot be written back to '{source.Name}' of type {source.Type.Name}.");
                return;
            }
            writeExpression = change.ReadFrom(binding.Variable);
        }
        AddBinding(change.Subscribe(binding.Variable, $"(sender, args) => {sourceExpression} = {writeExpression}"));
    }

    /// <summary>The converter of a binding: <c>{x:Static p:Converters.Upper}</c>, a static member that holds an <c>IValueConverter</c>.</summary>
    private string? ConverterExpression(XElement scope, IXmlLineInfo at, string text)
    {
        var extension = XamlMarkupExtension.Parse(text);
        if (extension is null || XamlKind(extension, scope) != "Static")
        {
            Report(XamlDiagnostics.InvalidValue, at, $"Converter takes {{x:Static p:Type.Member}}, a static member that holds an IValueConverter; '{text}' is not one.");
            return null;
        }
        var member = StaticMember(scope, at, extension);
        if (member is null)
        {
            return null;
        }
        if (Name(member.Value.Type) != ConverterFq && !member.Value.Type.AllInterfaces.Any(i => Name(i) == ConverterFq))
        {
            Report(XamlDiagnostics.InvalidValue, at, $"'{extension.Argument}' is a {member.Value.Type.Name}, not an iConsole.Xaml.IValueConverter.");
            return null;
        }
        return member.Value.Expression;
    }

    /// <summary>The binding mode: the one named, or WPF's default, which is TwoWay for a property the user can change and OneWay otherwise.</summary>
    private static string? ModeOf(PendingBinding binding, out string error)
    {
        error = string.Empty;
        var named = binding.Extension.Mode;
        if (named is null)
        {
            return ChangeEventOf(binding) is null ? "OneWay" : "TwoWay";
        }
        foreach (var mode in new[] { "OneTime", "OneWay", "TwoWay", "OneWayToSource" })
        {
            if (string.Equals(named, mode, StringComparison.OrdinalIgnoreCase))
            {
                return mode;
            }
        }
        error = $"'{named}' is not a binding mode; use OneTime, OneWay, TwoWay or OneWayToSource.";
        return null;
    }

    /// <summary>How a control reports that a property the user can change moved, for TwoWay and OneWayToSource; null when it does not.</summary>
    /// <remarks>A TextBox's Text and a CheckBox's IsChecked report through ValueChanged; any other property through an event named after it,
    /// <c>CurrentItem</c> through <c>CurrentItemChanged</c>, the convention WPF's dependency properties follow; a property backed by a dependency
    /// property (a static <c>NameProperty</c> field) through that property's value-changed handlers. An attached property reports only that way,
    /// and needs its owner's <c>GetName</c> to be read back.</remarks>
    private static ChangeHook? ChangeEventOf(PendingBinding binding)
    {
        if (binding.Attached is { } attached)
        {
            return attached.DependencyField is not null && attached.HasGetter
                ? new ChangeHook(null, attached.DependencyField, $"{attached.Owner}.Get{attached.Name}({{0}})")
                : null;
        }
        var control = binding.Control;
        var property = binding.Property;
        if (IsOrInherits(control, TextBoxFq) && property == "Text")
        {
            return new ChangeHook("ValueChanged", null, "{0}.Text");
        }
        if (IsOrInherits(control, CheckBoxFq) && property == "IsChecked")
        {
            return new ChangeHook("ValueChanged", null, "{0}.IsChecked");
        }
        for (ITypeSymbol? current = control; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(property + "Changed").OfType<IEventSymbol>().Any(e => e.DeclaredAccessibility == Accessibility.Public))
            {
                return new ChangeHook(property + "Changed", null, "{0}." + property);
            }
        }
        if (FindStaticField(control, property + "Property", DependencyPropertyFq) is { } field)
        {
            return new ChangeHook(null, $"{Name(field.ContainingType)}.{field.Name}", "{0}." + property);
        }
        return null;
    }

    // ---------------------------------------------------------------- Names

    /// <summary>
    /// <c>x:Name</c>: a member of the page that holds the element. It is a public property with a private setter unless
    /// <c>x:FieldModifier</c> says otherwise (WPF's default is internal; the first pages relied on public, so that stays the default).
    /// </summary>
    private void RegisterName(XElement element, XAttribute attribute, INamedTypeSymbol control, string variable)
    {
        var name = attribute.Value;
        if (!SyntaxFacts.IsValidIdentifier(name))
        {
            Report(XamlDiagnostics.InvalidName, attribute, $"'{name}' is not a valid name.");
            return;
        }
        if (!_names.Add(name))
        {
            Report(XamlDiagnostics.InvalidName, attribute, $"The name '{name}' is used twice.");
            return;
        }
        if (HasMember(_page, name))
        {
            Report(XamlDiagnostics.InvalidName, attribute, $"'{name}' is already a member of {_page.Name}.");
            return;
        }

        var modifier = "public";
        if (element.Attribute(XName.Get("FieldModifier", XamlNamespace)) is { } fieldModifier)
        {
            var value = FieldModifier(fieldModifier.Value);
            if (value is null)
            {
                Report(XamlDiagnostics.Directive, fieldModifier, $"'{fieldModifier.Value}' is not a field modifier; use public, internal, protected, private, protected internal or private protected.");
                return;
            }
            modifier = value;
        }
        var setter = modifier == "private" ? "set;" : "private set;";
        _fields.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCode(\"iConsole.Xaml.Generator\", \"1.0\")]");
        _fields.AppendLine($"    {modifier} {Name(control)} {name} {{ get; {setter} }} = null!;");
        SetLine(attribute);
        AddBody($"{name} = {variable};");
    }

    private static string? FieldModifier(string text) => text.Trim().ToLowerInvariant() switch
    {
        "public" => "public",
        "internal" or "notpublic" or "friend" => "internal",
        "protected" => "protected",
        "private" => "private",
        "protected internal" => "protected internal",
        "private protected" => "private protected",
        _ => null,
    };

    // ---------------------------------------------------------------- Output

    private void Report(DiagnosticDescriptor descriptor, IXmlLineInfo at, string message) =>
        _diagnostics.Add(XamlDiagnostics.At(descriptor, _path, _text, at, message));

    /// <summary>Points the following statements of the body at a line of the markup, the way WPF's generated code carries <c>#line</c>.</summary>
    private void SetLine(IXmlLineInfo at)
    {
        if (at.HasLineInfo() && at.LineNumber != _bodyLine)
        {
            _bodyLine = at.LineNumber;
            _body.AppendLine($"#line {_bodyLine.ToString(CultureInfo.InvariantCulture)} \"{_path}\"");
        }
    }

    private void SetBindingLine(IXmlLineInfo at)
    {
        if (at.HasLineInfo() && at.LineNumber != _bindingLine)
        {
            _bindingLine = at.LineNumber;
            _bindings.AppendLine($"#line {_bindingLine.ToString(CultureInfo.InvariantCulture)} \"{_path}\"");
        }
    }

    private void AddBody(string line) => _body.Append("        ").AppendLine(line);

    private void AddBinding(string line) => _bindings.Append("        ").AppendLine(line);

    private string NewVariable() => "c" + (++_counter).ToString(CultureInfo.InvariantCulture);

    /// <summary>The plain text of an attribute, or null when it is missing or a markup extension.</summary>
    private static string? PlainValue(XElement element, string name)
    {
        var value = element.Attribute(name)?.Value;
        return value is null || XamlMarkupExtension.Parse(value) is not null ? null : value;
    }

    // ---------------------------------------------------------------- Symbols

    private static string Name(ITypeSymbol type) => XamlValueText.Name(type);

    private static ITypeSymbol UnwrapNullable(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;

    private static bool IsOrInherits(ITypeSymbol type, string fullName)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (Name(current) == fullName || Name(current.OriginalDefinition) == fullName)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsNotifying(ITypeSymbol type) => type.AllInterfaces.Any(i => Name(i) == NotifyFq);

    private static bool IsCommandType(ITypeSymbol type) => Name(type) == CommandFq || type.AllInterfaces.Any(i => Name(i) == CommandFq);

    private static bool IsCommandMember(ISymbol? member)
    {
        var type = member switch
        {
            IPropertySymbol property => property.Type,
            IFieldSymbol field => field.Type,
            _ => null,
        };
        return type is not null && IsCommandType(type);
    }

    /// <summary>True when a value of <paramref name="from"/> can be assigned to <paramref name="to"/>: the same type, or an implicit conversion, as WPF accepts a list for an <c>IEnumerable</c>.</summary>
    private bool IsAssignable(ITypeSymbol from, ITypeSymbol to) =>
        Name(from) == Name(to)
        || (from.SpecialType == SpecialType.System_String && to.SpecialType == SpecialType.System_String)
        || _compilation.ClassifyCommonConversion(from, to) is { IsImplicit: true, Exists: true };

    private static bool IsSettable(IPropertySymbol property) => property.SetMethod is { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false };

    private static IPropertySymbol? FindSettable(ITypeSymbol type, string name) =>
        FindProperty(type, name) is { } property && IsSettable(property) ? property : null;

    private static IPropertySymbol? FindProperty(ITypeSymbol type, string name)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault(p => !p.IsStatic && !p.IsIndexer) is { } property)
            {
                return property;
            }
        }
        return null;
    }

    /// <summary>A property or a field, the members a binding or a command can name.</summary>
    private static ISymbol? FindMember(ITypeSymbol type, string name)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            var member = current.GetMembers(name).FirstOrDefault(m => m is IPropertySymbol or IFieldSymbol);
            if (member is not null)
            {
                return member;
            }
        }
        return null;
    }

    /// <summary>A public instance event of the type or its bases.</summary>
    private static IEventSymbol? FindEvent(ITypeSymbol type, string name)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name).OfType<IEventSymbol>().FirstOrDefault(e => !e.IsStatic && e.DeclaredAccessibility == Accessibility.Public) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>A public static method with <paramref name="parameters"/> parameters, of the type or its bases: an attached property's Set or Get.</summary>
    private static IMethodSymbol? FindStaticMethod(ITypeSymbol type, string name, int parameters)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name).OfType<IMethodSymbol>()
                .FirstOrDefault(m => m.IsStatic && m.DeclaredAccessibility == Accessibility.Public && m.Parameters.Length == parameters) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>A public static field of the given type, of the type or its bases: a dependency property's <c>NameProperty</c>.</summary>
    private static IFieldSymbol? FindStaticField(ITypeSymbol type, string name, string fieldType)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name).OfType<IFieldSymbol>()
                .FirstOrDefault(f => f.IsStatic && f.DeclaredAccessibility == Accessibility.Public && Name(f.Type) == fieldType) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>A method of the page (any accessibility: the generated code is part of the class) that can handle an event.</summary>
    private static bool HasMethod(ITypeSymbol type, string name)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name).OfType<IMethodSymbol>().Any(m => !m.IsStatic && m.MethodKind == MethodKind.Ordinary))
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasMember(ITypeSymbol type, string name)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name).Length > 0)
            {
                return true;
            }
        }
        return false;
    }
}

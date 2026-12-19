namespace iConsole.Markup;

/// <summary>
/// Maps an XML namespace of markup to a CLR namespace of the assembly, as WPF's <c>System.Windows.Markup.XmlnsDefinitionAttribute</c>
/// does. A page that declares <c>xmlns="https://github.com/nagytam/iTerminal/xaml"</c> (<see cref="XamlNamespaces.Presentation"/>) can
/// name every control of the mapped namespaces without a <c>clr-namespace:</c> prefix. Several assemblies can map into the same XML
/// namespace; the markup compiler looks the element up in each mapped CLR namespace in turn.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace) : Attribute
{
    /// <summary>The XML namespace URI.</summary>
    public string XmlNamespace { get; } = xmlNamespace;

    /// <summary>The CLR namespace whose public controls the XML namespace names.</summary>
    public string ClrNamespace { get; } = clrNamespace;
}

/// <summary>The XML namespaces of iConsole markup.</summary>
public static class XamlNamespaces
{
    /// <summary>The namespace of the iConsole controls, the counterpart of WPF's <c>http://schemas.microsoft.com/winfx/2006/xaml/presentation</c>.</summary>
    public const string Presentation = "https://github.com/nagytam/iTerminal/xaml";

    /// <summary>The XAML language namespace, for <c>x:Class</c>, <c>x:Name</c>, <c>x:Static</c> and the other directives. The same as WPF's.</summary>
    public const string Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
}

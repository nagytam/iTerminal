namespace iConsole.Markup;

/// <summary>
/// Names the property that takes the child elements of a control in markup, as WPF's <c>System.Windows.Markup.ContentPropertyAttribute</c>
/// does. <c>&lt;MenuItem Title="File"&gt;&lt;MenuItem Title="Open" /&gt;&lt;/MenuItem&gt;</c> adds the inner item to the outer one's
/// <see cref="Controls.MenuItem.Items"/>. The property is either a collection with a public <c>Add</c> method, which takes every child in
/// order, or a settable property of a control type, which takes the one child. The attribute is inherited, so a derived control keeps the
/// content property of its base.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
public sealed class ContentPropertyAttribute(string name) : Attribute
{
    /// <summary>The name of the content property.</summary>
    public string Name { get; } = name;
}

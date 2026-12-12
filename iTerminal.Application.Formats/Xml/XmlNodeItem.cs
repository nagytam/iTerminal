using iConsole.Model;
using System.Xml.Linq;

namespace iTerminal.Application.Formats.Xml;

/// <summary>
/// A node of an XML tree shown in a <see cref="iConsole.Controls.TreeView"/>: an element, a run of text, a comment or a
/// processing instruction. The document itself is the root node.
/// </summary>
public class XmlNodeItem(XmlNodeItem? parent, string name, XObject? node) : HierarchicalItemModel(parent, name)
{
    /// <summary>The XML node this item shows; null for the document itself.</summary>
    public XObject? Node { get; } = node;
}

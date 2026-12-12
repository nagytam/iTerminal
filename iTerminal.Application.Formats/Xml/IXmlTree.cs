using System.Xml.Linq;

namespace iTerminal.Application.Formats.Xml;

/// <summary>An XML document as a tree of rows, with an index from each XML node to its row, so that a query result can be shown in place.</summary>
public interface IXmlTree
{
    /// <summary>The parsed document.</summary>
    XDocument Document { get; }

    /// <summary>The row of the document itself.</summary>
    XmlNodeItem Root { get; }

    /// <summary>The row of an XML node, or null when the node has none.</summary>
    XmlNodeItem? ItemFor(XObject node);

    /// <summary>The row closest to a line of the source text, or null.</summary>
    XmlNodeItem? ItemAtLine(int line);
}

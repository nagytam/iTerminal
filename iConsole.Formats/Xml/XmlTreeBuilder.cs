using System.Xml.Linq;
using iConsole.Formats.Xml;

namespace iConsole.Formats.Xml;

/// <summary>The XML row tree, behind <see cref="IXmlTreeBuilder"/>.</summary>
public sealed class XmlTreeBuilder : IXmlTreeBuilder
{
    public IXmlTree Build(XDocument document) => XmlTree.Build(document);

    public string Tag(XElement element) => XmlTree.Tag(element);
}

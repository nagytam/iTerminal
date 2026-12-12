using System.Xml.Linq;

namespace iTerminal.Application.Formats.Xml;

/// <summary>Builds the row tree of a parsed XML document, and names its elements the way the rows show them. The implementation lives in iTerminal.Application.Formats.</summary>
public interface IXmlTreeBuilder
{
    IXmlTree Build(XDocument document);

    /// <summary>The name of an element as its row shows it: the tag, with its prefix.</summary>
    string Tag(XElement element);
}

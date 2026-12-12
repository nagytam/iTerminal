using iTerminal.Application.Formats.Xml;

namespace iTerminal.Application.Formats.Xml;

/// <summary>Runs an XPath expression against an XML row tree, behind <see cref="IXmlQueryRunner"/>.</summary>
public sealed class XmlQueryRunner : IXmlQueryRunner
{
    public XmlXPathOutcome Run(IXmlTree tree, string expression) => XmlXPathQuery.Run(tree, expression);
}

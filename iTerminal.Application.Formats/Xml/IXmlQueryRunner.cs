namespace iTerminal.Application.Formats.Xml;

/// <summary>Runs an XPath expression against a row tree. The implementation lives in iTerminal.Application.Formats.</summary>
public interface IXmlQueryRunner
{
    XmlXPathOutcome Run(IXmlTree tree, string expression);
}

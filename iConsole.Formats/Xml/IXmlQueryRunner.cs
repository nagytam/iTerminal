namespace iConsole.Formats.Xml;

/// <summary>Runs an XPath expression against a row tree. The implementation lives in iConsole.Formats.</summary>
public interface IXmlQueryRunner
{
    XmlXPathOutcome Run(IXmlTree tree, string expression);
}

using System.Xml.Linq;
using iTerminal.Application.Formats.Xml;

namespace iTerminal.Application.Formats.Xml;

/// <summary>Parses XML bytes into an <see cref="XDocument"/> with line numbers. Lives in <c>iTerminal.Application.Formats</c>.</summary>
public sealed class XmlDocumentParser : IXmlDocumentParser
{
    /// <inheritdoc/>
    public XDocument Parse(byte[] content) => XDocument.Load(new MemoryStream(content), LoadOptions.SetLineInfo);
}

namespace iTerminal.Application.Formats.Xml;

/// <summary>One node or value an XPath expression selected: where it is, the tree item to jump to, and its value.</summary>
public sealed record XmlXPathResult(XmlNodeItem? Node, string Path, string Value)
{
    public override string ToString() => Value.Length == 0 ? Path : $"{Path} = {Value}";
}

/// <summary>What a query gave: the first results, how many there were in all, and the error when it did not run.</summary>
public sealed record XmlXPathOutcome(IReadOnlyList<XmlXPathResult> Results, int Total, string? Error)
{
    public static XmlXPathOutcome Empty { get; } = new([], 0, null);
}

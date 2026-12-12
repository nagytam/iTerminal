namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;

/// <summary>What a node of the Document Explorer stands for.</summary>
public enum DocumentationNodeKind
{
    /// <summary>A .NET project: the root of its tree.</summary>
    Project,

    /// <summary>A namespace, one dotted segment at a time.</summary>
    Namespace,

    /// <summary>A class, struct, interface, enum or delegate. The XML documentation file does not say which.</summary>
    Type,

    /// <summary>A constructor, method, property, field or event.</summary>
    Member,
}

/// <summary>
/// One node of the Document Explorer tree.
/// </summary>
/// <param name="Key">Unique within its project: the project's path, the prefix <c>N:</c> and the name of a namespace, or the XML documentation ID of a type or member.</param>
/// <param name="Name">The name shown: the namespace segment, the type's name with its generic arguments, or the member's signature.</param>
/// <param name="Kind">What the node stands for.</param>
/// <param name="Summary">The summary of the type or member, in one line. Empty when the source has none.</param>
/// <param name="Children">The namespaces, then the types, then the members under the node, each group by name.</param>
public sealed record DocumentationNode(string Key, string Name, DocumentationNodeKind Kind, string Summary, IReadOnlyList<DocumentationNode> Children);

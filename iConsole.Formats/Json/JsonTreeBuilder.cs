using System.Text.Json;
using System.Text.Json.Nodes;
using iConsole.Formats.Json;
using iConsole.Formats.Structured;

namespace iConsole.Formats.Json;

/// <summary>The JSON row tree and the structured-to-document conversion, behind <see cref="IJsonTree"/>.</summary>
public sealed class JsonTreeBuilder : IJsonTree
{
    public JsonNodeItem Build(JsonDocument document) => JsonTree.Build(document);

    public JsonDocument ToDocument(JsonNode? node) => StructuredTree.ToDocument(node);
}

using System.Text.Json;
using System.Text.Json.Nodes;
using iTerminal.Application.Formats.Json;
using iTerminal.Application.Formats.Structured;

namespace iTerminal.Application.Formats.Json;

/// <summary>The JSON row tree and the structured-to-document conversion, behind <see cref="IJsonTree"/>.</summary>
public sealed class JsonTreeBuilder : IJsonTree
{
    public JsonNodeItem Build(JsonDocument document) => JsonTree.Build(document);

    public JsonDocument ToDocument(JsonNode? node) => StructuredTree.ToDocument(node);
}

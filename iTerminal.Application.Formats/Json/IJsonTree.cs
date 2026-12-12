using System.Text.Json;
using System.Text.Json.Nodes;

namespace iTerminal.Application.Formats.Json;

/// <summary>
/// Builds the rows of a parsed JSON document, and turns a structured (YAML or TOML) tree into the document those rows are built from.
/// The implementation lives in iTerminal.Application.Formats.
/// </summary>
public interface IJsonTree
{
    /// <summary>The root row of the document, with its children.</summary>
    JsonNodeItem Build(JsonDocument document);

    /// <summary>A document of the given structured tree. The tree must already be within <see cref="JsonLimits.MaxDepth"/>.</summary>
    JsonDocument ToDocument(JsonNode? node);
}

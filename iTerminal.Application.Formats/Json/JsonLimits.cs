namespace iTerminal.Application.Formats.Json;

/// <summary>Limits on the JSON the viewers read.</summary>
public static class JsonLimits
{
    /// <summary>Deepest nesting read; a document nested deeper is reported as not valid JSON.</summary>
    public const int MaxDepth = 256;
}

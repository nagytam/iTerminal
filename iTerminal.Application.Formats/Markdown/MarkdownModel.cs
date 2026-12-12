namespace iTerminal.Application.Formats.Markdown;

/// <summary>How a run of text is drawn. Flags combine: bold code is <c>Bold | Code</c>.</summary>
[Flags]
public enum MarkdownStyle
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Code = 4,
    Link = 8,
}

/// <summary>A run of text with one style.</summary>
public sealed record MarkdownSpan(string Text, MarkdownStyle Style = MarkdownStyle.None);

public enum MarkdownBlockKind
{
    Paragraph,
    Heading,
    ListItem,
    Quote,
    Code,
    Rule,
}

/// <summary>
/// One block of a document. <see cref="Level"/> is the heading level (1–6) or the list nesting depth;
/// <see cref="Marker"/> is a list item's bullet or number;
/// <see cref="Language"/> is the info string of a code fence (<c>```csharp</c>), empty for none.
/// </summary>
public sealed record MarkdownBlock(MarkdownBlockKind Kind, IReadOnlyList<MarkdownSpan> Spans, int Level = 0, string Marker = "", string Language = "");

/// <summary>One screen row of a laid-out document.</summary>
public sealed record MarkdownLine(IReadOnlyList<MarkdownSpan> Spans, MarkdownBlockKind Kind, int Level, string Language = "");

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// Jupyter notebooks (<c>.ipynb</c>): the text of every cell and the text of its outputs, so a search finds a word in a
/// markdown cell, in the code, in a printed line or in an error message.
///
/// <para>A notebook is JSON. Each cell's <c>source</c> and each output's text is either one string or an array of lines,
/// and both forms are joined back into one string. Image and HTML outputs are skipped: their text is either not in the
/// notebook or is markup that would only add noise. The ANSI colour codes that IPython puts into error tracebacks are
/// removed.</para>
/// </summary>
public sealed partial class NotebookTextExtractor : IDocumentTextExtractor
{
    public IReadOnlyCollection<string> Extensions { get; } = [".ipynb"];

    public DocumentTextResult Extract(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length == 0)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Empty);
            }

            using JsonDocument document = JsonDocument.Parse(bytes);
            if (!document.RootElement.TryGetProperty("cells", out JsonElement cells) || cells.ValueKind != JsonValueKind.Array)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Failed, "The file is JSON but not a Jupyter notebook (no cells)");
            }

            var parts = new List<string>();
            foreach (JsonElement cell in cells.EnumerateArray())
            {
                cancellationToken.ThrowIfCancellationRequested();

                string source = JoinText(cell, "source");
                if (source.Length > 0)
                {
                    parts.Add(source);
                }

                if (cell.TryGetProperty("outputs", out JsonElement outputs) && outputs.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement output in outputs.EnumerateArray())
                    {
                        string text = OutputText(output);
                        if (text.Length > 0)
                        {
                            parts.Add(text);
                        }
                    }
                }
            }

            string normalized = DocumentTextLimits.Normalize(string.Join("\n\n", parts));
            return normalized.Length == 0
                ? DocumentTextResult.None(DocumentExtractionStatus.Empty)
                : new DocumentTextResult(normalized, DocumentExtractionStatus.Extracted);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            return DocumentTextResult.None(DocumentExtractionStatus.Failed, "The file is not valid JSON: " + exception.Message);
        }
        catch (Exception exception)
        {
            return DocumentTextResult.None(DocumentExtractionStatus.Failed, exception.Message);
        }
    }

    /// <summary>The text of one output: a stream's text, a result's plain-text form, or an error's traceback without colour codes.</summary>
    private static string OutputText(JsonElement output)
    {
        string type = output.TryGetProperty("output_type", out JsonElement typeElement) && typeElement.ValueKind == JsonValueKind.String
            ? typeElement.GetString() ?? string.Empty
            : string.Empty;

        return type switch
        {
            "stream" => JoinText(output, "text"),
            "execute_result" or "display_data" => output.TryGetProperty("data", out JsonElement data) ? JoinText(data, "text/plain") : string.Empty,
            "error" => StripColour(JoinText(output, "traceback")),
            _ => string.Empty,
        };
    }

    /// <summary>A property that is either one string or an array of strings, joined into one string; empty when it is neither.</summary>
    private static string JoinText(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out JsonElement value))
        {
            return string.Empty;
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? string.Empty;
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        foreach (JsonElement line in value.EnumerateArray())
        {
            if (line.ValueKind == JsonValueKind.String)
            {
                text.Append(line.GetString());
            }
        }

        return text.ToString();
    }

    private static string StripColour(string text) => AnsiColour().Replace(text, string.Empty);

    [GeneratedRegex("\u001b\\[[0-9;]*m")]
    private static partial Regex AnsiColour();
}

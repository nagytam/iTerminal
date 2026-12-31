using System.Collections;

namespace iTerminal.Application.Formats;

/// <summary>How a format reader's run over a file ended.</summary>
public enum ReaderOutcome
{
    /// <summary>The file was read.</summary>
    Read,

    /// <summary>The file was read and holds nothing to show.</summary>
    Empty,

    /// <summary>The file is of a kind the reader does not read, such as a password protected workbook.</summary>
    Unsupported,

    /// <summary>The file could not be read, or only part of it could.</summary>
    Failed,
}

/// <summary>
/// What a format reader made of a file. The list itself is what the viewer shows, the reader's message for a file it could not read
/// included. <see cref="Content"/> and <see cref="Outcome"/> say the same without the message, so that nothing has to recognise its
/// wording.
/// </summary>
public sealed class ReaderText : IReadOnlyList<string>
{
    private readonly IReadOnlyList<string> _shown;

    private ReaderText(IReadOnlyList<string> shown, IReadOnlyList<string> content, ReaderOutcome outcome, string? error)
    {
        _shown = shown;
        Content = content;
        Outcome = outcome;
        Error = error;
    }

    /// <summary>The file's own text, without any message of the reader's.</summary>
    public IReadOnlyList<string> Content { get; }

    public ReaderOutcome Outcome { get; }

    /// <summary>Why the file was not read, or not wholly; null when it was.</summary>
    public string? Error { get; }

    public int Count => _shown.Count;

    public string this[int index] => _shown[index];

    /// <summary>A file that was read.</summary>
    public static ReaderText Of(IReadOnlyList<string> lines) => new(lines, lines, ReaderOutcome.Read, null);

    /// <summary>A file with nothing to show; the viewer says so with <paramref name="message"/>.</summary>
    public static ReaderText Nothing(string message) => new([$"[{message}]"], [], ReaderOutcome.Empty, null);

    /// <summary>A file of a kind that is not read.</summary>
    public static ReaderText Unsupported(string message, string? error = null) =>
        new([$"[{message}]"], [], ReaderOutcome.Unsupported, error ?? message);

    /// <summary>A file that failed; <paramref name="read"/> is what was read before it did, and stays.</summary>
    public static ReaderText Failed(string message, IReadOnlyList<string>? read = null) =>
        new([.. read ?? [], $"[{message}]"], [.. read ?? []], ReaderOutcome.Failed, message);

    /// <summary>A text put together from parts that were read one by one, where <paramref name="error"/> is the first part's that failed.</summary>
    public static ReaderText Combined(IReadOnlyList<string> shown, IReadOnlyList<string> content, string? error) =>
        new(shown, content, error is null ? ReaderOutcome.Read : ReaderOutcome.Failed, error);

    public IEnumerator<string> GetEnumerator() => _shown.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

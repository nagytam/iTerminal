using System.Text;
using DocumentFormat.OpenXml;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// Changes a paragraph's text in place. Its characters come from elements in reading order (text leaves, tabs, breaks); only the span
/// that differs between the old and the new text is rewritten, so every run outside it keeps its formatting.
/// </summary>
internal static class TextSplicer
{
    /// <summary>Makes the text storable: line endings become <c>\n</c>, and characters XML cannot hold are dropped.</summary>
    public static string Printable(string text)
    {
        StringBuilder result = new(text.Length);
        foreach (Rune rune in text.ReplaceLineEndings("\n").EnumerateRunes())
        {
            if (rune.Value is '\t' or '\n' || (rune.Value >= 0x20 && rune.Value is not (0xFFFE or 0xFFFF)))
            {
                result.Append(rune.ToString());
            }
        }

        return result.ToString();
    }

    /// <param name="atoms">The paragraph's characters and the elements that hold them.</param>
    /// <param name="text">The paragraph's new text.</param>
    /// <param name="create">
    /// Adds an empty text leaf before (true) or after the given element, or at the end of the paragraph when there is none.
    /// </param>
    public static void Replace(List<(OpenXmlElement Element, string Value)> atoms, string text, Func<OpenXmlElement?, bool, OpenXmlLeafTextElement> create)
    {
        string old = string.Concat(atoms.Select(atom => atom.Value));
        if (old == text)
        {
            return;
        }

        int shortest = Math.Min(old.Length, text.Length);
        int prefix = old.AsSpan().CommonPrefixLength(text);
        int suffix = 0;
        while (suffix < shortest - prefix && old[old.Length - 1 - suffix] == text[text.Length - 1 - suffix])
        {
            suffix++;
        }

        // A surrogate pair is one character: it is not cut in two.
        if (prefix > 0 && char.IsHighSurrogate(old[prefix - 1]))
        {
            prefix--;
        }
        if (suffix > 0 && char.IsLowSurrogate(old[old.Length - suffix]))
        {
            suffix--;
        }

        int removeEnd = old.Length - suffix;
        string inserted = text[prefix..(text.Length - suffix)];

        // Replaced text takes the formatting of what it replaces; typed text that of the character before it.
        bool replacing = removeEnd > prefix;
        OpenXmlLeafTextElement? target = null;
        int targetStart = 0;
        int start = 0;
        foreach ((OpenXmlElement element, string value) in atoms)
        {
            int end = start + value.Length;
            bool holds = replacing ? start <= prefix && prefix < end : start < prefix && prefix <= end;
            if (element is OpenXmlLeafTextElement leaf && (holds || (target is null && start == prefix)))
            {
                (target, targetStart) = (leaf, start);
                if (holds)
                {
                    break;
                }
            }

            start = end;
        }

        if (target is null && inserted.Length > 0)
        {
            int position = 0;
            OpenXmlElement? anchor = null;
            foreach ((OpenXmlElement element, string value) in atoms)
            {
                if (position >= prefix)
                {
                    anchor = element;
                    break;
                }
                position += value.Length;
            }

            target = create(anchor ?? atoms.LastOrDefault().Element, anchor is not null);
            targetStart = prefix;
        }

        List<OpenXmlElement> emptied = [];
        start = 0;
        foreach ((OpenXmlElement element, string value) in atoms)
        {
            int from = Math.Max(start, prefix) - start;
            int to = Math.Min(start + value.Length, removeEnd) - start;
            start += value.Length;
            if (to <= from)
            {
                continue;
            }

            if (element is OpenXmlLeafTextElement leaf)
            {
                Write(leaf, value.Remove(from, to - from));
                if (leaf.Text.Length == 0 && leaf != target)
                {
                    emptied.Add(leaf);
                }
            }
            else
            {
                emptied.Add(element);
            }
        }

        if (target is not null)
        {
            Write(target, target.Text.Insert(Math.Clamp(prefix - targetStart, 0, target.Text.Length), inserted));
            if (target.Text.Length == 0)
            {
                emptied.Add(target);
            }
        }

        foreach (OpenXmlElement element in emptied)
        {
            OpenXmlElement? parent = element.Parent;
            element.Remove();

            // A run left with nothing but its formatting goes too.
            if (parent?.LocalName == "r" && parent.ChildElements.All(child => child.LocalName == "rPr"))
            {
                parent.Remove();
            }
        }
    }

    private static void Write(OpenXmlLeafTextElement leaf, string value)
    {
        leaf.Text = value;
        if (leaf is DocumentFormat.OpenXml.Wordprocessing.Text word)
        {
            word.Space = SpaceProcessingModeValues.Preserve;
        }
    }
}

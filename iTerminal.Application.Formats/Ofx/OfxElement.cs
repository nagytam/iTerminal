using System.Net;

namespace iTerminal.Application.Formats.Ofx;

/// <summary>One element of an OFX file: its tag, its value when it is a leaf, and its child elements.</summary>
internal sealed class OfxElement(string name, string? value)
{
    public string Name { get; } = name;

    public string? Value { get; } = value;

    public List<OfxElement> Children { get; } = [];

    public OfxElement? Child(string name) => Children.FirstOrDefault(child => child.Name == name);

    /// <summary>The value of a direct child, or null when there is no such child or it holds no text.</summary>
    public string? Text(string name) => Child(name)?.Value;

    /// <summary>Every element with one of these names below this one, in document order.</summary>
    public IEnumerable<OfxElement> Descendants(params string[] names)
    {
        foreach (OfxElement child in Children)
        {
            if (names.Contains(child.Name))
            {
                yield return child;
            }

            foreach (OfxElement match in child.Descendants(names))
            {
                yield return match;
            }
        }
    }

    /// <summary>
    /// Builds the element tree from the tokens of an OFX body. A tag followed directly by text is a leaf whose value is
    /// that text, so it is closed whether or not the file closes it (OFX 1.x leaves its closing tags out). Any other tag
    /// opens an element that its closing tag, or the end of its parent, closes. A closing tag that does not match the open
    /// element is ignored, so stray tags cannot break the tree.
    /// </summary>
    public static OfxElement Build(IReadOnlyList<OfxToken> tokens)
    {
        var root = new OfxElement(string.Empty, null);
        var stack = new Stack<OfxElement>();
        stack.Push(root);

        int i = 0;
        while (i < tokens.Count)
        {
            OfxToken token = tokens[i];
            switch (token.Kind)
            {
                case OfxTokenKind.Open:
                    if (i + 1 < tokens.Count && tokens[i + 1].Kind == OfxTokenKind.Text && tokens[i + 1].Text.Trim().Length > 0)
                    {
                        stack.Peek().Children.Add(new OfxElement(token.Text, WebUtility.HtmlDecode(tokens[i + 1].Text.Trim())));
                        i++;
                    }
                    else
                    {
                        var element = new OfxElement(token.Text, null);
                        stack.Peek().Children.Add(element);
                        stack.Push(element);
                    }
                    break;

                case OfxTokenKind.Close:
                    if (stack.Count > 1 && stack.SkipLast(1).Any(open => open.Name == token.Text))
                    {
                        OfxElement closed;
                        do
                        {
                            closed = stack.Pop();
                        }
                        while (closed.Name != token.Text);
                    }
                    break;
            }

            i++;
        }

        return root;
    }
}

internal enum OfxTokenKind
{
    Open,
    Close,
    Text,
}

internal readonly record struct OfxToken(OfxTokenKind Kind, string Text);

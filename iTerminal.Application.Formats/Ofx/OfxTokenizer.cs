namespace iTerminal.Application.Formats.Ofx;

/// <summary>Splits an OFX body into tags and text. Comments and processing instructions are dropped.</summary>
internal static class OfxTokenizer
{
    public static List<OfxToken> Tokenize(string text, int start)
    {
        List<OfxToken> tokens = [];
        int pos = start;
        while (pos < text.Length)
        {
            int lt = text.IndexOf('<', pos);
            if (lt < 0)
            {
                AddText(tokens, text[pos..]);
                break;
            }

            AddText(tokens, text[pos..lt]);

            if (string.CompareOrdinal(text, lt, "<!--", 0, 4) == 0)
            {
                int end = text.IndexOf("-->", lt + 4, StringComparison.Ordinal);
                pos = end < 0 ? text.Length : end + 3;
                continue;
            }

            if (string.CompareOrdinal(text, lt, "<?", 0, 2) == 0)
            {
                int end = text.IndexOf("?>", lt + 2, StringComparison.Ordinal);
                pos = end < 0 ? text.Length : end + 2;
                continue;
            }

            int gt = text.IndexOf('>', lt + 1);
            if (gt < 0)
            {
                AddText(tokens, text[lt..]);
                break;
            }

            string tag = text[(lt + 1)..gt].Trim();
            if (tag.StartsWith('/'))
            {
                tokens.Add(new OfxToken(OfxTokenKind.Close, tag[1..].Trim()));
            }
            else if (tag.Length > 0)
            {
                tokens.Add(new OfxToken(OfxTokenKind.Open, tag));
            }

            pos = gt + 1;
        }

        return tokens;
    }

    private static void AddText(List<OfxToken> tokens, string text)
    {
        if (text.Length > 0)
        {
            tokens.Add(new OfxToken(OfxTokenKind.Text, text));
        }
    }
}

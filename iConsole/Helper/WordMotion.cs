namespace iConsole.Helper;

/// <summary>
/// Where Ctrl+Left and Ctrl+Right stop in a line of code. A word is a run of letters, digits and underscores, and a run of
/// other visible characters is a word of its own, so <c>list.Count()</c> takes four stops going forward. Blanks are skipped
/// between them, as <c>TextBox.WordStart</c> and <c>TextBox.WordEnd</c> do for a one-line box.
/// </summary>
public static class WordMotion
{
    /// <summary>Where the word before <paramref name="column"/> starts: the blanks to its left are skipped, then the run of the same kind.</summary>
    public static int PreviousWordStart(string? line, int column)
    {
        line ??= string.Empty;
        int i = Math.Clamp(column, 0, line.Length);
        while (i > 0 && char.IsWhiteSpace(line[i - 1]))
        {
            i--;
        }

        if (i == 0)
        {
            return 0;
        }

        bool word = IsWordCharacter(line[i - 1]);
        while (i > 0 && !char.IsWhiteSpace(line[i - 1]) && IsWordCharacter(line[i - 1]) == word)
        {
            i--;
        }

        return i;
    }

    /// <summary>Where the next word starts after <paramref name="column"/>: the rest of the run it is in is skipped, then the blanks (the end of the line when there is no next word).</summary>
    public static int NextWordStart(string? line, int column)
    {
        line ??= string.Empty;
        int i = Math.Clamp(column, 0, line.Length);
        if (i < line.Length && !char.IsWhiteSpace(line[i]))
        {
            bool word = IsWordCharacter(line[i]);
            while (i < line.Length && !char.IsWhiteSpace(line[i]) && IsWordCharacter(line[i]) == word)
            {
                i++;
            }
        }

        while (i < line.Length && char.IsWhiteSpace(line[i]))
        {
            i++;
        }

        return i;
    }

    private static bool IsWordCharacter(char c) => char.IsLetterOrDigit(c) || c == '_';
}

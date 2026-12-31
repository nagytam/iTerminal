namespace iTerminal.Presentation.Helper;

/// <summary>How the labels of a key bar share a line that is too narrow for them.</summary>
public static class KeyTitleBudget
{
    /// <summary>
    /// The buttons that give way first when the row is too narrow, most expendable first: the screen
    /// list, the task list, the terminal (Ctrl+O opens a real shell anyway) and the editor. Each key still works;
    /// it is only not advertised. Anything else goes from the right — except <see cref="KeptLast"/>.
    /// </summary>
    private static readonly string[] ExpendableFirst = ["F12-", "F9-", "F11-", "F2-", "F4-"];

    /// <summary>Help and Quit: the two keys someone new to the app has to be able to find.</summary>
    private static readonly string[] KeptLast = ["F1-", "F10-"];

    /// <summary>A word shorter than this reads as a typo ("Hel", "Ter"); below it, buttons go first.</summary>
    private const int ReadableWordLength = 4;

    /// <summary>
    /// Fits the labels into <paramref name="budget"/> the way a reader can still use them, in this
    /// order: cut only the longest words, to a common length, keeping short words whole and the key
    /// ("F2-", "Ctrl-F5-") always; once that would leave words shorter than
    /// <see cref="ReadableWordLength"/>, leave out the least important buttons instead (keeping at least two
    /// of them); and only on a screen too narrow even for that, cut the remaining words further.
    /// A width of 0 means the button is left out.
    ///
    /// <para>The bar used to scale every button by the same factor, which cut the short words as
    /// hard as the long ones — "[F1-Hel][F2-Termi][F3-Vie][F4-Edi]" at 100 columns — and, on a narrow
    /// screen, the keys themselves.</para>
    /// </summary>
    public static List<int> FitTitlesToBudget(
        IReadOnlyList<string> titles,
        IReadOnlyList<int> naturals,
        int budget,
        IReadOnlyList<string>? expendableFirst = null,
        IReadOnlyList<string>? keptLast = null)
    {
        expendableFirst ??= ExpendableFirst;
        keptLast ??= KeptLast;

        var parts = titles
            .Select(title =>
            {
                var dash = title.LastIndexOf('-');
                return dash < 0 || dash == title.Length - 1
                    ? (Key: title.Length, Word: 0)
                    : (Key: dash + 1, Word: title.Length - dash - 1);
            })
            .ToList();
        var longestWord = parts.Count == 0 ? 0 : parts.Max(p => p.Word);
        var readable = Math.Min(ReadableWordLength, longestWord);
        var included = Enumerable.Repeat(true, parts.Count).ToList();

        List<int> Widths(int wordLength) =>
            parts.Select((p, i) => included[i] ? 2 + p.Key + Math.Min(p.Word, wordLength) : 0).ToList();

        // 0. Whole words beat keys that are only a convenience. If leaving out the expendable buttons, in their order,
        // lets every word be shown whole, leave them out: "[F6-Rename]" is worth more than "[F4-Edit]", whose key still
        // works, and "[F6-Rena]" reads as a typo. If even that does not fit, nothing is left out and step 1 applies.
        if (Widths(longestWord).Sum() > budget)
        {
            var dropped = new List<int>();
            foreach (var index in DropOrder(titles, expendableFirst, keptLast).Where(i => included[i] && IsExpendable(titles[i], expendableFirst)))
            {
                included[index] = false;
                dropped.Add(index);
                if (Widths(longestWord).Sum() <= budget)
                {
                    return Widths(longestWord);
                }
            }

            foreach (var index in dropped)
            {
                included[index] = true;
            }
        }

        // 1. Shorten the longest words, never below a readable length.
        for (var wordLength = longestWord; wordLength >= readable; wordLength--)
        {
            if (Widths(wordLength).Sum() <= budget)
            {
                return Widths(wordLength);
            }
        }

        // 2. Leave buttons out, the expendable ones first, keeping at least two. Below a readable word length a button goes
        // before its word is cut further: at 60 columns seven keys with two-letter words ("[F5-Co][F6-Re][F7-Fi]") read as
        // nothing, where four with whole words do.
        foreach (var index in DropOrder(titles, expendableFirst, keptLast))
        {
            if (included.Count(i => i) <= 2)
            {
                break;
            }
            included[index] = false;
            if (Widths(readable).Sum() <= budget)
            {
                return Widths(readable);
            }
        }

        // 3. Too narrow even so: the buttons that are left, their words shortened as far as one letter.
        for (var wordLength = readable - 1; wordLength >= 1; wordLength--)
        {
            if (Widths(wordLength).Sum() <= budget)
            {
                return Widths(wordLength);
            }
        }

        // 4. Not even a letter each for the half that is left: keep leaving buttons out, the expendable first and never
        // the last two, rather than scale them all down until the keys themselves are cut ("[F][F][F]" at 40 columns).
        foreach (var index in DropOrder(titles, expendableFirst, keptLast))
        {
            if (!included[index])
            {
                continue;
            }

            if (included.Count(i => i) <= 2)
            {
                break;
            }

            included[index] = false;
            if (Widths(1).Sum() <= budget)
            {
                return Widths(1);
            }
        }

        return FitWidthsToBudget(naturals, budget);
    }

    private static bool IsExpendable(string title, IReadOnlyList<string> expendableFirst) =>
        expendableFirst.Any(prefix => title.StartsWith(prefix, StringComparison.Ordinal));

    private static List<int> DropOrder(IReadOnlyList<string> titles, IReadOnlyList<string> expendableFirst, IReadOnlyList<string> keptLast)
    {
        bool Starts(int i, string prefix) => titles[i].StartsWith(prefix, StringComparison.Ordinal);
        var order = new List<int>();
        foreach (var prefix in expendableFirst)
        {
            order.AddRange(Enumerable.Range(0, titles.Count).Where(i => !order.Contains(i) && Starts(i, prefix)));
        }
        order.AddRange(Enumerable.Range(0, titles.Count).Reverse()
            .Where(i => !order.Contains(i) && !keptLast.Any(prefix => Starts(i, prefix))));
        order.AddRange(Enumerable.Range(0, titles.Count).Reverse().Where(i => !order.Contains(i)));
        return order;
    }

    private static List<int> FitWidthsToBudget(IReadOnlyList<int> naturals, int budget)
    {
        var n = naturals.Count;
        var sum = naturals.Sum();
        var w = new List<int>(n);
        for (var i = 0; i < n; i++)
        {
            var scaled = (int)Math.Round(naturals[i] * (double)budget / sum);
            w.Add(Math.Max(1, scaled));
        }

        var total = w.Sum();
        for (var guard = 0; guard < 4096 && total != budget; guard++)
        {
            if (total > budget)
            {
                var j = -1;
                var maxW = -1;
                for (var i = 0; i < n; i++)
                {
                    if (w[i] <= 1)
                        continue;
                    if (w[i] > maxW)
                    {
                        maxW = w[i];
                        j = i;
                    }
                }

                if (j < 0)
                    break;
                w[j]--;
                total--;
            }
            else
            {
                w[^1]++;
                total++;
            }
        }

        return w;
    }
}

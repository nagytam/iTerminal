using iTerminal.Application.Formats.Bibliography;

namespace iTerminal.Application.Formats.Test.Bibliography;

/// <summary>The BibTeX summary, checked on the example in Test/FileTypes and on small inline entries.</summary>
[TestClass]
public class BibTexSummaryTest
{
    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void Example_CountsEntriesByType()
    {
        var lines = BibTexSummary.Summarize(Sample("example.bib"));

        Assert.IsTrue(lines[0].StartsWith("Entries: 4 (", StringComparison.Ordinal));
        CollectionAssert.Contains(lines.ToList(), "String macros: 1");
        CollectionAssert.Contains(lines.ToList(), "Duplicate keys: none");
    }

    [TestMethod]
    public void DuplicateKeys_AreListed()
    {
        const string text = """
            @article{smith2020, title = {One}, author = {Smith}, year = {2020}}
            @book{smith2020, title = {Two}, author = {Jones}, year = {2021}}
            """;

        var lines = BibTexSummary.Summarize(text);

        CollectionAssert.Contains(lines.ToList(), "Duplicate keys: smith2020");
    }

    [TestMethod]
    public void EntryWithoutAuthor_IsCounted()
    {
        const string text = "@misc{anon, title = {Untitled}, year = {2019},\n}\n";

        var lines = BibTexSummary.Summarize(text);

        CollectionAssert.Contains(lines.ToList(), "Without a title: 0, without an author or editor: 1, without a year: 0");
    }

    [TestMethod]
    public void TextWithoutEntries_Throws()
    {
        Assert.ThrowsExactly<FormatException>(() => BibTexSummary.Summarize("no entries here"));
    }
}

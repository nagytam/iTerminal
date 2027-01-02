using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Controls;
using Moq;

namespace iTerminal.Presentation.Xaml.Test.Controls;

[TestClass]
public class EntryListTypeAheadTest
{
    private static EntryList CreateList(params string[] names)
    {
        var theme = new Mock<IThemeService>();
        theme.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        var list = new EntryList(theme.Object)
        {
            ItemsSource = names.Select(name => new FileEntry(name, false)).ToList(),
        };
        return list;
    }

    private static string NameUnderCursor(EntryList list) => list.CurrentItem!.Name;

    [TestMethod]
    public void AltLetterMovesToTheFirstRowStartingWithIt()
    {
        var list = CreateList("Alpha.txt", "beta.txt", "Bravo.txt", "charlie.md");
        var now = new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc);

        Assert.IsTrue(list.TypeAhead('c', now));

        Assert.AreEqual("charlie.md", NameUnderCursor(list));
    }

    [TestMethod]
    public void TheMatchIsCaseInsensitive()
    {
        var list = CreateList("Alpha.txt", "beta.txt");
        var now = new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc);

        list.TypeAhead('B', now);

        Assert.AreEqual("beta.txt", NameUnderCursor(list));
    }

    [TestMethod]
    public void RepeatingTheLetterStepsToTheNextMatch()
    {
        var list = CreateList("Alpha.txt", "beta.txt", "Bravo.txt", "charlie.md");
        var now = new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc);

        list.TypeAhead('b', now);
        list.TypeAhead('b', now.AddMilliseconds(200));

        Assert.AreEqual("Bravo.txt", NameUnderCursor(list));
    }

    [TestMethod]
    public void QuickLettersFormOneSearchAndASecondPauseStartsANewOne()
    {
        var list = CreateList("Alpha.txt", "beta.txt", "Bravo.txt", "charlie.md");
        var now = new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc);

        list.TypeAhead('b', now);
        list.TypeAhead('r', now.AddMilliseconds(300));
        Assert.AreEqual("br", list.TypedSearch);
        Assert.AreEqual("Bravo.txt", NameUnderCursor(list));

        list.TypeAhead('c', now.AddSeconds(3));
        Assert.AreEqual("c", list.TypedSearch);
        Assert.AreEqual("charlie.md", NameUnderCursor(list));
    }

    [TestMethod]
    public void ALetterWithNoMatchLeavesTheCursorWhereItIs()
    {
        var list = CreateList("Alpha.txt", "beta.txt");
        var now = new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc);
        list.TypeAhead('b', now);

        list.TypeAhead('z', now.AddSeconds(2));

        Assert.AreEqual("beta.txt", NameUnderCursor(list));
    }

    [TestMethod]
    public void ControlCharactersAndNothingTypedAreIgnored()
    {
        var list = CreateList("Alpha.txt");
        var now = new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc);

        Assert.IsFalse(list.TypeAhead('\0', now));
        Assert.IsFalse(list.TypeAhead('\t', now));
        Assert.AreEqual(string.Empty, list.TypedSearch);
    }
}

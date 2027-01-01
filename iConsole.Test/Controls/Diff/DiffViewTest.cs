using iConsole.Controls.Diff;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Test.Core;
using Moq;

namespace iConsole.Test.Controls.Diff;

[TestClass]
public class DiffViewTest
{
    private static IThemeService Theme()
    {
        Mock<IThemeService> m = new();
        m.Setup(x => x.CurrentColorScheme).Returns(new ColorScheme());
        return m.Object;
    }

    private static DiffRow Same(int n, string text) => new(DiffRowKind.Same, n, text, n, text);

    private static DiffRow Changed(int n, string left, string right) => new(DiffRowKind.Changed, n, left, n, right);

    private static IReadOnlyList<DiffRow> Sample() =>
    [
        Same(1, "keep"),
        Changed(2, "old", "new"),
        Same(3, "keep again"),
        new DiffRow(DiffRowKind.RightOnly, null, null, 4, "added"),
        Same(5, "end"),
    ];

    [Timeout(60_000)]
    [TestMethod]
    public void HunkStarts_MarkEachRunOfDifferingRows()
    {
        CollectionAssert.AreEqual(new[] { 1, 3 }, DiffView.HunkStartsOf(Sample()).ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Rows_PutTheCursorOnTheFirstDifference()
    {
        DiffView view = new(Theme()) { ViewSize = new Size(20, 4) };
        view.Rows = Sample();
        Assert.AreEqual(1, view.CursorRow);
        Assert.AreEqual(1, view.CurrentHunkNumber);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void JumpToHunk_MovesForwardAndBackAndStopsAtTheEnds()
    {
        DiffView view = new(Theme()) { ViewSize = new Size(20, 4) };
        view.Rows = Sample();
        Assert.IsTrue(view.JumpToHunk(next: true));
        Assert.AreEqual(3, view.CursorRow);
        Assert.AreEqual(2, view.CurrentHunkNumber);
        Assert.IsFalse(view.JumpToHunk(next: true));
        Assert.IsTrue(view.JumpToHunk(next: false));
        Assert.AreEqual(1, view.CursorRow);
        Assert.IsFalse(view.JumpToHunk(next: false));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Draw_PutsTheLeftColumnLeftOfTheDividerAndTheRightColumnRight()
    {
        MockBuffer buffer = new(new Size(20, 2));
        DiffView view = new(Theme()) { Position = new Position(0, 0), ViewSize = new Size(20, 2) };
        view.Rows = [Changed(1, "old", "new")];
        view.Draw(buffer);
        string line = buffer.ContentAsString.Split(Environment.NewLine)[0];
        int divider = DiffView.DividerColumn(20);
        Assert.AreEqual('│', line[divider]);
        Assert.IsTrue(line.StartsWith("    1 old", StringComparison.Ordinal), "[" + line + "]");
        Assert.IsTrue(line[(divider + 1)..].StartsWith("    1 new", StringComparison.Ordinal), "[" + line + "]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Draw_PaintsTheRowsPastTheEndAsBlankWithTheDivider()
    {
        MockBuffer buffer = new(new Size(20, 3));
        DiffView view = new(Theme()) { Position = new Position(0, 0), ViewSize = new Size(20, 3) };
        view.Rows = [Same(1, "only")];
        view.Draw(buffer);
        string[] lines = buffer.ContentAsString.Split(Environment.NewLine);
        int divider = DiffView.DividerColumn(20);
        Assert.AreEqual('│', lines[2][divider]);
        Assert.AreEqual(20, lines[2].Length, "[" + string.Join("|", lines) + "]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Cursor_ScrollsTheRowIntoView()
    {
        DiffView view = new(Theme()) { ViewSize = new Size(20, 2) };
        view.Rows = Enumerable.Range(1, 10).Select(n => Same(n, "line")).ToList();
        view.CursorRow = 7;
        MockBuffer buffer = new(new Size(20, 2));
        view.Position = new Position(0, 0);
        view.Draw(buffer);
        string[] lines = buffer.ContentAsString.Split(Environment.NewLine);
        Assert.IsTrue(lines[1][(DiffView.DividerColumn(20) + 1)..].StartsWith("    8 line", StringComparison.Ordinal), "[" + string.Join("|", lines) + "]");
    }
}

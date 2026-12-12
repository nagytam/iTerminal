using iTerminal.Application.Formats.Markdown;
using iConsole.Controls;
using iTerminal.Presentation.Dialogs.Viewers;
using iConsole.Data;
using iConsole.Test.Core;

namespace iTerminal.Presentation.Dialogs.Test.Viewers;

[TestClass]
public class MarkdownViewerControlTest
{
    private readonly TestThemeService _theme = new();

    private static string Document(int paragraphs) =>
        string.Join("\n\n", Enumerable.Range(1, paragraphs).Select(i => $"Paragraph {i}"));

    private (Control Root, MarkdownViewerControl Viewer) Create(int height, string markdown)
    {
        var root = new Control(_theme) { ViewSize = new Size(30, height) };
        var viewer = new MarkdownViewerControl(_theme) { Position = new Position(0, 0), ViewSize = new Size(30, height) };
        root.AddControl(viewer);
        viewer.SetDocument(markdown, new MarkdownParser().Parse(markdown));
        viewer.SetFocus();
        return (root, viewer);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DrawsTheRenderedText()
    {
        var (root, _) = Create(6, "# Title\n\nSome **bold** text.");

        var screen = ScreenBuffer.Render(root, 30, 6);

        Assert.IsNotNull(screen.Find("Title"));
        Assert.IsNotNull(screen.Find("Some bold text."));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task DownArrow_ScrollsOneRow_WhenFocused()
    {
        var (_, viewer) = Create(5, Document(20));

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.DownArrow, false, false, false));

        Assert.AreEqual(1, viewer.ScrollOffset);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void KeyHints_ListTheScrollKeysOnlyForADocument()
    {
        var (_, viewer) = Create(5, Document(20));
        var keys = viewer.GetKeyHints().Select(h => h.Key).ToList();
        CollectionAssert.AreEqual(new[] { "Up/Down", "PageUp/PageDown", "Home/End" }, keys);

        viewer.SetDocument(string.Empty, new MarkdownParser().Parse(string.Empty));
        Assert.AreEqual(0, viewer.GetKeyHints().Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Click_TakesTheFocusSoTheArrowKeysScroll()
    {
        var viewer = new MarkdownViewerControl(_theme) { Position = new Position(0, 0), ViewSize = new Size(30, 5) };
        viewer.SetDocument(Document(20), new MarkdownParser().Parse(Document(20)));
        Assert.IsFalse(viewer.IsFocused);

        await viewer.HandleMouseEventAsync(new MouseEvent { Position = new Position(3, 2), LeftClicked = true });

        Assert.IsTrue(viewer.IsFocused);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task PageDown_End_AndHome_MoveWithinTheDocument()
    {
        var (_, viewer) = Create(5, Document(20));
        var lines = viewer.Lines.Count;

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.PageDown, false, false, false));
        Assert.AreEqual(4, viewer.ScrollOffset);

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.End, false, false, false));
        Assert.AreEqual(lines - 5, viewer.ScrollOffset, "End shows the last screenful, not an empty one.");

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.Home, false, false, false));
        Assert.AreEqual(0, viewer.ScrollOffset);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ScrollingUpAtTheTop_StaysAtTheTop()
    {
        var (_, viewer) = Create(5, Document(20));

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.UpArrow, false, false, false));

        Assert.AreEqual(0, viewer.ScrollOffset);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Wheel_ScrollsThreeRows()
    {
        var (_, viewer) = Create(5, Document(20));

        var handled = await viewer.HandleMouseEventAsync(new MouseEvent { Position = new Position(3, 2), WheelDelta = -1 });

        Assert.IsTrue(handled);
        Assert.AreEqual(3, viewer.ScrollOffset);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Setting_Markdown_ReturnsToTheTop()
    {
        var (_, viewer) = Create(5, Document(20));
        viewer.ScrollBy(5);

        viewer.SetDocument(Document(20), new MarkdownParser().Parse(Document(20)));

        Assert.AreEqual(0, viewer.ScrollOffset);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RedrawAfterShorterContent_MatchesAFreshDraw()
    {
        var (root, viewer) = Create(3, "A long line of text that fills the row and wraps onto a second line");
        var screen = new ScreenBuffer(30, 3);
        root.Draw(screen);

        viewer.SetDocument("Short", new MarkdownParser().Parse("Short"));
        root.Draw(screen);

        Assert.AreEqual(ScreenBuffer.Render(root, 30, 3).ToString(), screen.ToString());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task IgnoresKeysAndWheel_WhenDisabled()
    {
        var (root, viewer) = Create(6, Document(10));
        viewer.IsEnabled = false;
        string before = ScreenBuffer.Render(root, 30, 6).ToString();

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.DownArrow, false, false, false));
        await viewer.HandleMouseEventAsync(new MouseEvent { Position = new Position(1, 1), WheelDelta = 1 });

        Assert.AreEqual(before, ScreenBuffer.Render(root, 30, 6).ToString());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task IgnoresKeys_WhenItDoesNotHaveFocus()
    {
        var root = new Control(_theme) { ViewSize = new Size(30, 6) };
        var viewer = new MarkdownViewerControl(_theme) { Position = new Position(0, 0), ViewSize = new Size(30, 6) };
        root.AddControl(viewer);
        viewer.SetDocument(Document(10), new MarkdownParser().Parse(Document(10)));
        string before = ScreenBuffer.Render(root, 30, 6).ToString();

        await viewer.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.DownArrow, false, false, false));

        Assert.AreEqual(before, ScreenBuffer.Render(root, 30, 6).ToString());
    }
}

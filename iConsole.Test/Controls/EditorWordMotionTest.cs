using iConsole.Controls;
using iConsole.Controls.Editors;
using iConsole.Data;
using iConsole.Display;
using iConsole.Model;
using iConsole.Services;
using iConsole.Test.Core;
using Moq;

namespace iConsole.Test.Controls;

/// <summary>Ctrl+Left and Ctrl+Right in the text editor: word by word, across line ends, and with Shift a selection by word.</summary>
[TestClass]
public class EditorWordMotionTest
{
    private static IThemeService Theme()
    {
        Mock<IThemeService> m = new();
        m.Setup(x => x.CurrentColorScheme).Returns(new ColorScheme());
        return m.Object;
    }

    private static TextEditorControl NewEditor(string[] lines, long x, long y)
    {
        Window root = new(Theme()) { Position = new Position(0, 0), ViewSize = new Size(80, 25) };
        TextEditorControl editor = new(Theme()) { Position = new Position(0, 0), ViewSize = new Size(40, 5) };
        root.AddControl(editor);
        foreach (string line in lines)
        {
            editor.TextModel.Lines.Add(line);
        }

        editor.OnInitializeLayout();
        editor.Refresh();
        editor.SetFocus();
        editor.ScrollableModel.CursorPosition.X = x;
        editor.ScrollableModel.CursorPosition.Y = y;
        return editor;
    }

    private static Task<bool> Ctrl(TextEditorControl editor, ConsoleKey key, bool shift = false) =>
        editor.HandleKeyEventAsync(new KeyEvent('\0', key, shift, false, true));

    private static (long X, long Y) Cursor(TextEditorControl editor)
        => (editor.ScrollableModel.CursorPosition.X, editor.ScrollableModel.CursorPosition.Y);

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlRight_StepsThroughTheWordsAndPunctuationOfALine()
    {
        TextEditorControl editor = NewEditor(["list.Count()"], 0, 0);
        long[] stops = [4, 5, 10, 12];
        foreach (long stop in stops)
        {
            Assert.IsTrue(await Ctrl(editor, ConsoleKey.RightArrow));
            Assert.AreEqual((stop, 0L), Cursor(editor));
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlLeft_StepsBackThroughTheWordsAndPunctuationOfALine()
    {
        TextEditorControl editor = NewEditor(["list.Count()"], 12, 0);
        long[] stops = [10, 5, 4, 0];
        foreach (long stop in stops)
        {
            Assert.IsTrue(await Ctrl(editor, ConsoleKey.LeftArrow));
            Assert.AreEqual((stop, 0L), Cursor(editor));
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlRight_AtTheEndOfALine_GoesToTheStartOfTheNextLine()
    {
        TextEditorControl editor = NewEditor(["abc", "de"], 3, 0);
        Assert.IsTrue(await Ctrl(editor, ConsoleKey.RightArrow));
        Assert.AreEqual((0L, 1L), Cursor(editor));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlLeft_AtTheStartOfALine_GoesToTheEndOfTheLineAbove()
    {
        TextEditorControl editor = NewEditor(["abc", "de"], 0, 1);
        Assert.IsTrue(await Ctrl(editor, ConsoleKey.LeftArrow));
        Assert.AreEqual((3L, 0L), Cursor(editor));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftRight_SelectsByWord()
    {
        TextEditorControl editor = NewEditor(["alpha beta"], 0, 0);
        Assert.IsTrue(await Ctrl(editor, ConsoleKey.RightArrow, shift: true));
        Assert.IsTrue(editor.HasSelection);
        Assert.AreEqual("alpha ", editor.SelectedText);
        Assert.IsTrue(await Ctrl(editor, ConsoleKey.RightArrow, shift: true));
        Assert.AreEqual("alpha beta", editor.SelectedText, "the second press extends the same selection");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlLeftWithoutShift_ClearsTheSelection()
    {
        TextEditorControl editor = NewEditor(["alpha beta"], 10, 0);
        Assert.IsTrue(await Ctrl(editor, ConsoleKey.LeftArrow, shift: true));
        Assert.AreEqual("beta", editor.SelectedText);
        Assert.IsTrue(await Ctrl(editor, ConsoleKey.LeftArrow));
        Assert.IsFalse(editor.HasSelection);
        Assert.AreEqual((0L, 0L), Cursor(editor), "the plain key moves from the cursor, over the blank, to the start of 'alpha'");
    }
}

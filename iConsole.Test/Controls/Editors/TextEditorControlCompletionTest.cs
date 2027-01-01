using iConsole.Controls.Editors;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls.Editors;

[TestClass]
public class TextEditorControlCompletionTest
{
    private static TextEditorControl NewEditor() => new(new Mock<IThemeService>().Object);

    [TestMethod]
    public void CursorOffset_CountsTheLineFeedsAndTheColumn()
    {
        var editor = NewEditor();
        editor.InsertText("ab\ncd");

        Assert.AreEqual("ab\ncd", editor.AllText);
        Assert.AreEqual(5, editor.CursorOffset);
    }

    [TestMethod]
    public void ReplaceBeforeCursor_ReplacesTheWordBeforeTheCursor()
    {
        var editor = NewEditor();
        editor.InsertText("SEL");

        bool replaced = editor.ReplaceBeforeCursor(3, "SELECT");

        Assert.IsTrue(replaced);
        Assert.AreEqual("SELECT", editor.AllText);
        Assert.AreEqual(6, editor.CursorOffset);
    }

    [TestMethod]
    public void ReplaceBeforeCursor_KeepsTheTextAfterTheCursor()
    {
        var editor = NewEditor();
        editor.InsertText("SEL FROM t");
        editor.ScrollableModel.CursorPosition.X = 3;

        editor.ReplaceBeforeCursor(3, "SELECT");

        Assert.AreEqual("SELECT FROM t", editor.AllText);
        Assert.AreEqual(6, editor.CursorOffset);
    }

    [TestMethod]
    public void ReplaceBeforeCursor_IsUndone_ByUndo()
    {
        var editor = NewEditor();
        editor.InsertText("SEL");
        editor.ReplaceBeforeCursor(3, "SELECT");

        bool undone = editor.Undo();

        Assert.IsTrue(undone);
        Assert.AreEqual("SEL", editor.AllText);
    }

    [TestMethod]
    public void ReplaceBeforeCursor_RefusesMoreCharactersThanAreBeforeTheCursor()
    {
        var editor = NewEditor();
        editor.InsertText("ab");

        Assert.IsFalse(editor.ReplaceBeforeCursor(3, "x"));
        Assert.AreEqual("ab", editor.AllText);
    }

    [TestMethod]
    public void ReplaceBeforeCursor_RefusesAReadOnlyText()
    {
        var editor = NewEditor();
        editor.InsertText("ab");
        editor.IsReadOnly = true;

        Assert.IsFalse(editor.ReplaceBeforeCursor(2, "x"));
        Assert.AreEqual("ab", editor.AllText);
    }
}

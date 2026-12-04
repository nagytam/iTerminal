using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using iConsole.Controls;
using iConsole.Services;
using iConsole.Test.Core;
using iConsole.Data;

namespace iConsole.Controls.Test;

[TestClass]
public class MenuBarTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Constructor_ShouldBeVisible()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new iConsole.Display.ColorScheme());

        var menu = new MenuBar(new MenuItem[] { }, mockTheme.Object);

        Assert.IsTrue(menu.IsVisible);
        Assert.AreEqual("MenuBar", menu.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Draw_ShouldRenderItems()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new iConsole.Display.ColorScheme());

        var items = new[] { new MenuItem("X", null, new MenuItem[] { }, mockTheme.Object) };
        var menu = new MenuBar(items, mockTheme.Object)
        {
            ViewSize = new Size(10, 1),
            Position = new Position(0, 0)
        };

        var buffer = new MockBuffer(new Size(10, 1));
        menu.Draw(buffer);

        Assert.IsTrue(buffer.ContentAsString.Contains("X"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OpenFirstMenu_OpensTheFirstMenuAndTakesTheKeyboard()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new iConsole.Display.ColorScheme());

        var first = new MenuItem("File", null, [new MenuItem("Open", null, [], mockTheme.Object)], mockTheme.Object);
        var second = new MenuItem("Edit", null, [new MenuItem("Copy", null, [], mockTheme.Object)], mockTheme.Object);
        var menu = new MenuBar([first, second], mockTheme.Object);

        menu.OpenFirstMenu();

        Assert.IsTrue(first.IsOpened, "the first menu should open");
        Assert.IsFalse(second.IsOpened, "only the first menu should open");
        Assert.IsTrue(menu.IsModal, "an open menu takes the keyboard");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OpenFirstMenu_WhileAMenuIsOpen_KeepsTheOpenOne()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new iConsole.Display.ColorScheme());

        var first = new MenuItem("File", null, [new MenuItem("Open", null, [], mockTheme.Object)], mockTheme.Object);
        var second = new MenuItem("Edit", null, [new MenuItem("Copy", null, [], mockTheme.Object)], mockTheme.Object);
        var menu = new MenuBar([first, second], mockTheme.Object);
        second.OpenMenu();

        menu.OpenFirstMenu();

        Assert.IsTrue(second.IsOpened, "an open menu should stay open");
        Assert.IsFalse(first.IsOpened, "the first menu should not replace it");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OpenMenuWithHotKey_OpensTheMenuWithThatLetter()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new iConsole.Display.ColorScheme());

        var edit = new MenuItem("Edit", null, [new MenuItem("Copy", null, [], mockTheme.Object)], mockTheme.Object) { HotKeyChar = 'E' };
        var help = new MenuItem("Help", null, [new MenuItem("Help", null, [], mockTheme.Object)], mockTheme.Object) { HotKeyChar = 'H' };
        var menu = new MenuBar([edit, help], mockTheme.Object);

        Assert.IsTrue(menu.OpenMenuWithHotKey('h'), "the letter should match case-insensitively");

        Assert.IsTrue(help.IsOpened, "the Help menu should open");
        Assert.IsFalse(edit.IsOpened, "only the matching menu should open");
        Assert.IsTrue(menu.IsModal, "an open menu takes the keyboard");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OpenMenuWithHotKey_UnknownLetterOrOpenMenu_DoesNothing()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new iConsole.Display.ColorScheme());

        var edit = new MenuItem("Edit", null, [new MenuItem("Copy", null, [], mockTheme.Object)], mockTheme.Object) { HotKeyChar = 'E' };
        var help = new MenuItem("Help", null, [new MenuItem("Help", null, [], mockTheme.Object)], mockTheme.Object) { HotKeyChar = 'H' };
        var menu = new MenuBar([edit, help], mockTheme.Object);

        Assert.IsFalse(menu.OpenMenuWithHotKey('Z'), "a letter no menu has should not open anything");

        edit.OpenMenu();
        Assert.IsFalse(menu.OpenMenuWithHotKey('H'), "an open menu should not be replaced");
        Assert.IsTrue(edit.IsOpened, "the open menu should stay open");
        Assert.IsFalse(help.IsOpened, "the Help menu should not open");
    }
}

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls.Test;

/// <summary>A submenu of a drop-down opens beside the entry it hangs from, not over the top of its parent.</summary>
[TestClass]
public class MenuSubmenuPlacementTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void SubmenuOpensBesideItsEntryAndNotAtTheParentsTop()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());

        var inner = new MenuItem("Inner", null, [], mockTheme.Object);
        var submenu = new MenuItem("Sub", null, [inner], mockTheme.Object);
        var file = new MenuItem("File", null, [new MenuItem("Open", null, [], mockTheme.Object), submenu], mockTheme.Object);
        var menu = new iConsole.Controls.MenuBar([file], mockTheme.Object) { ViewSize = new Size(80, 24), Position = new Position(0, 0) };

        file.OpenMenu();
        submenu.OpenMenu();

        // "Sub" is the second entry: its row is 2 (the border is row 0), so the submenu's top border sits on row 1.
        Assert.AreEqual(1, submenu.Position.Y, "the submenu's first entry is level with the entry it opened from");
        Assert.AreEqual(file.ViewSize.Width - 1, submenu.Position.X, "the submenu opens to the right of its parent");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SubmenuNearTheBottomOfTheScreenMovesUpSoItFits()
    {
        var mockTheme = new Mock<IThemeService>();
        mockTheme.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());

        // On a 12-row screen the drop-down shows 9 entries, and "Sub" (the ninth) would open at row 9 with 7 rows: off the bottom.
        var submenu = new MenuItem("Sub", null, [.. Enumerable.Range(0, 5).Select(i => new MenuItem($"Inner {i}", null, [], mockTheme.Object))], mockTheme.Object);
        var file = new MenuItem("File", null, [.. Enumerable.Range(0, 8).Select(i => new MenuItem($"Entry {i}", null, [], mockTheme.Object)), submenu, new MenuItem("Last", null, [], mockTheme.Object)], mockTheme.Object);
        var menu = new iConsole.Controls.MenuBar([file], mockTheme.Object) { ViewSize = new Size(80, 12), Position = new Position(0, 0) };

        file.OpenMenu();
        submenu.OpenMenu();

        long bottom = submenu.AbsolutePosition.Y + submenu.ViewSize.Height;
        Assert.IsTrue(bottom <= 12, $"the submenu's bottom border (row {bottom}) stays on the screen");
        Assert.IsTrue(submenu.AbsolutePosition.Y >= 1, "the submenu moves up but stays below the menu bar");
    }
}

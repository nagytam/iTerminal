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
}

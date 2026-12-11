using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Model;
using iConsole.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Linq;

namespace iConsole.Controls.Test;

[TestClass]
public class ListBoxReorderTest
{
    private static Mock<IThemeService> ThemeMock()
    {
        var m = new Mock<IThemeService>();
        m.Setup(x => x.CurrentColorScheme).Returns(new ColorScheme());
        return m;
    }

    private static (ListBox<string> List, ConcurrentObservableCollection<string> Items) Make(bool reorderable, params string[] values)
    {
        var items = new ConcurrentObservableCollection<string>();
        foreach (var value in values)
        {
            items.Add(value);
        }
        var list = new ListBox<string>(new ListBoxModel<string>(items), ThemeMock().Object) { Reorderable = reorderable };
        list.UpdateModel();
        return (list, items);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MoveCursorItem_MovesTheItemDownAndKeepsTheCursorOnIt()
    {
        var (list, items) = Make(true, "a", "b", "c");
        list.ScrollableModel.CursorPosition.Y = 0;

        Assert.IsTrue(list.MoveCursorItem(1));

        CollectionAssert.AreEqual(new[] { "b", "a", "c" }, items.ToList());
        Assert.AreEqual(1, (int)list.ScrollableModel.CursorPosition.Y);
        Assert.AreEqual("a", list.ListModel.ListItems[(int)list.ScrollableModel.CursorPosition.Y].Item);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MoveCursorItem_DoesNothingAtTheEdgesOrWhenNotReorderable()
    {
        var (list, items) = Make(true, "a", "b");
        list.ScrollableModel.CursorPosition.Y = 0;
        Assert.IsFalse(list.MoveCursorItem(-1));
        CollectionAssert.AreEqual(new[] { "a", "b" }, items.ToList());

        var (fixedList, fixedItems) = Make(false, "a", "b");
        fixedList.ScrollableModel.CursorPosition.Y = 0;
        Assert.IsFalse(fixedList.MoveCursorItem(1));
        CollectionAssert.AreEqual(new[] { "a", "b" }, fixedItems.ToList());
    }
}

using iConsole.Data;
using iConsole.Model;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iConsole.Test.Model;

[TestClass]
public class ListBoxModelTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Initialize_PopulatesListItems_WhenUpdated()
    {
        var items = new ConcurrentObservableCollection<string> { "item-1", "item-2" };
        var model = new ListBoxModel<string>(items);

        model.UpdateListItems();

        Assert.AreEqual(2, model.ListItems.Count);
        Assert.AreEqual("item-1", model.ListItems[0].Item);
        Assert.AreEqual("item-2", model.ListItems[1].Item);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CollectionChanged_DefersRefreshUntilUpdateListItems()
    {
        var items = new ConcurrentObservableCollection<string> { "item-1" };
        IListBoxModel<string> model = new ListBoxModel<string>(items);
        model.UpdateListItems();

        items.Add("item-2");

        Assert.IsTrue(model.HasPendingUpdate);
        Assert.AreEqual(1, model.ListItems.Count);

        model.UpdateListItems();

        Assert.IsFalse(model.HasPendingUpdate);
        Assert.AreEqual(2, model.ListItems.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MoveItemPast_PutsTheItemOnTheSideTheNeighbourIsOn()
    {
        var items = new ConcurrentObservableCollection<string> { "a", "b", "c" };
        IListBoxModel<string> model = new ListBoxModel<string>(items);
        model.UpdateListItems();

        Assert.IsTrue(model.MoveItemPast("a", "b"));
        CollectionAssert.AreEqual(new[] { "b", "a", "c" }, items.ToList());

        Assert.IsTrue(model.MoveItemPast("c", "a"));
        CollectionAssert.AreEqual(new[] { "b", "c", "a" }, items.ToList());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MoveItemPast_ReturnsFalseForAnItemNotInTheCollection()
    {
        var items = new ConcurrentObservableCollection<string> { "a", "b" };
        IListBoxModel<string> model = new ListBoxModel<string>(items);

        Assert.IsFalse(model.MoveItemPast("x", "a"));
        Assert.IsFalse(model.MoveItemPast("a", "a"));
        CollectionAssert.AreEqual(new[] { "a", "b" }, items.ToList());
    }
}

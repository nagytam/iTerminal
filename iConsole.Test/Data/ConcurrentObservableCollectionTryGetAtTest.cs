using iConsole.Data;

namespace iConsole.Test.Data;

[TestClass]
public class ConcurrentObservableCollectionTryGetAtTest
{
    [TestMethod]
    public void TryGetAt_ReturnsTheItemInRange_AndFalseOutOfRange()
    {
        var rows = new ConcurrentObservableCollection<string> { "a", "b" };

        Assert.IsTrue(rows.TryGetAt(1, out string? item));
        Assert.AreEqual("b", item);
        Assert.IsFalse(rows.TryGetAt(2, out _));
        Assert.IsFalse(rows.TryGetAt(-1, out _));
    }

    [TestMethod]
    public void TryGetAt_DoesNotThrow_WhenAnotherThreadShrinksTheCollection()
    {
        // The table checked the count, then read the row: a Clear between the two used to throw.
        for (int round = 0; round < 200; round++)
        {
            var rows = new ConcurrentObservableCollection<int>(Enumerable.Range(0, 1000));
            var clearing = Task.Run(() => rows.Clear());
            for (int index = 0; index < 1000; index++)
            {
                _ = rows.TryGetAt(index, out _);
            }
            clearing.Wait();
        }
    }
}

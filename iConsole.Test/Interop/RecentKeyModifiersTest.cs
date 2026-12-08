using iConsole.Data;
using iConsole.Interop;

namespace iConsole.Test.Interop;

[TestClass]
public class RecentKeyModifiersTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Current_FollowsTheModifiersOfTheLastKeyRecorded()
    {
        RecentKeyModifiers.Record(new KeyEvent('\0', ConsoleKey.G, shift: false, alt: false, control: true));
        Assert.AreEqual((Shift: false, Control: true, Alt: false), RecentKeyModifiers.Current);

        RecentKeyModifiers.Record(new KeyEvent('a', ConsoleKey.A, shift: false, alt: false, control: false));
        Assert.AreEqual((Shift: false, Control: false, Alt: false), RecentKeyModifiers.Current);
    }
}

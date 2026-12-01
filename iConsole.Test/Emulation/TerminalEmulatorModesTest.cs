using iConsole.Emulation;

namespace iConsole.Test.Emulation;

[TestClass]
public class TerminalEmulatorModesTest
{
    private static string Text(TerminalEmulator emulator, int row) =>
        new string(emulator.Screen[row].Select(c => c.Character).ToArray()).TrimEnd();

    [TestMethod]
    public void Mode47_SwitchesWithoutClearing_AndKeepsPrimaryContents()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("main");
        emulator.Feed("\u001b[?47h");
        Assert.IsTrue(emulator.Snapshot().AlternateBuffer);
        Assert.AreEqual("", Text(emulator, 0), "the alternate buffer starts blank");
        emulator.Feed("\u001b[?47l");
        Assert.IsFalse(emulator.Snapshot().AlternateBuffer);
        Assert.AreEqual("main", Text(emulator, 0));
    }

    [TestMethod]
    public void Mode1047_ClearsTheAlternateBufferOnEntryAndAgainOnLeaving()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("\u001b[?1047hALT");
        Assert.AreEqual("ALT", Text(emulator, 0));
        emulator.Feed("\u001b[?1047l");
        emulator.Feed("\u001b[?1047h");
        Assert.AreEqual("", Text(emulator, 0), "the alternate buffer was cleared when it was left");
    }

    [TestMethod]
    public void Mode1049_SavesTheCursorAndPen_AndRestoresThemOnLeaving()
    {
        var emulator = new TerminalEmulator(6, 3);
        emulator.Feed("\u001b[2;3H\u001b[1m");
        emulator.Feed("\u001b[?1049h");
        Assert.AreEqual((1, 2), (emulator.CursorRow, emulator.CursorColumn), "entering the alternate buffer keeps the cursor");
        emulator.Feed("\u001b[?1049l");
        Assert.AreEqual((1, 2), (emulator.CursorRow, emulator.CursorColumn));
        emulator.Feed("x");
        Assert.AreEqual(iConsole.Helper.SgrAttribute.Bold, emulator.Screen[1][2].Attributes);
    }

    [TestMethod]
    public void Mode1049_KeepsThePrimaryContentsAndScrollRegion()
    {
        var emulator = new TerminalEmulator(6, 4);
        emulator.Feed("\u001b[2;3r");
        emulator.Feed("main\r\nline");
        emulator.Feed("\u001b[?1049hwork\u001b[?1049l");
        Assert.AreEqual("main", Text(emulator, 0));
        Assert.AreEqual("line", Text(emulator, 1));
        var snapshot = emulator.Snapshot();
        Assert.AreEqual((1, 2), (snapshot.ScrollTop, snapshot.ScrollBottom));
    }

    [TestMethod]
    public void Mode6_OriginModeSetHomesTheCursorToTheRegion()
    {
        var emulator = new TerminalEmulator(6, 6);
        emulator.Feed("\u001b[3;5r\u001b[4;2H");
        emulator.Feed("\u001b[?6h");
        Assert.AreEqual((2, 0), (emulator.CursorRow, emulator.CursorColumn));
        Assert.IsTrue(emulator.Snapshot().OriginMode);
    }

    [TestMethod]
    public void Mode7_AutowrapIsOnByDefault()
    {
        var emulator = new TerminalEmulator(2, 2);
        emulator.Feed("abc");
        Assert.AreEqual("c", Text(emulator, 1));
        Assert.IsTrue(emulator.Snapshot().Autowrap);
    }

    [TestMethod]
    public void Mode25_CursorVisibilityIsOnByDefaultAndTogglesAlone()
    {
        var emulator = new TerminalEmulator(4, 2);
        Assert.IsTrue(emulator.IsCursorVisible);
        emulator.Feed("\u001b[?25l");
        Assert.IsFalse(emulator.IsCursorVisible);
        Assert.IsFalse(emulator.Snapshot().CursorVisible);
    }

    [TestMethod]
    public void OtherPrivateModes_AreIgnored()
    {
        var emulator = new TerminalEmulator(4, 2);
        var before = emulator.Snapshot();
        emulator.Feed("\u001b[?1000h\u001b[?2004h");
        Assert.AreEqual(before, emulator.Snapshot());
    }
}

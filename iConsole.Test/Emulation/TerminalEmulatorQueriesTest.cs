using iConsole.Emulation;

namespace iConsole.Test.Emulation;

/// <summary>The questions a program asks the terminal (cursor position, device attributes) and the mode that changes the arrow keys.</summary>
[TestClass]
public class TerminalEmulatorQueriesTest
{
    [TestMethod]
    public void CursorPositionRequest_AnswersWithTheOneBasedRowAndColumn()
    {
        var emulator = new TerminalEmulator(10, 5);
        emulator.Feed("ab\r\ncd");
        emulator.Feed("\u001b[6n");

        Assert.AreEqual("\u001b[2;3R", emulator.TakeResponses());
    }

    [TestMethod]
    public void CursorPositionRequest_IsRelativeToTheTopMarginInOriginMode()
    {
        var emulator = new TerminalEmulator(10, 6);
        emulator.Feed("\u001b[3;5r\u001b[?6h");
        emulator.Feed("\u001b[2;4H\u001b[6n");

        Assert.AreEqual("\u001b[2;4R", emulator.TakeResponses(), "row 2 counts from the top margin on row 3");
    }

    [TestMethod]
    public void DeviceStatusRequest_AnswersThatTheTerminalIsReady()
    {
        var emulator = new TerminalEmulator(10, 5);
        emulator.Feed("\u001b[5n");

        Assert.AreEqual("\u001b[0n", emulator.TakeResponses());
    }

    [TestMethod]
    public void PrimaryAndSecondaryDeviceAttributes_AreAnswered()
    {
        var emulator = new TerminalEmulator(10, 5);
        emulator.Feed("\u001b[c\u001b[0c\u001b[>c");

        var answers = emulator.TakeResponses();
        StringAssert.Contains(answers, "\u001b[?62;22c");
        Assert.AreEqual(2, answers.Split("\u001b[?62;22c").Length - 1);
        StringAssert.Contains(answers, "\u001b[>0;95;0c");
    }

    [TestMethod]
    public void Responses_AreReturnedOnceInOrder()
    {
        var emulator = new TerminalEmulator(10, 5);
        emulator.Feed("\u001b[5n\u001b[6n");

        Assert.AreEqual("\u001b[0n\u001b[1;1R", emulator.TakeResponses());
        Assert.AreEqual(string.Empty, emulator.TakeResponses(), "reading clears them");
    }

    [TestMethod]
    public void Queries_DoNotChangeTheScreen()
    {
        var emulator = new TerminalEmulator(10, 5);
        emulator.Feed("ab\u001b[6n\u001b[c");

        Assert.AreEqual(2, emulator.CursorColumn);
        Assert.AreEqual("ab", new string(emulator.Screen[0].Take(2).Select(c => c.Character).ToArray()));
    }

    [TestMethod]
    public void ApplicationCursorKeys_FollowModeOneAndItsReset()
    {
        var emulator = new TerminalEmulator(10, 5);
        Assert.IsFalse(emulator.ApplicationCursorKeys);

        emulator.Feed("\u001b[?1h");
        Assert.IsTrue(emulator.ApplicationCursorKeys);

        emulator.Feed("\u001b[?1l");
        Assert.IsFalse(emulator.ApplicationCursorKeys);
    }
}

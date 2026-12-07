using iConsole.Data;
using iConsole.Inputs;
using iConsole.Inputs.Windows.Data;
using iConsole.Inputs.Windows.Jobs;

namespace iConsole.Inputs.Windows.Test;

/// <summary>
/// The console key a Windows key record names. The file panel's letter and digit chords, Ctrl+letter menu mnemonics, Tab,
/// Backspace and Delete all compare ConsoleKey, so a record that names no key silently loses them.
/// </summary>
[TestClass]
public class WindowsKeyNamesTest
{
    private static KEY_EVENT_RECORD Down(ushort virtualKey, char unicodeChar = '\0', int controlState = 0) => new()
    {
        bKeyDown = true,
        wRepeatCount = 1,
        wVirtualKeyCode = virtualKey,
        UnicodeChar = unicodeChar,
        dwControlKeyState = controlState,
    };

    private static KeyEvent MapSingle(KEY_EVENT_RECORD record)
    {
        List<KeyEvent> events = [.. MouseEventPublisherJob.MapKeyRecord(record, new KeyRepeatTracker())];
        Assert.AreEqual(1, events.Count);
        return events[0];
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow((ushort)0x41, 'a', ConsoleKey.A)]
    [DataRow((ushort)0x5A, 'z', ConsoleKey.Z)]
    [DataRow((ushort)0x30, '0', ConsoleKey.D0)]
    [DataRow((ushort)0x39, '9', ConsoleKey.D9)]
    [DataRow((ushort)0x60, '0', ConsoleKey.NumPad0)]
    [DataRow((ushort)0x08, '\b', ConsoleKey.Backspace)]
    [DataRow((ushort)0x09, '\t', ConsoleKey.Tab)]
    [DataRow((ushort)0x2D, '\0', ConsoleKey.Insert)]
    [DataRow((ushort)0x2E, '\0', ConsoleKey.Delete)]
    [DataRow((ushort)0xBD, '-', ConsoleKey.OemMinus)]
    [DataRow((ushort)0x74, '\0', ConsoleKey.F5)]
    public void KeyDown_NamesTheConsoleKeyOfItsVirtualKey(ushort virtualKey, char unicodeChar, ConsoleKey expected)
    {
        Assert.AreEqual(expected, MapSingle(Down(virtualKey, unicodeChar)).ConsoleKey);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CtrlLetter_IsTheLetterWithControl_AndItsControlCharacter()
    {
        // Ctrl+F arrives as the control character 0x06 together with the F key.
        var keyEvent = MapSingle(Down(0x46, '\x06', KEY_EVENT_RECORD.LEFT_CTRL_PRESSED));

        Assert.AreEqual(ConsoleKey.F, keyEvent.ConsoleKey);
        Assert.IsTrue(keyEvent.Control);
        Assert.IsFalse(keyEvent.Alt);
        Assert.AreEqual('\x06', keyEvent.KeyChar);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CtrlSpace_IsTheSpacebarWithControl()
    {
        var keyEvent = MapSingle(Down(0x20, '\0', KEY_EVENT_RECORD.LEFT_CTRL_PRESSED));

        Assert.AreEqual(ConsoleKey.Spacebar, keyEvent.ConsoleKey);
        Assert.IsTrue(keyEvent.Control);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AltLetter_WithoutACharacter_StillCarriesTheLetter()
    {
        var lower = MapSingle(Down(0x46, '\0', KEY_EVENT_RECORD.LEFT_ALT_PRESSED));
        Assert.AreEqual(ConsoleKey.F, lower.ConsoleKey);
        Assert.IsTrue(lower.Alt);
        Assert.AreEqual('f', lower.KeyChar);

        var upper = MapSingle(Down(0x46, '\0', KEY_EVENT_RECORD.LEFT_ALT_PRESSED | KEY_EVENT_RECORD.SHIFT_PRESSED));
        Assert.AreEqual('F', upper.KeyChar);
        Assert.IsTrue(upper.Shift);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow((ushort)0x10)]  // SHIFT
    [DataRow((ushort)0x11)]  // CONTROL
    [DataRow((ushort)0x12)]  // MENU (Alt)
    [DataRow((ushort)0xA0)]  // LSHIFT
    [DataRow((ushort)0xA3)]  // RCONTROL
    [DataRow((ushort)0xA5)]  // RMENU
    [DataRow((ushort)0x5B)]  // LWIN
    [DataRow((ushort)0x14)]  // CAPITAL
    public void KeyDown_OfAModifierAlone_IsNotInput(ushort virtualKey)
    {
        // A modifier on its own reached the controls as an unhandled key, and beeped.
        List<KeyEvent> events = [.. MouseEventPublisherJob.MapKeyRecord(Down(virtualKey, '\0', KEY_EVENT_RECORD.SHIFT_PRESSED), new KeyRepeatTracker())];

        Assert.AreEqual(0, events.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void KeyDown_OfAnArrow_CarriesNoCharacter()
    {
        // A space here would be typed into an active type-to-search filter, and sent to an embedded shell.
        var keyEvent = MapSingle(Down(0x25));

        Assert.AreEqual(ConsoleKey.LeftArrow, keyEvent.ConsoleKey);
        Assert.AreEqual('\0', keyEvent.KeyChar);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void KeyUp_OfAnArrow_IsStillReportedAsARelease()
    {
        // The release is dropped before the controls by the consumer; the mapping still reports it.
        var up = new KEY_EVENT_RECORD { bKeyDown = false, wRepeatCount = 1, wVirtualKeyCode = 0x25, UnicodeChar = '\0' };

        var keyEvent = MapSingle(up);

        Assert.AreEqual(ConsoleKey.LeftArrow, keyEvent.ConsoleKey);
        Assert.AreEqual(KeyPressType.Up, keyEvent.KeyPressType);
    }
}

using iTerminal.Presentation.Controls.Terminals;
using System.Text;
using iConsole.Data;
using iTerminal.Core.Controls.Terminals;

namespace iTerminal.Core.Controls.Terminals.Test;

[TestClass]
public class TerminalKeyEncoderTest
{
    private static string Encode(KeyEvent keyEvent) =>
        TerminalKeyEncoder.Encode(keyEvent) is { } bytes ? Encoding.UTF8.GetString(bytes) : "<null>";

    private static KeyEvent Key(ConsoleKey key, bool shift = false, bool alt = false, bool control = false, char keyChar = '\0') =>
        new(keyChar, key, shift, alt, control);

    [TestMethod]
    public void Enter_Tab_Escape_Backspace()
    {
        Assert.AreEqual("\r", Encode(Key(ConsoleKey.Enter, keyChar: '\r')));
        Assert.AreEqual("\t", Encode(Key(ConsoleKey.Tab, keyChar: '\t')));
        Assert.AreEqual("\u001b[Z", Encode(Key(ConsoleKey.Tab, shift: true)));
        Assert.AreEqual("\u001b", Encode(Key(ConsoleKey.Escape, keyChar: '\u001b')));
        Assert.AreEqual("\u007f", Encode(Key(ConsoleKey.Backspace, keyChar: '\b')));
    }

    [TestMethod]
    public void CursorKeys_UseTheCsiForm_AndModifiersAddAParameter()
    {
        Assert.AreEqual("\u001b[A", Encode(Key(ConsoleKey.UpArrow)));
        Assert.AreEqual("\u001b[D", Encode(Key(ConsoleKey.LeftArrow)));
        Assert.AreEqual("\u001b[1;2C", Encode(Key(ConsoleKey.RightArrow, shift: true)));
        Assert.AreEqual("\u001b[1;5B", Encode(Key(ConsoleKey.DownArrow, control: true)));
        Assert.AreEqual("\u001b[1;6A", Encode(Key(ConsoleKey.UpArrow, shift: true, control: true)));
    }

    [TestMethod]
    public void EditingKeys_UseTildeCodes()
    {
        Assert.AreEqual("\u001b[2~", Encode(Key(ConsoleKey.Insert)));
        Assert.AreEqual("\u001b[3~", Encode(Key(ConsoleKey.Delete)));
        Assert.AreEqual("\u001b[5~", Encode(Key(ConsoleKey.PageUp)));
        Assert.AreEqual("\u001b[6;5~", Encode(Key(ConsoleKey.PageDown, control: true)));
        Assert.AreEqual("\u001b[H", Encode(Key(ConsoleKey.Home)));
        Assert.AreEqual("\u001b[F", Encode(Key(ConsoleKey.End)));
    }

    [TestMethod]
    public void FunctionKeys()
    {
        Assert.AreEqual("\u001bOP", Encode(Key(ConsoleKey.F1)));
        Assert.AreEqual("\u001bOS", Encode(Key(ConsoleKey.F4)));
        Assert.AreEqual("\u001b[1;2P", Encode(Key(ConsoleKey.F1, shift: true)));
        Assert.AreEqual("\u001b[15~", Encode(Key(ConsoleKey.F5)));
        Assert.AreEqual("\u001b[24~", Encode(Key(ConsoleKey.F12)));
    }

    [TestMethod]
    public void ControlLetters_AreTheirAlphabetPosition()
    {
        Assert.AreEqual("\u0003", Encode(Key(ConsoleKey.C, control: true)));
        Assert.AreEqual("\u0001", Encode(Key(ConsoleKey.A, control: true)));
        Assert.AreEqual("\u001a", Encode(Key(ConsoleKey.Z, control: true)));
        Assert.AreEqual("\u0000", Encode(Key(ConsoleKey.Spacebar, control: true)));
    }

    [TestMethod]
    public void Alt_SendsEscapeBeforeTheCharacter()
    {
        Assert.AreEqual("\u001bx", Encode(Key(ConsoleKey.X, alt: true, keyChar: 'x')));
    }

    [TestMethod]
    public void PrintableCharacters_AreUtf8()
    {
        Assert.AreEqual("é", Encode(Key(ConsoleKey.E, keyChar: 'é')));
        Assert.AreEqual("中", Encode(Key(ConsoleKey.D0, keyChar: '中')));
    }

    [TestMethod]
    public void KeysWithNoMeaning_AreNotEncoded()
    {
        Assert.AreEqual("<null>", Encode(Key(ConsoleKey.Pause)));
        Assert.AreEqual("<null>", Encode(Key(ConsoleKey.Applications)));
    }

    [TestMethod]
    public void ApplicationCursorKeys_SendTheSs3FormWithoutModifiers_AndCsiWithThem()
    {
        Assert.AreEqual("\u001bOA", Encoding.UTF8.GetString(TerminalKeyEncoder.Encode(Key(ConsoleKey.UpArrow), applicationCursorKeys: true)!));
        Assert.AreEqual("\u001bOH", Encoding.UTF8.GetString(TerminalKeyEncoder.Encode(Key(ConsoleKey.Home), applicationCursorKeys: true)!));
        Assert.AreEqual("\u001b[1;5A", Encoding.UTF8.GetString(TerminalKeyEncoder.Encode(Key(ConsoleKey.UpArrow, control: true), applicationCursorKeys: true)!));
        Assert.AreEqual("\u001b[B", Encoding.UTF8.GetString(TerminalKeyEncoder.Encode(Key(ConsoleKey.DownArrow))!), "the normal mode is unchanged");
    }
}

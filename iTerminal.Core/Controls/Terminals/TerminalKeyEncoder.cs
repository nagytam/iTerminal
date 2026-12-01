using System.Text;
using iConsole.Data;

namespace iTerminal.Core.Controls.Terminals;

/// <summary>
/// Turns a key press into the bytes a program on a terminal reads: the xterm sequences that the emulator understands.
/// It is pure, so the keys can be tested without a process. Cursor keys always use the normal (CSI) form, because the
/// emulator ignores the application cursor mode.
/// </summary>
public static class TerminalKeyEncoder
{
    private static readonly byte[] Enter = "\r"u8.ToArray();
    private static readonly byte[] Tab = "\t"u8.ToArray();
    private static readonly byte[] BackTab = "\u001b[Z"u8.ToArray();
    private static readonly byte[] Escape = [0x1b];
    private static readonly byte[] Delete = [0x7f];

    /// <summary>The bytes for the key, or null when the key has no meaning in a terminal.</summary>
    public static byte[]? Encode(KeyEvent keyEvent)
    {
        ArgumentNullException.ThrowIfNull(keyEvent);

        var modifiers = 1 + (keyEvent.Shift ? 1 : 0) + (keyEvent.Alt ? 2 : 0) + (keyEvent.Control ? 4 : 0);
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.Enter: return Enter;
            case ConsoleKey.Tab: return keyEvent.Shift ? BackTab : Tab;
            case ConsoleKey.Escape: return Escape;
            case ConsoleKey.Backspace: return keyEvent.Alt ? [0x1b, 0x7f] : Delete;
            case ConsoleKey.UpArrow: return Csi('A', modifiers);
            case ConsoleKey.DownArrow: return Csi('B', modifiers);
            case ConsoleKey.RightArrow: return Csi('C', modifiers);
            case ConsoleKey.LeftArrow: return Csi('D', modifiers);
            case ConsoleKey.Home: return Csi('H', modifiers);
            case ConsoleKey.End: return Csi('F', modifiers);
            case ConsoleKey.Insert: return Tilde(2, modifiers);
            case ConsoleKey.Delete: return Tilde(3, modifiers);
            case ConsoleKey.PageUp: return Tilde(5, modifiers);
            case ConsoleKey.PageDown: return Tilde(6, modifiers);
            case ConsoleKey.F1: return FunctionKey('P', modifiers);
            case ConsoleKey.F2: return FunctionKey('Q', modifiers);
            case ConsoleKey.F3: return FunctionKey('R', modifiers);
            case ConsoleKey.F4: return FunctionKey('S', modifiers);
            case ConsoleKey.F5: return Tilde(15, modifiers);
            case ConsoleKey.F6: return Tilde(17, modifiers);
            case ConsoleKey.F7: return Tilde(18, modifiers);
            case ConsoleKey.F8: return Tilde(19, modifiers);
            case ConsoleKey.F9: return Tilde(20, modifiers);
            case ConsoleKey.F10: return Tilde(21, modifiers);
            case ConsoleKey.F11: return Tilde(23, modifiers);
            case ConsoleKey.F12: return Tilde(24, modifiers);
        }

        if (keyEvent.Control && !keyEvent.Alt && TryControlCharacter(keyEvent, out var control))
        {
            return [control];
        }

        var character = keyEvent.KeyChar;
        if (character == '\0' || char.IsControl(character))
        {
            return null;
        }

        // Alt sends the character after an escape, as the xterm family does with meta.
        var text = Encoding.UTF8.GetBytes(character.ToString());
        return keyEvent.Alt ? [0x1b, .. text] : text;
    }

    /// <summary>Ctrl+letter is the letter's position in the alphabet, and Ctrl+Space is NUL.</summary>
    private static bool TryControlCharacter(KeyEvent keyEvent, out byte control)
    {
        if (keyEvent.ConsoleKey is >= ConsoleKey.A and <= ConsoleKey.Z)
        {
            control = (byte)(keyEvent.ConsoleKey - ConsoleKey.A + 1);
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.Spacebar)
        {
            control = 0;
            return true;
        }

        control = 0;
        return false;
    }

    private static byte[] Csi(char final, int modifiers) =>
        modifiers == 1
            ? [0x1b, (byte)'[', (byte)final]
            : Encoding.ASCII.GetBytes($"\u001b[1;{modifiers}{final}");

    private static byte[] Tilde(int code, int modifiers) =>
        modifiers == 1
            ? Encoding.ASCII.GetBytes($"\u001b[{code}~")
            : Encoding.ASCII.GetBytes($"\u001b[{code};{modifiers}~");

    private static byte[] FunctionKey(char final, int modifiers) =>
        modifiers == 1
            ? Encoding.ASCII.GetBytes($"\u001bO{final}")
            : Encoding.ASCII.GetBytes($"\u001b[1;{modifiers}{final}");
}

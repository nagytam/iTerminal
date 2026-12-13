using iConsole.Controls;
using iConsole.Data;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Moves Tab and Shift+Tab between fields by hand: in a dialog over a dialog it does not reach them by itself.</summary>
internal static class TabCycle
{
    public static bool Handle(KeyEvent keyEvent, params IControl[] fields)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down || keyEvent.ConsoleKey != ConsoleKey.Tab || keyEvent.Control || keyEvent.Alt)
        {
            return false;
        }
        var at = Array.FindIndex(fields, field => field.IsFocused);
        fields[at < 0 ? 0 : (at + (keyEvent.Shift ? fields.Length - 1 : 1)) % fields.Length].SetFocus();
        return true;
    }
}

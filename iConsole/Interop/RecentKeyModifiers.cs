using iConsole.Data;

namespace iConsole.Interop;

/// <summary>
/// The modifier keys of the most recent key event. Hosts without a physical keyboard query (Linux) only know the
/// modifiers from a key that was pressed: a terminal sends nothing for a modifier held on its own.
/// </summary>
public static class RecentKeyModifiers
{
    private static readonly Lock Gate = new();
    private static (bool Shift, bool Control, bool Alt) _current;

    /// <summary>The modifiers of the last key event received; none before the first key.</summary>
    public static (bool Shift, bool Control, bool Alt) Current
    {
        get
        {
            lock (Gate)
            {
                return _current;
            }
        }
    }

    /// <summary>Remembers the modifiers of a key event that has just arrived.</summary>
    public static void Record(KeyEvent keyEvent)
    {
        lock (Gate)
        {
            _current = (keyEvent.Shift, keyEvent.Control, keyEvent.Alt);
        }
    }
}

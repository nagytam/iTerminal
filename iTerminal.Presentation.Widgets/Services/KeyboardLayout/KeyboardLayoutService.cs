using System.Globalization;
using System.Runtime.InteropServices;

namespace iTerminal.Presentation.Widgets.Services.KeyboardLayout;

/// <summary>One keyboard layout installed in the system, identified by its handle (HKL) and named by its language, such as <c>EN-US</c>.</summary>
public sealed record KeyboardLayout(nint Handle, string Name);

/// <summary>
/// The keyboard input language of the window that has the focus, and the layouts installed in the system. Windows only:
/// elsewhere <see cref="IsSupported"/> is false and no layout is listed.
/// </summary>
public interface IKeyboardLayoutService
{
    bool IsSupported { get; }

    /// <summary>The layout the focused window types with, or null when it cannot be read.</summary>
    KeyboardLayout? Active();

    /// <summary>Every installed layout, in the order the system lists them.</summary>
    IReadOnlyList<KeyboardLayout> Installed();

    /// <summary>Asks the focused window to switch to the layout. False when there is no window to ask.</summary>
    bool Activate(KeyboardLayout layout);
}

/// <summary>The Windows keyboard layout of the focused window, read and switched through user32.</summary>
public sealed class KeyboardLayoutService : IKeyboardLayoutService
{
    /// <summary>The message the shell posts to change a window's input language (WM_INPUTLANGCHANGEREQUEST).</summary>
    private const uint InputLanguageChangeRequest = 0x0050;

    public bool IsSupported => OperatingSystem.IsWindows();

    public KeyboardLayout? Active()
    {
        if (!IsSupported)
        {
            return null;
        }

        nint window = NativeGetForegroundWindow();
        if (window == 0)
        {
            return null;
        }

        uint thread = NativeGetWindowThreadProcessId(window, out _);
        nint handle = thread == 0 ? 0 : NativeGetKeyboardLayout(thread);
        return handle == 0 ? null : Describe(handle);
    }

    public IReadOnlyList<KeyboardLayout> Installed()
    {
        if (!IsSupported)
        {
            return [];
        }

        int count = NativeGetKeyboardLayoutList(0, null);
        if (count <= 0)
        {
            return [];
        }

        var handles = new nint[count];
        count = NativeGetKeyboardLayoutList(count, handles);
        return handles.Take(Math.Max(count, 0)).Select(Describe).ToList();
    }

    public bool Activate(KeyboardLayout layout)
    {
        if (!IsSupported)
        {
            return false;
        }

        nint window = NativeGetForegroundWindow();
        return window != 0 && NativePostMessage(window, InputLanguageChangeRequest, 0, layout.Handle);
    }

    /// <summary>Names a layout handle: its low word is the language identifier of the layout.</summary>
    public static KeyboardLayout Describe(nint handle) =>
        new(handle, LanguageName((int)(handle & 0xFFFF)));

    /// <summary>The culture name of a language identifier in upper case, such as <c>HU-HU</c>; the hexadecimal identifier when the system has no such culture.</summary>
    internal static string LanguageName(int languageId)
    {
        try
        {
            // The invariant culture (identifier 0x7F) has no name: that reads as no language at all.
            string name = new CultureInfo(languageId).Name;
            if (name.Length > 0)
            {
                return name.ToUpperInvariant();
            }
        }
        catch (ArgumentException)
        {
            // An identifier the system has no culture for falls through to its hexadecimal form.
        }

        return languageId.ToString("X4", CultureInfo.InvariantCulture);
    }

    #pragma warning disable S4200 // Thin wrappers over the Win32 keyboard API: the native signatures are declared here on purpose.
    [DllImport("user32.dll", EntryPoint = "GetForegroundWindow", ExactSpelling = true)]
    private static extern nint NativeGetForegroundWindow();

    [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId", ExactSpelling = true)]
    private static extern uint NativeGetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll", EntryPoint = "GetKeyboardLayout", ExactSpelling = true)]
    private static extern nint NativeGetKeyboardLayout(uint threadId);

    [DllImport("user32.dll", EntryPoint = "GetKeyboardLayoutList", ExactSpelling = true)]
    private static extern int NativeGetKeyboardLayoutList(int capacity, nint[]? layouts);

    [DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool NativePostMessage(nint window, uint message, nint wParam, nint lParam);
    #pragma warning restore S4200
}

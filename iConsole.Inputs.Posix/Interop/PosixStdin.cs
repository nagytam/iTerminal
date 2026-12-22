using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace iConsole.Inputs.Posix.Interop;

/// <summary>
/// The tty and stdin calls of the POSIX terminal input, on Linux (glibc) and macOS (Darwin). <c>termios</c> is passed as the raw
/// bytes libc fills in, and <see cref="TermiosLayout"/> says where each field sits on the platform the process runs on.
/// </summary>
#pragma warning disable S6640 // Required for the POSIX terminal-input interop (termios) (unsafe block for the stdin read).
internal static unsafe class PosixStdin
#pragma warning restore S6640
{
    // "libc" is the C library on both systems: libc.so.6 on Linux, libSystem on macOS.
    private const string Libc = "libc";

    public const int StdinFd = 0;
    public const int TcsaNow = 0;
    public const int TcsaFlush = 2;
    public const int FGetFl = 3;
    public const int FSetFl = 4;
    public const int ONonBlock = 0x800;

    /// <summary>Room for <c>struct termios</c>: 60 bytes with glibc, 72 on macOS.</summary>
    public const int TermiosSize = 128;

    /// <summary>Whether this platform reads the terminal's input here (Linux and macOS).</summary>
    public static bool IsSupported => OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

    /// <summary>The layout of the platform the process runs on.</summary>
    public static TermiosLayout Layout => OperatingSystem.IsMacOS() ? TermiosLayout.Darwin : TermiosLayout.Linux;

    /// <summary>EAGAIN: 11 with glibc, 35 on macOS.</summary>
    public static int Eagain => OperatingSystem.IsMacOS() ? 35 : 11;

    /// <summary>
    /// The settings a raw read needs: no canonical line, no echo, no signals, and a read that returns at once with whatever is there
    /// (VMIN and VTIME zero). Everything else in <paramref name="original"/> is kept, so the terminal gets back what it had.
    /// </summary>
    public static byte[] RawFrom(byte[] original, TermiosLayout layout)
    {
        var raw = (byte[])original.Clone();
        ulong local = ReadLocalFlags(raw, layout);
        ulong clear = layout.Icanon | layout.Echo | layout.Isig;
        WriteLocalFlags(raw, layout, local & ~clear);
        raw[layout.ControlCharsOffset + layout.Vmin] = 0;
        raw[layout.ControlCharsOffset + layout.Vtime] = 0;
        return raw;
    }

    /// <summary>The local mode flags (<c>c_lflag</c>) of a <c>termios</c> buffer.</summary>
    public static ulong ReadLocalFlags(byte[] termios, TermiosLayout layout) =>
        layout.FlagWidth == 8
            ? BinaryPrimitives.ReadUInt64LittleEndian(termios.AsSpan(layout.LocalFlagsOffset))
            : BinaryPrimitives.ReadUInt32LittleEndian(termios.AsSpan(layout.LocalFlagsOffset));

    /// <summary>Sets the local mode flags (<c>c_lflag</c>) of a <c>termios</c> buffer.</summary>
    public static void WriteLocalFlags(byte[] termios, TermiosLayout layout, ulong value)
    {
        if (layout.FlagWidth == 8)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(termios.AsSpan(layout.LocalFlagsOffset), value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(termios.AsSpan(layout.LocalFlagsOffset), (uint)value);
        }
    }

    [DllImport(Libc, SetLastError = true, EntryPoint = "tcgetattr")]
    public static extern int TcGetAttr(int fd, byte[] termios);

    [DllImport(Libc, SetLastError = true, EntryPoint = "tcsetattr")]
    public static extern int TcSetAttr(int fd, int optionalActions, byte[] termios);

    [DllImport(Libc, SetLastError = true)]
    public static extern int read(int fd, byte* buf, nuint count);

    /// <summary>Linux only: <c>fcntl</c> is variadic, and macOS on Apple silicon passes variadic arguments differently, so it is not called there.</summary>
    [DllImport(Libc, SetLastError = true)]
    public static extern int fcntl(int fd, int cmd, int arg);
}

/// <summary>Where the fields of <c>struct termios</c> sit on one platform, and the values of the flags the input needs.</summary>
internal readonly record struct TermiosLayout(
    int FlagWidth,
    int LocalFlagsOffset,
    int ControlCharsOffset,
    ulong Icanon,
    ulong Echo,
    ulong Isig,
    int Vmin,
    int Vtime)
{
    /// <summary>glibc (x86-64 and arm64): four 32-bit flag words, <c>c_line</c>, then 32 control characters.</summary>
    public static readonly TermiosLayout Linux = new(
        FlagWidth: 4,
        LocalFlagsOffset: 12,
        ControlCharsOffset: 17,
        Icanon: 0x2,
        Echo: 0x8,
        Isig: 0x1,
        Vmin: 6,
        Vtime: 5);

    /// <summary>Darwin (macOS, x86-64 and arm64): four 64-bit flag words, then 20 control characters.</summary>
    public static readonly TermiosLayout Darwin = new(
        FlagWidth: 8,
        LocalFlagsOffset: 24,
        ControlCharsOffset: 32,
        Icanon: 0x100,
        Echo: 0x8,
        Isig: 0x80,
        Vmin: 16,
        Vtime: 17);
}

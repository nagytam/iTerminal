using System.Runtime.InteropServices;

namespace iTerminal.Application.Services.Mac;

/// <summary>
/// The Objective-C runtime of macOS, for the few Foundation and AppKit calls the app makes (the system Trash, the file clipboard).
/// Each call goes through <c>objc_msgSend</c> with a fixed argument list, which is how the calls are made on Apple silicon too:
/// none of the methods used here is variadic. Object pointers are plain <see cref="IntPtr"/>s, and a method's <c>BOOL</c> is read
/// as one byte, the width both x64 and arm64 return it in.
///
/// <para>Every member is safe to call on any platform: on a system without the frameworks <see cref="Available"/> is false and the
/// callers take their fallback. The calls must be made from the thread that owns the autorelease pool <see cref="WithPool{T}"/> makes.</para>
/// </summary>
internal static partial class MacObjectiveC
{
    private const string LibObjc = "/usr/lib/libobjc.A.dylib";
    private const string Foundation = "/System/Library/Frameworks/Foundation.framework/Foundation";
    private const string AppKit = "/System/Library/Frameworks/AppKit.framework/AppKit";

    private static readonly Lazy<bool> Loaded = new(LoadFrameworks);

    /// <summary>True on macOS when the Foundation and AppKit classes can be used.</summary>
    public static bool Available => OperatingSystem.IsMacOS() && Loaded.Value;

    private static bool LoadFrameworks()
    {
        try
        {
            // The classes are registered when their framework is loaded; a process that has not used them yet has no such class.
            return NativeLibrary.TryLoad(Foundation, out _) && NativeLibrary.TryLoad(AppKit, out _);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return false;
        }
    }

    /// <summary>Runs <paramref name="work"/> inside an autorelease pool, so the temporary objects it creates are released at its end.</summary>
    public static T WithPool<T>(Func<T> work)
    {
        IntPtr pool = objc_autoreleasePoolPush();
        try
        {
            return work();
        }
        finally
        {
            objc_autoreleasePoolPop(pool);
        }
    }

#pragma warning disable S4200 // The lookups are the entry points themselves; the wrappers add the name's marshalling and nothing else.
    public static IntPtr Class(string name) => objc_getClass(name);

    public static IntPtr Selector(string name) => sel_registerName(name);
#pragma warning restore S4200

    /// <summary>A Foundation string holding <paramref name="text"/>.</summary>
    public static IntPtr NewString(string text)
    {
        IntPtr utf8 = Marshal.StringToCoTaskMemUTF8(text);
        try
        {
            return Send(Class("NSString"), Selector("stringWithUTF8String:"), utf8);
        }
        finally
        {
            Marshal.FreeCoTaskMem(utf8);
        }
    }

    /// <summary>The text of a Foundation string, or null when <paramref name="value"/> is nil.</summary>
    public static string? ToText(IntPtr value)
    {
        if (value == IntPtr.Zero)
        {
            return null;
        }

        IntPtr utf8 = Send(value, Selector("UTF8String"));
        return utf8 == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(utf8);
    }

    /// <summary>A file URL for a local path.</summary>
    public static IntPtr FileUrl(string path) => Send(Class("NSURL"), Selector("fileURLWithPath:"), NewString(path));

    /// <summary>The local path a file URL names.</summary>
    public static string? PathOf(IntPtr url) => ToText(Send(url, Selector("path")));

    /// <summary>A localized description of an NSError, or the code when it has none.</summary>
    public static string Describe(IntPtr error)
    {
        if (error == IntPtr.Zero)
        {
            return "an unknown error";
        }

        return ToText(Send(error, Selector("localizedDescription")))
            ?? $"error code {(long)Send(error, Selector("code"))}";
    }

    [DllImport(LibObjc, EntryPoint = "objc_getClass")]
    private static extern IntPtr objc_getClass([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(LibObjc, EntryPoint = "sel_registerName")]
    private static extern IntPtr sel_registerName([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(LibObjc, EntryPoint = "objc_autoreleasePoolPush")]
    private static extern IntPtr objc_autoreleasePoolPush();

    [DllImport(LibObjc, EntryPoint = "objc_autoreleasePoolPop")]
    private static extern void objc_autoreleasePoolPop(IntPtr pool);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern IntPtr Send(IntPtr receiver, IntPtr selector);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr a);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr a, IntPtr b);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern byte SendTrash(IntPtr receiver, IntPtr selector, IntPtr url, ref IntPtr resultingUrl, ref IntPtr error);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendArray(IntPtr receiver, IntPtr selector, IntPtr[] objects, nint count);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern nint SendCount(IntPtr receiver, IntPtr selector);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendIndex(IntPtr receiver, IntPtr selector, nint index);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendReadObjects(IntPtr receiver, IntPtr selector, IntPtr classes, IntPtr options);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern nint SendInteger(IntPtr receiver, IntPtr selector);

    [DllImport(LibObjc, EntryPoint = "objc_msgSend")]
    public static extern byte SendWriteObjects(IntPtr receiver, IntPtr selector, IntPtr objects);
}

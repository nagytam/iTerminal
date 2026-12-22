using iConsole.Inputs.Posix.Interop;

namespace iConsole.Inputs.Posix.Test;

/// <summary>The termios layouts of Linux and macOS, checked on any platform: the bytes are laid out by hand.</summary>
[TestClass]
public class PosixStdinTest
{
    [TestMethod]
    public void Darwin_LocalFlagsAreEightBytesAtOffset24()
    {
        var termios = new byte[PosixStdin.TermiosSize];
        PosixStdin.WriteLocalFlags(termios, TermiosLayout.Darwin, 0x100UL | 0x8UL | 0x80UL | 0x40UL);

        Assert.AreEqual(0x100UL | 0x8UL | 0x80UL | 0x40UL, PosixStdin.ReadLocalFlags(termios, TermiosLayout.Darwin));
        Assert.AreEqual((byte)0x00, termios[23]);
        Assert.AreEqual((byte)0xC8, termios[24]);
        Assert.AreEqual((byte)0x01, termios[25]);
    }

    [TestMethod]
    public void Linux_LocalFlagsAreFourBytesAtOffset12()
    {
        var termios = new byte[PosixStdin.TermiosSize];
        PosixStdin.WriteLocalFlags(termios, TermiosLayout.Linux, 0x2 | 0x8 | 0x1);

        Assert.AreEqual(0x2UL | 0x8UL | 0x1UL, PosixStdin.ReadLocalFlags(termios, TermiosLayout.Linux));
        Assert.AreEqual((byte)0x0B, termios[12]);
    }

    [TestMethod]
    public void Darwin_RawModeClearsCanonicalEchoAndSignalsAndSetsZeroReadLimits()
    {
        var original = new byte[PosixStdin.TermiosSize];
        const ulong keep = 0x4000; // EXTPROC-style bit that must survive
        ulong flags = keep | TermiosLayout.Darwin.Icanon | TermiosLayout.Darwin.Echo | TermiosLayout.Darwin.Isig;
        PosixStdin.WriteLocalFlags(original, TermiosLayout.Darwin, flags);
        original[TermiosLayout.Darwin.ControlCharsOffset + TermiosLayout.Darwin.Vmin] = 1;
        original[TermiosLayout.Darwin.ControlCharsOffset + TermiosLayout.Darwin.Vtime] = 9;

        var raw = PosixStdin.RawFrom(original, TermiosLayout.Darwin);

        Assert.AreEqual(keep, PosixStdin.ReadLocalFlags(raw, TermiosLayout.Darwin));
        Assert.AreEqual((byte)0, raw[TermiosLayout.Darwin.ControlCharsOffset + TermiosLayout.Darwin.Vmin]);
        Assert.AreEqual((byte)0, raw[TermiosLayout.Darwin.ControlCharsOffset + TermiosLayout.Darwin.Vtime]);
        Assert.AreEqual(flags, PosixStdin.ReadLocalFlags(original, TermiosLayout.Darwin), "The original is not changed.");
    }

    [TestMethod]
    public void Linux_RawModeClearsTheSameBitsWithGlibcValues()
    {
        var original = new byte[PosixStdin.TermiosSize];
        PosixStdin.WriteLocalFlags(original, TermiosLayout.Linux, TermiosLayout.Linux.Icanon | TermiosLayout.Linux.Echo | TermiosLayout.Linux.Isig | 0x8000UL);
        original[TermiosLayout.Linux.ControlCharsOffset + TermiosLayout.Linux.Vmin] = 1;

        var raw = PosixStdin.RawFrom(original, TermiosLayout.Linux);

        Assert.AreEqual(0x8000UL, PosixStdin.ReadLocalFlags(raw, TermiosLayout.Linux));
        Assert.AreEqual((byte)0, raw[TermiosLayout.Linux.ControlCharsOffset + TermiosLayout.Linux.Vmin]);
    }

    [TestMethod]
    public void Layouts_PickTheSystemValuesForEachPlatform()
    {
        Assert.AreEqual(6, TermiosLayout.Linux.Vmin);
        Assert.AreEqual(16, TermiosLayout.Darwin.Vmin);
        Assert.AreEqual(0x2UL, TermiosLayout.Linux.Icanon);
        Assert.AreEqual(0x100UL, TermiosLayout.Darwin.Icanon);
        Assert.AreEqual(0x1UL, TermiosLayout.Linux.Isig);
        Assert.AreEqual(0x80UL, TermiosLayout.Darwin.Isig);
    }
}

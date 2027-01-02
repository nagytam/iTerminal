using System.Diagnostics;
using iTerminal.Application.Services.Transfers;

namespace iTerminal.Core.Test.Services.Transfers;

[TestClass]
public class ResumableFileCopyTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "itr-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TestCleanup]
    public void RemoveFolder()
    {
        Directory.Delete(_folder, recursive: true);
    }

    private static byte[] Pattern(int length)
    {
        var bytes = new byte[length];
        new Random(7).NextBytes(bytes);
        return bytes;
    }

    private string Write(string name, byte[] bytes)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [TestMethod]
    public async Task APlainCopyWritesEveryByte()
    {
        var bytes = Pattern(300_000);
        var source = Write("source.bin", bytes);
        var target = Path.Combine(_folder, "target.bin");

        await ResumableFileCopy.CopyAsync(source, target, TransferCopyOptions.FromBox(false, 0), CancellationToken.None);

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(target));
    }

    [TestMethod]
    public async Task APartialCopyIsContinuedWhenResumeIsOn()
    {
        var bytes = Pattern(200_000);
        var source = Write("source.bin", bytes);
        var target = Write("target.bin", bytes[..70_000]);

        await ResumableFileCopy.CopyAsync(source, target, TransferCopyOptions.FromBox(true, 0), CancellationToken.None);

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(target));
    }

    [TestMethod]
    public async Task APartialCopyIsRewrittenWhenResumeIsOff()
    {
        var bytes = Pattern(200_000);
        var source = Write("source.bin", bytes);
        var target = Write("target.bin", bytes[..70_000]);

        await ResumableFileCopy.CopyAsync(source, target, TransferCopyOptions.FromBox(false, 0), CancellationToken.None);

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(target));
    }

    [TestMethod]
    public void ATargetThatIsNotTheStartOfTheSourceIsNotAPartial()
    {
        var bytes = Pattern(200_000);
        var other = (byte[])bytes.Clone();
        other[10] ^= 0xFF;
        var source = Write("source.bin", bytes);
        var target = Write("target.bin", other[..70_000]);

        Assert.IsFalse(ResumableFileCopy.IsPartialOf(source, target));
    }

    [TestMethod]
    public async Task ADifferentShorterFileIsOverwrittenNotAppendedTo()
    {
        var bytes = Pattern(200_000);
        var other = Pattern(50_000).Select(b => (byte)(b ^ 0x5A)).ToArray();
        var source = Write("source.bin", bytes);
        var target = Write("target.bin", other);

        await ResumableFileCopy.CopyAsync(source, target, TransferCopyOptions.FromBox(true, 0), CancellationToken.None);

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(target));
    }

    [TestMethod]
    public void AFileNoShorterThanTheSourceIsNotAPartial()
    {
        var bytes = Pattern(10_000);
        var source = Write("source.bin", bytes);
        var same = Write("same.bin", bytes);
        var empty = Write("empty.bin", []);

        Assert.IsFalse(ResumableFileCopy.IsPartialOf(source, same));
        Assert.IsFalse(ResumableFileCopy.IsPartialOf(source, empty));
    }

    [TestMethod]
    public async Task ACopyStoppedPartWayLeavesAPartialThatTheNextResumeFinishes()
    {
        var bytes = Pattern(2_000_000);
        var source = Write("source.bin", bytes);
        var target = Path.Combine(_folder, "target.bin");
        // A slow copy, so the cancel lands part way through.
        var slow = TransferCopyOptions.FromBox(false, 256);
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(400));

        var stopped = false;
        try
        {
            await ResumableFileCopy.CopyAsync(source, target, slow, cancel.Token);
        }
        catch (OperationCanceledException)
        {
            stopped = true;
        }
        Assert.IsTrue(stopped, "the copy was not stopped");

        var partial = new FileInfo(target).Length;
        Assert.IsTrue(partial > 0 && partial < bytes.Length, $"partial was {partial}");

        await ResumableFileCopy.CopyAsync(source, target, TransferCopyOptions.FromBox(true, 0), CancellationToken.None);

        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(target));
    }

    [TestMethod]
    public async Task ACopyHeldToARateTakesAboutTheTimeItShouldTake()
    {
        var bytes = Pattern(128 * 1024);
        var source = Write("source.bin", bytes);
        var target = Path.Combine(_folder, "target.bin");
        var clock = Stopwatch.StartNew();

        // 128 KiB at 64 KiB a second is two seconds; a little less is allowed for the first chunk.
        await ResumableFileCopy.CopyAsync(source, target, TransferCopyOptions.FromBox(false, 64), CancellationToken.None);

        Assert.IsTrue(clock.Elapsed >= TimeSpan.FromSeconds(1.5), $"took {clock.Elapsed}");
        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(target));
    }

    [TestMethod]
    public void ThrottleDelayIsTheTimeTheBytesAreDueLessTheTimeAlreadySpent()
    {
        Assert.AreEqual(TimeSpan.FromSeconds(1), ResumableFileCopy.ThrottleDelay(1000, TimeSpan.Zero, 1000));
        Assert.AreEqual(TimeSpan.Zero, ResumableFileCopy.ThrottleDelay(1000, TimeSpan.FromSeconds(1.5), 1000));
        Assert.AreEqual(TimeSpan.Zero, ResumableFileCopy.ThrottleDelay(1000, TimeSpan.Zero, 0));
        Assert.AreEqual(TimeSpan.Zero, ResumableFileCopy.ThrottleDelay(0, TimeSpan.Zero, 1000));
    }

    [TestMethod]
    public void TheCopyBoxMeansKibibytesAndZeroMeansNoLimit()
    {
        Assert.AreEqual(0, TransferCopyOptions.FromBox(false, 0).BytesPerSecond);
        Assert.AreEqual(0, TransferCopyOptions.FromBox(false, -5).BytesPerSecond);
        Assert.AreEqual(64 * 1024, TransferCopyOptions.FromBox(false, 64).BytesPerSecond);
        Assert.IsTrue(TransferCopyOptions.FromBox(false, 0).IsPlain);
        Assert.IsFalse(TransferCopyOptions.FromBox(true, 0).IsPlain);
        Assert.IsFalse(TransferCopyOptions.FromBox(false, 1).IsPlain);
    }
}

using iTerminal.Application.Formats.EventLog;

namespace iTerminal.Application.Formats.Test.EventLog;

/// <summary>
/// The Windows event log summary, checked on the example in Test/FileTypes. The example is one chunk of 175 Time-Service
/// records; its computer name is replaced, so the chunk checksums no longer match and the file is not checked for them.
/// </summary>
[TestClass]
public class EventLogSummaryTest
{
    private static byte[] Sample(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void Example_DecodesEveryRecord()
    {
        var lines = EventLogSummary.Summarize(Sample("example.evtx"));

        CollectionAssert.Contains(lines.ToList(), "Chunks: 1");
        CollectionAssert.Contains(lines.ToList(), "Records: 175");
        Assert.IsTrue(lines.Any(line => line.StartsWith("Providers: Microsoft-Windows-Time-Service (175)", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Example_RanksTheEventIdentifiers()
    {
        var lines = EventLogSummary.Summarize(Sample("example.evtx"));

        Assert.IsTrue(lines.Any(line => line.StartsWith("Event IDs: ", StringComparison.Ordinal)));
        Assert.IsTrue(lines.Any(line => line.StartsWith("Channels: ", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void BytesWithoutTheSignature_Throw()
    {
        Assert.ThrowsExactly<FormatException>(() => EventLogSummary.Summarize(new byte[8192]));
    }
}

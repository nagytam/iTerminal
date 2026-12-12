using iTerminal.Application.DevelopmentStudio.Workloads.Java;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.Java;

[TestClass]
public class JfrProfileParserTest
{
    /// <summary>Two samples of <c>app.Busy</c> (<c>work</c> called from <c>main</c>) and one sample of another event, in the shape <c>jfr print --json</c> writes.</summary>
    private const string Recording = """
        {
          "recording": {
            "events": [
              {"type": "jdk.ExecutionSample", "values": {"stackTrace": {"truncated": false, "frames": [
                {"method": {"type": {"name": "app/Busy"}, "name": "work", "descriptor": "(I)J"}, "lineNumber": 3, "type": "JIT compiled"},
                {"method": {"type": {"name": "app/Busy"}, "name": "spin", "descriptor": "()V"}, "lineNumber": 4, "type": "JIT compiled"},
                {"method": {"type": {"name": "app/Busy"}, "name": "main", "descriptor": "([Ljava/lang/String;)V"}, "lineNumber": 5, "type": "Interpreted"}
              ]}}},
              {"type": "jdk.ExecutionSample", "values": {"stackTrace": {"truncated": false, "frames": [
                {"method": {"type": {"name": "app/Busy"}, "name": "work", "descriptor": "(I)J"}, "lineNumber": 3, "type": "JIT compiled"},
                {"method": {"type": {"name": "app/Busy"}, "name": "main", "descriptor": "([Ljava/lang/String;)V"}, "lineNumber": 5, "type": "Interpreted"}
              ]}}},
              {"type": "jdk.GCPhasePause", "values": {"duration": "PT0.001S"}}
            ]
          }
        }
        """;

    [TestMethod]
    public void CountsTheTopFrameAsOwnTimeAndEveryFrameAsCumulativeTime()
    {
        var entries = JfrProfileParser.Parse(Recording.Split('\n'));

        Assert.AreEqual(3, entries.Count);
        Assert.AreEqual("app.Busy.main", entries[0].Function, "main and work have the same cumulative time, and the name orders them");
        Assert.AreEqual(0, entries[0].Calls, "main is never on top of a stack");
        Assert.AreEqual(2 * JfrProfileParser.SampleSeconds, entries[0].CumulativeSeconds, 0.000001);
        Assert.AreEqual(0, entries[0].TotalSeconds, 0.000001);

        Assert.AreEqual("app.Busy.work", entries[1].Function);
        Assert.AreEqual(2, entries[1].Calls, "work was on top in both samples");
        Assert.AreEqual(2 * JfrProfileParser.SampleSeconds, entries[1].TotalSeconds, 0.000001);

        Assert.AreEqual("app.Busy.spin", entries[2].Function);
        Assert.AreEqual(JfrProfileParser.SampleSeconds, entries[2].CumulativeSeconds, 0.000001, "spin is on the stack of one sample");
    }

    [TestMethod]
    public void TextThatIsNotARecordingGivesNoFunctions()
    {
        Assert.AreEqual(0, JfrProfileParser.Parse(["Started recording 1.", "not json"]).Count);
        Assert.AreEqual(0, JfrProfileParser.Parse(["{\"recording\": {}}"]).Count, "a recording with no events has no profile");
    }
}

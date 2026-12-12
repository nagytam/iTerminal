using iTerminal.Application.Formats.Json;
using System.Text;

namespace iTerminal.Application.Formats.Test.Json;

[TestClass]
public class JsonValidatorTest
{
    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    [Timeout(60_000)]
    [TestMethod]
    public void ValidJson_HasNoIssue()
    {
        Assert.IsNull(new JsonValidator().Validate(Utf8("""{"a":[1,2,{"b":null}],"c":"d"}""")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AMissingComma_IsReportedAtItsLineAndColumn()
    {
        JsonValidationIssue? issue = new JsonValidator().Validate(Utf8("{\n  \"a\": 1\n  \"b\": 2\n}"));

        Assert.IsNotNull(issue);
        Assert.AreEqual(3, issue.Line);
        Assert.AreEqual(3, issue.Column);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TrailingComma_IsNotValidJson()
    {
        Assert.IsNotNull(new JsonValidator().Validate(Utf8("[1, 2,]")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Comments_AreNotValidJson()
    {
        Assert.IsNotNull(new JsonValidator().Validate(Utf8("// settings\n{}")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnEmptyFile_IsNotValidJson()
    {
        Assert.IsNotNull(new JsonValidator().Validate([]));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANestingTooDeep_IsReportedNotCrashed()
    {
        string deep = new string('[', JsonLimits.MaxDepth + 1) + new string(']', JsonLimits.MaxDepth + 1);

        Assert.IsNotNull(new JsonValidator().Validate(Utf8(deep)));
    }
}

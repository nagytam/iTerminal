using iTerminal.Application.Formats.Mail;

namespace iTerminal.Application.Formats.Test.Mail;

/// <summary>The mail header summary, checked on the example in Test/FileTypes.</summary>
[TestClass]
public class MailHeaderSummaryTest
{
    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void HeadersExample_ListsTheRouteAndTheAuthenticationResults()
    {
        var lines = MailHeaderSummary.Summarize(Sample("example.headers"));

        CollectionAssert.Contains(lines.ToList(), "Route: 3 hop(s), oldest first");
        CollectionAssert.Contains(lines.ToList(), "Authentication results (by mx.example.test): spf=pass, dkim=pass, dmarc=fail");
        CollectionAssert.Contains(lines.ToList(), "SPF result (Received-SPF): pass");
        CollectionAssert.Contains(lines.ToList(), "DKIM signature: domain example.org, selector 2026a, algorithm rsa-sha256");
    }

    [TestMethod]
    public void HeadersExample_NotesTheReplyToDomainThatDiffersFromTheSender()
    {
        var lines = MailHeaderSummary.Summarize(Sample("example.headers"));

        CollectionAssert.Contains(lines.ToList(), "Note: the Reply-To domain (example.net) is not the From domain (example.org)");
    }

    [TestMethod]
    public void HeadersExample_DecodesTheEncodedWordSubject()
    {
        var lines = MailHeaderSummary.Summarize(Sample("example.headers"));

        Assert.IsTrue(lines.Any(line => line.StartsWith("Subject: ", StringComparison.Ordinal) && line.Contains("January report", StringComparison.Ordinal)));
    }
}

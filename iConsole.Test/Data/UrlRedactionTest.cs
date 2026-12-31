using iConsole.Data;

namespace iConsole.Test.Data;

[TestClass]
public class UrlRedactionTest
{
    [Timeout(60_000)]
    [TestMethod]
    [DataRow("ftp://alice:s3cret@host/pub/file.txt", "ftp://alice:***@host/pub/file.txt")]
    [DataRow("sftp://alice:pw@host:2222/home", "sftp://alice:***@host:2222/home")]
    [DataRow("ftp://alice:p@ss@host/pub", "ftp://alice:***@host/pub")]
    [DataRow("dav://bob:x:y@server/dav/", "dav://bob:***@server/dav/")]
    public void PasswordIsReplacedInEveryAuthority(string raw, string expected)
    {
        Assert.AreEqual(expected, Url.RedactCredentials(raw));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("ftp://alice@host/pub/file.txt")]
    [DataRow("ftp://host/pub/file.txt")]
    [DataRow("http://host:8080/a")]
    [DataRow("archive:///home/x/a.zip@/entry.txt")]
    [DataRow("plain text without a url")]
    [DataRow("")]
    public void TextWithoutAPasswordIsUnchanged(string raw)
    {
        Assert.AreEqual(raw, Url.RedactCredentials(raw));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NullIsEmpty()
    {
        Assert.AreEqual(string.Empty, Url.RedactCredentials(null));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RedactionOnlyChangesTheSecretInALogLine()
    {
        var line = "FTP list error for ftp://alice:s3cret@host/pub and ftp://bob@host/x";
        Assert.AreEqual("FTP list error for ftp://alice:***@host/pub and ftp://bob@host/x", Url.RedactCredentials(line));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RedactedUrlKeepsTheTypedTextForIdentity()
    {
        var url = new Url("ftp://alice:s3cret@host/pub/file.txt");
        Assert.AreEqual("ftp://alice:s3cret@host/pub/file.txt", url.FullUrl, "FullUrl is unchanged, for identity and reopening");
        Assert.AreEqual("ftp://alice:***@host/pub/file.txt", url.RedactedUrl);
    }
}

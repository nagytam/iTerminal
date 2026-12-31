using iTerminal.Infrastructure.Documents.Extractors;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;
using iTerminal.Infrastructure.Documents;
using System.IO.Compression;
using System.Text;

namespace iTerminal.Core.Test.Documents;

/// <summary>
/// The formats the index reads through the F3 viewer's readers: mail, e-books, XPS, web archives, iWork, contacts and
/// calendars. Each goes through the factory, so the registration is covered with the extraction.
/// </summary>
[TestClass]
public class ReaderFormatExtractorTest
{
    private static readonly DocumentTextExtractorFactory Factory = new();

    private string _folder = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _folder = Path.Combine(Path.GetTempPath(), "ReaderFormatTest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_folder);
    }

    [TestCleanup]
    public void Cleanup()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch
        {
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("example.eml", "This is an example e-mail message", DocumentKind.Text)]
    [DataRow("example.emlx", "the way Apple Mail stores one", DocumentKind.Text)]
    [DataRow("example.msg", "iTerminal", DocumentKind.Text)]
    [DataRow("example.epub", "small EPUB example", DocumentKind.Office)]
    [DataRow("example.fb2", "small FictionBook example", DocumentKind.Office)]
    [DataRow("example.mobi", "small MOBI example", DocumentKind.Office)]
    [DataRow("example.azw", "small MOBI example", DocumentKind.Office)]
    [DataRow("example.xps", "small XPS document", DocumentKind.Office)]
    [DataRow("example.oxps", "small XPS document", DocumentKind.Office)]
    [DataRow("example.webarchive", "Safari web archive", DocumentKind.Markup)]
    public void SampleFile_YieldsItsText(string fileName, string expected, DocumentKind kind)
    {
        string path = Sample(fileName);

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status, result.Note);
        StringAssert.Contains(result.Text, expected);
        Assert.AreEqual(kind, DocumentTextExtractorFactory.GetKind(path));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Azw3_IsReadAsAKindleBook()
    {
        string path = Path.Combine(_folder, "book.azw3");
        File.Copy(Sample("example.mobi"), path);

        DocumentTextResult result = Extract(path);

        StringAssert.Contains(result.Text, "small MOBI example");
        Assert.AreEqual(DocumentKind.Office, DocumentTextExtractorFactory.GetKind(path));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Eml_SubjectAndSenderAreTitleAndAuthor()
    {
        DocumentTextResult result = Extract(Sample("example.eml"));

        Assert.AreEqual("iTerminal example", result.Title);
        Assert.AreEqual("Ada <ada@example.test>", result.Author);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Xps_ReportsItsPageCount() => Assert.AreEqual(1, Extract(Sample("example.xps")).PageCount);

    [Timeout(60_000)]
    [TestMethod]
    public void Xps_PagesWithoutText_AreEmpty()
    {
        string path = WriteZip(
            "pictures.xps",
            ("FixedDocumentSequence.fdseq", "<S><DocumentReference Source=\"d.fdoc\"/></S>"),
            ("d.fdoc", "<D><PageContent Source=\"p.fpage\"/></D>"),
            ("p.fpage", "<FixedPage Width=\"10\" Height=\"10\"/>"));

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Empty, result.Status, result.Text);
        Assert.AreEqual(1, result.PageCount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Mbox_ReadsEveryMessage()
    {
        string path = Write(
            "box.mbox",
            "From a@example.test Mon Jan 5 10:00:00 2026\nSubject: first\n\nalpha body\n\n"
            + "From b@example.test Mon Jan 5 11:00:00 2026\nSubject: second\n\nbravo body\n");

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status, result.Note);
        StringAssert.Contains(result.Text, "alpha body");
        StringAssert.Contains(result.Text, "bravo body");
        Assert.AreEqual(DocumentKind.Text, DocumentTextExtractorFactory.GetKind(path));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Mbox_WithNoMessages_IsEmpty() =>
        Assert.AreEqual(DocumentExtractionStatus.Empty, Extract(Write("none.mbox", "just text\n")).Status);

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("card.vcf", "BEGIN:VCARD\r\nVERSION:3.0\r\nFN:Grace Hop\r\n per\r\nEND:VCARD\r\n", "Grace Hopper")]
    [DataRow("meet.ics", "BEGIN:VCALENDAR\r\nBEGIN:VEVENT\r\nSUMMARY:Quarterly plan\r\n ning\r\nEND:VEVENT\r\nEND:VCALENDAR\r\n", "Quarterly planning")]
    public void ContactsAndCalendars_UnfoldTheirValues(string fileName, string content, string expected)
    {
        string path = Write(fileName, content);

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status, result.Note);
        StringAssert.Contains(result.Text, expected);
        Assert.AreEqual(DocumentKind.Text, DocumentTextExtractorFactory.GetKind(path));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("letter.pages")]
    [DataRow("deck.key")]
    public void IWork_YieldsItsTextStorages(string fileName)
    {
        string path = WriteIWork(fileName, "An iWork paragraph");

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status, result.Note);
        StringAssert.Contains(result.Text, "An iWork paragraph");
        Assert.AreEqual(DocumentKind.Office, DocumentTextExtractorFactory.GetKind(path));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Numbers_IsReadByTheIWorkReader()
    {
        string path = Path.Combine(_folder, "table.numbers");
        File.Copy(RepositoryFile(Path.Combine("iTerminal.Application.Formats.Test", "Services", "TestFiles", "issue-18.numbers")), path);

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status, result.Note);
        StringAssert.Contains(result.Text, "Sheet:");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IWork09_IsNotedAsNotRead()
    {
        DocumentTextResult result = Extract(WriteZip("old.pages", ("index.xml", "<doc/>")));

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status);
        StringAssert.Contains(result.Note, "iWork '09");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PrivateKeyNamedKey_IsNotIndexed()
    {
        string path = Write("server.key", "-----BEGIN PRIVATE KEY-----\nc2VjcmV0\n-----END PRIVATE KEY-----\n");

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(string.Empty, result.Text);
        Assert.AreEqual(DocumentExtractionStatus.Empty, result.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(".emlx")]
    [DataRow(".msg")]
    [DataRow(".epub")]
    [DataRow(".fb2")]
    [DataRow(".mobi")]
    [DataRow(".azw")]
    [DataRow(".azw3")]
    [DataRow(".xps")]
    [DataRow(".oxps")]
    [DataRow(".webarchive")]
    [DataRow(".pages")]
    [DataRow(".numbers")]
    public void Garbage_IsNeverUnsupportedAndNeverThrows(string extension)
    {
        // A zip signature so that the iWork extractor hands the file to its reader.
        string path = Write("broken" + extension, "PK\u0003\u0004 not really");

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status, result.Text);
        Assert.AreNotEqual(string.Empty, result.Note);
    }

    /// <summary>The reader's message for a file with nothing in it is the viewer's, and is not indexed.</summary>
    [Timeout(60_000)]
    [TestMethod]
    [DataRow(".vcf")]
    [DataRow(".ics")]
    [DataRow(".mbox")]
    public void NothingToRead_IsEmpty_AndTheViewersMessageIsNotIndexed(string extension)
    {
        DocumentTextResult result = Extract(Write("none" + extension, "nothing of the kind\n"));

        Assert.AreEqual(DocumentExtractionStatus.Empty, result.Status, result.Text);
        Assert.AreEqual(string.Empty, result.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PasswordProtectedWorkbook_IsNotedAsNotRead_AndItsMessageIsNotIndexed()
    {
        string path = Path.Combine(_folder, "locked.xls");
        using (FileStream file = File.Create(path))
        using (OpenMcdf.RootStorage root = OpenMcdf.RootStorage.Create(file, OpenMcdf.Version.V3, OpenMcdf.StorageModeFlags.LeaveOpen))
        using (OpenMcdf.CfbStream workbook = root.CreateStream("Workbook"))
        {
            // A FILEPASS record, which says the records after it are encrypted.
            workbook.Write([0x2F, 0x00, 0x00, 0x00]);
        }

        DocumentTextResult result = Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status, result.Text);
        Assert.AreEqual("The workbook is password protected and cannot be read", result.Note);
        Assert.AreEqual(string.Empty, result.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OversizedFile_IsTooLarge()
    {
        string path = Path.Combine(_folder, "huge.eml");
        using (FileStream stream = File.Create(path))
        {
            stream.SetLength(DocumentTextLimits.MaxFileSize + 1);
        }

        Assert.AreEqual(DocumentExtractionStatus.TooLarge, Extract(path).Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Text_IsCutAtTheLimit()
    {
        string path = Write("long.eml", "Subject: long\n\n" + new string('a', DocumentTextLimits.MaxTextLength + 100));

        StringAssert.EndsWith(Extract(path).Text, DocumentTextLimits.TruncationMarker);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Cancellation_IsPassedOn()
    {
        using CancellationTokenSource source = new();
        source.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(
            () => new MailTextExtractor().Extract(Sample("example.eml"), source.Token));
    }

    private static DocumentTextResult Extract(string path)
    {
        IDocumentTextExtractor? extractor = Factory.GetExtractor(path);
        Assert.IsNotNull(extractor, $"Nothing claims {Path.GetExtension(path)}");
        return extractor.Extract(path);
    }

    private string Write(string fileName, string content)
    {
        string path = Path.Combine(_folder, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    private string WriteZip(string fileName, params (string Name, string Content)[] parts)
    {
        string path = Path.Combine(_folder, fileName);
        using FileStream stream = File.Create(path);
        using ZipArchive archive = new(stream, ZipArchiveMode.Create);
        foreach ((string name, string content) in parts)
        {
            using Stream entry = archive.CreateEntry(name).Open();
            entry.Write(Encoding.UTF8.GetBytes(content));
        }

        return path;
    }

    /// <summary>
    /// The smallest Pages document: one text storage (type 2001, field 3) as a protobuf message, in an .iwa chunk
    /// holding a Snappy block of one literal. Every length here fits one byte.
    /// </summary>
    private string WriteIWork(string fileName, string paragraph)
    {
        byte[] text = Encoding.UTF8.GetBytes(paragraph);
        byte[] storage = [0x08, 0x00, 0x1A, (byte)text.Length, .. text];
        byte[] messageInfo = [0x08, 0xD1, 0x0F, 0x18, (byte)storage.Length];
        byte[] info = [0x08, 0x01, 0x12, (byte)messageInfo.Length, .. messageInfo];
        byte[] plain = [(byte)info.Length, .. info, .. storage];
        byte[] block = [(byte)plain.Length, (byte)((plain.Length - 1) << 2), .. plain];

        string path = Path.Combine(_folder, fileName);
        using FileStream stream = File.Create(path);
        using ZipArchive archive = new(stream, ZipArchiveMode.Create);
        using Stream entry = archive.CreateEntry("Index/Document.iwa").Open();
        entry.Write([0x00, (byte)block.Length, 0x00, 0x00, .. block]);
        return path;
    }

    private static string Sample(string fileName) => RepositoryFile(Path.Combine("Test", "FileTypes", fileName));

    private static string RepositoryFile(string relativePath)
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        Assert.Inconclusive($"{relativePath} was not found above the test output folder.");
        return string.Empty;
    }
}

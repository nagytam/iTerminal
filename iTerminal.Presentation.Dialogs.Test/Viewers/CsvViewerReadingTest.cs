using System.Text;
using iConsole.Csv;
using iConsole.Formats.Csv;
using iTerminal.Presentation.Dialogs.Viewers;

namespace iTerminal.Presentation.Dialogs.Test.Viewers;

/// <summary>How the CSV viewer reads a file's bytes into text: the byte-order marks, and the short files that must not be mistaken for UTF-16.</summary>
[TestClass]
public class CsvViewerReadingTest
{
    #region Reading the file

    [Timeout(60_000)]
    [TestMethod]
    public void AUtf16FileWithItsByteOrderMarkIsReadAsText()
    {
        const string text = "név,érték\nalma,3\n";
        byte[] little = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(text)];
        byte[] big = [.. Encoding.BigEndianUnicode.GetPreamble(), .. Encoding.BigEndianUnicode.GetBytes(text)];

        Assert.AreEqual(text, CsvViewerDialog.Decode(little));
        Assert.AreEqual(text, CsvViewerDialog.Decode(big));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AUtf8FileIsStillReadAsUtf8_WithOrWithoutItsMark()
    {
        const string text = "név,érték\nalma,3\n";
        byte[] plain = Encoding.UTF8.GetBytes(text);
        byte[] marked = [.. Encoding.UTF8.GetPreamble(), .. plain];

        Assert.AreEqual(text, CsvViewerDialog.Decode(plain));
        // The mark stays in the text and the reader drops it.
        CsvDocument document = new CsvDocumentParser().Parse(CsvViewerDialog.Decode(marked));
        Assert.AreEqual("név", document.Headers[0]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AShortFileIsNotMistakenForUtf16()
    {
        Assert.AreEqual(string.Empty, CsvViewerDialog.Decode([]));
        Assert.AreEqual("x", CsvViewerDialog.Decode([(byte)'x']));
        Assert.AreEqual("ÿ", CsvViewerDialog.Decode(Encoding.UTF8.GetBytes("ÿ")));
    }

    #endregion
}

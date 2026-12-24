using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class FileEntryLabelTest
{
    [TestMethod]
    [DataRow(20, "docs/deep/two.log")]
    [DataRow(17, "docs/deep/two.log")]
    [DataRow(12, "…eep/two.log")]
    [DataRow(9, "…/two.log")]
    [DataRow(8, "two.log")]
    [DataRow(0, "two.log")]
    public void TheFolderIsCutFromTheLeftAndTheNameStaysWhole(int width, string expected)
    {
        FileEntry row = new("two.log", false) { Folder = "docs/deep/" };

        Assert.AreEqual(expected, row.Label(width));
    }

    [TestMethod]
    public void WithoutAFolderTheLabelIsTheName() => Assert.AreEqual("two.log", new FileEntry("two.log", false).Label(3));
}

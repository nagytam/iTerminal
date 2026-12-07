using System.Text;
using iConsole.Test.Common;
using iTerminal.Application.Documents;
using iTerminal.Domain.Data.Documents;
using iTerminal.Infrastructure.Documents;
using iTerminal.Infrastructure.Documents.Extractors;

namespace iTerminal.Core.Test.Documents;

/// <summary>The notebook, NumPy and MATLAB extractors read the example files in Test/FileTypes, and fail cleanly on bytes that are not their format.</summary>
[TestClass]
public class ScientificFormatExtractorTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _folder = Path.Combine(Path.GetTempPath(), "SciExtractorTest_" + Guid.NewGuid().ToString("N")[..8]);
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

    private string Write(string name, byte[] bytes)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Notebook_ExtractsMarkdownCodeAndOutputsWithoutColourCodes()
    {
        DocumentTextResult result = new NotebookTextExtractor().Extract(SampleFiles.Path("example.ipynb"));

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status);
        StringAssert.Contains(result.Text, "Squares of the first n numbers");
        StringAssert.Contains(result.Text, "def squares_sum(n):");
        StringAssert.Contains(result.Text, "[1, 5, 14, 30, 55]");
        StringAssert.Contains(result.Text, "385");
        StringAssert.Contains(result.Text, "ZeroDivisionError: division by zero");
        StringAssert.Contains(result.Text, "Raw cells are kept as written.");
        Assert.IsFalse(result.Text.Contains('\u001b'), "Colour codes from the traceback should be removed.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Notebook_JsonWithoutCellsFails()
    {
        string path = Write("settings.ipynb", Encoding.UTF8.GetBytes("{\"name\": \"not a notebook\"}"));

        DocumentTextResult result = new NotebookTextExtractor().Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Notebook_BrokenJsonFails()
    {
        string path = Write("broken.ipynb", Encoding.UTF8.GetBytes("{\"cells\": ["));

        DocumentTextResult result = new NotebookTextExtractor().Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NumPy_Npy_DescribesTypeShapeAndOrder()
    {
        DocumentTextResult result = new NumPyTextExtractor().Extract(SampleFiles.Path("example.npy"));

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status);
        Assert.AreEqual("float64 shape (3, 4), C order", result.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NumPy_Npz_ListsEveryNamedArray()
    {
        DocumentTextResult result = new NumPyTextExtractor().Extract(SampleFiles.Path("example.npz"));

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status);
        StringAssert.Contains(result.Text, "weights: float32 shape (2, 3), C order");
        StringAssert.Contains(result.Text, "labels: int64 shape (5,), C order");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NumPy_BytesWithoutTheMagicFail()
    {
        string path = Write("fake.npy", Encoding.ASCII.GetBytes("this is not an array at all"));

        DocumentTextResult result = new NumPyTextExtractor().Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Matlab_Level5_ListsEachVariableWithItsClassAndSize()
    {
        DocumentTextResult result = new MatlabTextExtractor().Extract(SampleFiles.Path("example.mat"));

        Assert.AreEqual(DocumentExtractionStatus.Extracted, result.Status, result.Note);
        StringAssert.StartsWith(result.Text, "MATLAB 5.0 MAT-file");
        StringAssert.Contains(result.Text, "matrix: double 3 x 3");
        StringAssert.Contains(result.Text, "label: char 1 x 9");
        StringAssert.Contains(result.Text, "count: int32 1 x 1");
        StringAssert.Contains(result.Text, "notes: cell 1 x 2");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Matlab_Version73IsHdf5AndReportedAsUnsupported()
    {
        byte[] bytes = new byte[256];
        Encoding.ASCII.GetBytes("MATLAB 7.3 MAT-file, Platform: PCWIN64").CopyTo(bytes, 0);
        bytes[124] = 0x00;
        bytes[125] = 0x02;
        bytes[126] = (byte)'I';
        bytes[127] = (byte)'M';
        string path = Write("v73.mat", bytes);

        DocumentTextResult result = new MatlabTextExtractor().Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Unsupported, result.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Matlab_BytesWithoutTheHeaderFail()
    {
        string path = Write("fake.mat", Encoding.ASCII.GetBytes(new string('x', 300)));

        DocumentTextResult result = new MatlabTextExtractor().Extract(path);

        Assert.AreEqual(DocumentExtractionStatus.Failed, result.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Factory_RoutesTheScientificExtensionsAndTheTextFormats()
    {
        var factory = new DocumentTextExtractorFactory();

        Assert.IsInstanceOfType<NotebookTextExtractor>(factory.GetExtractor("a.ipynb"));
        Assert.IsInstanceOfType<NumPyTextExtractor>(factory.GetExtractor("a.npy"));
        Assert.IsInstanceOfType<NumPyTextExtractor>(factory.GetExtractor("a.NPZ"));
        Assert.IsInstanceOfType<MatlabTextExtractor>(factory.GetExtractor("a.mat"));
        Assert.IsInstanceOfType<PlainTextExtractor>(factory.GetExtractor("paper.tex"));
        Assert.IsInstanceOfType<PlainTextExtractor>(factory.GetExtractor("refs.bib"));
        Assert.IsInstanceOfType<PlainTextExtractor>(factory.GetExtractor("package.wl"));
        Assert.IsInstanceOfType<PlainTextExtractor>(factory.GetExtractor("notebook.nb"));
        Assert.IsInstanceOfType<PlainTextExtractor>(factory.GetExtractor("matrix.mtx"));
    }
}

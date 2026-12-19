using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Xaml.Test;

[TestClass]
public class TransferProgressModelTest
{
    [TestMethod]
    public void Tick_ShowsTheRowBeingCopied_AndTheFilesAndBytesDone()
    {
        var model = new TransferProgressModel("Copy", "Copying");
        model.SetTotals(4, 4000);
        model.StartRow("docs");
        model.RowDone(3, 3000);
        model.Tick();

        Assert.AreEqual("Copying docs", model.CurrentText);
        Assert.AreEqual(75, model.Percent);
        StringAssert.Contains(model.Stats, "Files: 3/4");
    }

    [TestMethod]
    public void Tick_MeasuresByFilesWhenThereAreNoBytes()
    {
        var model = new TransferProgressModel("Move", "Moving");
        model.SetTotals(2, 0);
        model.RowDone(1, 0);
        model.Tick();

        Assert.AreEqual(50, model.Percent);
        Assert.AreEqual(string.Empty, model.CurrentText, "No row has started yet.");
    }

    [TestMethod]
    public void Percent_NeverGoesPastAFullBar_WhenAMeasureFellShort()
    {
        var model = new TransferProgressModel("Copy", "Copying");
        model.SetTotals(1, 10);
        model.RowDone(2, 20);
        model.Tick();

        Assert.AreEqual(100, model.Percent);
    }

    [TestMethod]
    public void Cancel_StopsARunThatIsStillGoing()
    {
        var model = new TransferProgressModel("Copy", "Copying");
        model.Cancel();

        Assert.IsTrue(model.Token.IsCancellationRequested);
    }

    [TestMethod]
    public void Cancel_DoesNothingOnceTheRunIsOver()
    {
        var model = new TransferProgressModel("Copy", "Copying");
        model.Finish();
        model.Cancel();

        Assert.IsTrue(model.Finished);
        Assert.IsFalse(model.Token.IsCancellationRequested);
    }

    [TestMethod]
    public void Measure_CountsAFolderFilesAndBytes_AndAFileAsOne()
    {
        var root = Path.Combine(Path.GetTempPath(), "transfer-measure-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "inner"));
            File.WriteAllBytes(Path.Combine(root, "a.bin"), new byte[100]);
            File.WriteAllBytes(Path.Combine(root, "inner", "b.bin"), new byte[50]);

            Assert.AreEqual((2L, 150L), ShellViewModel.Measure(root));
            Assert.AreEqual((1L, 100L), ShellViewModel.Measure(Path.Combine(root, "a.bin")));
            Assert.AreEqual((0L, 0L), ShellViewModel.Measure(Path.Combine(root, "missing")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

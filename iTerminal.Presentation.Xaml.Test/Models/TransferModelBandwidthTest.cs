using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test.Models;

[TestClass]
public class TransferModelBandwidthTest
{
    [TestMethod]
    public void TheBoxReadsAWholeNumberOfKibibytesAndNothingMeansNoLimit()
    {
        var model = new TransferModel("Copy", "a.txt", "/tmp");

        model.BandwidthText = "64";
        Assert.AreEqual(64, model.BandwidthKiB);

        model.BandwidthText = "  ";
        Assert.AreEqual(0, model.BandwidthKiB);

        model.BandwidthText = "0";
        Assert.AreEqual(0, model.BandwidthKiB);
    }

    [TestMethod]
    public void ANonNumberIsRefusedWithTheReasonAndNoFolderIsReturned()
    {
        var model = new TransferModel("Copy", "a.txt", "/tmp")
        {
            BandwidthText = "fast",
        };

        Assert.IsNull(model.Validate(Path.GetTempPath()));
        StringAssert.Contains(model.Error, "KiB");
    }

    [TestMethod]
    public void ANegativeLimitIsRefused()
    {
        var model = new TransferModel("Copy", "a.txt", "/tmp")
        {
            BandwidthText = "-4",
        };

        Assert.IsNull(model.Validate(Path.GetTempPath()));
        Assert.AreEqual(0, model.BandwidthKiB);
    }
}

using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class ScreensModelTest
{
    [TestMethod]
    public void DisplayName_DropsTheNamespaceAndTheScreenSuffixAndSpacesTheWords()
    {
        Assert.AreEqual("File Panel", ScreensModel.DisplayName("iTerminal.Presentation.Screens.FilePanelScreen"));
        Assert.AreEqual("Terminal", ScreensModel.DisplayName("iTerminal.Presentation.Screens.TerminalScreen"));
    }

    [TestMethod]
    public void DisplayName_NamesAMissingTypeAsUnnamed()
    {
        Assert.AreEqual("(unnamed)", ScreensModel.DisplayName(null));
        Assert.AreEqual("(unnamed)", ScreensModel.DisplayName("  "));
    }
}

[TestClass]
public class FormatViewerModelTest
{
    [TestMethod]
    public async Task AFileWithNothingToShow_SaysSoInItsHeading()
    {
        var model = new FormatViewerModel(() => Task.FromResult<IReadOnlyList<FormatSection>>([]));
        await WaitForAsync(() => { model.Tick(); return model.Heading == "The file holds nothing to show."; });
        Assert.AreEqual("The file holds nothing to show.", model.Heading);
    }

    private static async Task WaitForAsync(Func<bool> done)
    {
        for (var i = 0; i < 500 && !done(); i++)
        {
            await Task.Delay(10);
        }
        Assert.IsTrue(done(), "the viewer finished reading");
    }
}

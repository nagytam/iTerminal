using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Remote;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Xaml.Models;
using Moq;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class FolderSelectorHistoryMaskTest
{
    private const string Remembered = "ftp://alice:s3cret@host/pub";

    private static FolderSelectorModel Model()
    {
        var settings = new Mock<ISettingsService>(MockBehavior.Loose);
        var history = new FolderHistoryService(settings.Object);
        history.Add(new Url(Remembered));
        return new FolderSelectorModel(settings.Object, history, new DriveInfoModel(), Mock.Of<IRemoteConnectionService>(), "/");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void HistoryRowIsLabelledMaskedButOpensWithTheStoredUrl()
    {
        var model = Model();
        model.GoToPage(2);

        var row = model.Rows.Single();

        Assert.AreEqual(Remembered, row.Location, "the stored text, with the password, is what the row opens");
        Assert.IsFalse(row.Text.Contains("s3cret", StringComparison.Ordinal), row.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PathSuggestionIsDrawnMaskedWhileMatchingUsesTheStoredText()
    {
        var model = Model();
        model.GoToPage(6);

        model.Path = "alice";

        var suggestion = Assert.ContainsSingle(model.Suggestions);
        Assert.AreEqual("ftp://alice:***@host/pub", suggestion);
    }
}

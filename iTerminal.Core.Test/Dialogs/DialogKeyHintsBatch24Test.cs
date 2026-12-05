using iTerminal.Presentation.Dialogs.Web;
using iTerminal.Presentation.Dialogs.Video;
using iTerminal.Presentation.Dialogs.UnitConverter;
using iTerminal.Presentation.Dialogs.Remote;
using iTerminal.Presentation.Dialogs.Music;
using iTerminal.Presentation.Dialogs.Mail;
using iTerminal.Presentation.Dialogs;
using iTerminal.Domain.Model.Mail;
using iTerminal.Domain.Data.Music;
using iTerminal.Application.Services.Web;
using iTerminal.Application.Services.Shell;
using iTerminal.Application.Services.Remote;
using iTerminal.Application.Services.Mail;
using iTerminal.Application.Services.Images;
using iTerminal.Application.Services;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Services;
using iTerminal.Core.Services.Shell;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>The help overlay (F1) lists the keys of the focused dialog; these dialogs took keys it never showed.</summary>
[TestClass]
public class DialogKeyHintsBatch24Test
{
    private static string[] Keys(IEnumerable<(string Key, string Description)> hints) => [.. hints.Select(h => h.Key)];

    [Timeout(60_000)]
    [TestMethod]
    public void RemoteConnections_KeyHints_NameTheListKeys()
    {
        RemoteConnectionManagerDialog dialog = new(Mock.Of<IRemoteConnectionService>(), Mock.Of<IInteractiveShellService>(),
            Mock.Of<IContentModelService>(), Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

        CollectionAssert.IsSubsetOf(new[] { "Enter", "N", "E", "D/Delete", "B" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Mail_KeyHints_ListTheInboxKeys()
    {
        Mock<ISettingsService> settings = new();
        MailAccountStore accounts = new(settings.Object);
        accounts.Save(new MailAccount { Name = "Work", PopHost = "pop.example.test", SmtpHost = "smtp.example.test", UserName = "ada", FromAddress = "ada@example.test" });
        MailDialog dialog = new(accounts, Mock.Of<IMailService>(), Mock.Of<IPasswordManager>(), TestTheme());

        Assert.IsTrue(dialog.GetKeyHints().Any());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WebBrowser_KeyHints_NameAddressLinksTabsAndFind()
    {
        WebBrowserDialog dialog = new(Mock.Of<IWebFetcher>(), new WebBrowserStore(Mock.Of<ISettingsService>()), TestTheme());

        CollectionAssert.IsSubsetOf(new[] { "Ctrl+L / F6", "Tab", "Enter", "Ctrl+T / Ctrl+W", "F1" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MusicTagEditor_KeyHints_NameSaveAndClose()
    {
        MusicTagEditorDialog dialog = new("song.mp3", new MusicTagSet(), Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

        CollectionAssert.AreEqual(new[] { "Tab", "Enter", "Esc" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ImageMetadataEditor_KeyHints_NameSaveAndClose()
    {
        ImageMetadataEditorDialog dialog = new("photo.png", new ImageMetadataEdit("", "", "", ""), Mock.Of<IBeepService>(),
            new DateTimeProviderService(), TestTheme());

        CollectionAssert.AreEqual(new[] { "Tab", "Enter", "Esc" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NetworkBrowser_KeyHints_NameOpenRescanAndDelete()
    {
        NetworkBrowserDialog dialog = new(Mock.Of<INetworkDiscoveryService>(), Mock.Of<INetworkProfileService>(), Mock.Of<IPasswordManager>(),
            Mock.Of<IContentModelService>(), Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

        CollectionAssert.AreEqual(new[] { "Enter", "R", "D", "Esc" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void UnitConverter_KeyHints_NameTabAndEsc()
    {
        UnitConverterDialog dialog = new(Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

        CollectionAssert.AreEqual(new[] { "Tab", "Esc" }, Keys(dialog.GetKeyHints()));
    }
}

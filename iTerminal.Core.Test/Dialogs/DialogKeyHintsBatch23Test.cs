using iTerminal.Presentation.Model;
using iTerminal.Presentation.Dialogs.Search;
using iTerminal.Presentation.Dialogs.PasswordManager;
using iTerminal.Presentation.Dialogs.PackageManager;
using iTerminal.Presentation.Dialogs.Documents;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Services.Search;
using iTerminal.Application.Services.PackageManager;
using iTerminal.Application.Services.Drives;
using iTerminal.Application.Services.Documents;
using iTerminal.Application.Services;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Widgets.Dialogs.CurrencyConverter;
using iTerminal.Presentation.Widgets.Dialogs.Translator;
using iTerminal.Core.Model;
using iTerminal.Core.Services;
using iTerminal.Presentation.Widgets.Services.Currency;
using iTerminal.Presentation.Widgets.Services.Translation;
using Microsoft.Extensions.Options;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>The help overlay (F1) lists the keys of the focused dialog; these dialogs took keys it never showed.</summary>
[TestClass]
public class DialogKeyHintsBatch23Test
{
    private static string[] Keys(IEnumerable<(string Key, string Description)> hints) => [.. hints.Select(h => h.Key)];

    [Timeout(60_000)]
    [TestMethod]
    public void ProcessManager_KeyHints_NameFilterAndMovement()
    {
        ProcessManagerDialog dialog = new(Mock.Of<IBeepService>(), new ProcessService(), new DateTimeProviderService(), TestTheme(), new SystemTimeProvider());

        CollectionAssert.IsSubsetOf(new[] { "Type", "Up/Down", "Ctrl+Home/End" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DiskManager_KeyHints_AreOfferedOnlyWhenDriveActionsExist()
    {
        using TaskManager taskManager = new();
        DiskManagerDialog without = new(taskManager, new DriveInfoModel(), TestTheme(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>());
        DiskManagerDialog with = new(taskManager, new DriveInfoModel(), TestTheme(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), Mock.Of<IDriveActionsService>());

        // Opening, filtering, sorting and reading again work without the drive actions; only the actions are left out.
        var withoutKeys = Keys(without.GetKeyHints()).ToList();
        CollectionAssert.IsSubsetOf(new[] { "Enter", "/", "T", "R" }, withoutKeys);
        CollectionAssert.DoesNotContain(withoutKeys, "E");
        CollectionAssert.DoesNotContain(withoutKeys, "F");
        CollectionAssert.DoesNotContain(withoutKeys, "M");
        CollectionAssert.IsSubsetOf(new[] { "Enter", "/", "T", "R", "E", "M" }, Keys(with.GetKeyHints()).ToList());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DocumentManager_KeyHints_NameSearchRescanAndPreview()
    {
        DocumentManagerDialog dialog = new(Mock.Of<IDocumentLibraryService>(), Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

        CollectionAssert.IsSubsetOf(new[] { "Type", "Enter", "Ctrl+R", "Ctrl+X", "Ctrl+T" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CurrencyConverter_KeyHints_NameRefreshAndSwap()
    {
        CurrencyConverterDialog dialog = new(Mock.Of<ICurrencyService>(), Mock.Of<ISettingsService>(), Mock.Of<IBeepService>(),
            new DateTimeProviderService(), TestTheme());

        CollectionAssert.AreEqual(new[] { "F5", "F6" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IPhoneBrowser_KeyHints_NameConnectAndRescan()
    {
        IPhoneBrowserDialog dialog = new(Mock.Of<IIPhoneDeviceService>(), Mock.Of<IContentModelService>(), TestTheme());

        CollectionAssert.AreEqual(new[] { "Enter", "R", "Esc" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FindFiles_KeyHints_NameSearchSendAndCancel()
    {
        FindFilesDialog dialog = new(Mock.Of<IFileSearchService>(), Mock.Of<IContentModelService>(), Mock.Of<IBeepService>(),
            new DateTimeProviderService(), TestTheme());

        CollectionAssert.IsSubsetOf(new[] { "Enter", "Ctrl+P", "Ctrl+X" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PasswordManager_KeyHints_NameTheListKeys()
    {
        PasswordManagerDialog dialog = new(Mock.Of<IPasswordManager>(), TestTheme());

        CollectionAssert.IsSubsetOf(new[] { "N", "Enter/E", "Delete/D", "V" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PackageManager_KeyHints_NameRefreshSearchAndInstalled()
    {
        PackageManagerDialog dialog = new(Mock.Of<IPackageManagerService>(), Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

        CollectionAssert.IsSubsetOf(new[] { "R", "S", "I", "X" }, Keys(dialog.GetKeyHints()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Translator_KeyHints_NameTranslateSwapDetectAndClear()
    {
        TranslatorDialog dialog = new(Mock.Of<ITranslationService>(), Mock.Of<ISettingsService>(), Options.Create(new TranslationOptions()), TestTheme());

        CollectionAssert.AreEqual(new[] { "F5", "F6", "F7", "F8" }, Keys(dialog.GetKeyHints()));
    }
}

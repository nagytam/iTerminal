using iTerminal.Core.Test.Helper;
using System.Resources;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Dialogs.CurrencyConverter;
using iTerminal.Presentation.Widgets.Services.Currency;
using iTerminal.Presentation.Widgets.Test.Services.Currency;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Presentation.Widgets.Test.Localization;

/// <summary>The converter's result line follows the chosen language, with the amount and the currencies filled in.</summary>
[TestClass]
public class CurrencyResultLanguageTest
{
    private IDisposable? _language;

    [TestCleanup]
    public void Reset() => _language?.Dispose();

    private void Speak(string code)
    {
        Localizer localizer = new(
        [
            new ResourceLocalizationSource(new ResourceManager("iConsole.Localization.Resources.Strings", typeof(Localizer).Assembly)),
            new ResourceLocalizationSource(new ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly)),
        ]);
        Assert.IsTrue(localizer.SetLanguage(code), code);
        _language?.Dispose();
        _language = UiText.Scope(localizer);
    }

    private static CurrencyConverterDialog Create()
    {
        var settings = new CurrencyTest.MemorySettings();
        return new CurrencyConverterDialog(
            new CurrencyService(new CurrencyTest.FakeProvider(), settings), settings, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WithNoRatesYetTheLineSaysSoInGerman()
    {
        Speak("de");

        Assert.AreEqual("Noch keine Kurse – F5 lädt sie herunter.", Create().ResultLine());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WithNoRatesYetTheLineIsEnglishWithNoLanguageChosen()
    {
        Assert.AreEqual("No rates yet — press F5 to download them.", Create().ResultLine());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnAmountThatIsNotANumberIsQuotedInGerman()
    {
        Speak("de");
        var settings = new CurrencyTest.MemorySettings();
        settings.Values[CurrencyService.RatesKey] = CurrencyTest.Sample().Serialize();
        CurrencyConverterDialog dialog = new(
            new CurrencyService(new CurrencyTest.FakeProvider(), settings), settings, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await dialog.RequestTask;
        dialog.AmountBox.Text = "abc";

        Assert.AreEqual("„abc” ist keine Zahl.", dialog.ResultLine());
    }
}

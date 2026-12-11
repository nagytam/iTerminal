using iTerminal.Presentation.Dialogs;
using iTerminal.Infrastructure.Services;
using iTerminal.Domain.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Data;
using iTerminal.Core.Data;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Services;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

/// <summary>Page 3 of the settings dialog: one switch for each widget of the menu bar.</summary>
[TestClass]
public class SettingsIndicatorsTabPageTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void EveryWidgetIsOnByDefault()
    {
        var page = new SettingsIndicatorsTabPage(new SettingsService(), TestTheme());

        foreach (string key in new[] { Settings.IsDateIndicatorEnabled, Settings.IsTimeIndicatorEnabled, Settings.IsOnlineIndicatorEnabled, Settings.IsAudioIndicatorEnabled, Settings.IsBatteryIndicatorEnabled, Settings.IsTaskIndicatorEnabled, Settings.IsMusicIndicatorEnabled, Settings.IsEthereumIndicatorEnabled, Settings.IsBitcoinIndicatorEnabled, Settings.IsWeatherIndicatorEnabled })
        {
            Assert.IsTrue(page.IsEnabled(key), key);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StoredChoicesAreLoaded()
    {
        var settings = new SettingsService();
        settings.Set(Settings.IsBatteryIndicatorEnabled, bool.FalseString);
        settings.Set(Settings.IsAudioIndicatorEnabled, bool.FalseString);
        settings.Set(Settings.IsTimeIndicatorEnabled, bool.FalseString);
        var page = new SettingsIndicatorsTabPage(settings, TestTheme());

        await page.OnInitializeAsync();

        Assert.IsFalse(page.IsEnabled(Settings.IsBatteryIndicatorEnabled));
        Assert.IsFalse(page.IsEnabled(Settings.IsAudioIndicatorEnabled));
        Assert.IsFalse(page.IsEnabled(Settings.IsTimeIndicatorEnabled));
        Assert.IsTrue(page.IsEnabled(Settings.IsDateIndicatorEnabled));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AQuotesChoiceMadeBeforeTheSplitStillAppliesToBothQuotes()
    {
        var settings = new SettingsService();
        settings.Set(Settings.IsQuotesIndicatorEnabled, bool.FalseString);
        var page = new SettingsIndicatorsTabPage(settings, TestTheme());

        await page.OnInitializeAsync();

        Assert.IsFalse(page.IsEnabled(Settings.IsBitcoinIndicatorEnabled));
        Assert.IsFalse(page.IsEnabled(Settings.IsEthereumIndicatorEnabled));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ChangingAChoiceIsStoredAtOnce()
    {
        var settings = new SettingsService();
        var page = new SettingsIndicatorsTabPage(settings, TestTheme());

        page.SetEnabled(Settings.IsWeatherIndicatorEnabled, false);

        Assert.AreEqual(bool.FalseString, settings.Get(Settings.IsWeatherIndicatorEnabled));
        Assert.IsFalse(page.IsEnabled(Settings.IsWeatherIndicatorEnabled));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheSwitchesFillTwoColumnsOfFiveRowsEach()
    {
        var page = new SettingsIndicatorsTabPage(new SettingsService(), TestTheme()) { ViewSize = new Size(40, 5) };

        page.OnInitializeLayout();

        var positions = page.Controls.AsSnapshot().Select(c => ((int)c.Position.X, (int)c.Position.Y)).ToList();
        CollectionAssert.AreEquivalent(
            Enumerable.Range(0, 5).SelectMany(row => new[] { (0, row), (20, row) }).ToList(),
            positions);
    }
}

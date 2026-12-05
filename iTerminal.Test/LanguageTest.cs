using iTerminal.Domain.Data;
using iTerminal.Application.Services;
using iConsole.Localization;

namespace iTerminal.Test;

/// <summary>The language selector used the way a person uses it: open it, pick a language, see the screen change.</summary>
[TestClass]
public class LanguageTest
{
    private TerminalApp _app = null!;

    [TestInitialize]
    public async Task StartAsync() => _app = await TerminalApp.StartAsync();

    [TestCleanup]
    public async Task StopAsync() => await (_app?.DisposeAsync() ?? ValueTask.CompletedTask);

    private async Task OpenSelectorAsync()
    {
        Assert.IsTrue(await _app.PressAsync("Ctrl+Shift+F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.LanguageDialog, "the language dialog to open");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task EnglishIsTheDefaultAndTheSelectorListsEveryLanguageByItsOwnName()
    {
        await _app.WaitForTextAsync("F1-Help");

        await OpenSelectorAsync();

        foreach (string name in new[] { "English", "Deutsch", "Français", "Español", "Italiano", "Magyar" })
        {
            await _app.WaitForTextAsync(name);
        }

        await _app.WaitForTextAsync("Enter:apply  Esc:close");
        await _app.PressAsync("Esc");
        await _app.WaitForNoDialogAsync();
        Assert.AreEqual("en", _app.Driver.GetRequiredService<ILocalizer>().LanguageCode);
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task PickingALanguageChangesTheFooterAndTheMenuAtOnceAndSavesTheChoice()
    {
        await OpenSelectorAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForNoDialogAsync();

        await _app.WaitForTextAsync("F1-Hilfe");
        await _app.WaitForTextAsync("Datei");
        await _app.WaitForTextGoneAsync("F1-Help");

        Assert.AreEqual("de", _app.Driver.GetRequiredService<ILocalizer>().LanguageCode);
        Assert.AreEqual("de", _app.Driver.GetRequiredService<ISettingsService>().Get(Settings.Language));
    }

    /// <summary>
    /// A German application must leave nothing behind for the next one in the same test process: the application started
    /// after it speaks English (its own saved language), not the German of the application that ran before.
    /// </summary>
    [Timeout(120_000)]
    [TestMethod]
    public async Task AnApplicationStartedAfterAGermanOneSpeaksEnglish()
    {
        await _app.SwitchToGermanAsync();

        await using TerminalApp next = await TerminalApp.StartAsync();
        await next.WaitForTextAsync("F1-Help");

        Assert.AreEqual("en", next.Driver.GetRequiredService<ILocalizer>().LanguageCode);
    }
}

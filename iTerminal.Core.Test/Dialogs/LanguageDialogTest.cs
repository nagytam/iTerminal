using iTerminal.Presentation.Dialogs;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services;
using System.Resources;
using iConsole.Controls;
using iConsole.Localization;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Services;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

/// <summary>Ctrl+Shift+F3: pick the language of the interface; it applies at once and is saved in the settings.</summary>
[TestClass]
public class LanguageDialogTest
{
    private static Localizer CreateLocalizer(ISettingsService settings) =>
        new(
            [new ResourceLocalizationSource(new ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly))],
            new SettingsLanguageStore(settings));

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListsEveryLanguageByItsOwnNameAndMarksTheOneInUse()
    {
        var dialog = new LanguageDialog(CreateLocalizer(new SettingsService()), TestTheme());
        await ShowAsync(dialog);

        var screen = Render(dialog);

        foreach (string name in new[] { "Deutsch", "Français", "Español", "Italiano", "Magyar" })
        {
            AssertScreenContains(screen, name);
        }

        AssertScreenContains(screen, "English");
        AssertScreenContains(screen, "•");
        AssertScreenContains(screen, "Enter:apply  Esc:close");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterAppliesTheLanguageUnderTheCursorSavesItAndCloses()
    {
        var settings = new SettingsService();
        var localizer = CreateLocalizer(settings);
        var dialog = new LanguageDialog(localizer, TestTheme());
        var root = await ShowAsync(dialog);
        int raised = 0;
        localizer.LanguageChanged += (_, _) => raised++;

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        Assert.AreEqual("de", localizer.LanguageCode);
        Assert.AreEqual("de", settings.Get(iTerminal.Domain.Data.Settings.Language));
        Assert.AreEqual(1, raised);
        Assert.IsFalse(root.Controls.AsSnapshot().Contains(dialog), "the dialog closes");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SpaceAppliesTheLanguageUnderTheCursorLikeEnter()
    {
        var localizer = CreateLocalizer(new SettingsService());
        var dialog = new LanguageDialog(localizer, TestTheme());
        await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Spacebar, ' '));

        Assert.AreEqual("de", localizer.LanguageCode);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AClickOnALanguageMovesTheCursorButDoesNotChangeTheLanguage()
    {
        var localizer = CreateLocalizer(new SettingsService());
        var dialog = new LanguageDialog(localizer, TestTheme());
        var root = await ShowAsync(dialog);

        // The list starts two columns and one row inside the dialog; row 1 is the second language, German.
        var click = new iConsole.Data.MouseEvent
        {
            Position = new iConsole.Data.Position(dialog.AbsolutePosition.X + 4, dialog.AbsolutePosition.Y + 2),
            LeftClicked = true,
        };
        await dialog.HandleMouseEventAsync(click);

        Assert.AreEqual("en", localizer.LanguageCode, "a stray click must not change the language of the whole interface");
        Assert.AreEqual("de", dialog.Selected.Code);
        Assert.IsTrue(root.Controls.AsSnapshot().Contains(dialog), "the dialog stays open after a click");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheCursorStartsOnTheLanguageInUseAndTheDialogSpeaksIt()
    {
        var localizer = CreateLocalizer(new SettingsService());
        localizer.SetLanguage("hu");
        var dialog = new LanguageDialog(localizer, TestTheme());
        await ShowAsync(dialog);
        dialog.Load();

        Assert.AreEqual("hu", dialog.Selected.Code);
        Assert.AreEqual("Nyelv", dialog.Title);
        AssertScreenContains(Render(dialog), "Enter:alkalmaz  Esc:bezárás");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscapeClosesWithoutChangingTheLanguage()
    {
        var localizer = CreateLocalizer(new SettingsService());
        var dialog = new LanguageDialog(localizer, TestTheme());
        await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.AreEqual("en", localizer.LanguageCode);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ApplyingAnotherLanguage_SaysThatSomeDialogsChangeAfterARestart()
    {
        var localizer = CreateLocalizer(new SettingsService());
        var notifications = new Moq.Mock<iConsole.Services.INotificationService>();
        var dialog = new LanguageDialog(localizer, TestTheme(), notifications.Object);
        await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        notifications.Verify(n => n.Notify(Moq.It.IsAny<string>(), Moq.It.Is<string?>(m => m != null && m.Contains("Neustart")), Moq.It.IsAny<iConsole.Services.NotificationSeverity>(), Moq.It.IsAny<TimeSpan?>()), Moq.Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ApplyingTheLanguageAlreadyInUse_SaysNothing()
    {
        var localizer = CreateLocalizer(new SettingsService());
        var notifications = new Moq.Mock<iConsole.Services.INotificationService>();
        var dialog = new LanguageDialog(localizer, TestTheme(), notifications.Object);
        await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        notifications.Verify(n => n.Notify(Moq.It.IsAny<string>(), Moq.It.IsAny<string?>(), Moq.It.IsAny<iConsole.Services.NotificationSeverity>(), Moq.It.IsAny<TimeSpan?>()), Moq.Times.Never);
    }
}
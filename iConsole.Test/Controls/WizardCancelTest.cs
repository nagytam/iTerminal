using iConsole.Controls;
using iConsole.Controls.Wizard;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls;

[TestClass]
public class WizardCancelTest
{
    private static IThemeService Theme()
    {
        var themeService = new Mock<IThemeService>();
        themeService.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return themeService.Object;
    }

    private static Wizard Create()
    {
        IThemeService theme = Theme();
        var wizard = new Wizard(theme) { ViewSize = new Size(40, 8) };
        wizard.AddStep(new WizardStep("Name", new Label("page", theme)));
        wizard.AddStep(new WizardStep("Done", new Label("page", theme)));
        return wizard;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Cancel_RaisesCancelledOnce_AndMarksTheWizard()
    {
        Wizard wizard = Create();
        var cancelled = 0;
        wizard.Cancelled += (_, _) => cancelled++;

        Assert.IsTrue(wizard.Cancel());
        Assert.IsFalse(wizard.Cancel());

        Assert.AreEqual(1, cancelled);
        Assert.IsTrue(wizard.IsCancelled);
        Assert.IsFalse(wizard.IsFinished);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Cancel_StopsFurtherMovesAndFinish()
    {
        Wizard wizard = Create();
        wizard.Cancel();

        Assert.IsFalse(await wizard.NextAsync());
        Assert.AreEqual(0, wizard.CurrentIndex);
        Assert.IsFalse(wizard.Back());
        Assert.IsFalse(wizard.IsFinished);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Cancel_HasNoEffect_AfterTheWizardFinished()
    {
        Wizard wizard = Create();
        var cancelled = 0;
        wizard.Cancelled += (_, _) => cancelled++;
        var finished = 0;
        wizard.Finished += (_, _) => finished++;

        Assert.IsTrue(await wizard.NextAsync());
        Assert.IsTrue(await wizard.NextAsync());
        Assert.AreEqual(1, finished);

        Assert.IsFalse(wizard.Cancel());
        Assert.AreEqual(0, cancelled);
        Assert.IsFalse(wizard.IsCancelled);
    }
}

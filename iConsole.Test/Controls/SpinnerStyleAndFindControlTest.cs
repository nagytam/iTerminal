using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Test.Core;
using Moq;

namespace iConsole.Test.Controls;

[TestClass]
public class SpinnerStyleAndFindControlTest
{
    private static IThemeService Theme()
    {
        var themeService = new Mock<IThemeService>();
        themeService.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return themeService.Object;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EveryStyle_HasOneColumnFrames()
    {
        foreach (var style in Enum.GetValues<SpinnerStyle>())
        {
            var spinner = new Spinner(Theme(), Mock.Of<IDateTimeProviderService>()) { Style = style, ViewSize = new Size(3, 1) };
            var screen = new ScreenBuffer(3, 1);

            spinner.Draw(screen);

            Assert.AreNotEqual(' ', screen.Line(0)[0], style.ToString());
            Assert.AreEqual("  ", screen.Line(0)[1..], style.ToString());
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FindControl_LooksThroughTheWholeTree_ByNameAndType()
    {
        var root = new Control(Theme());
        var panel = new Control(Theme());
        var deep = new Label("x", Theme());
        root.AddControl(panel, "panel");
        panel.AddControl(deep, "deep");

        Assert.AreSame(deep, root.FindControl<Label>("deep"));
        Assert.IsNull(root.FindControl<Spinner>("deep"), "Another type is not it.");
        Assert.IsNull(root.FindControl<Label>("missing"));
    }
}

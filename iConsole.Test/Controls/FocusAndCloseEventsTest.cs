using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls;

[TestClass]
public class FocusAndCloseEventsTest
{
    private static IThemeService Theme()
    {
        var themeService = new Mock<IThemeService>();
        themeService.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return themeService.Object;
    }

    private static CheckBox FocusableBox(IThemeService theme) =>
        new(theme) { CanFocus = true, Position = new Position(0, 0), ViewSize = new Size(10, 1) };

    [Timeout(60_000)]
    [TestMethod]
    public void GotFocusAndLostFocus_FollowTheFocusAcrossSiblings()
    {
        IThemeService theme = Theme();
        var root = new Window(theme) { ViewSize = new Size(40, 10) };
        var first = FocusableBox(theme);
        var second = FocusableBox(theme);
        root.AddControl(first);
        root.AddControl(second);

        var gotFirst = 0;
        var lostFirst = 0;
        var gotSecond = 0;
        var lostSecond = 0;
        first.GotFocus += (_, _) => gotFirst++;
        first.LostFocus += (_, _) => lostFirst++;
        second.GotFocus += (_, _) => gotSecond++;
        second.LostFocus += (_, _) => lostSecond++;

        first.SetFocus();
        Assert.AreEqual(1, gotFirst);
        Assert.AreEqual(0, lostFirst);

        second.SetFocus();
        Assert.AreEqual(1, lostFirst, "the first control loses focus when the second takes it");
        Assert.AreEqual(1, gotSecond);
        Assert.AreEqual(0, lostSecond);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void GotFocus_IsNotRaisedAgain_WhenFocusIsSetOnTheFocusedControl()
    {
        IThemeService theme = Theme();
        var root = new Window(theme) { ViewSize = new Size(40, 10) };
        var box = FocusableBox(theme);
        root.AddControl(box);

        var got = 0;
        box.GotFocus += (_, _) => got++;

        box.SetFocus();
        box.SetFocus();

        Assert.AreEqual(1, got);
        Assert.IsTrue(box.IsFocused);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void LostFocus_IsRaised_WhenTheRootResetsFocus()
    {
        IThemeService theme = Theme();
        var root = new Window(theme) { ViewSize = new Size(40, 10) };
        var box = FocusableBox(theme);
        root.AddControl(box);
        box.SetFocus();

        var lost = 0;
        box.LostFocus += (_, _) => lost++;

        root.ResetFocus();

        Assert.AreEqual(1, lost);
        Assert.IsFalse(box.IsFocused);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Closing_And_Closed_AreRaisedOnceForAnOpenWindow_AndNeverForAClosedOne()
    {
        IThemeService theme = Theme();
        var window = new Window(theme) { ViewSize = new Size(20, 5), IsVisible = true };

        var closing = 0;
        var closed = 0;
        window.Closing += (_, _) => closing++;
        window.Closed += (_, _) => closed++;

        window.Close();
        Assert.AreEqual(1, closing);
        Assert.AreEqual(1, closed);
        Assert.IsFalse(window.IsVisible);

        window.Close();
        Assert.AreEqual(1, closing, "a window that is already closed raises nothing");
        Assert.AreEqual(1, closed);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Closing_IsRaisedBeforeTheWindowIsHidden_AndClosedAfter()
    {
        IThemeService theme = Theme();
        var window = new Window(theme) { ViewSize = new Size(20, 5), IsVisible = true };
        var order = new List<string>();
        window.Closing += (_, _) => order.Add($"closing visible={window.IsVisible}");
        window.Closed += (_, _) => order.Add($"closed visible={window.IsVisible}");

        window.Close();

        CollectionAssert.AreEqual(new[] { "closing visible=True", "closed visible=False" }, order);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Popup_RaisesClosingAndClosedOnce_WhenItCloses()
    {
        IThemeService theme = Theme();
        var root = new Window(theme) { Position = new Position(0, 0), ViewSize = new Size(80, 25) };
        var owner = new CheckBox(theme) { Position = new Position(5, 5), ViewSize = new Size(10, 1) };
        root.AddControl(owner);
        var popup = new Popup(theme) { ViewSize = new Size(20, 6) };
        await popup.ShowAsync(owner);

        var closing = 0;
        var closed = 0;
        popup.Closing += (_, _) => closing++;
        popup.Closed += (_, _) => closed++;

        popup.Close();
        Assert.AreEqual(1, closing);
        Assert.AreEqual(1, closed);
        Assert.IsFalse(popup.IsOpen);

        popup.Close();
        Assert.AreEqual(1, closing, "a popup that is not open raises nothing");
        Assert.AreEqual(1, closed);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CancelledClosing_KeepsTheWindowOpen_AndRaisesNoClosed()
    {
        IThemeService theme = Theme();
        var window = new Window(theme) { ViewSize = new Size(20, 5), IsVisible = true };
        var closed = 0;
        window.Closing += (_, args) => args.Cancel = true;
        window.Closed += (_, _) => closed++;

        window.Close();

        Assert.IsTrue(window.IsVisible);
        Assert.AreEqual(0, closed);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CloseOverride_WhoseCloseIsCancelled_DoesNotRunItsCleanUp()
    {
        var window = new CleanUpWindow(Theme()) { ViewSize = new Size(20, 5), IsVisible = true };
        window.Closing += (_, args) => args.Cancel = true;

        window.Close();

        Assert.IsFalse(window.CleanedUp);
        Assert.IsTrue(window.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CloseOverride_NotCancelled_RunsItsCleanUpAndRaisesClosingOnce()
    {
        var window = new CleanUpWindow(Theme()) { ViewSize = new Size(20, 5), IsVisible = true };
        var closing = 0;
        window.Closing += (_, _) => closing++;

        window.Close();

        Assert.IsTrue(window.CleanedUp);
        Assert.AreEqual(1, closing);
        Assert.IsFalse(window.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CancelledPopupClose_KeepsThePopupOpen()
    {
        IThemeService theme = Theme();
        var root = new Window(theme) { Position = new Position(0, 0), ViewSize = new Size(80, 25) };
        var owner = new CheckBox(theme) { Position = new Position(5, 5), ViewSize = new Size(10, 1) };
        root.AddControl(owner);
        var popup = new Popup(theme) { ViewSize = new Size(20, 6) };
        await popup.ShowAsync(owner);
        var closed = 0;
        popup.Closing += (_, args) => args.Cancel = true;
        popup.Closed += (_, _) => closed++;

        popup.Close();

        Assert.IsTrue(popup.IsOpen);
        Assert.AreEqual(0, closed);
    }

    /// <summary>A window whose close does clean-up first, the way the dialogs do, and gates it with <c>BeginClose</c>.</summary>
    private sealed class CleanUpWindow(IThemeService theme) : Window(theme)
    {
        public bool CleanedUp { get; private set; }

        public override void Close()
        {
            if (!BeginClose())
            {
                return;
            }

            CleanedUp = true;
            base.Close();
        }
    }
}

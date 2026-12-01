using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls;

[TestClass]
public class TextBoxSubmittedTest
{
    private static TextBox FocusedBox(string text)
    {
        var theme = new Mock<IThemeService>();
        theme.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        var box = new TextBox(new Mock<IBeepService>().Object, new Mock<IDateTimeProviderService>().Object, theme.Object)
        {
            Text = text,
            ViewSize = new Size(25, 1),
        };
        box.ScrollableModel.ScrollableSize = new Size(box.TextLength, 1);
        box.ScrollableModel.ViewSize = new Size(25, 1);
        box.SetFocus();
        return box;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterRaisesSubmittedWithTheText_AndLeavesTheTextAlone()
    {
        TextBox box = FocusedBox("hello");
        var submitted = new List<string>();
        box.Submitted += (_, text) => submitted.Add(text);

        bool handled = await box.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));

        CollectionAssert.AreEqual(new[] { "hello" }, submitted);
        Assert.IsTrue(handled);
        Assert.AreEqual("hello", box.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterWithoutASubscriber_IsLeftToTheParent()
    {
        TextBox box = FocusedBox("hello");

        bool handled = await box.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));

        Assert.IsFalse(handled);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TypingRaisesNoSubmitted()
    {
        TextBox box = FocusedBox(string.Empty);
        var submitted = 0;
        box.Submitted += (_, _) => submitted++;

        await box.HandleKeyEventAsync(new KeyEvent('a', ConsoleKey.A, false, false, false));

        Assert.AreEqual(0, submitted);
        Assert.AreEqual("a", box.Text);
    }
}

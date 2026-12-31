using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls;

/// <summary>Keys a focused control declines are offered to every control; a box that requires focus leaves them alone.</summary>
[TestClass]
public class TextBoxRequiresFocusTest
{
    private static TextBox Box(bool requiresFocus)
    {
        var theme = new Mock<IThemeService>();
        theme.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        var box = new TextBox(new Mock<IBeepService>().Object, new Mock<IDateTimeProviderService>().Object, theme.Object)
        {
            Text = "hello",
            ViewSize = new Size(25, 1),
            RequiresFocus = requiresFocus,
        };
        box.ScrollableModel.ScrollableSize = new Size(box.TextLength, 1);
        box.ScrollableModel.ViewSize = new Size(25, 1);
        box.ScrollableModel.CursorPosition.X = 2;
        return box;
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow('x', ConsoleKey.X)]
    [DataRow('\b', ConsoleKey.Backspace)]
    [DataRow('\0', ConsoleKey.Delete)]
    [DataRow('\0', ConsoleKey.Home)]
    [DataRow('\0', ConsoleKey.End)]
    [DataRow('\0', ConsoleKey.LeftArrow)]
    public async Task WithoutFocus_TheKeyIsLeftAlone(char character, ConsoleKey key)
    {
        TextBox box = Box(requiresFocus: true);

        bool handled = await box.HandleKeyEventAsync(new KeyEvent(character, key, false, false, false));

        Assert.IsFalse(handled);
        Assert.AreEqual("hello", box.Text);
        Assert.AreEqual(2, box.ScrollableModel.CursorPosition.X);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WithFocus_TheBoxIsTypedInto()
    {
        TextBox box = Box(requiresFocus: true);
        box.SetFocus();
        box.ScrollableModel.CursorPosition.X = 2;

        await box.HandleKeyEventAsync(new KeyEvent('x', ConsoleKey.X, false, false, false));

        Assert.AreEqual("hexllo", box.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ByDefault_AnUnfocusedBoxStillTakesTyping()
    {
        TextBox box = Box(requiresFocus: false);

        await box.HandleKeyEventAsync(new KeyEvent('x', ConsoleKey.X, false, false, false));

        Assert.AreEqual("hexllo", box.Text);
    }
}

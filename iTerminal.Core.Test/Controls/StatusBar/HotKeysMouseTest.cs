using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Commands;
using iTerminal.Core.Services;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Controls.StatusBar.Test;

/// <summary>
/// A click on the hot key bar runs the button under the pointer, and only that one: a button of another layer
/// that is hidden keeps the position of its last layout and must not take the click.
/// </summary>
[TestClass]
public class HotKeysMouseTest
{
    /// <summary>Exposes the modifier state the bar otherwise reads from the physical keyboard.</summary>
    private sealed class TestHotKeys() : HotKeys(
        null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!,
        null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!,
        NullSettingsService.Instance, null!, TestTheme(), null!, null!, null!, null!)
    {
        public void Hold(bool shift = false)
        {
            IsShiftActive = shift;
        }
    }

    private static Mock<ICommand> Command(ConsoleKey key, bool shift)
    {
        var command = new Mock<ICommand>();
        command.Setup(c => c.CanExecute()).Returns(true);
        command.Setup(c => c.RunAsync(It.IsAny<object?>())).ReturnsAsync(true);
        command.Setup(c => c.ActiveKey).Returns(new Key(key, shift, false, false));
        return command;
    }

    /// <summary>A bar with none of the built-in buttons, so only the ones a test adds take part.</summary>
    private static TestHotKeys EmptyBar(Control parent)
    {
        var hotKeys = new TestHotKeys();
        foreach (var button in hotKeys.Controls.AsSnapshot().OfType<Button>().ToList())
        {
            hotKeys.RemoveControl(button);
        }
        parent.AddControl(hotKeys);
        return hotKeys;
    }

    private static void Add(HotKeys hotKeys, string title, Mock<ICommand> command)
    {
        var button = new Button(title, command.Object, TestTheme()) { Position = new Position(0, 0), ViewSize = new Size(8, 1), IsVisible = false };
        hotKeys.AddControl(button);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClickingAVisibleButtonRunsItsCommand()
    {
        var parent = new Control(TestTheme()) { ViewSize = new Size(400, 1) };
        var hotKeys = EmptyBar(parent);
        var f1 = Command(ConsoleKey.F1, shift: false);
        Add(hotKeys, "F1-Help", f1);
        hotKeys.LayoutHotKeysRow();

        var handled = await parent.HandleMouseEventAsync(new MouseEvent { Position = new Position(1, 0), LeftClicked = true });

        Assert.IsTrue(handled);
        f1.Verify(c => c.RunAsync(It.IsAny<object?>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AHiddenButtonOfAnotherLayerDoesNotTakeTheClick()
    {
        var parent = new Control(TestTheme()) { ViewSize = new Size(400, 1) };
        var hotKeys = EmptyBar(parent);
        var f1 = Command(ConsoleKey.F1, shift: false);
        var shiftF1 = Command(ConsoleKey.F1, shift: true);
        Add(hotKeys, "F1-Help", f1);
        Add(hotKeys, "Shift-F1-Other", shiftF1);
        hotKeys.LayoutHotKeysRow();

        // Shift is held: the plain key is hidden but still sits where the base layer put it.
        hotKeys.Hold(shift: true);
        hotKeys.LayoutHotKeysRow();
        var shown = hotKeys.Controls.AsSnapshot().OfType<Button>().Single(b => b.IsVisible);
        var click = new MouseEvent { Position = new Position(shown.AbsolutePosition.X + 1, shown.AbsolutePosition.Y), LeftClicked = true };

        await parent.HandleMouseEventAsync(click);

        f1.Verify(c => c.RunAsync(It.IsAny<object?>()), Times.Never);
        shiftF1.Verify(c => c.RunAsync(It.IsAny<object?>()), Times.Once);
    }
}

using iTerminal.Application.Services;
using HotKeys = iTerminal.Presentation.Controls.StatusBar.HotKeys;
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

    /// <summary>Adds a button the way the bar's own are set up: a click runs it without taking the focus.</summary>
    private static void Add(HotKeys hotKeys, string title, Mock<ICommand> command)
    {
        var button = new Button(title, command.Object, TestTheme()) { Position = new Position(0, 0), ViewSize = new Size(8, 1), IsVisible = false, FocusesOnClick = false };        hotKeys.AddControl(button);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheBarsOwnButtonsDoNotTakeTheFocusOnAClick()
    {
        var hotKeys = new TestHotKeys();

        var buttons = hotKeys.Controls.AsSnapshot().OfType<Button>().ToList();
        Assert.IsTrue(buttons.Count > 0);
        Assert.IsTrue(buttons.All(b => !b.FocusesOnClick));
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
    public async Task ClickingAHotKeyRunsItsCommandWithoutMovingTheFocusToTheBar()
    {
        var parent = new Control(TestTheme()) { ViewSize = new Size(400, 1) };
        var panel = new Control(TestTheme()) { CanFocus = true, ViewSize = new Size(40, 1) };
        parent.AddControl(panel);
        var hotKeys = EmptyBar(parent);
        var f3 = Command(ConsoleKey.F3, shift: false);
        Add(hotKeys, "F3-View", f3);
        hotKeys.LayoutHotKeysRow();
        panel.SetFocus();
        var button = hotKeys.Controls.AsSnapshot().OfType<Button>().Single();

        var handled = await parent.HandleMouseEventAsync(new MouseEvent { Position = new Position(button.AbsolutePosition.X + 1, button.AbsolutePosition.Y), LeftClicked = true });

        Assert.IsTrue(handled);
        f3.Verify(c => c.RunAsync(It.IsAny<object?>()), Times.Once);
        Assert.IsTrue(panel.IsFocused, "The focused panel keeps the focus after a hot key click.");
        Assert.IsFalse(button.IsFocused, "The hot key bar does not take the focus on a click.");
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

using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls;

/// <summary>A button from markup has no command until one is set: pressing it must do nothing.</summary>
[TestClass]
public class ButtonWithoutCommandTest
{
    [Timeout(10_000)]
    [TestMethod]
    public async Task AClickAndSpace_DoNothing()
    {
        var button = new Button(new Mock<IThemeService>().Object) { ViewSize = new Size(10, 1) };

        await button.HandleMouseEventAsync(new MouseEvent { Position = new Position(0, 0), LeftClicked = true });
        await button.HandleKeyEventAsync(new KeyEvent(' ', ConsoleKey.Spacebar, false, false, false));
        await button.Commands[0].RunAsync(null);
        await button.TriggerHotKeyAsync();
    }
}

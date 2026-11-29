using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Drivers;
using iConsole.Services;
using Buffer = iConsole.Buffers.Buffer;

namespace iConsole.Controls.PopUpWindows.Test;

/// <summary>
/// A dialog opened from another dialog shares no layer with it. Dialogs on one layer repaint over each other, so the one beneath,
/// repainting on its own while a background task runs, showed through the one on top: it flickered.
/// </summary>
[TestClass]
public class PopUpWindowLayerTest
{
    private static Mock<IThemeService> ThemeMock()
    {
        var theme = new Mock<IThemeService>();
        theme.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());
        return theme;
    }

    private static Buffer CreateBuffer()
    {
        var driver = new Mock<IConsoleDriver>();
        driver.Setup(d => d.WindowSize).Returns(new Size(80, 25));
        driver.Setup(d => d.ForegroundColor).Returns(Color.White);
        driver.Setup(d => d.BackgroundColor).Returns(Color.Black);
        return new Buffer(driver.Object);
    }

    /// <summary>One frame as the renderer makes it: the layers the screen needs, the given controls drawn, then composited.</summary>
    private static void Frame(Buffer buffer, IControl screen, params IControl[] drawn)
    {
        buffer.UpdateLayers(screen.GetMaxZOrder());
        foreach (IControl control in drawn)
        {
            control.Draw(buffer);
        }

        buffer.Merge();
    }

    private static Dialog CreateDialog(IThemeService theme, string title, Position position, Size size) =>
        new(title, theme) { Position = position, ViewSize = size };

    [TestMethod]
    [Timeout(60_000)]
    public async Task ADialogOnAnEmptyScreenStaysOnTheFirstLayer()
    {
        var theme = ThemeMock().Object;
        var screen = new Control(theme) { ViewSize = new Size(80, 25) };
        var dialog = CreateDialog(theme, "First", new Position(0, 0), new Size(40, 12));

        await screen.ShowDialogAsync(dialog);

        Assert.AreEqual(1, dialog.ZOrder);
    }

    [TestMethod]
    [Timeout(60_000)]
    public async Task ADialogOpenedFromAnotherDialogGetsALayerAboveIt()
    {
        var theme = ThemeMock().Object;
        var screen = new Control(theme) { ViewSize = new Size(80, 25) };
        var lower = CreateDialog(theme, "Studio", new Position(0, 0), new Size(60, 20));
        await screen.ShowDialogAsync(lower);
        var upper = CreateDialog(theme, "Chat", new Position(10, 4), new Size(30, 8));

        await lower.ShowDialogAsync(upper);

        Assert.IsTrue(upper.ZOrder > lower.ZOrder, $"The dialog opened from another must be drawn above it (lower {lower.ZOrder}, upper {upper.ZOrder}).");
    }

    [TestMethod]
    [Timeout(60_000)]
    public async Task TheDialogOnTopKeepsItsCellsWhenTheOneBeneathRepaints()
    {
        var theme = ThemeMock().Object;
        var screen = new Control(theme) { ViewSize = new Size(80, 25) };
        var lower = CreateDialog(theme, "Studio", new Position(0, 0), new Size(60, 20));
        await screen.ShowDialogAsync(lower);
        var upper = CreateDialog(theme, "Chat", new Position(10, 4), new Size(30, 8));
        await lower.ShowDialogAsync(upper);

        // The top dialog is drawn once, then only the one beneath repaints (as a background refresh makes it do).
        Buffer buffer = CreateBuffer();
        Frame(buffer, screen, upper, lower);
        Frame(buffer, screen, lower);
        Frame(buffer, screen, lower);

        Buffer reference = CreateBuffer();
        Frame(reference, screen, upper);

        int left = (int)upper.Position.X;
        int top = (int)upper.Position.Y;
        for (int y = top; y < top + (int)upper.ViewSize.Height; y++)
        {
            for (int x = left; x < left + (int)upper.ViewSize.Width; x++)
            {
                Assert.AreEqual(reference.MergedLayer[y].Span[x].Char, buffer.MergedLayer[y].Span[x].Char,
                    $"The top dialog's cell ({x},{y}) changed when the dialog beneath repainted.");
            }
        }
    }
}

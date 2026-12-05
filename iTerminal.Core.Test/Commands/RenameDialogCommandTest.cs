using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Core.Commands;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Model;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Commands.Test;

[TestClass]
public class RenameDialogCommandTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Constructor_Default_ShouldCreateInstance()
    {
        // Arrange

        // Act
        var type = typeof(iTerminal.Presentation.Commands.RenameDialogCommand);
        object? instance = null;
        try { instance = Activator.CreateInstance(type); }
        catch
        {
            foreach (var c in type.GetConstructors())
            {
                var args = c.GetParameters().Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
                try { instance = c.Invoke(args); break; } catch { }
            }
        }

        Assert.IsNotNull(instance, "Could not instantiate iTerminal.Presentation.Commands.RenameDialogCommand");
    }

    private sealed class FakeBottomBar(IThemeService themeService) : Window(themeService), IBottomBar
    {
        public int PreferredHeight(int configuredHeight) => configuredHeight;

        public event EventHandler? PreferredHeightChanged
        {
            add { }
            remove { }
        }
    }

    /// <summary>F6 on the hot key bar is disabled while the AI chat has the focus, as the other file commands are.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_FollowsTheFilePanelFocus()
    {
        var theme = TestTheme();
        var root = new Window(theme);
        var bar = new FakeBottomBar(theme) { CanFocus = true };
        root.AddControl(bar);
        bar.SetFocus();

        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(new Url("file:///tmp/report.txt"));
        var panel = new Mock<IContentModel>(MockBehavior.Loose);
        panel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        panel.Setup(m => m.ExistsFile(It.IsAny<Url>())).Returns(true);
        panel.Setup(m => m.ExistsFileAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.GetLastContentModel()).Returns(panel.Object);

        var dialog = new RenameDialog(Mock.Of<IBeepService>(), new DateTimeProviderService(), contentModelService.Object, theme);
        var command = new RenameDialogCommand(dialog, contentModelService.Object) { Control = bar };

        Assert.IsFalse(command.CanExecute());

        var panelWindow = new Window(theme) { CanFocus = true };
        root.AddControl(panelWindow);
        panelWindow.SetFocus();
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(panel.Object);
        command.Control = panelWindow;

        Assert.IsTrue(command.CanExecute());
    }
}

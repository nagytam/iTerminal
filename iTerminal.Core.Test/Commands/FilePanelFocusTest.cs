using iTerminal.Presentation.Commands;
using iTerminal.Application.Extensions;
using iConsole.Controls;
using iConsole.Interfaces;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Core.Commands;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Commands.Test;

/// <summary>The file-panel commands act on the panel with the focus; off a panel they are disabled, but a menu over a panel still uses it.</summary>
[TestClass]
public class FilePanelFocusTest
{
    private static IThemeService Theme()
    {
        Mock<IThemeService> theme = new();
        theme.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());
        return theme.Object;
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

    private static Window Focusable(IThemeService theme)
    {
        Window window = new(theme) { CanFocus = true };
        return window;
    }

    private static IContentModelService Service(IContentModel? focused, IContentModel? last)
    {
        Mock<IContentModelService> service = new();
        service.Setup(s => s.GetFocusedModel()).Returns(focused);
        service.Setup(s => s.GetLastContentModel()).Returns(last);
        return service.Object;
    }

    [TestMethod]
    public void AiBarFocused_NoFileOperationModel()
    {
        var theme = Theme();
        var root = new Window(theme);
        var bar = new FakeBottomBar(theme) { CanFocus = true };
        root.AddControl(bar);
        bar.SetFocus();
        var panel = Mock.Of<IContentModel>();

        var model = Service(null, panel).FileOperationModel(bar);

        Assert.IsNull(model);
        Assert.IsTrue(FilePanelFocus.IsOnNonPanelFocus(bar));
    }

    [TestMethod]
    public void FilePanelFocused_ReturnsTheFocusedPanel()
    {
        var theme = Theme();
        var root = new Window(theme);
        var panel = Focusable(theme);
        root.AddControl(panel);
        panel.SetFocus();
        var focused = Mock.Of<IContentModel>();

        var model = Service(focused, focused).FileOperationModel(panel);

        Assert.AreSame(focused, model);
        Assert.IsFalse(FilePanelFocus.IsOnNonPanelFocus(panel));
    }

    [TestMethod]
    public void MenuOverAPanel_FallsBackToTheLastPanel()
    {
        var theme = Theme();
        var root = new Window(theme);
        var bar = new FakeBottomBar(theme) { CanFocus = true };
        var menu = Focusable(theme);
        root.AddControl(bar);
        root.AddControl(menu);
        menu.SetFocus();
        var lastPanel = Mock.Of<IContentModel>();

        var model = Service(null, lastPanel).FileOperationModel(menu);

        Assert.AreSame(lastPanel, model);
        Assert.IsFalse(FilePanelFocus.IsOnNonPanelFocus(menu));
    }

    [TestMethod]
    public void NoControl_KeepsTheLastPanel()
    {
        var lastPanel = Mock.Of<IContentModel>();

        var model = Service(null, lastPanel).FileOperationModel(null);

        Assert.AreSame(lastPanel, model);
    }

    [TestMethod]
    public void NonPanelFocusKind_NamesTheBottomBar_AndNullOnAPanel()
    {
        var theme = Theme();
        var root = new Window(theme);
        var bar = new FakeBottomBar(theme) { CanFocus = true };
        var panel = Focusable(theme);
        root.AddControl(bar);
        root.AddControl(panel);

        bar.SetFocus();
        Assert.AreEqual("AiChat", FilePanelFocus.NonPanelFocusKind(bar));

        panel.SetFocus();
        Assert.IsNull(FilePanelFocus.NonPanelFocusKind(panel));
    }

    [TestMethod]
    public void DialogFocused_FocusedDialogIsTheDialogTheFocusIsIn()
    {
        var theme = Theme();
        var root = new Window(theme);
        var dialog = new iConsole.Dialogs.Dialog("Test", theme) { IsVisible = true };
        root.AddControl(dialog);
        var field = Focusable(theme);
        dialog.AddControl(field);
        field.SetFocus();

        Assert.AreSame(dialog, FilePanelFocus.FocusedDialog(field));
        Assert.IsNull(FilePanelFocus.NonPanelFocusKind(field));
    }

    [TestMethod]
    public void NoDialogFocused_FocusedDialogIsNull()
    {
        var theme = Theme();
        var root = new Window(theme);
        var panel = Focusable(theme);
        root.AddControl(panel);
        panel.SetFocus();

        Assert.IsNull(FilePanelFocus.FocusedDialog(panel));
    }
}

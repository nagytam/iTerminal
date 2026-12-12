using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Controls.MenuBar;
using iTerminal.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Controls;
using iTerminal.Core.Test.Controls.MenuBar;

namespace iTerminal.Core.Controls.MenuBar.Test;

/// <summary>The Tools menu's entries, in order. Their shortcuts are checked by <see cref="MenuShortcutTest"/>.</summary>
[TestClass]
public class ToolsMenuItemTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ListsItsEntriesInOrder()
    {
        var menu = MenuShortcutTest.Menus().Single(m => m.Text == "Tools");

        var entries = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle)
            .Where(m => m.Text != "-")
            .Select(m => m.Text.Split('\t')[0])
            .ToArray();

        CollectionAssert.AreEqual(new[] { "Terminal", "Disk Manager", "Network Manager", "iPhone Browser", "Settings", "Task Manager", "Process Manager", "Scan…", "System Info", "Files", "Media", "Network", "Office", "Games", "System" }, entries, string.Join(" | ", entries));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheLargerFeaturesAreListedWithTheirOwnKeys()
    {
        // No menu led to the Git client, the document search, the calculator and the rest; they
        // were reachable only through hot keys nothing on screen named.
        var theme = iTerminal.Core.Test.Helper.UiTestHelper.TestTheme();
        var menu = new ToolsMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, null!, null!, null!, null!, null!, new iTerminal.Presentation.Dialogs.Calculator.CalculatorDialog(theme), new iTerminal.Presentation.Dialogs.UnitConverter.UnitConverterDialog(
                Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(), theme)), Moq.Mock.Of<iConsole.Interfaces.IContentModelService>(), theme);

        var entries = Entries(menu).Select(m => m.Text).ToList();

        CollectionAssert.Contains(entries, "Calculator" + (char)9 + "Ctrl+A");
        CollectionAssert.Contains(entries, "Unit Converter" + (char)9 + "Shift+Alt+F5");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheTranslatorIsListedWithItsKey()
    {
        var theme = iTerminal.Core.Test.Helper.UiTestHelper.TestTheme();
        var translator = new iTerminal.Presentation.Widgets.Dialogs.Translator.TranslatorDialog(
            Moq.Mock.Of<iTerminal.Presentation.Widgets.Services.Translation.ITranslationService>(),
            Moq.Mock.Of<iTerminal.Application.Services.ISettingsService>(),
            Microsoft.Extensions.Options.Options.Create(new iTerminal.Presentation.Widgets.Services.Translation.TranslationOptions()),
            theme);
        var menu = new ToolsMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, null!, null!, null!, null!, null!), Moq.Mock.Of<iConsole.Interfaces.IContentModelService>(), theme, widgetContributions: [new iTerminal.Presentation.Widgets.Application.WidgetToolsMenuEntry("office", new iTerminal.Presentation.Widgets.Commands.TranslatorDialogCommand(translator))]);

        var entries = Entries(menu).Select(m => m.Text).ToList();

        Assert.IsTrue(entries.Any(e => e.StartsWith("Translator" + (char)9, StringComparison.Ordinal) && e.Contains("F4", StringComparison.Ordinal)),
            string.Join(" | ", entries));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RuntimeDependenciesIsListedWithoutAHotKey()
    {
        // Reached from here and the command palette only, so the label carries no key and no tab.
        var theme = iTerminal.Core.Test.Helper.UiTestHelper.TestTheme();
        var service = Moq.Mock.Of<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService>();
        var menu = new ToolsMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, null!, null!, null!, null!, null!, new iTerminal.Presentation.Dialogs.RuntimeDependencyDialog(service, theme)), Moq.Mock.Of<iConsole.Interfaces.IContentModelService>(), theme);

        var entries = Entries(menu).Select(m => m.Text).ToList();

        CollectionAssert.Contains(entries, "Runtime Dependencies");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RelatedToolsSitInSubmenusUnderTheirTitle()
    {
        var theme = iTerminal.Core.Test.Helper.UiTestHelper.TestTheme();
        var menu = new ToolsMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, null!, null!, null!, null!, null!, new iTerminal.Presentation.Dialogs.Calculator.CalculatorDialog(theme), new iTerminal.Presentation.Dialogs.RuntimeDependencyDialog(
                Moq.Mock.Of<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService>(), theme)), Moq.Mock.Of<iConsole.Interfaces.IContentModelService>(), theme);

        var topLevel = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).ToList();
        var office = topLevel.Single(m => m.Text == "Office");
        var system = topLevel.Single(m => m.Text == "System");

        // The title is the drop-down's own row: it carries the submenu arrow and no shortcut.
        Assert.AreEqual("▶", office.HotKeyText);
        CollectionAssert.AreEqual(new[] { "Calculator" + (char)9 + "Ctrl+A" }, office.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Select(m => m.Text).ToArray());
        CollectionAssert.AreEqual(new[] { "Theme Manager" + (char)9 + "Alt+F6", "Runtime Dependencies" }, system.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Select(m => m.Text).ToArray());
        Assert.IsFalse(topLevel.Any(m => m.Text == "Calculator" + (char)9 + "Ctrl+A"), "the calculator belongs in the Office submenu, not the top level");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EnvironmentVariablesSitInTheSystemSubmenu()
    {
        var theme = iTerminal.Core.Test.Helper.UiTestHelper.TestTheme();
        var menu = new ToolsMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, null!, null!, null!, null!, null!, new iTerminal.Presentation.Dialogs.EnvVars.EnvironmentVariablesDialog(
                Moq.Mock.Of<iTerminal.Application.Services.SystemSettings.ISystemSettingsService>(),
                Moq.Mock.Of<iTerminal.Application.Services.SystemSettings.ISessionEnvironment>(),
                theme)), Moq.Mock.Of<iConsole.Interfaces.IContentModelService>(), theme);

        var topLevel = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).ToList();
        var system = topLevel.Single(m => m.Text == "System");

        Assert.IsTrue(system.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Any(m => m.Text.StartsWith("Environment variables" + (char)9, StringComparison.Ordinal)),
            "Environment variables is listed in the System submenu with its key");
        Assert.IsFalse(topLevel.Any(m => m.Text.StartsWith("Files", StringComparison.Ordinal) && m.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Any(e => e.Text.StartsWith("Environment variables", StringComparison.Ordinal))),
            "the environment variables belong in the System submenu, not Files");
    }

    /// <summary>Every entry of the menu in order, including those inside a submenu; a submenu's own title is not one.</summary>
    private static IEnumerable<MenuItem> Entries(MenuItem menu)
    {
        foreach (MenuItem item in menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Where(m => !m.IsSeparator))
        {
            if (item.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Any())
            {
                foreach (MenuItem child in Entries(item))
                {
                    yield return child;
                }
            }
            else
            {
                yield return item;
            }
        }
    }
}

using iTerminal.Core.Test.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Controls;
using iTerminal.Core.Test.Controls.MenuBar;

namespace iTerminal.Core.Controls.MenuBar.Test;

/// <summary>The Edit menu's entries, in order. Their shortcuts are checked by <see cref="MenuShortcutTest"/>.</summary>
[TestClass]
public class EditMenuItemTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ListsItsEntriesInOrder()
    {
        var menu = MenuShortcutTest.Menus().Single(m => m.Text == "Edit");

        var entries = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle)
            .Where(m => m.Text != "-")
            .Select(m => m.Text.Split('\t')[0])
            .ToArray();

        CollectionAssert.AreEqual(new[] { "Copy Path", "Copy Name", "Context Menu", "Copy Files", "Move", "Rename", "Multi-rename", "Delete", "Mark", "Mark by Pattern", "Unmark by Pattern", "Invert Marks", "Mark All", "Unmark All", "Compare Folders", "Synchronise Folders", "Strip Metadata", "Colour Labels and Tags", "Filter by Label", "Compare Files" }, entries, string.Join(" | ", entries));
    }
}

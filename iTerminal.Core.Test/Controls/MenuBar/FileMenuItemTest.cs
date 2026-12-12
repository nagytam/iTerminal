using iTerminal.Core.Test.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Controls;
using iTerminal.Core.Test.Controls.MenuBar;

namespace iTerminal.Core.Controls.MenuBar.Test;

/// <summary>The File menu's entries, in order. Their shortcuts are checked by <see cref="MenuShortcutTest"/>.</summary>
[TestClass]
public class FileMenuItemTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ListsItsEntriesInOrder()
    {
        var menu = MenuShortcutTest.Menus().Single(m => m.Text == "File");

        var entries = menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle)
            .Where(m => m.Text != "-")
            .Select(m => m.Text.Split('\t')[0])
            .ToArray();

        CollectionAssert.AreEqual(new[] { "View", "Quick View", "Edit", "Find Files", "Find Large Files", "Find Old Files", "Create Folder", "Create File", "Rename", "Create Link", "Edit Link", "Compress", "Extract", "Checksums", "Hash Manifest…", "Signatures", "Print…", "Secure Wipe", "Encrypt / Decrypt…", "Streams and Attributes…", "Properties", "Quit" }, entries, string.Join(" | ", entries));
    }
}

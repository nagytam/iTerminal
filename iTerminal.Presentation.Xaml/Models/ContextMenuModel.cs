using iConsole.Controls;
using iConsole.Data;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The entries of a context menu and where the highlight is: the menu of a panel row and the bottom bar's switch menu. The rows are
/// laid out as the original's menu lays them out: a check column when an entry is a switch, the title, and the shortcut (or the
/// arrow of a submenu) at the right edge. The highlight moves over the entries that can be chosen; a separator is never highlighted.
/// </summary>
public sealed class ContextMenuModel
{
    /// <summary>The narrowest a menu is drawn, as the original's is.</summary>
    private const int MinimumWidth = 12;

    public ContextMenuModel(IReadOnlyList<ContextMenuItem> items, Size screen)
    {
        Items = items;
        var (check, title, right) = Measure(items);
        // Sized to the longest entry, but never wider or taller than the screen.
        long width = 1 + check + title + (right > 0 ? 2 + right : 0) + 1 + 2;
        ViewSize = new Size(Math.Min(Math.Max(width, MinimumWidth), screen.Width), Math.Min(items.Count + 2, screen.Height));
        var inner = (int)ViewSize.Width - 2;
        Rows = [.. items.Select(item => new ContextMenuRow(item.IsSeparator ? new string('─', inner) : FormatRow(item, check, title, inner)))];
        Selected = -1;
        Move(1);
    }

    /// <summary>The entries, top to bottom.</summary>
    public IReadOnlyList<ContextMenuItem> Items { get; }

    /// <summary>The rows as the list draws them, one per entry.</summary>
    public IReadOnlyList<ContextMenuRow> Rows { get; }

    /// <summary>The size of the menu, frame included.</summary>
    public Size ViewSize { get; }

    /// <summary>Index of the highlighted entry, or -1 when there is none.</summary>
    public int Selected { get; private set; }

    /// <summary>The highlighted entry, or null when the highlight is on nothing that can be chosen.</summary>
    public ContextMenuItem? Chosen => Selected >= 0 && Selected < Items.Count && Items[Selected].CanSelect ? Items[Selected] : null;

    /// <summary>Moves the highlight one entry up or down, skipping separators and disabled entries. It does not wrap.</summary>
    public void Move(int step)
    {
        for (var index = Selected + step; index >= 0 && index < Items.Count; index += step)
        {
            if (Items[index].CanSelect)
            {
                Selected = index;
                return;
            }
        }
    }

    /// <summary>Home: the first entry that can be chosen.</summary>
    public void First()
    {
        Selected = -1;
        Move(1);
    }

    /// <summary>End: the last entry that can be chosen.</summary>
    public void Last()
    {
        Selected = Items.Count;
        Move(-1);
    }

    /// <summary>Highlights the entry at <paramref name="index"/> when it can be chosen.</summary>
    public void Highlight(int index)
    {
        if (index >= 0 && index < Items.Count && Items[index].CanSelect)
        {
            Selected = index;
        }
    }

    /// <summary>
    /// A letter that starts no hot key moves the highlight to the next entry whose title starts with it, and does not choose. False
    /// when no entry starts with it.
    /// </summary>
    public bool JumpToLetter(char letter)
    {
        for (var offset = 1; Items.Count > 0 && offset <= Items.Count; offset++)
        {
            var index = (Selected + offset) % Items.Count;
            var text = Items[index].Text;
            if (Items[index].CanSelect && text.Length > 0 && char.ToUpperInvariant(text[0]) == char.ToUpperInvariant(letter))
            {
                Selected = index;
                return true;
            }
        }

        return false;
    }

    /// <summary>The widths of the check column, the titles and the right-hand column (a shortcut, or the arrow of a submenu).</summary>
    private static (int Check, int Title, int Right) Measure(IReadOnlyList<ContextMenuItem> items)
    {
        var entries = items.Where(item => !item.IsSeparator).ToList();
        var check = entries.Any(item => item.IsChecked is not null) ? 2 : 0;
        var title = entries.Select(item => item.Text.Length).DefaultIfEmpty(0).Max();
        var right = entries.Select(item => item.HasSubmenu ? 1 : item.Shortcut.Length).DefaultIfEmpty(0).Max();
        return (check, title, right);
    }

    private static string FormatRow(ContextMenuItem item, int checkWidth, int titleWidth, int inner)
    {
        var check = checkWidth == 0 ? string.Empty : item.IsChecked switch { true => "✓ ", _ => "  " };
        var row = " " + check + item.Text.PadRight(titleWidth);
        var right = item.HasSubmenu ? "▶" : item.Shortcut;
        if (right.Length > 0)
        {
            var gap = Math.Max(2, inner - row.Length - right.Length - 1);
            row += new string(' ', gap) + right;
        }

        return row.Length > inner ? row[..inner] : row.PadRight(inner);
    }
}

/// <summary>One row of a context menu: the text the list draws, which is what <see cref="object.ToString"/> returns.</summary>
public sealed class ContextMenuRow(string text)
{
    public override string ToString() => text;
}

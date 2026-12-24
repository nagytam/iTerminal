using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls.Buttons;
using iConsole.Controls.PopUpWindows;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Markup;
using iConsole.Services;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace iConsole.Controls;

[DebuggerDisplay("{Text}")]
[ContentProperty(nameof(Items))]
public class MenuItem : PopUpWindow
{
    public string Text { get; set; }
    protected ConcurrentList<MenuItem> MenuItems { get; private set; }

    public bool IsOpened { get; private set; } = false;

    public bool IsSelected { get; private set; } = false;

    /// <summary>The entry's name: <see cref="Text"/> up to the tab that separates its shortcut.</summary>
    public string Label
    {
        get
        {
            var tab = Text.IndexOf('\t');
            return tab < 0 ? Text : Text[..tab];
        }
    }

    /// <summary>
    /// The shortcut drawn in the entry's right-hand column: the one written after the tab in
    /// <see cref="Text"/> ("Create File\tShift+F4"), else the one its command is bound to. Never both —
    /// the column used to append the command's bare <see cref="ConsoleKey"/> to a label that already
    /// named the chord, so the File menu read "Create File	Shift+F4 F4", tab character and all.
    /// </summary>
    public string HotKeyText
    {
        get
        {
            var tab = Text.IndexOf('\t');
            if (tab >= 0)
            {
                return Text[(tab + 1)..];
            }
            // An entry of a drop-down that opens a submenu shows the same arrow the context menu does.
            if (MenuItems.Count > 0 && Parent is MenuItem and not MenuBar)
            {
                return "▶";
            }
            var command = Commands.FirstOrDefault();
            if (command is null)
            {
                return string.Empty;
            }
            var display = command.KeyDisplayText;
            return string.IsNullOrEmpty(display) ? iConsole.Commands.Command.FormatKey(command.ActiveKey) : display;
        }
    }

    public bool IsSeparator => Text == "-";

    /// <summary>The entry as one line: the label, then the shortcut right-aligned in its column.</summary>
    public string TextWithHotKey => FormatEntry(Label.Length, HotKeyText.Length);

    internal string FormatEntry(int labelWidth, int hotKeyWidth)
    {
        var hotKey = HotKeyText;
        if (hotKeyWidth == 0)
        {
            return Label.PadRight(labelWidth);
        }
        return Label.PadRight(labelWidth) + "  " + hotKey.PadLeft(hotKeyWidth);
    }

    private (int LabelWidth, int HotKeyWidth) GetEntryColumns()
    {
        var entries = MenuItems.Where(m => !m.IsSeparator).ToList();
        return entries.Count == 0
            ? (0, 0)
            : (entries.Max(m => m.Label.Length), entries.Max(m => m.HotKeyText.Length));
    }

    public MenuItem(string text, ICommand? command, IEnumerable<MenuItem> menuItems, IThemeService themeService)
        : base(text, themeService)
    {
        Text = text;
        MenuItems = [.. menuItems];
        IsVisible = false;
        if (command != null)
        {
            AddCommand(command);
        }
        foreach (var menuItem in MenuItems)
        {
            AddControl(menuItem);
        }

        if (!IsMenuBar)
        {
            #pragma warning disable S1699 // The hook must run during construction so the view is ready when it is first shown.
            OnInitializeActionButtons();
            #pragma warning restore S1699
        }
    }

    /// <summary>
    /// An empty entry, for markup: <see cref="Header"/> (or <see cref="Title"/>), <see cref="Command"/> and the <see cref="Items"/> are set
    /// after the constructor, as WPF sets a <c>MenuItem</c>'s. A title set on an entry built this way is also its <see cref="Text"/>, as the
    /// text argument of <see cref="MenuItem(string, ICommand?, IEnumerable{MenuItem}, IThemeService)"/> is.
    /// </summary>
    public MenuItem(IThemeService themeService)
        : this(string.Empty, null, [], themeService)
    {
        _textFollowsTitle = true;
    }

    /// <summary>True for an entry built for markup, whose <see cref="Title"/> sets its <see cref="Text"/> too.</summary>
    private readonly bool _textFollowsTitle;

    /// <summary>The window title; on an entry built by <see cref="MenuItem(IThemeService)"/> it is the entry's text as well.</summary>
    public override string Title
    {
        get => base.Title;
        set
        {
            base.Title = value;
            if (_textFollowsTitle)
            {
                Text = value ?? string.Empty;
            }
        }
    }

    /// <summary>The entry's text, by WPF's name for it: the label, then an optional tab and the shortcut ("Open\tF3").</summary>
    public string Header
    {
        get => Text;
        set
        {
            Text = value ?? string.Empty;
            base.Title = Text;
        }
    }

    /// <summary>The command the entry runs, or null for an entry that only opens its submenu. Setting it replaces the previous one.</summary>
    public ICommand? Command
    {
        get => Commands.FirstOrDefault();
        set
        {
            var current = Command;
            if (ReferenceEquals(current, value))
            {
                return;
            }
            if (current is not null)
            {
                Commands.Remove(current);
            }
            if (value is not null)
            {
                value.Control = this;
                value.CommandLogger = CommandLogger;
                Commands.InsertAt(0, value);
            }
        }
    }

    /// <summary>
    /// The entries of the submenu (of the bar, for a <see cref="MenuBar"/>), in order. <c>Items.Add</c> attaches an entry, as the
    /// constructor's list does; it is the content property, so the child elements of a <c>&lt;MenuItem&gt;</c> in markup land here.
    /// </summary>
    public ICollection<MenuItem> Items => _items ??= new MenuItemCollection(this);

    private MenuItemCollection? _items;

    /// <summary>The entries of a menu, as a collection whose <see cref="Add"/> attaches the entry to the menu.</summary>
    private sealed class MenuItemCollection(MenuItem owner) : ICollection<MenuItem>
    {
        public int Count => owner.MenuItems.Count;

        public bool IsReadOnly => false;

        public void Add(MenuItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            owner.MenuItems.Add(item);
            owner.AddControl(item);
        }

        public void Clear()
        {
            foreach (var item in owner.MenuItems.AsSnapshot())
            {
                Remove(item);
            }
        }

        public bool Contains(MenuItem item) => owner.MenuItems.Contains(item);

        public void CopyTo(MenuItem[] array, int arrayIndex) => owner.MenuItems.AsSnapshot().CopyTo(array, arrayIndex);

        public bool Remove(MenuItem item)
        {
            if (!owner.MenuItems.Contains(item))
            {
                return false;
            }
            owner.MenuItems.Remove(item);
            owner.RemoveControl(item);
            return true;
        }

        public IEnumerator<MenuItem> GetEnumerator() => ((IEnumerable<MenuItem>)owner.MenuItems.AsSnapshot()).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>True for the menu bar itself, which lays its entries out differently from a drop-down.</summary>
    protected virtual bool IsMenuBar => false;

    public override void OnInitializeActionButtons()
    {
        AddActionButton(new ActionButton("CloseMenu", "[X]", new CloseMenuCommand(), ThemeService));
    }

    public override void OnInitializeZOrder()
    {
        base.OnInitializeZOrder();
        ZOrder = 0;
    }

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            ViewSize = new Size(Parent.ViewSize.Width, 1);
        }
        base.OnInitializeLayout();
        var subMenuItems = Controls
            .AsSnapshot()
            .Where(c => c is MenuItem)
            .Cast<MenuItem>();
        long width = 0;
        if (IsMenuBar)
        {
            width = Parent?.ViewSize.Width ?? 0;
        }
        else if (subMenuItems.Any())
        {
            var (labelWidth, hotKeyWidth) = GetEntryColumns();
            width = labelWidth + (hotKeyWidth > 0 ? hotKeyWidth + 2 : 0) + 4;
            // Wide enough for the title in the top border too.
            width = Math.Max(width, Text.Length + 4);
        }
        else
        {
            width = (uint)Text.Length + 1;
        }
        var height = IsOpened ? (uint)(VisibleRowCount(subMenuItems.Count()) + 2) : 1;
        ViewSize = new Size(width, height);
        Position = new Position(0, 0);
        if (Parent is MenuBar menuBar)
        {
            Position = new Position(menuBar.GetDropDownColumn(this, width), 1);
        }
        else if (Parent is MenuItem parentMenu and not MenuBar)
        {
            Position = SubmenuPosition(parentMenu, width);
        }
    }

    /// <summary>
    /// Where a submenu opens: beside the entry it hangs from, with its first entry level with that entry, so it
    /// never covers the top of the drop-down it belongs to. It opens on the left when the right has no room.
    /// </summary>
    private Position SubmenuPosition(MenuItem parentMenu, long width)
    {
        // The parent's entry rows start one row under its top border, and the submenu's top border sits one row above its first entry.
        long entryIndex = parentMenu.MenuItems.AsSnapshot().ToList().FindIndex(m => ReferenceEquals(m, this));
        long row = Math.Max(0, entryIndex - parentMenu._firstVisibleEntry);

        long column = parentMenu.ViewSize.Width - 1;
        long screenWidth = GetRootControl().ViewSize.Width;
        if (screenWidth > 0 && parentMenu.AbsolutePosition.X + column + width > screenWidth)
        {
            column = 1 - width;
            // No room on the left either: over the parent, against the right edge, rather than off the screen.
            if (parentMenu.AbsolutePosition.X + column < 0)
            {
                column = Math.Max(0, screenWidth - width) - parentMenu.AbsolutePosition.X;
            }
        }

        // Near the bottom of the screen the submenu moves up, so its bottom border stays on the last row. It never goes
        // above the menu bar, and VisibleRowCount keeps it no taller than the screen below that row.
        long screenHeight = GetRootControl().ViewSize.Height;
        if (screenHeight > 0)
        {
            long parentTop = parentMenu.AbsolutePosition.Y;
            long top = Math.Min(parentTop + row, screenHeight - ViewSize.Height);
            row = Math.Max(1, top) - parentTop;
        }

        return new Position(column, row);
    }

    /// <summary>First entry drawn when the drop-down is taller than the screen allows.</summary>
    private int _firstVisibleEntry;

    /// <summary>
    /// How many entries the drop-down shows: all of them, unless the screen is too short — the Tools
    /// menu has more entries than an 80x24 terminal has rows, and its tail (and bottom border) was
    /// drawn off screen. Then it shows a window of the list that follows the selection.
    /// </summary>
    private int VisibleRowCount(int entryCount)
    {
        if (IsMenuBar || entryCount == 0)
        {
            return entryCount;
        }
        var rootHeight = (int)GetRootControl().ViewSize.Height;
        if (rootHeight <= 0)
        {
            return entryCount;
        }
        // Row 0 is the menu bar, then the drop-down's two border rows.
        var room = Math.Max(3, rootHeight - 1 - 2);
        return Math.Min(entryCount, room);
    }

    /// <summary>Moves the window so the selected entry is inside it.</summary>
    private void KeepSelectionVisible(int visibleRows)
    {
        var selected = MenuItems.AsSnapshot().ToList().FindIndex(m => m.IsSelected);
        var maxFirst = Math.Max(0, MenuItems.Count - visibleRows);
        if (selected >= 0)
        {
            if (selected < _firstVisibleEntry)
            {
                _firstVisibleEntry = selected;
            }
            else if (selected >= _firstVisibleEntry + visibleRows)
            {
                _firstVisibleEntry = selected - visibleRows + 1;
            }
        }
        _firstVisibleEntry = Math.Clamp(_firstVisibleEntry, 0, maxFirst);
    }

    /// <summary>
    /// The column a top-level menu's drop-down opens at: under its own name in the bar, pulled back
    /// left only as far as it takes to stay on screen. Every drop-down used to open at column 1, so
    /// the Tools menu appeared under "File".
    /// </summary>
    internal long GetDropDownColumn(MenuItem topLevel, long dropDownWidth)
    {
        long column = 0;
        foreach (var menuItem in MenuItems)
        {
            if (ReferenceEquals(menuItem, topLevel))
            {
                break;
            }
            column += menuItem.Text.Length + 1;
        }
        var screenWidth = ViewSize.Width;
        if (screenWidth > 0 && column + dropDownWidth > screenWidth)
        {
            column = Math.Max(0, screenWidth - dropDownWidth);
        }
        return column;
    }

    protected void AddMenuItem(MenuItem menuItem)
    {
        menuItem.Parent = this;
        MenuItems.Add(menuItem);
        Controls.Add(menuItem);
    }

    /// <summary>False for an entry whose text is the user's own, such as a name they gave: <see cref="Localize"/> leaves it alone.</summary>
    public bool IsLocalizable { get; init; } = true;

    /// <summary>The English text the entry was built with; what a language without a translation falls back to.</summary>
    private string? _sourceText;

    /// <summary>
    /// The resource key of an entry's label: <c>Menu.</c> and the English label without anything that is not a
    /// letter or a digit, so "Edit With…" is <c>Menu.EditWith</c>. The shortcut after the tab is not part of it.
    /// </summary>
    public static string LocalizationKey(string text)
    {
        var tab = text.IndexOf('\t');
        var label = tab < 0 ? text : text[..tab];
        return "Menu." + new string(label.Where(char.IsLetterOrDigit).ToArray());
    }

    /// <summary>
    /// Shows this entry and every entry below it in the localizer's language. The text each was built with is kept
    /// as the English source, so switching back (or to a language that lacks an entry) restores it; the shortcut
    /// after the tab is never translated.
    /// </summary>
    public void Localize(ILocalizer localizer)
    {
        _sourceText ??= Text;
        foreach (var menuItem in MenuItems.AsSnapshot())
        {
            menuItem.Localize(localizer);
        }

        if (_sourceText == "-" || !IsLocalizable)
        {
            return;
        }

        var tab = _sourceText.IndexOf('\t');
        var shortcut = tab < 0 ? string.Empty : _sourceText[tab..];
        Text = localizer.TryGet(LocalizationKey(_sourceText), out var label)
            ? label + shortcut
            : _sourceText;
        Title = Text;
    }

    /// <summary>
    /// The layer an open drop-down draws on: one above whatever opened it. Every menu item sits on
    /// layer 0 so the bar itself is part of the screen — and an open drop-down used to stay there
    /// too, on the same layer as the file panels, which repaint at least once a second and painted
    /// straight over it. Ctrl+F gave the keyboard to a File menu nobody could see.
    /// </summary>
    private void LiftAboveTheScreen()
    {
        if (IsMenuBar)
        {
            return;
        }
        ZOrder = Parent is MenuItem parentMenu and not MenuBar ? parentMenu.ZOrder + 1 : 1;
    }

    public virtual void OpenMenu()
    {
        Title = Text;
        IsOpened = true;
        // Ensure this menu is visible when opened so child visibility
        // checks that depend on parent visibility succeed.
        IsVisible = true;
        if (Parent is not null)
        {
            var parent = Parent as MenuItem;
            if (parent is not null && !parent.IsOpened)
            {
                parent.IsOpened = true;
                parent.LiftAboveTheScreen();
                // Also ensure the parent is visible when opening a child menu.
                parent.IsVisible = true;
            }
        }
        // After the parent: a submenu goes one layer above the menu it opened from.
        LiftAboveTheScreen();
        var menuItem = MenuItems.FirstOrDefault();
        if (menuItem is not null)
        {
            menuItem.IsVisible = true;
            menuItem.SetSelected();
        }
        OnInitializeLayout();
        StateHasChanged();
        FindMenuBar()?.SyncModalState();
    }

    public virtual void CloseMenu()
    {
        IsOpened = false;
        if (!IsMenuBar)
        {
            ZOrder = 0;
        }
        foreach (var menuItem in MenuItems)
        {
            menuItem.IsVisible = false;
            menuItem.ClearSelected();
            if (menuItem.IsOpened)
            {
                menuItem.CloseMenu();
            }
        }
        GetRootControl().Refresh();
        OnInitializeLayout();
        StateHasChanged();
        FindMenuBar()?.SyncModalState();
    }

    // Walks up to the owning MenuBar so opening/closing any item in the tree can
    // keep MenuBar.IsModal in sync (it drives whether the desktop routes all key
    // events straight into the menu instead of the focused panel).
    private MenuBar? FindMenuBar()
    {
        IControl? current = this;
        while (current is not null)
        {
            if (current is MenuBar menuBar)
            {
                return menuBar;
            }
            current = current.Parent;
        }
        return null;
    }

    // The direct child of the MenuBar that owns the currently open chain — used to switch
    // between top-level menus with Left/Right without having to walk back up from scratch.
    private MenuItem GetTopLevelMenu()
    {
        var current = this;
        while (current.Parent is MenuItem parentItem && parentItem is not MenuBar)
        {
            current = parentItem;
        }
        return current;
    }

    // Closes the entire open menu chain. Prefers closing from the owning MenuBar (so its
    // IsOpened/IsModal reset correctly) and falls back to the top-level item when this tree
    // has no MenuBar ancestor (e.g. a MenuItem used standalone in tests).
    private void CloseWholeMenu()
    {
        MenuItem closer = FindMenuBar() ?? GetTopLevelMenu();
        closer.CloseMenu();
    }

    private List<MenuItem> SelectableMenuItems() => MenuItems.Where(m => m.Text != "-").ToList();

    private void MoveSelection(int direction)
    {
        var siblings = SelectableMenuItems();
        if (siblings.Count == 0)
        {
            return;
        }
        var current = siblings.FirstOrDefault(m => m.IsSelected);
        var index = current is null ? 0 : siblings.IndexOf(current);
        var nextIndex = ((index + direction) % siblings.Count + siblings.Count) % siblings.Count;
        siblings[nextIndex].SetSelected();
    }

    /// <summary>Selects the first or the last entry of this drop-down, skipping separators.</summary>
    private void SelectEdge(bool last)
    {
        var siblings = SelectableMenuItems();
        if (siblings.Count > 0)
        {
            (last ? siblings[^1] : siblings[0]).SetSelected();
        }
    }

    private void SwitchTopLevelMenu(int direction)
    {
        if (Parent is not MenuBar menuBar)
        {
            return;
        }
        var siblings = menuBar.MenuItems.Where(m => m.Text != "-").ToList();
        var index = siblings.IndexOf(this);
        if (index < 0 || siblings.Count == 0)
        {
            return;
        }
        var nextIndex = ((index + direction) % siblings.Count + siblings.Count) % siblings.Count;
        CloseMenu();
        siblings[nextIndex].OpenMenu();
    }

    private async Task ActivateSelectedAsync()
    {
        var selected = MenuItems.FirstOrDefault(m => m.IsSelected);
        if (selected is null)
        {
            return;
        }
        if (selected.MenuItems.Count > 0)
        {
            selected.OpenMenu();
            return;
        }
        var command = selected.Commands.FirstOrDefault();
        if (command is not null)
        {
            await command.RunAsync(null);
        }
        CloseWholeMenu();
    }

    /// <summary>The submenu of this item that is currently open, if any.</summary>
    internal MenuItem? OpenChild => MenuItems.FirstOrDefault(m => m.IsOpened);

    /// <summary>
    /// A left click inside this open drop-down: the entry under the pointer is selected and activated, as
    /// Enter would do — a leaf runs its command and closes the menu, a branch opens its submenu. A click on
    /// a separator, the border or the empty rows is swallowed. Returns false when the click is not on this
    /// drop-down at all.
    /// </summary>
    internal async Task<bool> HandleDropDownClickAsync(MouseEvent mouseEvent)
    {
        if (IsMenuBar || !IsOpened || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return false;
        }

        if (await TryClickActionButtonAsync(mouseEvent))
        {
            return true;
        }

        var row = (int)(mouseEvent.Position.Y - AbsolutePosition.Y);
        var column = (int)(mouseEvent.Position.X - AbsolutePosition.X);
        var entryIndex = _firstVisibleEntry + row - 1;
        if (row >= 1 && row <= (int)ViewSize.Height - 2 && column >= 1 && column <= (int)ViewSize.Width - 2
            && entryIndex >= 0 && entryIndex < MenuItems.Count && !MenuItems[entryIndex].IsSeparator)
        {
            MenuItems[entryIndex].SetSelected();
            await ActivateSelectedAsync();
        }

        return true;
    }

    private async Task OpenOrAdvanceAsync()
    {
        var selected = MenuItems.FirstOrDefault(m => m.IsSelected);
        if (selected is not null && selected.MenuItems.Count > 0)
        {
            selected.OpenMenu();
            return;
        }
        if (Parent is MenuBar)
        {
            SwitchTopLevelMenu(1);
        }
        await Task.CompletedTask;
    }

    private void CloseOrRetreat()
    {
        if (Parent is MenuBar)
        {
            SwitchTopLevelMenu(-1);
            return;
        }
        CloseMenu();
    }

    public virtual void SetSelected()
    {
        if (Parent != null)
        {
            if (Parent is MenuItem parentMenu)
            {
                foreach (var menuItem in parentMenu.MenuItems.Where(m => m.IsSelected))
                {
                    menuItem.ClearSelected();
                }
            }
            IsSelected = true;
            Parent.Refresh();
        }
        else
        {
            IsSelected = true;
            StateHasChanged();
        }
    }

    public virtual void ClearSelected()
    {
        if (Parent != null)
        {
            IsSelected = false;
            if (Parent is MenuItem parentMenu)
            {
                foreach (var menuItem in parentMenu.MenuItems.Where(m => m.IsSelected))
                {
                    menuItem.ClearSelected();
                }
            }
            Parent.Refresh();
        }
        else
        {
            IsSelected = false;
            StateHasChanged();
        }
    }

    /// <summary>
    /// A menu's Ctrl+letter mnemonic gives way to a command bound to that same chord that can run right now,
    /// anywhere on the screen. The menu bar is offered keys ahead of the controls below it, so the Edit menu's
    /// Ctrl+E used to take the key from the unit converter — whose own button, and the Tools menu entry
    /// for it, both told the user to press Ctrl+E. A command that cannot run (a file panel's Ctrl+T while
    /// another panel or a dialog has the focus) does not take the chord, so the mnemonic still opens its menu.
    /// A mnemonic is a shortcut to a menu that ←/→ also reach once any menu is open.
    /// </summary>
    public override Task<bool> HandleHotKeyEventAsync(KeyEvent keyEvent)
    {
        if (HotKeyChar is not null && keyEvent.Control && IsBoundToARunnableCommand(GetRootControl(), keyEvent))
        {
            return Task.FromResult(false);
        }
        return base.HandleHotKeyEventAsync(keyEvent);
    }

    private static bool IsBoundToARunnableCommand(IControl control, KeyEvent keyEvent)
    {
        // A menu's own entries name their commands' keys, but run them only from the menu.
        if (control is MenuItem || control is not Control concrete)
        {
            return false;
        }

        if (concrete.Commands.AsSnapshot().Any(command => command.ActiveKey is not null
            && command.ActiveKey.IsIdentical(keyEvent)
            && command.CanExecute())) return true;

        return concrete.Controls.AsArray().Any(child => IsBoundToARunnableCommand(child, keyEvent));
    }

    public override Task TriggerHotKeyAsync()
    {

        if (!IsOpened)
        {
            OpenMenu();
        }
        else
        {
            CloseMenu();
        }
        return Task.CompletedTask;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (!IsOpened)
        {
            yield break;
        }

        yield return ("Up/Down", UiText.Get("Hint.MoveOverMenuItems", "Move over the menu items"));
        yield return ("Home/End", UiText.Get("Hint.JumpFirstLastItem", "Jump to the first or last item"));
        yield return ("Enter/Space", UiText.Get("Hint.RunSelectedItem", "Run the selected item"));
        yield return ("Right", UiText.Get("Hint.OpenSubmenuOrNext", "Open the submenu or go to the next menu"));
        yield return ("Left", UiText.Get("Hint.CloseSubmenuOrPrevious", "Close the submenu or go to the previous menu"));
        yield return ("Esc", UiText.Get("Hint.CloseMenu", "Close the menu"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (IsOpened)
        {
            // Always defer to the deepest open submenu — MenuBar and every open ancestor
            // along the chain all report IsOpened simultaneously, but only the innermost
            // one holds the selection the user is currently navigating.
            var openChild = MenuItems.FirstOrDefault(m => m.IsOpened);
            if (openChild is not null)
            {
                return await openChild.HandleKeyEventAsync(keyEvent);
            }

            if (!keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
            {
                switch (keyEvent.ConsoleKey)
                {
                    case ConsoleKey.UpArrow:
                        MoveSelection(-1);
                        return true;
                    case ConsoleKey.DownArrow:
                        MoveSelection(1);
                        return true;
                    case ConsoleKey.Enter:
                    case ConsoleKey.Spacebar:
                        await ActivateSelectedAsync();
                        return true;
                    case ConsoleKey.Home:
                        SelectEdge(last: false);
                        return true;
                    case ConsoleKey.End:
                        SelectEdge(last: true);
                        return true;
                    case ConsoleKey.RightArrow:
                        await OpenOrAdvanceAsync();
                        return true;
                    case ConsoleKey.LeftArrow:
                        CloseOrRetreat();
                        return true;
                    case ConsoleKey.Escape:
                        CloseWholeMenu();
                        return true;
                }
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override void Draw(IBuffer buffer)
    {
        if (!IsOpened || IsMenuBar)
        {
            var position = AbsolutePosition;
            var colorScheme = ThemeService.CurrentColorScheme;
            var parentIsOpened = (Parent as MenuItem)?.IsOpened ?? false;
            var width = (int)ViewSize.Width;
            if (parentIsOpened && Parent is not null)
            {
                width = (int)Parent.ViewSize.Width - 2;
            }

            ConxelString s;
            if (IsMenuBar)
            {
                // Highlight each top-level item's Ctrl-hotkey letter (e.g. the 'F' in "File")
                // so the menu advertises how it's opened from the keyboard.
                s = new ConxelString();
                var isFirst = true;
                foreach (var menuItem in MenuItems)
                {
                    if (!isFirst)
                    {
                        s.Append(" ", colorScheme.Foreground, colorScheme.Background);
                    }
                    isFirst = false;
                    var segment = new ConxelString(menuItem.Text, colorScheme.Foreground, colorScheme.Background);
                    segment.HighlightHotKey(menuItem.HotConsoleKey, menuItem.HotKeyChar,
                        colorScheme.SelectedFocusedForeground, colorScheme.Background);
                    s.Append(segment);
                }
                s.Expand(width, colorScheme.Foreground, colorScheme.Background);
            }
            else
            {
                var text = new StringBuilder();
                foreach (var menuItem in MenuItems)
                {
                    if (text.Length > 0)
                    {
                        text.Append(' ');
                    }
                    text.Append(menuItem.Text);
                }
                var label = text.ToString().ExpandRight((int)ViewSize.Width);
                s = new ConxelString(label, colorScheme.Foreground, colorScheme.Background);
            }
            buffer.Write(ZOrder, position, ViewSize, s);
        }
        else
        {
            var colorScheme = ThemeService.CurrentColorScheme;
            var headerLine = " " + Title + " ";

            var actionButtons = GetActionButtons();
            var line = Border.TopLeft +
                        Border.Horizontal.Repeat((int)ViewSize.Width - actionButtons.Length - 2) +
                        actionButtons +
                        Border.TopRight;
            line = StringHelper.AlignCenter(line, headerLine);
            var s = new ConxelString(line, colorScheme.Foreground, colorScheme.Background);
            buffer.Write(ZOrder, AbsolutePosition, new Size(s.Count, 1), s);
            var (labelWidth, hotKeyWidth) = GetEntryColumns();
            var innerWidth = (int)ViewSize.Width - 2;
            var visibleRows = (int)ViewSize.Height - 2;
            KeepSelectionVisible(visibleRows);
            var hiddenAbove = _firstVisibleEntry > 0;
            var hiddenBelow = _firstVisibleEntry + visibleRows < MenuItems.Count;
            for (uint y = 1; y < ViewSize.Height - 1; y++)
            {
                s = new ConxelString(Border.Vertical, colorScheme.Foreground, colorScheme.Background);
                buffer.Write(ZOrder,
                    new Position(AbsolutePosition.X, y + AbsolutePosition.Y),
                    new Size(s.Count, 1), s
                    );
                var entryIndex = _firstVisibleEntry + (int)y - 1;
                if (entryIndex < MenuItems.Count)
                {
                    var item = MenuItems[entryIndex];
                    if (item.IsSeparator)
                    {
                        s = new ConxelString(Border.Horizontal.Repeat(innerWidth), colorScheme.Foreground, colorScheme.Background);
                    }
                    else
                    {
                        // The selected entry keeps its "<…>" marks (readable on a monochrome terminal)
                        // and is drawn in the selection colours, like a focused list row.
                        var entry = item.FormatEntry(labelWidth, hotKeyWidth);
                        line = (item.IsSelected ? "<" + entry + ">" : " " + entry + " ").ExpandRight(innerWidth);
                        s = item.IsSelected
                            ? new ConxelString(line, colorScheme.SelectedFocusedForeground, colorScheme.SelectedFocusedBackground)
                            : new ConxelString(line, colorScheme.Foreground, colorScheme.Background);
                    }
                    buffer.Write(ZOrder,
                        new Position(AbsolutePosition.X + 1, y + AbsolutePosition.Y),
                        new Size(s.Count, 1), s
                        );
                }
                // A "▲" / "▼" in the right border says the list goes on beyond the screen.
                var rightEdge = Border.Vertical;
                if (y == 1 && hiddenAbove) rightEdge = "▲";
                else if (y == ViewSize.Height - 2 && hiddenBelow) rightEdge = "▼";
                s = new ConxelString(rightEdge, colorScheme.Foreground, colorScheme.Background);
                buffer.Write(ZOrder,
                    new Position(AbsolutePosition.X + ViewSize.Width - 1, y + AbsolutePosition.Y), 
                    new Size(s.Count, 1), s
                    );
            }
            line = Border.BottomLeft +
                        Border.Horizontal.Repeat((int)ViewSize.Width - 2) +
                        Border.BottomRight;
            var lineStr = new ConxelString(line, colorScheme.Foreground, colorScheme.Background);
            buffer.Write(ZOrder,
                new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), 
                new Size(lineStr.Count, 1), lineStr
                );
        }

        var openedSubMenu = MenuItems.FirstOrDefault(m => m.IsOpened);
        openedSubMenu?.Draw(buffer);        
    }
}

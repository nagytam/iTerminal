using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.UserMenu;
using iTerminal.Presentation.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F10: the user menu. Up/Down and Enter, or an entry's own key, run an entry: the dialog closes first and the entry runs on the
/// whole terminal, as Ctrl+O does. F4 opens the menu file for editing. Its layout is in <c>UserMenuDialog.xaml</c>.
/// </summary>
public sealed partial class UserMenuDialog : XamlDialog
{
    private readonly IReadOnlyList<UserMenuItem> _items;
    private readonly string _filePath;
    private readonly Action<UserMenuItem> _run;
    private readonly Action _edit;
    private int _cursor;
    private int _top;

    public UserMenuDialog(IThemeService themeService, IServiceProvider services, IReadOnlyList<UserMenuItem> items, string filePath,
        Action<UserMenuItem> run, Action edit)
        : base(UiText.Get("Dialog.UserMenu", "User menu"), themeService)
    {
        _items = items;
        _filePath = filePath;
        _run = run;
        _edit = edit;
        InitializeComponent(services);
    }

    private string EmptyMessage => "  (no entries - F4 edits " + Path.GetFileName(_filePath) + ")";

    /// <summary>The entry under the cursor, or null when there are none.</summary>
    public UserMenuItem? Selected => _cursor >= 0 && _cursor < _items.Count ? _items[_cursor] : null;

    protected override Size? PreferredSize
    {
        get
        {
            if (Parent is null)
            {
                return null;
            }
            var rows = Math.Max(3, _items.Count + 1);
            // Wide enough for the longest title, or, with no entries, for the message that says where to add some.
            var width = Math.Max(Math.Max(40, EmptyMessage.Length + 6), _items.Select(i => i.Title.Length).DefaultIfEmpty(0).Max() + 12);
            return new Size(
                Math.Min(width, Math.Max(20, (int)Parent.ViewSize.Width - 4)),
                Math.Min(rows + 4, Math.Max(6, (int)Parent.ViewSize.Height - 2)));
        }
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        // The entries stand one column further in than the frame, above the hint in the bottom border.
        if (Root is not null)
        {
            Root.Position = new Position(2, 1);
            Root.ViewSize = new Size(Math.Max(1, ViewSize.Width - 4), Math.Max(1, ViewSize.Height - 3));
            Root.OnInitializeLayout();
        }
        UpdateLines();
    }

    private void UpdateLines()
    {
        var lines = new List<InfoLines.Line>();
        if (_items.Count == 0)
        {
            lines.Add(new(EmptyMessage, null));
        }

        var visible = Math.Max(1, (int)EntryLines.ViewSize.Height);

        // The window moves only when the cursor leaves it: it used to be placed so the cursor was on its last row, so
        // every Up in a long menu scrolled the list a row instead of moving the cursor.
        if (_cursor < _top)
        {
            _top = _cursor;
        }
        else if (_cursor >= _top + visible)
        {
            _top = _cursor - visible + 1;
        }

        _top = Math.Clamp(_top, 0, Math.Max(0, _items.Count - visible));
        for (var i = _top; i < _items.Count && lines.Count < visible; i++)
        {
            var item = _items[i];
            var key = item.Hotkey == ' ' ? " " : item.Hotkey.ToString();
            lines.Add(new($"{(i == _cursor ? "▶" : " ")} {key}  {item.Title}", i == _cursor ? Color.Yellow : null));
        }

        EntryLines.Lines = lines;
        StateHasChanged();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", UiText.Get("DialogHint.MoveOverEntries", "Move the cursor over the entries"));
        yield return ("Home/End", UiText.Get("DialogHint.JumpFirstLastEntry", "Jump to the first or last entry"));
        yield return ("Enter", UiText.Get("DialogHint.RunEntryUnderCursor", "Run the entry under the cursor"));
        yield return ("Hotkey", UiText.Get("DialogHint.RunEntryMarkedKey", "Run the entry marked with that key"));
        yield return ("F4", UiText.Get("DialogHint.OpenWithSystemDefault", "Open the file with the system default program"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Alt && !keyEvent.Control)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.UpArrow:
                    _cursor = Math.Max(0, _cursor - 1);
                    UpdateLines();
                    return true;
                case ConsoleKey.DownArrow:
                    _cursor = Math.Min(Math.Max(0, _items.Count - 1), _cursor + 1);
                    UpdateLines();
                    return true;
                case ConsoleKey.Home:
                    _cursor = 0;
                    UpdateLines();
                    return true;
                case ConsoleKey.End:
                    _cursor = Math.Max(0, _items.Count - 1);
                    UpdateLines();
                    return true;
                case ConsoleKey.Enter:
                    RunSelected();
                    return true;
                case ConsoleKey.F4:
                    Close();
                    _edit();
                    return true;
            }

            if (!keyEvent.Shift && keyEvent.KeyChar != '\0' && !char.IsWhiteSpace(keyEvent.KeyChar))
            {
                var index = _items.ToList().FindIndex(i => i.Hotkey == keyEvent.KeyChar);
                if (index >= 0)
                {
                    _cursor = index;
                    RunSelected();
                    return true;
                }
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>
    /// The wheel moves the cursor a row; a click on an entry runs it, as its key or Enter would. Before this the menu
    /// could only be driven from the keyboard.
    /// </summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            _cursor = Math.Clamp(_cursor + (mouseEvent.WheelDelta > 0 ? -1 : 1), 0, Math.Max(0, _items.Count - 1));
            UpdateLines();
            return true;
        }

        if (mouseEvent.LeftClicked
            && mouseEvent.Position.X >= EntryLines.AbsolutePosition.X
            && mouseEvent.Position.X < EntryLines.AbsolutePosition.X + EntryLines.ViewSize.Width)
        {
            var row = (int)(mouseEvent.Position.Y - EntryLines.AbsolutePosition.Y);
            var index = _top + row;
            if (row >= 0 && row < EntryLines.ViewSize.Height && index < _items.Count)
            {
                _cursor = index;
                RunSelected();
                return true;
            }
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    /// <summary>Closes the menu and runs the entry under the cursor.</summary>
    private void RunSelected()
    {
        if (Selected is not { } item)
        {
            return;
        }
        Close();
        _run(item);
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var footer = " Enter:run  F4:edit  Esc:close ".FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }
}

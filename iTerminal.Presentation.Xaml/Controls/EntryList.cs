using System.Globalization;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Model;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Security;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The rows of a file panel: name, size, date and time columns with their rules (also down the empty
/// rows), the cursor's bar, folders in italics, marked rows in yellow and suspicious names in red. A panel too narrow for every
/// column drops the time first, then the date. The long listing shows the attributes in place of the size.
/// </summary>
public sealed class EntryList(IThemeService themeService) : ItemsListBox<FileEntry>(themeService)
{
    private const int AttributeLength = 9;

    /// <summary>The narrowest name column of a Brief listing; the column count is the width over this.</summary>
    private const int MinimumBriefWidth = 16;

    /// <summary>A pause longer than this starts a new type-ahead search.</summary>
    private static readonly TimeSpan TypeAheadPause = TimeSpan.FromSeconds(1);

    private bool _brief;
    private int _firstLine;
    private string _typed = string.Empty;
    private DateTime _typedAt;

    /// <summary>
    /// The type-ahead search the panel keeps: the letters typed in quick succession, with the pause that ends them. Exposed for tests.
    /// </summary>
    public string TypedSearch => _typed;

    /// <summary>The Brief listing: names alone, in several columns, read across and then down.</summary>
    public bool IsBrief
    {
        get => _brief;
        set
        {
            _brief = value;
            _firstLine = 0;
            StateHasChanged();
        }
    }

    private int Columns => _brief ? Math.Max(1, (int)ViewSize.Width / MinimumBriefWidth) : 1;

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var colors = ThemeService.CurrentColorScheme;
        var rows = ListModel.ListItems.ToList();
        var width = (int)ViewSize.Width;
        if (_brief)
        {
            DrawBrief(buffer, rows.Select(row => row.Item).ToList(), colors);
            return;
        }
        for (var y = 0; y < ViewSize.Height; y++)
        {
            var index = y + (int)ScrollableModel.ScrollPosition.Y;
            var entry = index < rows.Count ? rows[index].Item : null;
            var cursor = entry is not null && index == (int)ScrollableModel.CursorPosition.Y;
            var text = y == 0 && rows.Count == 0
                ? new ConxelString(UiText.Get("Panel.Empty", " (empty)"), colors.Foreground, colors.Background)
                : Format(entry, width, cursor, colors);
            if (text.Count < width)
            {
                text.Expand(width, colors.Foreground, colors.Background);
            }
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + y), new Size(width, 1), text);
        }
    }

    private void DrawBrief(IBuffer buffer, IReadOnlyList<FileEntry?> items, ColorScheme colors)
    {
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        var columns = Columns;
        var cell = width / columns;
        var cursor = (int)ScrollableModel.CursorPosition.Y;
        _firstLine = Math.Clamp(_firstLine, Math.Max(0, cursor / columns - height + 1), Math.Max(0, cursor / columns));
        for (var row = 0; row < height; row++)
        {
            var x = 0;
            for (var column = 0; column < columns; column++)
            {
                var last = column == columns - 1;
                var size = last ? width - cell * (columns - 1) : cell;
                var index = (_firstLine + row) * columns + column;
                var entry = index < items.Count ? items[index] : null;
                var current = entry is not null && index == cursor;
                var (foreground, background) = ColorsOf(entry, current, colors);
                var room = last ? size : size - 1;
                var name = entry is null ? string.Empty : FileDisguise.Mask(entry.Label(room));
                var text = new ConxelString();
                foreach (var character in name.Length > room ? name[..room] : name.PadRight(room))
                {
                    text.Append(character, foreground, background, isBold: entry?.IsMarked == true, isItalic: entry?.IsFolder == true);
                }
                if (!last)
                {
                    text.Append(Border.VerticalSingle, colors.Foreground, colors.Background);
                }
                buffer.Write(ZOrder, new Position(AbsolutePosition.X + x, AbsolutePosition.Y + row), new Size(size, 1), text);
                x += size;
            }
        }
    }

    /// <summary>
    /// Type-to-search: Alt with a printable key moves the cursor to the next row whose name starts with what was typed. Typing the same
    /// letter again steps to the next match. Plain keys stay with the command line, and a panel command that takes an Alt chord is
    /// answered before the list sees it.
    /// </summary>
    public bool TypeAhead(char character, DateTime now)
    {
        var rows = ListModel.ListItems;
        if (character == '\0' || char.IsControl(character) || rows.Count == 0)
        {
            return false;
        }
        var cursor = (int)ScrollableModel.CursorPosition.Y;
        var repeated = _typed.Length == 1 && char.ToUpperInvariant(_typed[0]) == char.ToUpperInvariant(character) && now - _typedAt <= TypeAheadPause;
        _typed = now - _typedAt > TypeAheadPause ? character.ToString() : repeated ? _typed : _typed + character;
        _typedAt = now;
        // The same letter twice steps past the row under the cursor; a longer search starts at the cursor.
        var start = repeated ? cursor + 1 : cursor;
        var match = FindMatch(rows, _typed, start);
        if (match < 0 && repeated)
        {
            match = FindMatch(rows, _typed, 0);
        }
        if (match < 0)
        {
            return true;
        }
        CurrentItem = rows[match].Item;
        StateHasChanged();
        return true;
    }

    /// <summary>The first row, from <paramref name="start"/> on and then wrapping, whose name starts with <paramref name="prefix"/>; -1 when none does.</summary>
    private static int FindMatch(IReadOnlyList<IListItem<FileEntry>> rows, string prefix, int start)
    {
        for (var step = 0; step < rows.Count; step++)
        {
            var index = (start + step) % rows.Count;
            var name = rows[index].Item.Name;
            if (name.StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase))
            {
                return index;
            }
        }
        return -1;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        var rows = ListModel.ListItems;
        if (IsFocused && keyEvent.KeyPressType == KeyPressType.Down && keyEvent.Alt && !keyEvent.Control
            && keyEvent.KeyChar != '\0' && TypeAhead(keyEvent.KeyChar, DateTime.UtcNow))
        {
            return true;
        }
        if (_brief && IsFocused && rows.Count > 0 && keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt)
        {
            var page = Columns * Math.Max(1, (int)ViewSize.Height);
            int? step = keyEvent.ConsoleKey switch
            {
                ConsoleKey.LeftArrow => -1,
                ConsoleKey.RightArrow => 1,
                ConsoleKey.UpArrow => -Columns,
                ConsoleKey.DownArrow => Columns,
                ConsoleKey.PageUp => -page,
                ConsoleKey.PageDown => page,
                ConsoleKey.Home => -rows.Count,
                ConsoleKey.End => rows.Count,
                _ => null,
            };
            if (step is { } move)
            {
                var index = Math.Clamp((int)ScrollableModel.CursorPosition.Y + move, 0, rows.Count - 1);
                CurrentItem = rows[index].Item;
                StateHasChanged();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (_brief && mouseEvent.LeftClicked && !mouseEvent.IsRelease && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            var cell = (int)ViewSize.Width / Columns;
            var column = Math.Min(Columns - 1, (int)(mouseEvent.Position.X - AbsolutePosition.X) / Math.Max(1, cell));
            var index = (_firstLine + (int)(mouseEvent.Position.Y - AbsolutePosition.Y)) * Columns + column;
            SetFocus();
            if (index < ListModel.ListItems.Count)
            {
                CurrentItem = ListModel.ListItems[index].Item;
                StateHasChanged();
            }
            return true;
        }
        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private (Color Foreground, Color Background) ColorsOf(FileEntry? entry, bool cursor, ColorScheme colors)
    {
        var suspicious = entry is { IsFolder: false, Url: null } && FileDisguiseCache.Findings(entry.Name, entry.Name) != DisguiseFindings.None;
        var foreground = entry is null ? colors.Foreground
            : entry.IsMarked ? cursor ? Color.DarkRed : Color.Yellow
            : cursor ? colors.SelectedFocusedForeground
            : suspicious ? Color.Red
            : Color.Cyan;
        return (foreground, !cursor ? colors.Background : IsFocused ? Color.Yellow : Color.DarkYellow);
    }

    private ConxelString Format(FileEntry? entry, int width, bool cursor, ColorScheme colors)
    {
        var (foreground, background) = ColorsOf(entry, cursor, colors);
        var suspicious = entry is { IsFolder: false, Url: null } && FileDisguiseCache.Findings(entry.Name, entry.Name) != DisguiseFindings.None;
        var text = new ConxelString();
        void Cell(string value, int length, bool right = false)
        {
            value = value.Length > length ? value[..length] : right ? value.PadLeft(length) : value.PadRight(length);
            foreach (var character in value)
            {
                text.Append(character, foreground, background, isBold: entry?.IsMarked == true, isItalic: entry?.IsFolder == true);
            }
        }

        string NameIn(int length) => entry is null ? string.Empty : FileDisguise.Mask(entry.Label(length));
        var date = entry is { Modified: var modified } && modified != default ? modified.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;
        var time = entry is { Modified: var changed } && changed != default ? changed.ToString("HH:mm", CultureInfo.InvariantCulture) : string.Empty;
        var rule = Border.VerticalSingle.ToString();

        if (entry?.IsLong == true && width >= AttributeLength + EntryBase.DateLength + EntryBase.TimeLength + 11)
        {
            var longName = width - AttributeLength - EntryBase.DateLength - EntryBase.TimeLength - 3;
            Cell(NameIn(longName), longName);
            Cell(rule, 1);
            Cell(entry.Attributes, AttributeLength);
            Cell(rule, 1);
            Cell(date, EntryBase.DateLength);
            Cell(rule, 1);
            Cell(time, EntryBase.TimeLength);
            return text;
        }

        // The column rule counts its width with the frame.
        var (nameLength, showDate, showTime) = EntryBase.ColumnLayout(width + 2);
        var size = entry is null ? string.Empty
            : entry.SizeText ?? (entry.IsFolder ? UiText.Get("Listing.FolderMark", "Folder") : entry.Size.ToFileSize());
        var name = NameIn(nameLength);
        Cell(name, nameLength);
        Cell(name.Length > nameLength ? "}" : suspicious ? "!" : rule, 1);
        Cell(size, EntryBase.SizeLength, right: true);
        if (showDate)
        {
            Cell(rule, 1);
            Cell(date, EntryBase.DateLength);
        }
        if (showTime)
        {
            Cell(rule, 1);
            Cell(time, EntryBase.TimeLength);
        }
        return text;
    }
}

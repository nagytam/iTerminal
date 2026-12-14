using System.Globalization;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Security;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The rows of a file panel as the original draws them: name, size, date and time columns with their rules (also down the empty
/// rows), the cursor's bar, folders in italics, marked rows in yellow and suspicious names in red. A panel too narrow for every
/// column drops the time first, then the date. The long listing shows the attributes in place of the size.
/// </summary>
public sealed class EntryList(IThemeService themeService) : ItemsListBox<FileEntry>(themeService)
{
    private const int AttributeLength = 9;

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var colors = ThemeService.CurrentColorScheme;
        var rows = ListModel.ListItems.ToList();
        var width = (int)ViewSize.Width;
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

    private ConxelString Format(FileEntry? entry, int width, bool cursor, ColorScheme colors)
    {
        var suspicious = entry is { IsFolder: false, Url: null } && FileDisguiseCache.Findings(entry.Name, entry.Name) != DisguiseFindings.None;
        var foreground = entry is null ? colors.Foreground
            : entry.IsMarked ? cursor ? Color.DarkRed : Color.Yellow
            : cursor ? colors.SelectedFocusedForeground
            : suspicious ? Color.Red
            : Color.Cyan;
        var background = !cursor ? colors.Background : IsFocused ? Color.Yellow : Color.DarkYellow;
        var text = new ConxelString();
        void Cell(string value, int length, bool right = false)
        {
            value = value.Length > length ? value[..length] : right ? value.PadLeft(length) : value.PadRight(length);
            foreach (var character in value)
            {
                text.Append(character, foreground, background, isBold: entry?.IsMarked == true, isItalic: entry?.IsFolder == true);
            }
        }

        var name = entry is null ? string.Empty : FileDisguise.Mask(entry.Name);
        var date = entry is { Modified: var modified } && modified != default ? modified.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;
        var time = entry is { Modified: var changed } && changed != default ? changed.ToString("HH:mm", CultureInfo.InvariantCulture) : string.Empty;
        var rule = Border.VerticalSingle.ToString();

        if (entry?.IsLong == true && width >= AttributeLength + EntryBase.DateLength + EntryBase.TimeLength + 11)
        {
            var longName = width - AttributeLength - EntryBase.DateLength - EntryBase.TimeLength - 3;
            Cell(name, longName);
            Cell(rule, 1);
            Cell(entry.Attributes, AttributeLength);
            Cell(rule, 1);
            Cell(date, EntryBase.DateLength);
            Cell(rule, 1);
            Cell(time, EntryBase.TimeLength);
            return text;
        }

        // The column rule of the original counts its width with the frame.
        var (nameLength, showDate, showTime) = EntryBase.ColumnLayout(width + 2);
        var size = entry is null ? string.Empty
            : entry.SizeText ?? (entry.IsFolder ? UiText.Get("Listing.FolderMark", "Folder") : entry.Size.ToFileSize());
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

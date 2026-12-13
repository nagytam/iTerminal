using iConsole.Data;
using iTerminal.Application.Services.UserMenu;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>An entry of the user menu: its key and its title.</summary>
public sealed record UserMenuRow(UserMenuItem Item)
{
    public override string ToString() => $"{(Item.Hotkey == ' ' ? ' ' : Item.Hotkey)}  {Item.Title}";
}

/// <summary>
/// Shift+F10: the user menu, mc's F2. The entries come from the menu file in the data folder, only those that apply to the file under the
/// cursor; an entry's own key chooses it at once.
/// </summary>
public sealed class UserMenuModel : ObservableModel
{
    private UserMenuRow? _current;

    public UserMenuModel(IReadOnlyList<UserMenuItem> items, string filePath)
    {
        Entries = [.. items.Select(item => new UserMenuRow(item))];
        _current = Entries.FirstOrDefault();
        Empty = $"  No entries apply. F4 edits {Path.GetFileName(filePath)}.";
    }

    public IReadOnlyList<UserMenuRow> Entries { get; }

    public UserMenuRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Empty { get; }

    public static string Footer => "Enter or an entry's key: run  F4 edit the menu  Esc close";

    /// <summary>The entry whose key is <paramref name="key"/>, ignoring case; null for none.</summary>
    public UserMenuItem? ForKey(char key) =>
        key == ' ' ? null : Entries.FirstOrDefault(row => char.ToLowerInvariant(row.Item.Hotkey) == char.ToLowerInvariant(key))?.Item;
}

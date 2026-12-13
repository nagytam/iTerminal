using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// One panel of the main screen: the rows of its folder in a list, and an info line about the row under the cursor, in a frame with the
/// folder in its top line. Its layout and bindings are in <c>FilePanel.xaml</c>; the screen binds <see cref="Window.Title"/> and
/// <see cref="Entries"/>. The list declines Enter, so the screen's open command takes it.
/// </summary>
public sealed partial class FilePanel : XamlPanel
{
    public FilePanel(IThemeService themeService, IServiceProvider services)
        : base(themeService)
    {
        ViewModel = new PanelModel();
        InitializeComponent(services, ViewModel);
    }

    public PanelModel ViewModel { get; }

    /// <summary>The screen's keys for the panel; they come before the list, which takes some of them whatever is held with them.</summary>
    public Func<KeyEvent, Task<bool>>? PanelKeys { get; set; }

    private string? _listedTitle;

    /// <summary>
    /// The rows. Rows of another folder put the cursor on the first one; the same folder listed again (the title, bound before the rows,
    /// has not changed) keeps it on the row it was on.
    /// </summary>
    public IReadOnlyList<FileEntry> Entries
    {
        get => ViewModel.Entries;
        set
        {
            if (_listedTitle is not null && _listedTitle == Title)
            {
                ViewModel.Relist(value);
            }
            else
            {
                ViewModel.Entries = value;
            }
            _listedTitle = Title;
        }
    }

    /// <summary>The row under the cursor, or null for an empty folder.</summary>
    public FileEntry? CurrentEntry => ViewModel.Current;

    /// <summary>Gives the keyboard to the panel's list: the panel with the focus is the active one.</summary>
    public void Activate() => List.SetFocus();

    /// <summary>
    /// Insert marks the row under the cursor (or unmarks it) and moves down. The panel takes it before its list, whose own Insert keeps a
    /// selection of its own that the file operations would not see.
    /// </summary>
    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Insert
            && !keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt && List.IsFocused)
        {
            ViewModel.ToggleMark();
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && List.IsFocused && PanelKeys is { } keys && await keys(keyEvent))
        {
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

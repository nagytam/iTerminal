using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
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
        _scrollBar = new iConsole.Controls.ScrollBar.ScrollBar(themeService) { ScrollableModel = List.ScrollableModel };
        AddControl(_scrollBar);
    }

    private readonly iConsole.Controls.ScrollBar.ScrollBar _scrollBar;

    protected override string FooterText => ViewModel.Footer;

    /// <summary>
    /// As the original's panel: the frame takes every row but the last, which holds the line about the row under the cursor, and the
    /// scrollbar is drawn over the frame's right side.
    /// </summary>
    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        if (width < 3 || height < 4)
        {
            return;
        }
        List.Position = new Position(1, 1);
        List.ViewSize = new Size(width - 2, height - 3);
        List.OnInitializeLayout();
        _scrollBar.Position = new Position(width - 1, 1);
        _scrollBar.ViewSize = new Size(1, height - 3);
    }

    protected override void DrawChrome(iConsole.Buffers.IBuffer buffer)
    {
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        var colors = ThemeService.CurrentColorScheme;
        var title = string.IsNullOrEmpty(Title) ? string.Empty : Title.Shrink(Math.Max(0, width - 3)) ?? string.Empty;
        DrawBorder(buffer, ZOrder, AbsolutePosition, new Size(width, Math.Max(0, height - 1)), title,
            FooterText.Shrink(Math.Max(0, width - 3)) ?? string.Empty, colors, GetVisualState(), HighlightFocusedBorder);
        _infoShown = ViewModel.Info(Math.Max(0, width - 1));
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + height - 1), new Size(width, 1),
            new ConxelString(_infoShown.PadRight(width), colors.Foreground, colors.Background));
    }

    private string _infoShown = string.Empty;

    public override void OnIdle()
    {
        base.OnIdle();
        if (ViewModel.Info(Math.Max(0, (int)ViewSize.Width - 1)) != _infoShown)
        {
            StateHasChanged();
        }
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
            ViewModel.Folder = Title;
        }
    }

    /// <summary>Alt+Shift+F11: names in several columns, or back to the full rows.</summary>
    public bool IsBrief { get => List.IsBrief; set => List.IsBrief = value; }

    /// <summary>A right click on a row: the cursor is on it, and the screen opens its menu there.</summary>
    public Func<Position, Task>? RowMenuRequested { get; set; }

    /// <summary>The screen cell just inside the cursor row's name: where a menu opened by a key appears.</summary>
    public Position CursorRowPoint() => new(List.AbsolutePosition.X,
        List.AbsolutePosition.Y + Math.Max(0, (int)(List.ScrollableModel.CursorPosition.Y - List.ScrollableModel.ScrollPosition.Y)));

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.RightClicked && !mouseEvent.IsRelease && RowMenuRequested is { } menu)
        {
            var row = (int)(mouseEvent.Position.Y - List.AbsolutePosition.Y + List.ScrollableModel.ScrollPosition.Y);
            if (mouseEvent.Position.Y >= List.AbsolutePosition.Y && mouseEvent.Position.Y < List.AbsolutePosition.Y + List.ViewSize.Height
                && mouseEvent.Position.X >= List.AbsolutePosition.X && mouseEvent.Position.X < List.AbsolutePosition.X + List.ViewSize.Width
                && row < ViewModel.Entries.Count)
            {
                Activate();
                List.CurrentItem = ViewModel.Entries[row];
                await menu(mouseEvent.Position);
                return true;
            }
        }
        return await base.HandleMouseEventAsync(mouseEvent);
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

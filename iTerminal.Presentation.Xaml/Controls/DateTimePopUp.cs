using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// Shift+Alt+F1 and the bar's [Calendar]: the local and UTC date and time, the time zone and its offset, and a world map with the zone
/// marked, in an 80x22 pop-up over the panels. It is not modal: the panels keep the keyboard, and Esc, Enter or its [X] closes it. The
/// screen puts it on and takes it off the tree. The text is refreshed on every idle pass, so the clock keeps running. Ctrl+F7 moves it
/// and Ctrl+F8 resizes it with the arrow keys (Shift takes five cells); Enter or Esc ends the move or the resize and keeps the pop-up up.
/// Its layout is in <c>DateTimePopUp.xaml</c>.
/// </summary>
public sealed partial class DateTimePopUp : XamlPanel
{
    private const string CloseButton = "[X]";
    private static readonly Size WindowSize = new(80, 22);

    private readonly IThemeService _themeService;
    private readonly Func<TimeZoneInfo> _zone;

    private enum KeyMode
    {
        None,
        Move,
        Resize,
    }

    // Where the user put the pop-up and how big they made it: layout keeps to them instead of centring it again.
    private Position? _userPosition;
    private Size? _userSize;
    private KeyMode _keyMode;

    /// <summary>Smallest size the pop-up can be resized to, as a pop-up window's is.</summary>
    private static readonly Size MinimumSize = new(20, 5);

    /// <summary>Whether Ctrl+F7 or Ctrl+F8 is under way: the arrow keys move or resize the pop-up, and no other key is taken from it.</summary>
    public bool IsBeingMoved => _keyMode != KeyMode.None;

    /// <param name="zone">The zone to show; the system's by default. A test passes a fixed one.</param>
    public DateTimePopUp(IThemeService themeService, IServiceProvider services, Func<TimeZoneInfo>? zone = null)
        : base(themeService)
    {
        _themeService = themeService;
        _zone = zone ?? (() => TimeZoneInfo.Local);
        InitializeComponent(services);
        Body.Lines = Lines();
    }

    /// <summary>Raised when the pop-up asks to close: its [X] was clicked. The screen takes it off the tree and answers Esc and Enter.</summary>
    public event EventHandler? Dismissed;

    /// <summary>Whether the screen has the pop-up on its tree.</summary>
    public bool IsShown { get; set; }

    /// <summary>The localized title, read again on every draw so a language change shows in it. A value set on it is not kept.</summary>
    public override string Title
    {
        get => DateTimeLines.Title;
        set => _ = value;
    }

    /// <summary>Asks the screen to close the pop-up.</summary>
    public void RequestDismiss() => Dismissed?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Centres the pop-up on its parent at 80x22, or at the parent's size where that is smaller. A pop-up the user moved or resized
    /// keeps its place and size, held on the screen.
    /// </summary>
    public override void OnInitializeLayout()
    {
        if (Parent is { ViewSize: { Width: > 0, Height: > 0 } room })
        {
            var size = _userSize ?? new Size(Math.Min(WindowSize.Width, room.Width), Math.Min(WindowSize.Height, room.Height));
            size = new Size(Math.Min(size.Width, room.Width), Math.Min(size.Height, room.Height));
            ViewSize = size;
            Position = _userPosition is { } placed
                ? ClampPosition(placed.X, placed.Y, room, size)
                : new Position((room.Width - size.Width) / 2, (room.Height - size.Height) / 2);
        }
        base.OnInitializeLayout();
    }

    private static Position ClampPosition(long x, long y, Size room, Size size) =>
        new(Math.Clamp(x, 0, Math.Max(0, room.Width - size.Width)), Math.Clamp(y, 0, Math.Max(0, room.Height - size.Height)));

    /// <summary>Moves the pop-up to <paramref name="x"/>, <paramref name="y"/>, held on the screen.</summary>
    private void MoveTo(long x, long y)
    {
        if (Parent is { ViewSize: { Width: > 0, Height: > 0 } room })
        {
            _userPosition = ClampPosition(x, y, room, ViewSize);
            Position = _userPosition;
        }
        // A tree change repaints the screen from scratch, so the place the pop-up left is painted again (its own layer keeps its old cells).
        InvalidateTree();
        GetRootControl()?.Refresh(0);
    }

    /// <summary>Gives the pop-up a new size, held between the minimum and the room left on the screen, and lays its contents out again.</summary>
    private void ResizeTo(long width, long height)
    {
        var room = Parent?.ViewSize ?? ViewSize;
        var maxWidth = Math.Max(MinimumSize.Width, room.Width - Position.X);
        var maxHeight = Math.Max(MinimumSize.Height, room.Height - Position.Y);
        _userPosition ??= Position;
        _userSize = new Size(Math.Clamp(width, MinimumSize.Width, maxWidth), Math.Clamp(height, MinimumSize.Height, maxHeight));
        OnInitializeLayout();
        InvalidateTree();
        GetRootControl()?.Refresh(0);
    }

    /// <summary>
    /// Ctrl+F7 starts moving the pop-up and Ctrl+F8 resizing it; while one is under way the arrow keys act on it (Shift takes five cells),
    /// and Enter or Esc ends it. Returns whether the key was used; the screen offers the pop-up each key before the panels.
    /// </summary>
    public bool HandleWindowKey(iConsole.Data.KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != iConsole.Data.KeyPressType.Down)
        {
            return false;
        }
        if (_keyMode != KeyMode.None)
        {
            var step = keyEvent.Shift ? 5 : 1;
            var dx = 0;
            var dy = 0;
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow: dx = -step; break;
                case ConsoleKey.RightArrow: dx = step; break;
                case ConsoleKey.UpArrow: dy = -step; break;
                case ConsoleKey.DownArrow: dy = step; break;
                case ConsoleKey.Enter or ConsoleKey.Escape:
                    _keyMode = KeyMode.None;
                    return true;
                default:
                    return true;
            }
            if (_keyMode == KeyMode.Move)
            {
                MoveTo(Position.X + dx, Position.Y + dy);
            }
            else
            {
                ResizeTo(ViewSize.Width + dx, ViewSize.Height + dy);
            }
            return true;
        }
        if (keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.F7)
            {
                _keyMode = KeyMode.Move;
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.F8)
            {
                _keyMode = KeyMode.Resize;
                return true;
            }
        }
        return false;
    }

    /// <summary>Puts the pop-up above the controls on the screen, as a pop-up does, so it is never drawn under the panels.</summary>
    public override void OnInitializeZOrder()
    {
        ZOrder = Parent is { Parent: null } screen ? ZOrderAboveVisibleControls(screen) : (Parent?.ZOrder + 1) ?? 1;
        foreach (var control in Controls.AsArray())
        {
            control.OnInitializeZOrder();
        }
        StateHasChanged();
    }

    private int ZOrderAboveVisibleControls(IControl screen)
    {
        int highest = 0;
        foreach (var control in screen.Controls.AsArray())
        {
            if (control is not null && !ReferenceEquals(control, this) && control.IsVisible)
            {
                highest = Math.Max(highest, control.GetMaxZOrder());
            }
        }

        return Math.Max(screen.ZOrder + 1, highest + 1);
    }

    public override void OnIdle()
    {
        Body.Lines = Lines();
        base.OnIdle();
    }

    /// <summary>
    /// A click inside the pop-up is its own: a left click on the [X] in the top border closes it, and any other click stops at it, so
    /// the panels under it do not take it. A click outside is left to the screen.
    /// </summary>
    public override Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return Task.FromResult(false);
        }

        if (mouseEvent.LeftClicked && !mouseEvent.IsRelease && !mouseEvent.IsDrag && mouseEvent.Position.Y == AbsolutePosition.Y)
        {
            long start = AbsolutePosition.X + ViewSize.Width - 1 - CloseButton.Length;
            if (mouseEvent.Position.X >= start && mouseEvent.Position.X < start + CloseButton.Length)
            {
                RequestDismiss();
            }
        }

        return Task.FromResult(true);
    }

    /// <summary>The frame with the title and the [X] in its top line, and no footer: the pop-up names no keys.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        var colorScheme = _themeService.CurrentColorScheme;
        int width = (int)ViewSize.Width;
        string title = Title.Shrink(Math.Max(0, width - 2 - CloseButton.Length - 2)) ?? string.Empty;
        string header = (" " + title + " ").PadRight(Math.Max(0, width - 2 - CloseButton.Length)) + CloseButton;
        DrawBorder(buffer, ZOrder, AbsolutePosition, ViewSize, header, string.Empty, colorScheme, GetVisualState(), HighlightFocusedBorder);
    }

    private IReadOnlyList<InfoLines.Line> Lines() =>
        [.. DateTimeLines.Build(DateTime.UtcNow, _zone()).Select(text => new InfoLines.Line(text))];
}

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
/// screen puts it on and takes it off the tree. The text is refreshed on every idle pass, so the clock keeps running. Its layout is in
/// <c>DateTimePopUp.xaml</c>.
/// </summary>
public sealed partial class DateTimePopUp : XamlPanel
{
    private const string CloseButton = "[X]";
    private static readonly Size WindowSize = new(80, 22);

    private readonly IThemeService _themeService;
    private readonly Func<TimeZoneInfo> _zone;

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

    /// <summary>Centres the pop-up on its parent at 80x22, or at the parent's size where that is smaller.</summary>
    public override void OnInitializeLayout()
    {
        if (Parent is { ViewSize: { Width: > 0, Height: > 0 } room })
        {
            var size = new Size(Math.Min(WindowSize.Width, room.Width), Math.Min(WindowSize.Height, room.Height));
            ViewSize = size;
            Position = new Position((room.Width - size.Width) / 2, (room.Height - size.Height) / 2);
        }
        base.OnInitializeLayout();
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

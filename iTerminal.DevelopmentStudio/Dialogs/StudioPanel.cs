using System.ComponentModel;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Display;
using iConsole.Model;
using iConsole.Services;
using iTerminal.DevelopmentStudio.Model;
using IBuffer = iConsole.Buffers.IBuffer;

namespace iTerminal.DevelopmentStudio.Dialogs;

/// <summary>Paints a panel's band: its top row, at <paramref name="x"/>,<paramref name="y"/>, <paramref name="width"/> columns wide.</summary>
internal delegate void StudioPanelBandPainter(IBuffer buffer, int x, int y, int width, ColorScheme colorScheme, bool focused);

/// <summary>
/// One panel of the Development studio, as its own component: a band across its top row (its heading, highlighted while
/// the panel has focus) and a body under it that fills the rest. The panel is docked by an <see cref="DockPanel"/> of the
/// dialog, which gives it its size; the panel sizes its body to what the band leaves. The body is the list the panel shows,
/// and the dialog keeps filling it. The band can be painted by the dialog instead (the output panel's tab strip).
/// </summary>
internal sealed class StudioPanel : Control
{
    /// <param name="scrollModel">
    /// The scroll model of the body, when the body is a list that scrolls. The panel then draws a scrollbar on the body's
    /// right edge and one under it, for the columns the list scrolls sideways by, and keeps the model's view size equal to
    /// the rows and columns the body shows.
    /// </param>
    public StudioPanel(StudioPanelKind kind, IControl body, Func<string> heading, IThemeService themeService, ScrollableModel? scrollModel = null)
        : base(themeService)
    {
        Kind = kind;
        Body = body;
        Heading = heading;
        CanFocus = false;
        AddControl(body);
        if (scrollModel is not null)
        {
            _scrollModel = scrollModel;
            _scrollBar = new ScrollBar(themeService) { ScrollableModel = scrollModel };
            AddControl(_scrollBar);
            _horizontalScrollBar = new ScrollBar(themeService) { ScrollBarOrientation = Orientation.Horizontal, ScrollableModel = new ColumnOffsetModel(scrollModel) };
            AddControl(_horizontalScrollBar);
        }
    }

    private readonly ScrollableModel? _scrollModel;
    private readonly ScrollBar? _scrollBar;
    private readonly ScrollBar? _horizontalScrollBar;

    /// <summary>Which panel this is. The dialog docks, moves and resizes it by this kind.</summary>
    public StudioPanelKind Kind { get; }

    /// <summary>The list the panel shows. It takes the keys while it has focus. <see cref="SwapBody"/> changes it.</summary>
    public IControl Body { get; private set; }

    /// <summary>
    /// Shows another body in the panel's place (the Source panel shows the editor or the Copilot chat). The old one leaves the tree,
    /// so it neither draws nor takes keys; the caller gives the focus to the new one when the old one had it.
    /// </summary>
    public void SwapBody(IControl body)
    {
        if (ReferenceEquals(body, Body)) return;
        RemoveControl(Body);
        Body = body;
        AddControl(body);
        LayoutBody();

        // A body the dock never laid out (the editor, shown after the start) takes its layer and its view size only from these hooks.
        body.OnInitializeZOrder();
        body.OnInitializeLayout();
        StateHasChanged();
    }

    /// <summary>The band's text, read on every draw so a changed cursor or mode shows at once.</summary>
    public Func<string> Heading { get; }

    /// <summary>Paints the band instead of the heading, when the band holds something more than a title (the output tabs).</summary>
    public StudioPanelBandPainter? BandPainter { get; init; }

    /// <summary>
    /// The rows pinned under the body, outside any scrolling: their text and colours are read on every draw, so a running clock
    /// moves with the dialog's redraw. The footer takes one row per line it returns, above the horizontal bar, and none when it
    /// returns no line, so the body gives up only the rows it needs. Null when the panel has no footer.
    /// </summary>
    public Func<IReadOnlyList<(string Text, Color? Color)>>? Footer { get; init; }

    /// <summary>Whether the panel's body has the focus, which is when its band is highlighted.</summary>
    public bool HasFocus => Body.IsFocused;

    /// <summary>
    /// Sizes the body to the rows under the band. The dock sets the panel's own size, so the dialog calls this after each
    /// layout; a list that has not been sized yet cannot move its cursor, so a key pressed before the first draw would do nothing.
    /// </summary>
    public void LayoutBody()
    {
        int width = (int)ViewSize.Width;
        int height = (int)ViewSize.Height;

        // The band takes the top row, the footer the rows above the horizontal bar, and the bar under the body its bottom row.
        int barRows = _horizontalScrollBar is null ? 0 : 1;
        int bodyHeight = Math.Max(0, height - 1 - FooterRows(height) - barRows);

        // With a scrollbar the body gives up its right-hand column to the bar, and the bar under it its bottom row.
        int bodyWidth = _scrollBar is null ? width : Math.Max(0, width - 1);
        Body.Position = new Position(0, 1);
        Body.ViewSize = new Size(Math.Max(0, bodyWidth), bodyHeight);

        if (_scrollBar is null || _scrollModel is null || _horizontalScrollBar is null) return;

        // The list sizes its scroll model only when its own layout runs, which a panel-sized body does not trigger, so the model
        // is given the rows the body shows here: the cursor then scrolls the list to keep it on screen.
        _scrollModel.ViewSize = Body.ViewSize;
        _scrollBar.Position = new Position(Math.Max(0, width - 1), 1);
        _scrollBar.ViewSize = new Size(1, bodyHeight);
        _horizontalScrollBar.Position = new Position(0, Math.Max(0, height - 1));
        _horizontalScrollBar.ViewSize = new Size(Math.Max(0, width - 1), 1);
    }

    public override void Draw(IBuffer buffer)
    {
        if (!IsVisible || ViewSize.IsEmpty) return;

        int width = (int)ViewSize.Width;
        LayoutBody();

        var colorScheme = ThemeService.CurrentColorScheme;
        int x = (int)AbsolutePosition.X;
        int y = (int)AbsolutePosition.Y;
        if (BandPainter is null)
        {
            WriteBand(buffer, x, y, width, " " + Heading(), HasFocus, colorScheme);
        }
        else
        {
            BandPainter(buffer, x, y, width, colorScheme, HasFocus);
        }

        if (Footer is not null)
        {
            // The footer is read once, so the rows counted and the rows drawn are the same ones.
            var lines = Footer();
            int height = (int)ViewSize.Height;
            int shown = FooterRows(height, lines.Count);
            int top = height - (_horizontalScrollBar is null ? 0 : 1) - shown;
            for (int row = 0; row < shown; row++)
            {
                WriteFooterLine(buffer, x, y + top + row, width, lines[lines.Count - shown + row], colorScheme);
            }
        }

        base.Draw(buffer);
    }

    /// <summary>The rows the footer takes at a panel height: its line count, never the band's row or the horizontal bar's.</summary>
    private int FooterRows(int height) => Footer is null ? 0 : FooterRows(height, Footer().Count);

    private int FooterRows(int height, int lines) => Math.Clamp(lines, 0, Math.Max(0, height - 1 - (_horizontalScrollBar is null ? 0 : 1)));

    /// <summary>One footer line, in its own colour when it has one and the panel's foreground otherwise; it is blank past its text.</summary>
    private void WriteFooterLine(IBuffer buffer, int x, int y, int width, (string Text, Color? Color) line, ColorScheme colorScheme)
    {
        if (width <= 0) return;

        string text = line.Text.Length > width ? line.Text[..width] : line.Text.PadRight(width);
        var foreground = line.Color ?? colorScheme.Foreground;
        buffer.Write(ZOrder, new Position(x, y), new Size(width, 1), new ConxelString(text, foreground, colorScheme.Background));
    }

    /// <summary>
    /// What a horizontal scroll bar reads of a list: the list's column offset, in the place of a cursor. The bar's thumb shows the
    /// offset, and a click or a drag on the bar moves it; the list keeps the offset when its cursor moves.
    /// </summary>
    private sealed class ColumnOffsetModel(ScrollableModel list) : IScrollableModel
    {
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => list.PropertyChanged += value;
            remove => list.PropertyChanged -= value;
        }

        public Position CursorPosition
        {
            get => list.ScrollPosition;
            set => list.ScrollPosition = value;
        }

        public Position ScrollPosition
        {
            get => list.ScrollPosition;
            set => list.ScrollPosition = value;
        }

        public Size ScrollableSize
        {
            get => list.ScrollableSize;
            set => list.ScrollableSize = value;
        }

        public Size ViewSize
        {
            get => list.ViewSize;
            set => list.ViewSize = value;
        }

        public void Reset() { }

        public void ScrollToVisible() { }

        public void Update() { }
    }

    /// <summary>A band is a single line of text: the focused one is drawn in the selection colours, the others on the quiet band.</summary>
    internal void WriteBand(IBuffer buffer, int x, int y, int width, string text, bool focused, ColorScheme colorScheme)
    {
        if (width <= 0) return;

        var foreground = focused ? colorScheme.SelectedFocusedForeground : colorScheme.Foreground;
        var background = focused ? colorScheme.SelectedFocusedBackground : colorScheme.ButtonBackground;
        string line = text.Length > width ? text[..width] : text.PadRight(width);
        buffer.Write(ZOrder, new Position(x, y), new Size(width, 1), new ConxelString(line, foreground, background));
    }
}

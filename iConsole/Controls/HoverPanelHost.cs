using iConsole.Data;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>
/// Opens the <see cref="IHoverPanelSource"/> panel under the pointer once the pointer has rested on the source for
/// <see cref="Delay"/>, keeps it open while the pointer is on the source or on the panel, and closes it when the pointer
/// goes elsewhere. Add one to the screen's root, last, so its panels are drawn above everything else.
///
/// <list type="bullet">
/// <item><b>The panel takes clicks.</b> Unlike a <see cref="ToolTipHost"/> tip, the pointer position used here is the one of
/// the last mouse event of any kind (<see cref="IToolTipService.LastPosition"/>), so a click inside the panel does not
/// close it. The panel is a non-modal <see cref="Popup"/> that never takes focus and closes on no outside click or key.</item>
/// <item><b>It works on the render thread, from <see cref="OnIdle"/>,</b> and measures the delay on <see cref="ITimeProvider"/>,
/// so a test can move past the delay without waiting for it.</item>
/// <item><b>Only one panel is open at a time,</b> and the innermost visible source under the pointer wins.</item>
/// </list>
/// </summary>
public class HoverPanelHost : Control
{
    private readonly IToolTipService _pointer;
    private readonly ITimeProvider _timeProvider;
    private Control? _candidate;
    private long _candidateSinceMilliseconds;

    // The pointer the candidate was found for. The tree is searched only when the pointer moves, not on every idle pass.
    private Position? _searchedAt;
    private Control? _owner;
    private Popup? _panel;

    public HoverPanelHost(IToolTipService pointer, ITimeProvider timeProvider, IThemeService themeService)
        : base(themeService)
    {
        _pointer = pointer;
        _timeProvider = timeProvider;
    }

    /// <summary>How long the pointer must rest on a source before its panel opens.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(350);

    /// <summary>The control whose panel is open, or null.</summary>
    public Control? Owner => _owner;

    /// <summary>True while a panel is on screen.</summary>
    public bool IsShowing => _panel is { IsOpen: true };

    public override void OnIdle()
    {
        Synchronize();
        base.OnIdle();
    }

    /// <summary>
    /// Opens, keeps or closes the panel to match the pointer. Runs on the render thread (see the class remarks); public so a
    /// test can do in one call what an idle pass does.
    /// </summary>
    public void Synchronize()
    {
        if (GetRootControl() is not Control root)
        {
            return;
        }

        var pointer = _pointer.LastPosition;
        if (_panel is not null && _owner is not null)
        {
            bool isInside = pointer is { } position
                && (_owner.AbsoluteBoundRect.Contains(position) || _panel.AbsoluteBoundRect.Contains(position));
            if (!isInside || !_owner.IsVisible || !_owner.IsParentVisible())
            {
                Close();
            }

            return;
        }

        if (!SamePosition(pointer, _searchedAt))
        {
            _searchedAt = pointer;
            var found = pointer is { } at ? FindSource(root, at) : null;
            if (found != _candidate)
            {
                // The pointer left the old source (no panel is open while a candidate is being searched) and came to rest on the new one.
                _candidate?.RaiseHoverStop();
                _candidate = found;
                _candidateSinceMilliseconds = _timeProvider.MonotonicMilliseconds;
                found?.RaiseHoverStart();
            }
        }

        var source = _candidate;

        if (source is null || _timeProvider.MonotonicMilliseconds - _candidateSinceMilliseconds < Delay.TotalMilliseconds)
        {
            return;
        }

        Open(source, root);
    }

    /// <summary>The innermost visible control under <paramref name="position"/> that is an <see cref="IHoverPanelSource"/>, or null.</summary>
    public static Control? FindSource(Control? control, Position position)
    {
        if (control is null)
        {
            return null;
        }

        var children = control.Controls.AsSnapshot();
        for (var i = children.Count - 1; i >= 0; i--)
        {
            // Every visible child is searched, not only those whose rectangle holds the pointer: a child can draw outside its
            // parent's rectangle (the menu bar's right-hand indicators sit past the end of the bar's own width).
            if (children[i] is Control child && child.IsVisible)
            {
                var deeper = FindSource(child, position);
                if (deeper is not null)
                {
                    return deeper;
                }
            }
        }

        return control is IHoverPanelSource && control.AbsoluteBoundRect.Contains(position) ? control : null;
    }

    private static bool SamePosition(Position? a, Position? b) => a is { } first && b is { } second && first.X == second.X && first.Y == second.Y
        || a is null && b is null;

    private void Open(Control source, Control root)
    {
        var content = ((IHoverPanelSource)source).CreateHoverPanel();

        // The border adds a cell on each side; the content is laid out inside it. Wider or taller than the screen, the panel is cut at the edge.
        var width = Math.Min(content.ViewSize.Width + 2, Math.Max(3, root.ViewSize.Width));
        var height = Math.Min(content.ViewSize.Height + 2, Math.Max(3, root.ViewSize.Height));
        var panel = new Popup(ThemeService)
        {
            HasBorder = true,
            Modal = false,
            CloseOnOutsideClick = false,
            CloseOnEscape = false,
            Placement = PopupPlacement.Below,
            ViewSize = new Size(width, height),
        };
        panel.SetContent(content);

        _owner = source;
        _panel = panel;
        _ = panel.ShowAsync(source);
    }

    private void Close()
    {
        var panel = _panel;
        var owner = _owner;
        _panel = null;
        _owner = null;
        _candidate = null;

        // The pointer may come back to the spot it left from: the next idle pass searches again rather than trust the old answer.
        _searchedAt = null;
        panel?.Close();
        owner?.RaiseHoverStop();
    }
}

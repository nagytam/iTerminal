using System.ComponentModel;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls;

public class Window(IThemeService themeService)
    : Control(themeService)
{
    private bool _closeStarted;

    public virtual string Title { get; set; } = string.Empty;

    /// <summary>Draws a drop shadow down the right and along the bottom of the window (see <see cref="Shadow"/>).</summary>
    public bool HasShadow { get; set; }

    /// <summary>
    /// Raised once as an open window starts to close, before it is hidden. A handler can set
    /// <see cref="CancelEventArgs.Cancel"/> to keep the window open: nothing is hidden, and <see cref="Closed"/> is not raised.
    /// Every close override calls <see cref="BeginClose"/> before its clean-up, so a cancelled close leaves that clean-up undone.
    /// </summary>
    public event EventHandler<CancelEventArgs>? Closing;

    /// <summary>Raised after the window has been hidden. Only an open window raises it.</summary>
    public event EventHandler? Closed;

    /// <summary>True while the window is open. A window that is shown but not yet open, or already closed, raises no close events.</summary>
    protected virtual bool IsWindowOpen => IsVisible;

    public override void Close()
    {
        if (!BeginClose())
        {
            return;
        }

        bool wasOpen = IsWindowOpen;
        base.Close();
        EndClose();

        if (wasOpen)
        {
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Starts a close. Raises <see cref="Closing"/> for an open window and returns false when a handler cancelled it; the
    /// caller then returns at once, before any clean-up. Returns true when the close may go on. Raised once per close, so
    /// the <c>base.Close()</c> that follows does not raise it again. Every <c>Close</c> override starts with
    /// <c>if (!BeginClose()) return;</c>.
    /// </summary>
    protected bool BeginClose()
    {
        if (_closeStarted || !IsWindowOpen)
        {
            return true;
        }

        var args = new CancelEventArgs();
        Closing?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        _closeStarted = true;
        return true;
    }

    /// <summary>Ends the close that <see cref="BeginClose"/> started. <see cref="Close"/> calls it; a subclass that hides itself without it calls it too.</summary>
    protected void EndClose() => _closeStarted = false;

    /// <summary>Raises <see cref="Closed"/>. For a subclass that closes without calling <see cref="Close"/>.</summary>
    protected void RaiseClosed() => Closed?.Invoke(this, EventArgs.Empty);

    public override void Draw(IBuffer buffer)
    {
        if (ViewSize.IsEmpty)
        {
            return;
        }

        if (HasShadow)
        {
            Shadow.Draw(buffer, ZOrder, AbsolutePosition, ViewSize, ThemeService.CurrentColorScheme);
        }

        DrawChrome(buffer);
        base.Draw(buffer);
    }

    /// <summary>
    /// Draws the border/title chrome. Overridden by <see cref="PopUpWindows.PopUpWindow"/> to add
    /// action buttons instead of being re-drawn wholesale, so a subclass's border (and the title in
    /// it) isn't immediately overwritten by this base implementation running again afterwards.
    /// </summary>
    protected virtual void DrawChrome(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var visualState = GetVisualState();
        var header = string.IsNullOrEmpty(Title) ? string.Empty : " " + Title + " ";
        DrawBorder(buffer, ZOrder, AbsolutePosition, ViewSize, header, FooterText, colorScheme, visualState,
            HighlightFocusedBorder);
    }

    /// <summary>The text in the bottom line of the frame, such as a listing's entry count; empty for none.</summary>
    protected virtual string FooterText => string.Empty;

    /// <summary>
    /// Whether the border takes <see cref="ColorScheme.FocusedBorder"/> while the window has focus. Off by default;
    /// the file panels and the bottom bars turn it on.
    /// </summary>
    protected virtual bool HighlightFocusedBorder => false;

    /// <summary>
    /// The cells a frame takes on each side of the window: 1 when the window is large enough to hold one, else 0 (a
    /// one-row bar has no room for a frame, so its content keeps the whole area).
    /// </summary>
    protected int FrameInset => ViewSize.Width >= 3 && ViewSize.Height >= 3 ? 1 : 0;

    public override void GetColor(ColorScheme colorScheme, VisualState visualState, out Color foreground, out Color background)
    {
        switch (visualState)
        {
            case VisualState.Focused:
                foreground = colorScheme.SelectedFocusedForeground;
                background = colorScheme.Background;
                break;
            case VisualState.Disabled:
                foreground = colorScheme.DisabledForeground;
                background = colorScheme.DisabledBackground;
                break;
            default:
                foreground = colorScheme.Foreground;
                background = colorScheme.Background;
                break;
        }
    }
}

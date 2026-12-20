using iConsole.Data;

namespace iConsole.Display;

public class ColorScheme
{
    public Color Background { get; set; }
    public Color Foreground { get; set; }
    public Color SelectedForeground { get; set; }
    public Color SelectedBackground { get; set; }
    public Color SelectedFocusedForeground { get; set; }
    public Color SelectedFocusedBackground { get; set; }
    public Color DisabledForeground { get; set; }
    public Color DisabledSelectedForeground { get; set; }
    public Color DisabledBackground { get; set; }
    public Color ButtonBackground { get; set; }
    public Color DisabledButtonBackground { get; set; }
    public Color Error { get; set; }

    /// <summary>The border of the focused window, where a window opts in to the focus highlight (see <c>Control.DrawBorder</c>).</summary>
    public Color FocusedBorder { get; set; }
    public Theme Theme { get; set; } = Theme.Default;

    public ColorScheme()
    {
        Background = Color.Blue;
        Foreground = Color.White;
        SelectedForeground = Color.Blue;
        SelectedBackground = Color.Yellow;
        // The cursor row: a black label on cyan. The old dark green on dark yellow was about 1.3:1 on the
        // usual 16-colour palettes, under the 3:1 a state indicator needs (WCAG 1.4.11).
        SelectedFocusedForeground = Color.Black;
        SelectedFocusedBackground = Color.Cyan;
        DisabledSelectedForeground = Color.DarkYellow;
        DisabledForeground = Color.White;
        DisabledBackground = Color.Gray;
        ButtonBackground = Color.DarkBlue;
        DisabledButtonBackground = Color.DarkGray;
        Error = Color.Red;
        FocusedBorder = Color.Yellow;
    }
}

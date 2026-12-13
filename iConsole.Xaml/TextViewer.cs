using iConsole.Controls.Viewers;
using iConsole.Data;
using iConsole.Markup;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// Read-only text that scrolls, bound from markup: <see cref="Text"/> is the whole text, one row per line, and a new text puts the view
/// back at the top. The keys and the scroll bars are <see cref="TextViewerControl"/>'s; the viewer takes the focus, so the arrows and Page
/// keys scroll it. Unlike the base viewer it keeps the place its panel gives it rather than centring itself.
/// <code>&lt;x:TextViewer Text="{Binding Article}" /&gt;</code>
/// </summary>
[ContentProperty(nameof(Text))]
public class TextViewer : TextViewerControl
{
    private string _text = string.Empty;

    public TextViewer(IThemeService themeService)
        : base(false, themeService)
    {
        CanFocus = true;
    }

    /// <summary>The text; a line break starts a new row.</summary>
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? string.Empty;
            var lines = new ConcurrentList<string>();
            lines.ReplaceAll(_text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'));
            TextModel.Lines = lines;
            ScrollableModel.ScrollableSize = new Size(lines.AsArray().Max(line => line.Length), lines.Count);
            ScrollableModel.ScrollPosition.X = 0;
            ScrollableModel.ScrollPosition.Y = 0;
            ScrollableModel.CursorPosition.X = 0;
            ScrollableModel.CursorPosition.Y = 0;
            TextModel.TriggerPropertyChanged();
            StateHasChanged();
        }
    }

    private Size _laidOut = new(-1, -1);

    /// <summary>
    /// The scroll bars are placed when the viewer is laid out. A panel can size it after that, or lay it out while it is hidden, so a
    /// viewer drawn at another size than it was laid out for lays itself out again first.
    /// </summary>
    public override void Draw(iConsole.Buffers.IBuffer buffer)
    {
        if (ViewSize != _laidOut)
        {
            OnInitializeLayout();
        }
        base.Draw(buffer);
    }

    public override void OnInitializeLayout()
    {
        _laidOut = new Size(ViewSize.Width, ViewSize.Height);
        // The base viewer centres itself in its parent, which is right for a viewer that fills a dialog but moves one placed in a pane.
        var placed = Position;
        base.OnInitializeLayout();
        Position = placed;
    }
}

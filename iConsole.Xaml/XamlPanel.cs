using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A framed panel whose content is markup: the reusable-control counterpart of <see cref="XamlScreen"/> and <see cref="XamlDialog"/>,
/// as a WPF <c>UserControl</c> is. The window draws the frame and its <see cref="Window.Title"/> in the top line; the markup root sits
/// inside the frame. A panel is placed in another page's markup like any control.
/// </summary>
public abstract class XamlPanel(IThemeService themeService) : Window(themeService)
{
    /// <summary>The root control of the markup, or null before <see cref="SetMarkupRoot"/> has run.</summary>
    public IControl? Root { get; private set; }

    /// <summary>The frame takes the focused colour while a control inside the panel has the focus, as the file panels' frames do.</summary>
    protected override bool HighlightFocusedBorder => true;

    /// <summary>Attaches the root of a page built by generated code.</summary>
    protected void SetMarkupRoot(IControl root)
    {
        Root = root;
        AddControl(root);
    }

    public override void OnInitializeLayout()
    {
        if (Root is not null)
        {
            var inset = FrameInset;
            Root.Position = new Position(inset, inset);
            Root.ViewSize = new Size(Math.Max(0, ViewSize.Width - 2 * inset), Math.Max(0, ViewSize.Height - 2 * inset));
        }
        base.OnInitializeLayout();
    }
}

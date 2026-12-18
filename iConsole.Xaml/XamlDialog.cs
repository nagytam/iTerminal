using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A dialog whose layout is markup, the dialog counterpart of <see cref="XamlScreen"/>. The generated <c>InitializeComponent</c> attaches
/// the markup root through <see cref="SetMarkupRoot"/>; the root fills the dialog, and the dialog's own layout still places the focus.
/// </summary>
public abstract class XamlDialog(string title, IThemeService themeService) : Dialog(title, themeService)
{
    /// <summary>The root control of the markup, or null before <see cref="SetMarkupRoot"/> has run.</summary>
    public IControl? Root { get; private set; }

    /// <summary>Attaches the root of a page built by generated code.</summary>
    protected void SetMarkupRoot(IControl root)
    {
        Root = root;
        AddControl(root);
    }

    /// <summary>The size of a small dialog, centred on its parent; null, the default, fills the parent.</summary>
    protected virtual Size? PreferredSize => null;

    /// <summary>
    /// The control that has the keyboard when the dialog opens; null, the default, leaves it to the first control that can take it. Showing
    /// the dialog focuses that first control, so a dialog that opens on another one names it here rather than focusing it while it
    /// initializes, which showing would undo.
    /// </summary>
    protected virtual IControl? InitialFocus => null;

    /// <summary>
    /// Whether the bottom line of the screen names this dialog and offers its keys while it has the focus. The default is yes; a dialog
    /// whose keys are all in its own box says so here, as the original's Settings dialog does.
    /// </summary>
    public virtual bool ShowsKeyBarHints => true;

    private Action? _stateRefresh;

    /// <summary>
    /// Takes the generated pushes of the page's <c>IsVisible</c> and <c>IsEnabled</c> bindings. Showing a dialog makes every child visible
    /// and enabled, so they are run again once it is shown, and a control the markup binds hidden stays hidden.
    /// </summary>
    protected void SetStateRefresh(Action refresh) => _stateRefresh = refresh;

    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        if (_stateRefresh is { } refresh)
        {
            refresh();
            OnInitializeLayout();
            // The first control took the keyboard while everything was visible; one the bindings hid or disabled gives it back.
            if (InitialFocus is null && GetFocusedControl() is { } focused && (!focused.IsVisible || !focused.IsEnabled))
            {
                ResetFocus();
                SetFocus();
            }
        }
        if (InitialFocus is { } initial)
        {
            // The dialog is not in its parent's tree yet, so focusing a control clears the focus from the screen but not from the
            // first control showing just focused here: that is cleared first, or two controls would hold the keyboard.
            ResetFocus();
            initial.SetFocus();
        }
    }

    public override void OnInitializeLayout()
    {
        // A dialog fills its parent, as the framework's full-screen dialogs do, unless it names a smaller size: then it is centred on
        // the parent, as the framework's small dialogs (search, go to line) are. The markup root then fills the dialog.
        if (Parent is not null)
        {
            if (PreferredSize is { } preferred)
            {
                CenterInParent(preferred);
            }
            else
            {
                ViewSize = Parent.ViewSize;
                Position = new Position(0, 0);
            }
        }
        // The frame is the dialog's own border: the markup root sits inside it, so the labels and controls never paint over the line.
        if (Root is not null)
        {
            var inset = FrameInset;
            Root.Position = new Position(inset, inset);
            Root.ViewSize = new Size(Math.Max(0, ViewSize.Width - 2 * inset), Math.Max(0, ViewSize.Height - 2 * inset));
        }
        base.OnInitializeLayout();
    }
}

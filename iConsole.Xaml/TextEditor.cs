using iConsole.Controls.Editors;
using iConsole.Data;
using iConsole.Markup;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// Multi-line text to edit, bound from markup: <see cref="Text"/> is the whole text, lines joined by <c>\n</c>, and it binds two-way through
/// <see cref="TextChanged"/>, raised after a key or a paste changes it. The keys are <see cref="TextEditorControl"/>'s, except Tab, which
/// moves to the next field as everywhere else in a form (<see cref="AcceptsTab"/> gives it back to the editor). It keeps the place its panel
/// gives it rather than centring itself.
/// <code>&lt;x:TextEditor Text="{Binding Source}" /&gt;</code>
/// </summary>
[ContentProperty(nameof(Text))]
public class TextEditor : TextEditorControl
{
    private string _text = string.Empty;

    public TextEditor(IThemeService themeService)
        : base(themeService)
    {
        CanFocus = true;
    }

    /// <summary>Raised when the user changed <see cref="Text"/>; not when it is set.</summary>
    public event EventHandler? TextChanged;

    /// <summary>Whether Tab indents, as in a code editor, rather than moving on. False by default.</summary>
    public bool AcceptsTab { get; set; }

    /// <summary>The text; a line break starts a new line.</summary>
    public string Text
    {
        get => _text;
        set
        {
            value ??= string.Empty;
            if (value == _text)
            {
                return;
            }
            _text = value;
            TextModel.Lines = [.. value.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')];
            ScrollableModel.CursorPosition.X = 0;
            ScrollableModel.CursorPosition.Y = 0;
            Refresh();
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (!AcceptsTab && keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
        {
            return false;
        }
        var handled = await base.HandleKeyEventAsync(keyEvent);
        NoteText();
        return handled;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        NoteText();
        return handled;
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
        var placed = Position;
        base.OnInitializeLayout();
        Position = placed;
    }

    /// <summary>Raises <see cref="TextChanged"/> when the lines no longer read as the text last known.</summary>
    private void NoteText()
    {
        var now = string.Join('\n', TextModel.Lines.AsSnapshot());
        if (now != _text)
        {
            _text = now;
            TextChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

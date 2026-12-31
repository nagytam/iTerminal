using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Model;
using iConsole.Model.Validations;
using iConsole.Services;

namespace iConsole.Controls;

public partial class TextBox : Control, IReadOnly
{
    private readonly IBeepService _beepService;
    public string Label { get; set; } = string.Empty;
    public ITextModel TextModel { get; set; } = new TextModel()
    {
        Lines = [string.Empty]
    };
    /// <summary>Raised after the text changes, whether the user typed, pasted or the program set it. Not raised when the text is set to what it already is.</summary>
    public event EventHandler? ValueChanged;

    /// <summary>Raised with the text when Enter is pressed in the focused, enabled box. Enter is left to the parent when nothing subscribes.</summary>
    public event EventHandler<string>? Submitted;

    public string Text 
    {
        get
        {
            return TextModel.Lines[0];
        }
        set
        {
            // Null is no text: it would fail every key and draw of the box.
            value ??= string.Empty;
            if (TextModel.Lines[0] != value)
            {
                TextModel.Lines[0] = value;
                ClearSelection();
                TextModel.TriggerPropertyChanged();
                OnPropertyChanged(Text);
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
    public int TextLength => TextModel.Lines[0].Length;
    public IScrollableModel ScrollableModel { get; private set; } = new ScrollableModel();
    public ISelectionTextModel SelectionTextModel { get; private set; } = new SelectionTextModel();
    public long MaxLength { get; set; } = 256;

    /// <summary>
    /// Hint drawn greyed inside the well while the box is empty, so a field says what it wants
    /// ("Search…", "host:port") without a label. It is never part of <see cref="Text"/>.
    /// </summary>
    private string _placeholder = string.Empty;

    public string Placeholder
    {
        get => _placeholder;
        set => _placeholder = value ?? string.Empty;
    }
    public bool IsReadOnly { get; set; } = false;
    private IValidationModel? _validationModel;
    public IValidationModel? ValidationModel 
    {
        get
        {
            return _validationModel;
        } 
        set
        {
            if (_validationModel != value)
            {
                _validationModel = value;
                OnPropertyChanged(nameof(ValidationModel));
            }
        }
    }
    /// <summary>Whether this box accepts <paramref name="c"/>; any printable character by default.</summary>
    protected virtual bool IsAllowedCharacter(char c) => ConsoleKeyHelper.IsTypeable(c);

    public bool IsValid => (_validationModel is null || _validationModel.IsValid);

    public AutoCompletion? AutoCompletion
    {
        get; set;
    } = null;

    public TextBox(IBeepService beepService, IDateTimeProviderService dateTimeProviderService, IThemeService themeService) 
        : base(themeService)
    {
        _beepService = beepService;
        CanFocus = true;
        CursorShape = CursorShape.BlinkingBar;
        PointerShape = PointerShape.Text;

        _validationModel = new ValidationModel<ITextModel>(dateTimeProviderService, TextModel);

        AddCommand(new BackspaceCommand(TextModel, ScrollableModel));
        AddCommand(new DeleteCharacterCommand(TextModel, ScrollableModel));
        AddCommand(new DeleteLineCommand(TextModel, ScrollableModel));

        CommandHelper.AddHorizontalScrollingCommands(this, ScrollableModel, TextModel, SelectionTextModel, true);
        _editingCommands = [.. Commands.AsSnapshot()];
    }

    /// <summary>
    /// When set, the box leaves its text and cursor alone on keys offered to it while it has no focus. Off by default: a box
    /// takes the typing a focused list declines, which is how several dialogs type-to-filter. Set it where the dialog has its
    /// own way into the box, so that a stray key on a list does not edit it unseen.
    /// </summary>
    public bool RequiresFocus { get; set; }

    // The box's own editing and cursor commands. One a caller adds is not among them, and runs whether the box has focus or not.
    private readonly HashSet<ICommand> _editingCommands;

    private protected override bool AcceptsKeyCommand(ICommand command) =>
        IsFocused || !RequiresFocus || !_editingCommands.Contains(command);

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        if (!HasSelection)
        {
            // A selection made before the box was shown (Select) keeps the cursor at its end.
            ScrollableModel.CursorPosition.X = Text.Length;
        }
    }

    /// <summary>Where the selection started; the selection runs from here to the cursor. Null when nothing is selected.</summary>
    private long? _selectionAnchor;

    /// <summary>True from a press in the well until the button is released: movement then selects.</summary>
    private bool _dragSelecting;

    /// <summary>
    /// Selects <paramref name="length"/> characters from <paramref name="start"/> and leaves the cursor at the end of
    /// them, so the next character typed replaces them. A dialog uses it to pre-select the part of a prefilled value
    /// that is likely to change, such as a file name without its extension.
    /// </summary>
    public void Select(int start, int length)
    {
        int from = Math.Clamp(start, 0, TextLength);
        int to = Math.Clamp(from + Math.Max(0, length), 0, TextLength);
        _selectionAnchor = from;
        ScrollableModel.CursorPosition.X = to;
        UpdateSelectionModel();
        KeepCursorVisible();
    }

    /// <summary>Whether any characters are selected.</summary>
    public bool HasSelection => _selectionAnchor is long anchor && anchor != ScrollableModel.CursorPosition.X;

    /// <summary>The selected text, or an empty string.</summary>
    public string SelectedText
    {
        get
        {
            if (!HasSelection)
            {
                return string.Empty;
            }

            var (start, end) = SelectedRange;
            return Text[start..end];
        }
    }

    private (int Start, int End) SelectedRange
    {
        get
        {
            var anchor = Math.Clamp(_selectionAnchor ?? 0, 0, TextLength);
            var cursor = Math.Clamp(ScrollableModel.CursorPosition.X, 0, TextLength);
            return ((int)Math.Min(anchor, cursor), (int)Math.Max(anchor, cursor));
        }
    }

    private void ClearSelection()
    {
        _selectionAnchor = null;
        SelectionTextModel.IsSelected = false;
        SelectionTextModel.Start = null;
        SelectionTextModel.End = null;
    }

    /// <summary>Publishes the selection to <see cref="SelectionTextModel"/>, whose end is the last selected column.</summary>
    private void UpdateSelectionModel()
    {
        if (!HasSelection)
        {
            ClearSelection();
            return;
        }

        var (start, end) = SelectedRange;
        SelectionTextModel.IsSelected = true;
        SelectionTextModel.Start = new Position(start, 0);
        SelectionTextModel.End = new Position(end - 1, 0);
    }

    /// <summary>Removes the selected characters and puts the cursor where they were.</summary>
    private void DeleteSelection()
    {
        var (start, end) = SelectedRange;
        var remaining = Text.Remove(start, end - start);
        ClearSelection();
        Text = remaining;
        ScrollableModel.CursorPosition.X = start;
        KeepCursorVisible();
    }

    /// <summary>
    /// Shift with Left, Right, Home or End extends the selection from where it began (the cursor, at the first press);
    /// with a selection up, Left and Right collapse it to its start or end, and Backspace and Delete remove it. Typing
    /// replaces it. Any other key that acts clears it.
    /// </summary>
    private bool HandleSelectionKey(KeyEvent keyEvent)
    {
        if (keyEvent.Alt || keyEvent.Control)
        {
            return false;
        }

        var cursor = ScrollableModel.CursorPosition.X;
        if (keyEvent.Shift)
        {
            long? target = keyEvent.ConsoleKey switch
            {
                ConsoleKey.LeftArrow => Math.Max(0, cursor - 1),
                ConsoleKey.RightArrow => Math.Min(TextLength, cursor + 1),
                ConsoleKey.Home => 0,
                ConsoleKey.End => TextLength,
                _ => null,
            };
            if (target is null)
            {
                return false;
            }

            _selectionAnchor ??= cursor;
            ScrollableModel.CursorPosition.X = target.Value;
            UpdateSelectionModel();
            KeepCursorVisible();
            StateHasChanged();
            return true;
        }

        if (!HasSelection)
        {
            return false;
        }

        var (start, end) = SelectedRange;
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.LeftArrow:
                ClearSelection();
                ScrollableModel.CursorPosition.X = start;
                break;
            case ConsoleKey.RightArrow:
                ClearSelection();
                ScrollableModel.CursorPosition.X = end;
                break;
            case ConsoleKey.Backspace or ConsoleKey.Delete when !IsReadOnly:
                DeleteSelection();
                break;
            default:
                return false;
        }

        KeepCursorVisible();
        StateHasChanged();
        return true;
    }

    /// <summary>Where the word before <paramref name="position"/> starts: the blanks to its left are skipped, then the word.</summary>
    public static int WordStart(string? text, int position)
    {
        text ??= string.Empty;
        int i = Math.Clamp(position, 0, text.Length);
        while (i > 0 && text[i - 1] == ' ')
        {
            i--;
        }

        while (i > 0 && text[i - 1] != ' ')
        {
            i--;
        }

        return i;
    }

    /// <summary>Where the next word starts after <paramref name="position"/>: the rest of this word is skipped, then the blanks (the end of the text if there is no next word).</summary>
    public static int WordEnd(string? text, int position)
    {
        text ??= string.Empty;
        int i = Math.Clamp(position, 0, text.Length);
        while (i < text.Length && text[i] != ' ')
        {
            i++;
        }

        while (i < text.Length && text[i] == ' ')
        {
            i++;
        }

        return i;
    }

    /// <summary>
    /// The shell and editor keys on Ctrl: Left and Right move by a word (with Shift they select by a word), Ctrl+Backspace
    /// and Ctrl+W delete the word before the cursor, Ctrl+Delete the word after it, Ctrl+U everything before it (Ctrl+K, which clears
    /// the line, is a command of its own). With a selection up the delete keys remove the selection instead.
    /// </summary>
    private bool HandleWordKey(KeyEvent keyEvent)
    {
        if (!keyEvent.Control || keyEvent.Alt)
        {
            return false;
        }

        int cursor = (int)Math.Clamp(ScrollableModel.CursorPosition.X, 0, TextLength);
        if (keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
        {
            int target = keyEvent.ConsoleKey == ConsoleKey.LeftArrow ? WordStart(Text, cursor) : WordEnd(Text, cursor);
            if (keyEvent.Shift)
            {
                _selectionAnchor ??= cursor;
                ScrollableModel.CursorPosition.X = target;
                UpdateSelectionModel();
            }
            else
            {
                ClearSelection();
                ScrollableModel.CursorPosition.X = target;
            }

            KeepCursorVisible();
            StateHasChanged();
            return true;
        }

        if (keyEvent.Shift || IsReadOnly)
        {
            return false;
        }

        (int Start, int End)? range = keyEvent.ConsoleKey switch
        {
            ConsoleKey.W or ConsoleKey.Backspace => (WordStart(Text, cursor), cursor),
            ConsoleKey.Delete => (cursor, WordEnd(Text, cursor)),
            ConsoleKey.U => (0, cursor),
            _ => null,
        };
        if (range is null)
        {
            return false;
        }

        if (HasSelection)
        {
            DeleteSelection();
        }
        else if (range.Value.End > range.Value.Start)
        {
            string remaining = Text.Remove(range.Value.Start, range.Value.End - range.Value.Start);
            Text = remaining;
            ScrollableModel.CursorPosition.X = range.Value.Start;
        }

        KeepCursorVisible();
        Parent?.Refresh();
        StateHasChanged();
        return true;
    }

    private ITextClipboardService? _clipboard;

    /// <summary>The clipboard Copy, Cut and Paste use: the application's (<see cref="TextClipboard.Current"/>) unless one is given.</summary>
    public ITextClipboardService Clipboard
    {
        get => _clipboard ?? TextClipboard.Current;
        set => _clipboard = value;
    }

    /// <summary>Whether a selection may be copied or cut out of the box. A password box says no.</summary>
    protected virtual bool AllowsCopyOut => true;

    /// <summary>Selects the whole value, with the cursor at its end.</summary>
    public void SelectAll()
    {
        if (TextLength == 0)
        {
            return;
        }

        _selectionAnchor = 0;
        ScrollableModel.CursorPosition.X = TextLength;
        UpdateSelectionModel();
        KeepCursorVisible();
        StateHasChanged();
    }

    /// <summary>
    /// Puts <paramref name="text"/> in the box at the cursor, in place of a selection. A one-line box has no line
    /// breaks: each becomes a blank. Characters the box does not accept are dropped, and what would pass
    /// <see cref="MaxLength"/> is cut off (with a beep, as typing would give).
    /// </summary>
    public void InsertText(string? text)
    {
        if (IsReadOnly || string.IsNullOrEmpty(text))
        {
            return;
        }

        if (_mask is not null)
        {
            InsertMasked(text);
            return;
        }

        var cleaned = new System.Text.StringBuilder();
        foreach (var c in ClipboardKeys.NormalizeLineBreaks(text))
        {
            if (c == '\n')
            {
                cleaned.Append(' ');
            }
            else if (IsAllowedCharacter(c))
            {
                cleaned.Append(c);
            }
        }

        if (cleaned.Length == 0)
        {
            return;
        }

        if (HasSelection)
        {
            DeleteSelection();
        }

        var room = (int)Math.Max(0, MaxLength - TextLength);
        var insert = cleaned.Length > room ? cleaned.ToString(0, room) : cleaned.ToString();
        if (insert.Length < cleaned.Length)
        {
            _beepService.Beep();
        }

        var position = (int)Math.Min(ScrollableModel.CursorPosition.X, TextLength);
        Text = Text.Insert(position, insert);
        ScrollableModel.CursorPosition.X = position + insert.Length;
        KeepCursorVisible();
        Parent?.Refresh();
        StateHasChanged();
    }

    /// <summary>Copy, Cut, Paste and Select all, on the keys <see cref="ClipboardKeys"/> names. A key the box cannot act on is left alone.</summary>
    private async Task<bool> HandleClipboardKeyAsync(KeyEvent keyEvent)
    {
        switch (ClipboardKeys.ActionFor(keyEvent))
        {
            case ClipboardKeyAction.SelectAll:
                if (TextLength == 0)
                {
                    return false;
                }

                SelectAll();
                return true;
            case ClipboardKeyAction.Copy when HasSelection && AllowsCopyOut:
                await ClipboardKeys.TrySetAsync(Clipboard, SelectedText);
                return true;
            case ClipboardKeyAction.Cut when HasSelection && AllowsCopyOut:
                await ClipboardKeys.TrySetAsync(Clipboard, SelectedText);
                if (!IsReadOnly)
                {
                    DeleteSelection();
                }

                return true;
            case ClipboardKeyAction.Paste when !IsReadOnly:
                var text = await ClipboardKeys.TryGetAsync(Clipboard);
                if (string.IsNullOrEmpty(text))
                {
                    return false;
                }

                InsertText(text);
                return true;
            default:
                return false;
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (!IsEnabled)
        {
            yield break;
        }

        yield return ("Left/Right", UiText.Get("Hint.MoveCursor", "Move the cursor"));
        yield return ("Home/End", UiText.Get("Hint.StartOrEndOfText", "Start or end of the text"));
        yield return ("Ctrl+Left/Right", UiText.Get("Hint.MoveByWord", "Move by a word"));
        yield return ("Ctrl+A", UiText.Get("Hint.SelectAll", "Select all"));
        if (AllowsCopyOut)
        {
            yield return ("Ctrl+C", UiText.Get("Hint.CopySelection", "Copy the selection"));
        }

        if (!IsReadOnly)
        {
            yield return ("Backspace/Delete", UiText.Get("Hint.DeleteCharacter", "Delete a character"));
            yield return ("Ctrl+W/Ctrl+Backspace", UiText.Get("Hint.DeleteWordBefore", "Delete the word before the cursor"));
            yield return ("Ctrl+Delete", UiText.Get("Hint.DeleteWordAfter", "Delete the word after the cursor"));
            yield return ("Ctrl+U", UiText.Get("Hint.DeleteToStart", "Delete to the start of the text"));
            yield return ("Ctrl+V", iConsole.Localization.UiText.Get("Common.Paste", "Paste"));
            if (AllowsCopyOut)
            {
                yield return ("Ctrl+X", UiText.Get("Hint.CutSelection", "Cut the selection"));
            }
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        KeepCursorVisible();
        if (IsFocused && IsEnabled && HandleSelectionKey(keyEvent))
        {
            return true;
        }

        if (IsFocused && IsEnabled && HandleWordKey(keyEvent))
        {
            return true;
        }

        if (IsFocused && IsEnabled && await HandleClipboardKeyAsync(keyEvent))
        {
            return true;
        }

        if (IsFocused && IsEnabled && HandleMaskedKey(keyEvent))
        {
            KeepCursorVisible();
            return true;
        }


        // The scrolling command for Right stops at the edge of the well, which the cursor may reach but not pass, so
        // it is handled here: one step right, and the view follows.
        if (IsFocused && IsEnabled && keyEvent.ConsoleKey == ConsoleKey.RightArrow
            && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            if (ScrollableModel.CursorPosition.X < TextLength)
            {
                ScrollableModel.CursorPosition.X++;
            }

            KeepCursorVisible();
            StateHasChanged();
            return true;
        }

        var isHandled = await base.HandleKeyEventAsync(keyEvent);
        if (!isHandled && IsFocused && IsEnabled && keyEvent.ConsoleKey == ConsoleKey.Enter && Submitted is not null)
        {
            Submitted.Invoke(this, Text);
            return true;
        }
        if (!isHandled && (IsFocused || !RequiresFocus) && IsEnabled && !IsReadOnly &&
            ConsoleKeyHelper.IsTypingKey(keyEvent) &&
            IsAllowedCharacter(keyEvent.KeyChar))
        {
            if (HasSelection && !IsReadOnly)
            {
                DeleteSelection();
            }

            if (TextLength < MaxLength)
            {
                var newValue = Text;
                if (TextLength < ScrollableModel.CursorPosition.X)
                {
                    newValue = newValue.ExpandRight((int)ScrollableModel.CursorPosition.X);
                }
                newValue = newValue.Insert((int)ScrollableModel.CursorPosition.X, keyEvent.KeyChar.ToString());
                Text = newValue;
                ScrollableModel.CursorPosition.X++;
                isHandled = true;
                Parent?.Refresh();
                if (AutoCompletion is not null && !AutoCompletion.IsVisible)
                {
                    await AutoCompletion.ShowAsync();
                }
            }
            else
            {
                _beepService.Beep();
            }
        }
        if (isHandled)
        {
            // A key that acted other than by selecting (Shift is the selecting modifier) ends the selection.
            if (!keyEvent.Shift)
            {
                ClearSelection();
            }

            KeepCursorVisible();
        }

        return isHandled;
    }

    /// <summary>
    /// Brings the cursor back onto the text and the view round it: the cursor is kept between the first and the last
    /// character (a value shortened from outside left it past the end), the scrollable size follows the length so the
    /// scrolling commands — which stop at it — know how far they may go, and the view scrolls to keep the cursor in
    /// the well. Before this the cursor could not move right of the well's edge in a long value, End did not scroll to
    /// the end of it, and a value shortened while scrolled drew an empty well.
    /// </summary>
    private void KeepCursorVisible() => ClampToText(followCursor: true);

    /// <summary>
    /// The part of <see cref="KeepCursorVisible"/> that is safe on every frame: the cursor on the text, the scrollable
    /// size following the length and the scroll no further than the end of the value. Only after a key does the view
    /// also follow the cursor, so a scroll position set from outside is not undone by drawing.
    /// </summary>
    private void ClampToText(bool followCursor)
    {
        SyncScrollViewport();
        ScrollableModel.ScrollableSize = new Size(TextLength, 1);

        // Draw runs this on the render thread while a key handler moves the caret from the input thread. A caret
        // written back unchanged can land after that handler's increment and undo it, so the next character went in
        // before the one typed first: only a value that really is out of range is written.
        if (ScrollableModel.CursorPosition.Y != 0)
        {
            ScrollableModel.CursorPosition.Y = 0;
        }

        var caret = ScrollableModel.CursorPosition.X;
        var clampedCaret = Math.Clamp(caret, 0, TextLength);
        if (clampedCaret != caret)
        {
            ScrollableModel.CursorPosition.X = clampedCaret;
        }

        var well = ScrollableModel.ViewSize.Width;
        if (well > 0)
        {
            // The cursor may sit on the cell after the last visible character (the closing bracket), as it does at the
            // end of a value that just fits. The value is never scrolled further than leaves its end at the right edge:
            // a value shortened while scrolled drew an empty well.
            var cursor = ScrollableModel.CursorPosition.X;
            var current = ScrollableModel.ScrollPosition.X;
            var scroll = current;
            if (followCursor && cursor < scroll)
            {
                scroll = cursor;
            }
            else if (followCursor && cursor > scroll + well)
            {
                scroll = cursor - well;
            }

            var clampedScroll = Math.Clamp(scroll, 0, Math.Max(0, TextLength - well));
            if (clampedScroll != current)
            {
                ScrollableModel.ScrollPosition.X = clampedScroll;
            }
        }
    }

    /// <summary>
    /// A click in the well takes the focus and puts the cursor under the pointer (past the end of
    /// the text it lands on the end), as in any text field. Before this the mouse could not place
    /// the cursor in a long value.
    /// </summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        // Dragging from a press in the well selects: the cursor follows the pointer, and past either end of the well
        // it moves a step with each movement, scrolling the value, so a long value can be selected beyond what shows.
        if (mouseEvent.IsDrag && _dragSelecting && IsEnabled)
        {
            long dragColumn = mouseEvent.Position.X - AbsolutePosition.X - WellTextOffset;
            var well = ScrollableModel.ViewSize.Width;
            long cursor = ScrollableModel.CursorPosition.X;
            long moved = dragColumn + ScrollableModel.ScrollPosition.X;
            if (dragColumn < 0) moved = cursor - 1;
            else if (dragColumn >= well) moved = cursor + 1;
            ScrollableModel.CursorPosition.X = Math.Clamp(moved, 0, TextLength);
            UpdateSelectionModel();
            KeepCursorVisible();
            StateHasChanged();
            return true;
        }

        if (mouseEvent.IsRelease)
        {
            _dragSelecting = false;
        }

        bool isHandled = await base.HandleMouseEventAsync(mouseEvent);
        if (isHandled || !mouseEvent.LeftClicked || !IsEnabled || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return isHandled;
        }

        if (!IsFocused)
        {
            SetFocus();
        }

        ClearSelection();
        long column = mouseEvent.Position.X - AbsolutePosition.X - WellTextOffset;
        long target = Math.Clamp(column + ScrollableModel.ScrollPosition.X, 0, TextLength);
        ScrollableModel.CursorPosition.X = target;
        _selectionAnchor = target;
        _dragSelecting = true;
        StateHasChanged();
        return true;
    }

    /// <summary>
    /// What is drawn ahead of the input well: the label and a <c>": "</c> separator, or nothing at
    /// all when there is no label. A label that already ends in a colon ("Path or URL: ") keeps its
    /// own — appending another drew "Path or URL: : [", and an unlabelled box (the one-line inputs
    /// of the Git and package dialogs, or any field hosted in a <see cref="FormPanel"/>,
    /// which draws the labels itself) drew a stray ": " in front of its well.
    /// </summary>
    public virtual string LabelPrefix => FormatLabelPrefix(Label);

    public static string FormatLabelPrefix(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return string.Empty;
        }

        var trimmed = label.TrimEnd();
        return trimmed.EndsWith(':') ? trimmed + " " : trimmed + ": ";
    }

    /// <summary>Column, relative to the control, of the first character inside the well.</summary>
    protected int WellTextOffset => LabelPrefix.Length + 1;

    /// <summary>Number of characters of the value visible inside the well.</summary>
    public int EditableWidth => (int)ViewSize.Width - LabelPrefix.Length - 3;

    /// <summary>The value as it is drawn; <see cref="PasswordBox"/> masks it.</summary>
    protected virtual string DisplayText => Text;

    /// <summary>Whether the greyed autocompletion suggestion is drawn after the value.</summary>
    protected virtual bool ShowsCompletion => true;

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        ClampToText(followCursor: false);
    }

    /// <summary>
    /// Keeps the horizontal scroll viewport the size of the well. Typing scrolls once the cursor
    /// passes <c>ScrollPosition + ViewSize.Width</c>, so a viewport left at zero — every text box
    /// whose dialog did not size it by hand — scrolled on every keystroke and hid what was typed.
    /// </summary>
    private void SyncScrollViewport()
    {
        var width = Math.Max(0, EditableWidth);
        if (ScrollableModel.ViewSize.Width != width || ScrollableModel.ViewSize.Height != 1)
        {
            ScrollableModel.ViewSize = new Size(width, 1);
        }
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        ClampToText(followCursor: false);

        var colorScheme = ThemeService.CurrentColorScheme;
        var visualState = GetVisualState();
        GetColor(colorScheme, visualState, out var foregroundColor, out var backgroundColor);
        var labelBackground = backgroundColor;
        var text = CreateLabel(colorScheme, foregroundColor, backgroundColor);

        // Black on the yellow well: green on yellow was about 1.3:1 on the usual palettes (WCAG 1.4.3).
        foregroundColor = Color.Black;
        if (IsReadOnly) backgroundColor = Color.DarkYellow;
        else backgroundColor = IsValid ? Color.Yellow : colorScheme.Error;
        if (!IsEnabled)
        {
            // The well is greyed with the label: a disabled box used to look as editable as an enabled one.
            foregroundColor = colorScheme.DisabledForeground;
            backgroundColor = colorScheme.DisabledBackground;
        }

        var displayText = DisplayText;
        var scrollX = Math.Clamp((int)ScrollableModel.ScrollPosition.X, 0, displayText.Length);
        var visibleWidth = Math.Max(0, EditableWidth);
        var startBorder = (scrollX == 0) ? Border.Start : Border.OpenToLeft;
        var endBorder = scrollX + visibleWidth >= displayText.Length ? Border.End : Border.OpenToRight;

        text.Append(startBorder, foregroundColor, backgroundColor);

        // The typed part in the value colour and the suggested remainder greyed after it — both cut
        // to the well, so a long value cannot push the closing bracket off the control.
        var visibleValue = displayText[scrollX..].Cut(visibleWidth);
        var completion = (displayText.Length == 0 && Placeholder.Length > 0
            ? Placeholder
            : GetCompletionSuffix(displayText[scrollX..])).Cut(visibleWidth - visibleValue.Length);
        text.Append(visibleValue, foregroundColor, backgroundColor);
        // The placeholder and the suggested remainder: grey was about 3.7:1 on the yellow well, dark blue is about 8.7:1 (WCAG 1.4.3).
        text.Append(completion, Color.DarkBlue, backgroundColor);
        text.Append(string.Empty.ExpandRight(visibleWidth - visibleValue.Length - completion.Length), foregroundColor, backgroundColor);
        text.Append(endBorder, foregroundColor, backgroundColor);

        text.HighlightSelection(SelectionTextModel, ScrollableModel, WellTextOffset, colorScheme.SelectedFocusedForeground, colorScheme.SelectedFocusedBackground);

        // Fill the rest of the row: nothing clears a layer between frames, so a box laid out wider
        // than its well would otherwise keep whatever was drawn there before.
        text.Expand((int)ViewSize.Width, colorScheme.Foreground, labelBackground);

        buffer.Write(ZOrder, AbsolutePosition, ViewSize, text);

        IsCursorVisible = IsFocused && IsEnabled;
        CursorPosition = new Position(
            (uint)(AbsolutePosition.X + WellTextOffset + ScrollableModel.CursorPosition.X - scrollX),
            AbsolutePosition.Y);
    }

    /// <summary>The <see cref="LabelPrefix"/> in the label colours, with the hot key picked out.</summary>
    protected virtual ConxelString CreateLabel(ColorScheme colorScheme, Color foreground, Color background)
    {
        var label = new ConxelString(LabelPrefix, foreground, background);
        label.HighlightHotKey(HotConsoleKey, HotKeyChar, colorScheme.SelectedFocusedForeground, background);
        return label;
    }

    /// <summary>
    /// The rest of the first autocompletion match after what has been typed, or empty when there
    /// is no completion or it does not extend <paramref name="typed"/>.
    /// </summary>
    private string GetCompletionSuffix(string typed)
    {
        if (_mask is not null && ScrollableModel.ScrollPosition.X == 0)
        {
            return _mask.TemplateAfter(Text.Length);
        }

        var completion = ShowsCompletion ? AutoCompletion?.CompletionModel?.MatchingValues.FirstOrDefault() : null;
        if (string.IsNullOrEmpty(completion) || !completion.StartsWith(typed, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }
        return completion[typed.Length..];
    }

    public override void GetColor(ColorScheme colorScheme, VisualState visualState, out Color foreground, out Color background)
    {
        if (IsReadOnly)
        {
            visualState = VisualState.Disabled;
        }
        switch (visualState)
        {
            case VisualState.Normal:
            default:
                {
                    foreground = colorScheme.Foreground;
                    background = colorScheme.Background;
                    break;
                }
            case VisualState.Disabled:
                {
                    foreground = colorScheme.DisabledForeground;
                    background = colorScheme.DisabledBackground;
                    break;
                }
            case VisualState.Focused:
                {
                    foreground = colorScheme.SelectedFocusedForeground;
                    background = colorScheme.Background;
                    break;
                }
        }
    }
}

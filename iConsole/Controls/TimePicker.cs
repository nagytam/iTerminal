using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>
/// A time-of-day field drawn as <c>[14:05]</c> (or <c>[14:05:30]</c> with <see cref="ShowSeconds"/>).
/// Left/Right (or Tab-like Enter) switch between hours, minutes and seconds; Up/Down step the field and wrap
/// within it; digits type a value (two digits, then the next field is selected); the wheel and a click on a
/// field work as expected. <see cref="Value"/> is a <see cref="TimeOnly"/>.
/// </summary>
public class TimePicker : Control, IReadOnly
{

    /// <summary>Raised after the value changes, whichever way it changed: by the user or by the program.</summary>
    public event EventHandler? OnChanged;
    private int _hour;
    private int _minute;
    private int _second;
    private int _field;
    private int _typed;
    private bool _showSeconds;

    public TimePicker(IThemeService themeService) : base(themeService)
    {
        CanFocus = true;
        ViewSize = new Size(8, 1);
    }

    public bool IsReadOnly { get; set; }

    public event EventHandler? ValueChanged;

    public bool ShowSeconds
    {
        get => _showSeconds;
        set
        {
            _showSeconds = value;
            _field = Math.Min(_field, FieldCount - 1);
            Size size = new(FieldCount == 3 ? 10 : 7, 1);
            // Dropping the seconds leaves cells outside the new rectangle that nothing else repaints.
            bool shrinks = size.Width < ViewSize.Width;
            ViewSize = size;
            if (shrinks)
            {
                InvalidateTree();
            }

            StateHasChanged();
        }
    }

    private int FieldCount => _showSeconds ? 3 : 2;

    /// <summary>The active field: 0 hours, 1 minutes, 2 seconds.</summary>
    public int ActiveField => _field;

    public TimeOnly Value
    {
        get => new(_hour, _minute, _showSeconds ? _second : 0);
        set
        {
            // Seconds that are not shown are still kept (ShowSeconds may be set afterwards) but are no change to announce.
            bool changed = _hour != value.Hour || _minute != value.Minute || (_showSeconds && _second != value.Second);
            _hour = value.Hour;
            _minute = value.Minute;
            _second = value.Second;
            if (changed)
            {
                ValueChanged?.Invoke(this, EventArgs.Empty);
                OnChanged?.Invoke(this, EventArgs.Empty);
                StateHasChanged();
            }
        }
    }

    private static int MaxOf(int field) => field == 0 ? 23 : 59;

    private int Get(int field) => field switch { 0 => _hour, 1 => _minute, _ => _second };

    private void Set(int field, int value)
    {
        int clamped = Math.Clamp(value, 0, MaxOf(field));
        if (Get(field) == clamped)
        {
            return;
        }

        switch (field)
        {
            case 0:
                _hour = clamped;
                break;
            case 1:
                _minute = clamped;
                break;
            default:
                _second = clamped;
                break;
        }

        ValueChanged?.Invoke(this, EventArgs.Empty);
        OnChanged?.Invoke(this, EventArgs.Empty);
        StateHasChanged();
    }

    /// <summary>Steps field <paramref name="field"/> by <paramref name="delta"/>, wrapping within its range.</summary>
    public static int Wrap(int value, int delta, int max)
    {
        // Long arithmetic: a delta near int.MaxValue overflowed, and a max below 0 divided by zero.
        long size = Math.Max(0, (long)max) + 1;
        return (int)((((long)value + delta) % size + size) % size);
    }

    private void Step(int delta)
    {
        Set(_field, Wrap(Get(_field), delta, MaxOf(_field)));

        // A stepped value is the start of a new entry: a digit typed next must not join onto it.
        _typed = 0;
    }

    private void MoveField(int field)
    {
        _field = Math.Clamp(field, 0, FieldCount - 1);
        _typed = 0;
        StateHasChanged();
    }

    private void TypeDigit(int digit)
    {
        int max = MaxOf(_field);
        if (_typed == 0)
        {
            Set(_field, digit);
            _typed = 1;
            if (digit * 10 > max)
            {
                CompleteField();
            }
        }
        else
        {
            int combined = Get(_field) * 10 + digit;
            // "2" then "5" for the hour is not 23: the second digit becomes the entry instead of being clamped.
            Set(_field, combined > max ? digit : combined);
            CompleteField();
        }
    }

    private void CompleteField()
    {
        _typed = 0;
        if (_field < FieldCount - 1)
        {
            _field++;
        }

        StateHasChanged();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        // A read-only picker takes no keys, so it offers none.
        if (!IsEnabled || IsReadOnly)
        {
            yield break;
        }

        yield return ("Left/Right", UiText.Get("Hint.MoveHourMinuteSecond", "Move between hour, minute and second"));
        yield return ("Home/End", UiText.Get("Hint.FirstOrLastField", "First or last field"));
        yield return (": or .", UiText.Get("Hint.NextField", "Next field"));
        yield return ("Up/Down", UiText.Get("Hint.StepField", "Step the field"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.StepFieldByTen", "Step the field by ten"));
        yield return ("0-9", UiText.Get("Hint.TypeField", "Type the field"));
        yield return ("Backspace/Delete", UiText.Get("Hint.ClearField", "Clear the field"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool isHandled = await base.HandleKeyEventAsync(keyEvent);
        if (isHandled || IsReadOnly || !IsFocused || !IsEnabled)
        {
            return isHandled;
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.UpArrow:
                Step(1);
                return true;
            case ConsoleKey.DownArrow:
                Step(-1);
                return true;
            case ConsoleKey.PageUp:
                Step(10);
                return true;
            case ConsoleKey.PageDown:
                Step(-10);
                return true;
            case ConsoleKey.LeftArrow:
                MoveField(_field - 1);
                return true;
            case ConsoleKey.RightArrow:
                MoveField(_field + 1);
                return true;
            case ConsoleKey.Home:
                MoveField(0);
                return true;
            case ConsoleKey.End:
                MoveField(FieldCount - 1);
                return true;
            case ConsoleKey.Backspace:
            case ConsoleKey.Delete:
                Set(_field, 0);
                _typed = 0;
                return true;
        }

        if (keyEvent.KeyChar is ':' or '.')
        {
            MoveField(_field + 1);
            return true;
        }

        if (keyEvent.KeyChar is >= '0' and <= '9')
        {
            TypeDigit(keyEvent.KeyChar - '0');
            return true;
        }

        return false;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        bool isHandled = await base.HandleMouseEventAsync(mouseEvent);
        if (IsReadOnly || !IsEnabled || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return isHandled;
        }

        if (mouseEvent.WheelDelta != 0)
        {
            Step(mouseEvent.WheelDelta > 0 ? 1 : -1);
            return true;
        }

        if (mouseEvent.LeftClicked)
        {
            int column = (int)mouseEvent.Position.X - (int)AbsolutePosition.X - 1;
            if (!IsFocused)
            {
                SetFocus();
            }

            MoveField(Math.Clamp(column / 3, 0, FieldCount - 1));
            return true;
        }

        return isHandled;
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        if (ViewSize.IsEmpty)
        {
            return;
        }

        ColorScheme colorScheme = ThemeService.CurrentColorScheme;
        bool disabled = IsReadOnly || !IsEnabled;
        Color wellForeground = disabled ? colorScheme.DisabledForeground : Color.Green;
        Color wellBackground = disabled ? colorScheme.DisabledBackground : Color.Yellow;
        ConxelString line = new(string.Empty, colorScheme.Foreground, colorScheme.Background);
        line.Append(Border.Start, wellForeground, wellBackground);
        for (int f = 0; f < FieldCount; f++)
        {
            if (f > 0)
            {
                line.Append(":", wellForeground, wellBackground);
            }

            bool active = f == _field && IsFocused && !disabled;
            line.Append(Get(f).ToString("00"),
                active ? colorScheme.SelectedFocusedForeground : wellForeground,
                active ? colorScheme.SelectedFocusedBackground : wellBackground);
        }

        line.Append(Border.End, wellForeground, wellBackground);
        line.Expand((int)ViewSize.Width, colorScheme.Foreground, colorScheme.Background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, line);
    }
}

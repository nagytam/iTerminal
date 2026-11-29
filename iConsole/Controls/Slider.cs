using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>
/// A one-line horizontal slider (Terminal.Gui's LinearRange): a track with a thumb for picking a value in
/// [<see cref="Minimum"/>, <see cref="Maximum"/>]. Left/Right step by <see cref="Step"/>, PageUp/PageDown by
/// <see cref="LargeStep"/>, Home/End jump to the bounds, and clicking the track moves the thumb there.
/// </summary>
public class Slider : Control, IReadOnly
{

    /// <summary>Raised after the value changes, whichever way it changed: by the user or by the program.</summary>
    public event EventHandler? OnChanged;
    private long _value;
    private long _minimum;
    private long _maximum = 100;

    public Slider(IThemeService themeService) : base(themeService)
    {
        CanFocus = true;
        ViewSize = new Size(20, 1);
    }

    public bool IsReadOnly { get; set; }
    private long _step = 1;
    private long _largeStep = 10;

    /// <summary>Distance of an arrow key or a wheel notch; at least 1, since a zero or negative step would stall or reverse the keys.</summary>
    public long Step
    {
        get => _step;
        set => _step = Math.Max(1, value);
    }

    /// <summary>Distance of PageUp/PageDown; at least 1.</summary>
    public long LargeStep
    {
        get => _largeStep;
        set => _largeStep = Math.Max(1, value);
    }

    /// <summary>Draws the current value right of the track, so the number is readable without counting cells.</summary>
    public bool ShowValue { get; set; }

    private int ValueColumns => ShowValue ? Math.Max(_maximum.ToString().Length, _minimum.ToString().Length) + 1 : 0;

    private int TrackWidth => Math.Max(1, (int)ViewSize.Width - ValueColumns);

    public event EventHandler? ValueChanged;

    public long Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            if (_maximum < _minimum)
            {
                _maximum = _minimum;
            }

            Value = _value;
            StateHasChanged(); // the thumb sits at a place in the range, which a new range moves even when the value stays
        }
    }

    public long Maximum
    {
        get => _maximum;
        set
        {
            _maximum = value;
            if (_minimum > _maximum)
            {
                _minimum = _maximum;
            }

            Value = _value;
            StateHasChanged(); // the thumb sits at a place in the range, which a new range moves even when the value stays
        }
    }

    public long Value
    {
        get => _value;
        set
        {
            long clamped = Math.Clamp(value, _minimum, _maximum);
            if (_value != clamped)
            {
                _value = clamped;
                ValueChanged?.Invoke(this, EventArgs.Empty);
                OnChanged?.Invoke(this, EventArgs.Empty);
                StateHasChanged();
            }
        }
    }

    /// <summary>Column of the thumb on a track of <paramref name="width"/> cells.</summary>
    public static int ThumbColumn(long value, long min, long max, int width)
    {
        if (width <= 1 || max <= min)
        {
            return 0;
        }

        double ratio = Math.Clamp(((double)value - min) / ((double)max - min), 0.0, 1.0);
        return (int)Math.Round(ratio * (width - 1));
    }

    /// <summary>The value a thumb at <paramref name="column"/> of a track <paramref name="width"/> cells wide stands for.</summary>
    public static long ValueAt(int column, long min, long max, int width)
    {
        if (width <= 1 || max <= min)
        {
            return min;
        }

        double ratio = Math.Clamp(column / (double)(width - 1), 0.0, 1.0);
        double offset = Math.Round(ratio * ((double)max - min));
        return offset >= (double)max - min ? max : min + (long)offset;
    }

    /// <summary>Adds without wrapping around: a step past <see cref="long.MaxValue"/> stays there instead of jumping to the minimum.</summary>
    private static long SaturatingAdd(long value, long delta)
    {
        long sum = unchecked(value + delta);
        if (delta > 0 && sum < value)
        {
            return long.MaxValue;
        }

        return delta < 0 && sum > value ? long.MinValue : sum;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (IsReadOnly || !IsEnabled)
        {
            yield break;
        }

        yield return ("Left/Right", UiText.Get("Hint.LowerRaiseValue", "Lower or raise the value"));
        yield return ("Up/Down", UiText.Get("Hint.LowerRaiseValue", "Lower or raise the value"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.RaiseLowerLargeStep", "Raise or lower the value by a large step"));
        yield return ("Home/End", UiText.Get("Hint.SetMinMax", "Set the minimum or maximum"));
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
            case ConsoleKey.RightArrow:
            case ConsoleKey.UpArrow:
                Value = SaturatingAdd(_value, Step);
                return true;
            case ConsoleKey.LeftArrow:
            case ConsoleKey.DownArrow:
                Value = SaturatingAdd(_value, -Step);
                return true;
            case ConsoleKey.PageUp:
                Value = SaturatingAdd(_value, LargeStep);
                return true;
            case ConsoleKey.PageDown:
                Value = SaturatingAdd(_value, -LargeStep);
                return true;
            case ConsoleKey.Home:
                Value = _minimum;
                return true;
            case ConsoleKey.End:
                Value = _maximum;
                return true;
        }

        return false;
    }

    /// <summary>True while the left button, pressed on the track, is held: the thumb follows the pointer.</summary>
    private bool _dragging;

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        bool isHandled = await base.HandleMouseEventAsync(mouseEvent);
        if (_dragging)
        {
            // The pointer may leave the track while dragging; the thumb keeps following it and only a release ends the drag.
            if (mouseEvent.IsRelease || IsReadOnly || !IsEnabled || (!mouseEvent.IsDrag && !mouseEvent.LeftClicked))
            {
                _dragging = false;
                return true;
            }

            if (mouseEvent.IsDrag)
            {
                int dragColumn = Math.Clamp((int)mouseEvent.Position.X - (int)AbsolutePosition.X, 0, TrackWidth - 1);
                Value = ValueAt(dragColumn, _minimum, _maximum, TrackWidth);
            }

            return true;
        }

        if (IsReadOnly || !IsEnabled || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return isHandled;
        }

        if (mouseEvent.WheelDelta != 0)
        {
            Value = SaturatingAdd(_value, mouseEvent.WheelDelta > 0 ? Step : -Step);
            return true;
        }

        if (mouseEvent.LeftClicked)
        {
            if (!IsFocused)
            {
                SetFocus();
            }

            // The value read-out right of the track is not part of it: a click there must not jump to the maximum.
            int column = (int)mouseEvent.Position.X - (int)AbsolutePosition.X;
            if (column < TrackWidth)
            {
                _dragging = !mouseEvent.IsRelease && !mouseEvent.IsDrag;
                Value = ValueAt(column, _minimum, _maximum, TrackWidth);
            }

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
        GetColor(colorScheme, GetVisualState(), out Color foreground, out Color background);

        int width = (int)ViewSize.Width;
        int trackWidth = TrackWidth;
        int thumb = ThumbColumn(_value, _minimum, _maximum, trackWidth);
        char[] track = new char[trackWidth];
        for (int i = 0; i < trackWidth; i++)
        {
            if (i < thumb) track[i] = '━';
            else track[i] = i == thumb ? '●' : '─';
        }

        string line = new string(track);
        if (ShowValue)
        {
            line = (line + " " + _value.ToString().PadLeft(ValueColumns - 1)).PadRight(width);
        }

        buffer.Write(ZOrder, AbsolutePosition, ViewSize, new ConxelString(line, foreground, background));
    }

    public override void GetColor(ColorScheme colorScheme, VisualState visualState, out Color foreground, out Color background)
    {
        if (IsReadOnly)
        {
            visualState = VisualState.Disabled;
        }

        switch (visualState)
        {
            case VisualState.Disabled:
                foreground = colorScheme.DisabledForeground;
                background = colorScheme.DisabledBackground;
                break;
            case VisualState.Focused:
                foreground = colorScheme.SelectedFocusedForeground;
                background = colorScheme.Background;
                break;
            default:
                foreground = colorScheme.Foreground;
                background = colorScheme.Background;
                break;
        }
    }
}

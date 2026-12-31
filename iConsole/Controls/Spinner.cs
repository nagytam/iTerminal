using iConsole.Buffers;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>The frames a <see cref="Spinner"/> cycles through. Every frame takes one column.</summary>
public enum SpinnerStyle
{
    Dots,
    /// <summary>Plain ASCII, for a terminal or font without the other glyphs.</summary>
    Line,
    Circle,
    Arc,
    Quadrant,
    Arrow,
    Pulse,
}

public class Spinner : Control
{
    private static readonly string[][] FrameSets =
    [
        ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"],
        ["-", "\\", "|", "/"],
        ["◐", "◓", "◑", "◒"],
        ["◜", "◠", "◝", "◞", "◡", "◟"],
        ["▖", "▘", "▝", "▗"],
        ["←", "↖", "↑", "↗", "→", "↘", "↓", "↙"],
        ["·", "•", "●", "•"],
    ];

    private string[] _frames = FrameSets[0];
    private SpinnerStyle _style;
    private bool _isActive = true;

    private readonly IDateTimeProviderService _dateTimeProviderService;
    private int _frameIndex = 0;
    private DateTime _lastFrameChange;

    public string Label { get; set; } = string.Empty;
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive != value)
            {
                _isActive = value;
                StateHasChanged();
            }
        }
    }

    /// <summary>Which frames are shown; a change starts at the first one.</summary>
    public SpinnerStyle Style
    {
        get => _style;
        set
        {
            if (_style != value)
            {
                _frames = FrameSets[Enum.IsDefined(value) ? (int)value : 0];
                _style = value;
                _frameIndex = 0;
                StateHasChanged();
            }
        }
    }

    /// <summary>How long each frame is shown. OnIdle is driven by the render loop (up to ~1000/s), so
    /// frame advancement is gated by elapsed wall-clock time rather than idle-tick count — otherwise the
    /// spin rate would track render-loop frequency instead of a fixed, human-perceivable cadence.</summary>
    public TimeSpan FrameInterval { get; set; } = TimeSpan.FromMilliseconds(120);

    /// <summary>Overrides the theme's foreground/background for callers embedding the spinner in a differently-colored line. Null falls back to the current color scheme.</summary>
    public Color? Foreground { get; set; }
    public Color? Background { get; set; }

    public Spinner(IThemeService themeService, IDateTimeProviderService dateTimeProviderService)
        : base(themeService)
    {
        _dateTimeProviderService = dateTimeProviderService;
        _lastFrameChange = _dateTimeProviderService.Now;
    }

    public override void OnIdle()
    {
        if (IsActive)
        {
            var now = _dateTimeProviderService.Now;
            if (now - _lastFrameChange >= FrameInterval)
            {
                _frameIndex = (_frameIndex + 1) % _frames.Length;
                _lastFrameChange = now;
                StateHasChanged();
            }
        }
        base.OnIdle();
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        var frame = IsActive ? _frames[_frameIndex] : " ";
        var text = string.IsNullOrEmpty(Label) ? frame : frame + " " + Label;
        text = text.PadRight((int)ViewSize.Width);
        var s = new ConxelString(text, Foreground ?? colorScheme.Foreground, Background ?? colorScheme.Background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, s);
    }
}

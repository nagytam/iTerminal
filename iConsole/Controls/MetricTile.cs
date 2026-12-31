using iConsole.Buffers;
using iConsole.Controls.Charts;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>
/// One figure with its name, as on a dashboard: the <see cref="Title"/> on the first row, the <see cref="Value"/> and how it changed on
/// the second, and, when there are <see cref="Values"/> and a third row, their trend as a sparkline.
/// </summary>
public class MetricTile(IThemeService themeService) : Control(themeService)
{
    private string _title = string.Empty;
    private string _value = string.Empty;
    private double? _delta;
    private string _deltaFormat = "0.##";
    private bool _higherIsBetter = true;
    private IReadOnlyList<double> _values = [];

    /// <summary>What the figure is.</summary>
    public string Title
    {
        get => _title;
        set => Set(ref _title, value ?? string.Empty);
    }

    /// <summary>The figure, already formatted.</summary>
    public string Value
    {
        get => _value;
        set => Set(ref _value, value ?? string.Empty);
    }

    /// <summary>The change since before; null shows none. An arrow says which way it went, so the colour is not the only sign.</summary>
    public double? Delta
    {
        get => _delta;
        set => Set(ref _delta, value);
    }

    /// <summary>The .NET number format of the change's size.</summary>
    public string DeltaFormat
    {
        get => _deltaFormat;
        set => Set(ref _deltaFormat, value ?? string.Empty);
    }

    /// <summary>False where a rise is bad news (latency, errors): it is then the rise that is red.</summary>
    public bool HigherIsBetter
    {
        get => _higherIsBetter;
        set => Set(ref _higherIsBetter, value);
    }

    /// <summary>The trend, oldest first, drawn on the third row.</summary>
    public IReadOnlyList<double> Values
    {
        get => _values;
        set => Set(ref _values, value ?? []);
    }

    /// <summary>"▲ 1.5", "▼ 2" or "= 0"; empty without a change.</summary>
    public static string DeltaText(double? delta, string format) => delta switch
    {
        null or double.NaN => string.Empty,
        > 0 => "▲ " + delta.Value.ToString(format, System.Globalization.CultureInfo.CurrentCulture),
        < 0 => "▼ " + (-delta.Value).ToString(format, System.Globalization.CultureInfo.CurrentCulture),
        _ => "= " + 0d.ToString(format, System.Globalization.CultureInfo.CurrentCulture),
    };

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var scheme = ThemeService.CurrentColorScheme;
        for (var row = 0; row < height; row++)
        {
            var line = row switch
            {
                0 => new ConxelString(TextWidth.Fit(_title, width), scheme.Foreground, scheme.Background),
                1 => ValueLine(width, scheme),
                2 => new ConxelString(TextWidth.Fit(Sparkline.Render(_values, width), width), scheme.Foreground, scheme.Background),
                _ => new ConxelString(new string(' ', width), scheme.Foreground, scheme.Background),
            };
            buffer.Write(ZOrder, new Data.Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Data.Size(width, 1), line);
        }
    }

    private ConxelString ValueLine(int width, ColorScheme scheme)
    {
        var value = TextWidth.Fit(_value, Math.Min(width, TextWidth.Of(_value)));
        var line = new ConxelString(value, scheme.Foreground, scheme.Background, isBold: true);
        var delta = DeltaText(_delta, _deltaFormat);
        var room = width - TextWidth.Of(value) - 2;
        // A change that does not fit whole is left out: a cut number reads as another number.
        if (delta.Length > 0 && TextWidth.Of(delta) <= room)
        {
            var color = _delta == 0 ? scheme.Foreground : (_delta > 0) == _higherIsBetter ? Color.Green : Color.Red;
            line.Append("  ", scheme.Foreground, scheme.Background);
            line.Append(delta, color, scheme.Background);
        }
        line.Expand(width, scheme.Foreground, scheme.Background);
        return line;
    }

    private void Set<T>(ref T field, T value)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            StateHasChanged();
        }
    }
}

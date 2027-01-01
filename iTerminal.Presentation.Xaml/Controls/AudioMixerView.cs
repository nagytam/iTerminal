using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The body of the audio widget's popup: the mute switch, the volume slider and the output and input device lines, with a
/// highlight moved by Up and Down. Left and Right move the volume, Enter or Space mutes or picks the highlighted line, and a
/// click does the same on the line clicked; a click or drag on the slider sets the volume there. The popup around it handles
/// Esc and a click outside.
/// </summary>
public sealed class AudioMixerView : Control
{
    /// <summary>The columns of the body, without the popup's border.</summary>
    public const int Width = 40;

    // The label, then the slider, then the percentage, in that order across the line.
    private const int LabelWidth = 8;
    private const int PercentWidth = 5;
    private const int SliderWidth = Width - LabelWidth - PercentWidth;

    private readonly AudioMixerModel _model;

    public AudioMixerView(AudioMixerModel model, IThemeService themeService) : base(themeService)
    {
        _model = model;
        CanFocus = true;
        ViewSize = new Size(Width, model.Rows.Count);
    }

    /// <summary>The number of lines the body needs; the popup sizes itself to it.</summary>
    public int LineCount => _model.Rows.Count;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", UiText.Get("Hint.MoveOverItems", "Move over the items"));
        yield return ("Left/Right", UiText.Get("Audio.Hint.AdjustVolume", "Change the volume"));
        yield return ("Enter/Space", UiText.Get("Audio.Hint.MuteOrChoose", "Mute, or choose the device"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.Control || keyEvent.Alt)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.UpArrow:
                _model.Move(-1);
                break;
            case ConsoleKey.DownArrow:
                _model.Move(1);
                break;
            case ConsoleKey.LeftArrow:
                _model.Adjust(-AudioMixerModel.VolumeStep);
                break;
            case ConsoleKey.RightArrow:
                _model.Adjust(AudioMixerModel.VolumeStep);
                break;
            case ConsoleKey.Enter:
            case ConsoleKey.Spacebar:
                _model.Activate();
                break;
            default:
                return await base.HandleKeyEventAsync(keyEvent);
        }
        StateHasChanged();
        return true;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }

        if (mouseEvent.IsHover)
        {
            return true;
        }
        var line = (int)(mouseEvent.Position.Y - AbsolutePosition.Y);
        var column = (int)(mouseEvent.Position.X - AbsolutePosition.X);
        if (line < 0 || line >= _model.Rows.Count || !(mouseEvent.LeftClicked || mouseEvent.IsDrag) || mouseEvent.IsRelease)
        {
            return true;
        }

        if (_model.Rows[line].Kind == AudioMixerRowKind.Volume)
        {
            if (column >= LabelWidth && column < LabelWidth + SliderWidth)
            {
                _model.Select(line);
                _model.SetVolumeFraction((column - LabelWidth) / (double)(SliderWidth - 1));
            }
        }
        else if (mouseEvent.LeftClicked)
        {
            _model.Select(line);
            _model.Activate();
        }
        StateHasChanged();
        return true;
    }

    public override void Draw(IBuffer buffer)
    {
        if (ViewSize.IsEmpty)
        {
            return;
        }

        var colors = ThemeService.CurrentColorScheme;
        var inner = (int)ViewSize.Width;
        for (var index = 0; index < _model.Rows.Count && index < ViewSize.Height; index++)
        {
            var row = _model.Rows[index];
            var selected = index == _model.Selected;
            var foreground = selected ? colors.SelectedFocusedForeground : colors.Foreground;
            var background = selected ? colors.SelectedFocusedBackground : colors.Background;
            var text = Line(row, inner);
            var position = new Position(AbsolutePosition.X, AbsolutePosition.Y + index);
            buffer.Write(ZOrder, position, new Size(inner, 1), new ConxelString(text, foreground, background));
        }
    }

    private string Line(AudioMixerRow row, int inner)
    {
        var text = row.Kind switch
        {
            AudioMixerRowKind.Mute => $"[{(_model.IsChecked(row) ? 'x' : ' ')}] {row.Text}",
            AudioMixerRowKind.Volume => Slider(),
            AudioMixerRowKind.OutputHeader or AudioMixerRowKind.InputHeader => $"{row.Text} ".PadRight(inner, '─'),
            _ => $"{(_model.IsChecked(row) ? '●' : '○')} {row.Text}",
        };
        return text.Length > inner ? text[..inner] : text.PadRight(inner);
    }

    private string Slider()
    {
        var volume = _model.Volume;
        var filled = (int)Math.Round(volume / 100.0 * (SliderWidth - 1));
        var bar = new string('█', filled) + new string('░', SliderWidth - filled);
        var label = UiText.Get("Audio.Volume", "Volume").PadRight(LabelWidth);
        return label + bar + $"{volume,4}%";
    }
}

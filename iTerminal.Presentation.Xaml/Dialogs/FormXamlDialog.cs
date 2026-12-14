using iConsole.Buffers;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Xaml;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// A dialog that asks for a few values and acts on Enter: Enter is read before the focused control, so it accepts from a text box and a
/// check box alike, and Esc (the dialog's own) cancels. <see cref="Accept"/> returns false, and keeps the dialog open, while the values
/// are not usable; the reason is then on the dialog.
/// </summary>
public abstract class FormXamlDialog(string title, IThemeService themeService) : XamlDialog(title, themeService)
{
    /// <summary>Acts on the values and closes the dialog; false keeps it open.</summary>
    public abstract bool Accept();

    /// <summary>True for a form laid out as the original's: a blank line at the top, the fields indented, a button row at the bottom.</summary>
    protected virtual bool IsForm => false;

    /// <summary>The first row of a form's fields: under one blank line, unless a dialog needs that row.</summary>
    protected virtual int FormTop => 2;

    /// <summary>What every form shares: Tab and Shift+Tab move between the fields.</summary>
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Tab", iConsole.Localization.UiText.Get("Hint.NextField", "Move to the next field"));
        yield return ("Shift+Tab", iConsole.Localization.UiText.Get("Hint.PreviousField", "Previous field"));
    }

    /// <summary>The words set into the bottom border, as the small chooser dialogs have them; empty for none.</summary>
    protected virtual string BorderFooter => string.Empty;

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var width = (int)ViewSize.Width;
        if (BorderFooter.Length == 0 || width < 4)
        {
            return;
        }
        var colors = ThemeService.CurrentColorScheme;
        GetColor(colors, GetVisualState(), out var foreground, out _);
        var bottom = iConsole.Display.Border.BottomLeft + iConsole.Display.Border.Horizontal.Repeat(width - 2) + iConsole.Display.Border.BottomRight;
        var line = new iConsole.Display.ConxelString(iConsole.Helper.StringHelper.AlignCenter(bottom, BorderFooter.FitHints(width - 4)), foreground, colors.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(line.Count, 1), line);
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (!IsForm || Root is null)
        {
            return;
        }
        // The fields start and end two columns inside the frame, under one blank line.
        Root.Position = new Position(3, FormTop);
        Root.ViewSize = new Size(Math.Max(0, ViewSize.Width - 6), Math.Max(0, ViewSize.Height - 1 - FormTop));
        Root.OnInitializeLayout();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter
            && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift
            // A focused button takes its own Enter: Cancel must not act.
            && GetFocusedControl() is not iConsole.Controls.Buttons.Button)
        {
            if (Accept())
            {
                Close();
            }
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

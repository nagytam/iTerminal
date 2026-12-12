using iTerminal.Presentation.Widgets.Services.KeyboardLayout;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;

namespace iTerminal.Presentation.Widgets.Controls.MenuBar;

/// <summary>
/// The keyboard input language in the menu bar, as <c>[EN-US]</c>. A click switches the focused window to the next
/// installed layout; the label follows the layout whenever the screen repaints, so a switch made with the keyboard
/// shows at once too.
/// </summary>
public class KeyboardLayoutIndicator(IKeyboardLayoutService keyboardLayouts, IThemeService themeService) : iConsole.Controls.Control(themeService), IHoverPanelSource
{
    /// <summary>The columns the label takes: the brackets and a language name such as <c>EN-US</c>.</summary>
    internal const int Width = 8;

    private const string Unknown = "[----]";

    /// <summary>The label to draw, fitted to <paramref name="width"/>.</summary>
    internal string Describe(int width)
    {
        KeyboardLayout? active = keyboardLayouts.Active();
        string text = active is null ? Unknown : $"[{active.Name}]";
        return (text.Shrink(width) ?? string.Empty).ExpandRight(width);
    }

    /// <summary>
    /// The index of the layout after the active one, wrapping round to the first. Without a readable active layout, the first.
    /// </summary>
    internal static int NextIndex(IReadOnlyList<KeyboardLayout> installed, KeyboardLayout? active)
    {
        int current = active is null ? -1 : installed.ToList().FindIndex(layout => layout.Handle == active.Handle);
        return (current + 1) % installed.Count;
    }

    /// <summary>Switches to the layout after the active one. False when no layout is installed or the switch could not be asked.</summary>
    internal bool SelectNext()
    {
        IReadOnlyList<KeyboardLayout> installed = keyboardLayouts.Installed();
        if (installed.Count == 0)
        {
            return false;
        }

        return keyboardLayouts.Activate(installed[NextIndex(installed, keyboardLayouts.Active())]);
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var isHandled = await base.HandleMouseEventAsync(mouseEvent);

        // A left click selects the next layout; the other buttons, and a wheel turn, are left to the controls under the pointer.
        if (AbsoluteBoundRect.Contains(mouseEvent.Position)
            && mouseEvent.WheelDelta == 0
            && mouseEvent.LeftClicked)
        {
            SelectNext();
            isHandled = true;
        }

        return isHandled;
    }

    /// <summary>The input language in use, and the click that switches it.</summary>
    public Control CreateHoverPanel()
    {
        KeyboardLayout? active = keyboardLayouts.Active();
        string name = active?.Name ?? "----";
        return new HoverInfoPanel(
        [
            string.Format(UiText.Get("Hover.Keyboard.Layout", "Input language: {0}"), name),
            UiText.Get("Hover.Keyboard.Switch", "Click to switch to the next layout."),
        ], ThemeService);
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var label = new ConxelString(Describe((int)ViewSize.Width), colorScheme.Foreground, colorScheme.Background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, label);
    }
}

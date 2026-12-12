using iTerminal.Domain.Data;
using iTerminal.Application.Services;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Widgets.Services.KeyboardLayout;
using iConsole.Services;

namespace iTerminal.Presentation.Widgets.Controls.MenuBar;

/// <summary>The keyboard input language in the menu bar, shown by default; only on Windows, where it can be read and switched.</summary>
public sealed class KeyboardLayoutMenuBarIndicator : IMenuBarIndicator
{
    private readonly IKeyboardLayoutService _keyboardLayouts;
    private readonly ISettingsService _settingsService;

    public KeyboardLayoutMenuBarIndicator(IKeyboardLayoutService keyboardLayouts, ISettingsService settingsService, IThemeService themeService)
    {
        _keyboardLayouts = keyboardLayouts;
        _settingsService = settingsService;
        Parts = [new MenuBarIndicatorPart(new KeyboardLayoutIndicator(keyboardLayouts, themeService), KeyboardLayoutIndicator.Width)];
    }

    // Next to the clock, ahead of the quotes and weather: when the bar is short, it is the last of the feature indicators to give way.
    public int Order => 5;

    public bool IsEnabled =>
        _keyboardLayouts.IsSupported
        && MenuBarIndicatorSettings.IsEnabled(_settingsService, Settings.IsKeyboardLayoutIndicatorEnabled, true);

    public IReadOnlyList<MenuBarIndicatorPart> Parts { get; }
}

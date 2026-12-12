using iTerminal.Domain.Data;
using iTerminal.Application.Services;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Widgets.Services;
using iConsole.Services;

namespace iTerminal.Presentation.Widgets.Controls.MenuBar;

/// <summary>One instrument's quote in the menu bar (Bitcoin or Ethereum), shown while its own switch is on.</summary>
public sealed class QuoteMenuBarIndicator : IMenuBarIndicator
{
    private readonly ISettingsService _settingsService;
    private readonly string _settingKey;

    public QuoteMenuBarIndicator(
        string instrumentName,
        string settingKey,
        int order,
        int width,
        OnlineQuoteService onlineQuoteService,
        ISettingsService settingsService,
        IThemeService themeService)
    {
        InstrumentName = instrumentName;
        Order = order;
        _settingKey = settingKey;
        _settingsService = settingsService;
        Parts = [new MenuBarIndicatorPart(new QuoteIndicator(instrumentName, onlineQuoteService, themeService), width)];
    }

    /// <summary>The instrument this indicator shows, as the quote service names it.</summary>
    public string InstrumentName { get; }

    public int Order { get; }

    /// <summary>The instrument's own switch; the former switch of both quotes is the fallback while it is unwritten.</summary>
    public bool IsEnabled => MenuBarIndicatorSettings.IsEnabled(_settingsService, _settingKey, true, Settings.IsQuotesIndicatorEnabled);

    public IReadOnlyList<MenuBarIndicatorPart> Parts { get; }
}

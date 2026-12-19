using iConsole.Dialogs;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Application;

/// <summary>
/// Registers the XAML widgets as tools of the XAML main screen. Called from the XAML host and its suite after <c>AddWidgets</c>,
/// whose services (rates, forecasts, quotes) the widgets run on.
/// </summary>
public static class WidgetsXamlApplicationBuilderExtension
{
    public static IServiceCollection AddXamlWidgets(this IServiceCollection services)
    {
        WidgetIndicators.Add(services);
        services.AddSingleton<IXamlTool>(new Tool("Currency",
            UiText.Get("Menu.CurrencyConverter", "Currency Converter"),
            "Convert amounts at the ECB's daily rates.",
            provider => new CurrencyConverterDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.F5, true, false, true)));
        services.AddSingleton<IXamlTool>(new Tool("Weather",
            UiText.Get("Dialog.Weather", "Weather"),
            "Weather now, the next 24 hours and the next 7 days.",
            provider => new WeatherDialog(provider.GetRequiredService<IThemeService>(), provider)));
        services.AddSingleton<IXamlTool>(new Tool("YouTube",
            UiText.Get("Menu.YouTube", "YouTube"),
            "Search YouTube and play a video's sound.",
            provider => new YouTubeDialog(provider.GetRequiredService<IThemeService>(), provider)));
        services.AddSingleton<IXamlTool>(new Tool("Encyclopedia",
            UiText.Get("Menu.Encyclopedia", "Encyclopedia"),
            "Look a term up in Wikipedia, Wiktionary or Britannica.",
            provider => new EncyclopediaDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.W, true, false, true)));
        services.AddSingleton<IXamlTool>(new Tool("Translator",
            UiText.Get("Menu.Translator", "Translator"),
            "Translate a text, with a translation API or an AI model.",
            provider => new TranslatorDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.F4, true, false, true)));
        services.AddSingleton<IXamlTool>(new Tool("Timetables",
            UiText.Get("Dialog.Travel", "Timetables"),
            "The next departures from a stop near you.",
            provider => new TravelDialog(provider.GetRequiredService<IThemeService>(), provider)));
        services.AddSingleton<IXamlTool>(new Tool("Stocks",
            UiText.Get("Dialog.Stocks", "Stocks"),
            "A watchlist of stocks with live quotes.",
            provider => new StocksDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.F7, false, true, false)));
        services.AddSingleton<IXamlTool>(new Tool("MarketTerminal",
            UiText.Get("Dialog.MarketTerminal", "Market Terminal"),
            "Look up a security: its price, chart and ranges.",
            provider => new MarketTerminalDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.F7, true, true, false)));
        services.AddSingleton<IXamlTool>(new Tool("Map",
            UiText.Get("Dialog.Map", "Map"),
            "OpenStreetMap as text, online or offline.",
            provider => new MapDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.F10, false, true, false)));
        services.AddSingleton<IXamlTool>(new Tool("Radio",
            UiText.Get("Radio.Title", "Online radio"),
            "Internet radio stations: play, keep favourites, add your own.",
            provider => new RadioDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.Y, true, false, true)));
        return services;
    }

    private sealed class Tool(string id, string title, string description, Func<IServiceProvider, Dialog> create, iConsole.Data.Key? key = null) : IXamlTool
    {
        public string Id { get; } = id;

        public string Title { get; } = title;

        public iConsole.Data.Key? Key { get; } = key;

        public string Description { get; } = description;

        public Dialog Create(IServiceProvider services) => create(services);
    }
}

using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Application.Services;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Widgets.Services;
using iTerminal.Domain.Data;
using iConsole.Services;
using System.Reflection;
using iConsole.Commands;
using iConsole.Jobs;
using iTerminal.Presentation.Widgets.Jobs;
using iTerminal.Presentation.Widgets.Services.RuntimeDependencies;
using iTerminal.Presentation.Widgets.Commands;
using iTerminal.Presentation.Widgets.Controls.MenuBar;
using iTerminal.Presentation.Widgets.Dialogs.Stocks;
using iTerminal.Presentation.Widgets.Dialogs.Terminal;
using iTerminal.Presentation.Widgets.Dialogs.Travel;
using iTerminal.Presentation.Widgets.Dialogs.Weather;
using iTerminal.Presentation.Widgets.Services.Travel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace iTerminal.Presentation.Widgets.Application;

/// <summary>
/// Registers the online information widgets: their services, dialogs, jobs and runtime dependency, and the entries they
/// add to the Tools menu, the hot-key row and the menu bar. The composition root calls this after <c>AddiTerminal</c>;
/// iTerminal.Core cannot call it, since it does not reference this project.
/// </summary>
public static class WidgetsApplicationBuilderExtension
{
    public static IServiceCollection AddWidgets(this IServiceCollection services, IConfiguration? configuration = null)
    {
        string databaseDirectory = iTerminal.Presentation.Hosting.DataDirectory.Resolve(configuration);

        if (configuration is not null)
        {
            services.Configure<iTerminal.Presentation.Widgets.Services.Translation.TranslationOptions>(configuration.GetSection("Translation"));
        }

        services.AddOptions<iTerminal.Presentation.Widgets.Services.Translation.TranslationOptions>();

        services.AddSingleton<iTerminal.Presentation.Widgets.Model.Radio.RadioStationStore>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Radio.OnlineRadioDialog>();
        // Alt+F10: the ASCII-art OpenStreetMap. Tiles are saved (and .mbtiles files read) under <data directory>/maps,
        // so it works offline; a test replaces the tile service so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Map.MapStore>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Map.IMapSearchService, iTerminal.Presentation.Widgets.Services.Map.MapSearchService>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Map.IMapTileService>(provider => new iTerminal.Presentation.Widgets.Services.Map.MapTileService(
            provider.GetRequiredService<iTerminal.Application.Services.Web.IWebFetcher>(),
            provider.GetRequiredService<iTerminal.Presentation.Widgets.Services.Map.MapStore>(),
            Path.Combine(databaseDirectory, "maps")));
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Map.MapDialog>();
        // Alt+F7: the full-screen stock browser. Quotes come from Yahoo Finance; a test replaces the
        // provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Stocks.IStockQuoteProvider, iTerminal.Presentation.Widgets.Services.Stocks.YahooStockQuoteProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Stocks.IStockService, iTerminal.Presentation.Widgets.Services.Stocks.StockService>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Stocks.StockBrowserDialog>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Terminal.MarketTerminalDialog>();
        // Ctrl+Shift+F4: the translator. A LibreTranslate-compatible API (Translation:ApiUrl) and the connected AI
        // model are two providers behind one service; a test replaces the providers so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Translation.ILanguageDetector, iTerminal.Presentation.Widgets.Services.Translation.LanguageDetector>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Translation.ITranslationProvider>(provider =>
        {
            var translation = provider.GetRequiredService<IOptions<iTerminal.Presentation.Widgets.Services.Translation.TranslationOptions>>().Value;
            return new iTerminal.Presentation.Widgets.Services.Translation.LibreTranslateProvider(translation.ApiUrl, () =>
            {
                string? key = Environment.GetEnvironmentVariable(translation.ApiKeyEnvVar);
                if (!string.IsNullOrEmpty(key))
                {
                    return key;
                }

                try
                {
                    return provider.GetRequiredService<IPasswordManager>().GetSecret(iTerminal.Presentation.Widgets.Services.Translation.TranslationOptions.ApiKeyPasswordId);
                }
                catch (Exception exception) when (exception is InvalidOperationException or IOException)
                {
                    return null;
                }
            });
        });
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Translation.ITranslationProvider, iTerminal.Presentation.Widgets.Services.Translation.LlmTranslationProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Translation.ITranslationService, iTerminal.Presentation.Widgets.Services.Translation.TranslationService>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Translator.TranslatorDialog>();
        // Ctrl+Shift+F5: the currency converter. Rates are the European Central Bank's daily file; a test replaces
        // the provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Currency.ICurrencyRateProvider, iTerminal.Presentation.Widgets.Services.Currency.EcbCurrencyRateProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Currency.ICurrencyService, iTerminal.Presentation.Widgets.Services.Currency.CurrencyService>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.CurrencyConverter.CurrencyConverterDialog>();
        // Tools > Weather: the forecast and place names are Open-Meteo's (no key). Places, the home place and the last forecast
        // of each are kept in the settings; a test replaces the provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Weather.IForecastProvider, iTerminal.Presentation.Widgets.Services.Weather.OpenMeteoForecastProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Weather.IForecastService, iTerminal.Presentation.Widgets.Services.Weather.ForecastService>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Weather.WeatherDialog>();
        // Tools > Timetables: the next departures from the stops near home, a place or a stop name. The timetables are GTFS
        // feeds, imported into <data directory>/travel and read offline; a test replaces the downloader so no run reaches the network.
        services.AddSingleton<IGtfsDownloader, GtfsDownloader>();
        services.AddSingleton<ITravelService>(provider => new TravelService(
            provider.GetRequiredService<ISettingsService>(),
            provider.GetRequiredService<IGtfsDownloader>(),
            Path.Combine(databaseDirectory, "travel")));
        services.AddTransient<TravelDialog>();
        // Ctrl+Shift+W: the encyclopedia. Wikipedia and Wiktionary are read through the MediaWiki API; a test replaces the
        // provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Encyclopedia.IEncyclopediaProvider, iTerminal.Presentation.Widgets.Services.Encyclopedia.WikiEncyclopediaProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Encyclopedia.IEncyclopediaService, iTerminal.Presentation.Widgets.Services.Encyclopedia.EncyclopediaService>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.Encyclopedia.EncyclopediaDialog>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.YouTube.IYouTubeService, iTerminal.Presentation.Widgets.Services.YouTube.YtDlpYouTubeService>();
        services.AddTransient<iTerminal.Presentation.Widgets.Dialogs.YouTube.YouTubeDialog>();
        services.AddSingleton<IJob, OnlineQuoteJob>();
        services.AddSingleton<IJob, WeatherJob>();
        services.AddSingleton<OnlineQuoteService>();
        services.AddSingleton<IRuntimeDependency, YtDlpRuntimeDependency>();
        services.AddSingleton<WeatherService>();

        // The Tools menu entries and hot keys resolve their dialog when the menu bar is built, one instance each, as before.
        AddToolsMenuEntry<StockBrowserDialog>(services, "office", dialog => new StockBrowserDialogCommand(dialog));
        AddToolsMenuEntry<MarketTerminalDialog>(services, "office", dialog => new MarketTerminalDialogCommand(dialog));
        AddToolsMenuEntry<iTerminal.Presentation.Widgets.Dialogs.Map.MapDialog>(services, "office", dialog => new MapDialogCommand(dialog));
        AddToolsMenuEntry<iTerminal.Presentation.Widgets.Dialogs.Translator.TranslatorDialog>(services, "office", dialog => new TranslatorDialogCommand(dialog));
        AddToolsMenuEntry<iTerminal.Presentation.Widgets.Dialogs.CurrencyConverter.CurrencyConverterDialog>(services, "office", dialog => new CurrencyConverterDialogCommand(dialog));
        AddToolsMenuEntry<WeatherDialog>(services, "office", dialog => new WeatherDialogCommand(dialog));
        AddToolsMenuEntry<iTerminal.Presentation.Widgets.Dialogs.Encyclopedia.EncyclopediaDialog>(services, "office", dialog => new EncyclopediaDialogCommand(dialog));
        AddToolsMenuEntry<TravelDialog>(services, "office", dialog => new TravelDialogCommand(dialog));
        AddToolsMenuEntry<iTerminal.Presentation.Widgets.Dialogs.YouTube.YouTubeDialog>(services, "media", dialog => new YouTubeDialogCommand(dialog));
        AddToolsMenuEntry<iTerminal.Presentation.Widgets.Dialogs.Radio.OnlineRadioDialog>(services, "media", dialog => new OnlineRadioDialogCommand(dialog));

        services.AddSingleton<IStatusBarHotKey>(provider => new WidgetHotKey(
            "Alt-F7-Stocks", 15, new StockBrowserDialogCommand(provider.GetRequiredService<StockBrowserDialog>())));
        services.AddSingleton<IStatusBarHotKey>(provider => new WidgetHotKey(
            "Shift-Ctrl-F4-Translate", 18, new TranslatorDialogCommand(provider.GetRequiredService<iTerminal.Presentation.Widgets.Dialogs.Translator.TranslatorDialog>())));
        services.AddSingleton<IStatusBarHotKey>(provider => new WidgetHotKey(
            "Shift-Ctrl-F5-Currency", 22, new CurrencyConverterDialogCommand(provider.GetRequiredService<iTerminal.Presentation.Widgets.Dialogs.CurrencyConverter.CurrencyConverterDialog>())));

        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.CurrencyConverter.CurrencyConverterDialog>("currency", "currencyconverter", "currency converter"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.Encyclopedia.EncyclopediaDialog>("encyclopedia", "wikipedia", "wiki", "britannica", "dictionary"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.Radio.OnlineRadioDialog>("radio", "online_radio", "internet_radio", "radio_stations"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.Translator.TranslatorDialog>("translator", "translate", "translation"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<WeatherDialog>("weather", "forecast"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<TravelDialog>("travel", "timetable", "timetables", "transit", "departures"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.Stocks.StockBrowserDialog>("stocks", "stock"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.Map.MapDialog>("map", "maps"));
        services.AddSingleton<IOpenableDialogContribution>(new OpenableWidgetDialog<iTerminal.Presentation.Widgets.Dialogs.YouTube.YouTubeDialog>("youtube", "videos"));

        // Ethereum is placed first, so it sits right of Bitcoin, as the two did when they shared one indicator.
        services.AddSingleton<IMenuBarIndicator>(provider => new QuoteMenuBarIndicator(
            "Ethereum", Settings.IsEthereumIndicatorEnabled, 10, 17,
            provider.GetRequiredService<OnlineQuoteService>(), provider.GetRequiredService<ISettingsService>(), provider.GetRequiredService<IThemeService>()));
        services.AddSingleton<IMenuBarIndicator>(provider => new QuoteMenuBarIndicator(
            "Bitcoin", Settings.IsBitcoinIndicatorEnabled, 11, 18,
            provider.GetRequiredService<OnlineQuoteService>(), provider.GetRequiredService<ISettingsService>(), provider.GetRequiredService<IThemeService>()));
        services.AddSingleton<IMenuBarIndicator, WeatherMenuBarIndicator>();
        // The keyboard input language, shown by default (Windows only): a click switches to the next installed layout.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.KeyboardLayout.IKeyboardLayoutService, iTerminal.Presentation.Widgets.Services.KeyboardLayout.KeyboardLayoutService>();
        services.AddSingleton<IMenuBarIndicator, KeyboardLayoutMenuBarIndicator>();

        // The key map may bind this project's commands by name, so its assembly is scanned with Core's.
        services.AddSingleton<ICommandAssemblyContribution>(new WidgetsCommandAssembly(typeof(WidgetsApplicationBuilderExtension).Assembly));

        return services;
    }

    private static void AddToolsMenuEntry<TDialog>(IServiceCollection services, string group, Func<TDialog, ICommand> command)
        where TDialog : notnull =>
        services.AddSingleton<IToolsMenuContribution>(provider => new WidgetToolsMenuEntry(group, command(provider.GetRequiredService<TDialog>())));
}

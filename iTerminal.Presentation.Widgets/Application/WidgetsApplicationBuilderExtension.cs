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
using iTerminal.Presentation.Widgets.Services.Travel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace iTerminal.Presentation.Widgets.Application;

/// <summary>
/// Registers the online information widgets: their services, dialogs, jobs and runtime dependency, and the entries they
/// add to the Tools menu, the hot-key row and the menu bar. The composition root calls this after <c>AddiTerminal</c>;
/// iTerminal.Presentation cannot call it, since it does not reference this project.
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
        // Alt+F10: the ASCII-art OpenStreetMap. Tiles are saved (and .mbtiles files read) under <data directory>/maps,
        // so it works offline; a test replaces the tile service so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Map.MapStore>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Map.IMapSearchService, iTerminal.Presentation.Widgets.Services.Map.MapSearchService>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Map.IMapTileService>(provider => new iTerminal.Presentation.Widgets.Services.Map.MapTileService(
            provider.GetRequiredService<iTerminal.Application.Services.Web.IWebFetcher>(),
            provider.GetRequiredService<iTerminal.Presentation.Widgets.Services.Map.MapStore>(),
            Path.Combine(databaseDirectory, "maps")));
        // Alt+F7: the full-screen stock browser. Quotes come from Yahoo Finance; a test replaces the
        // provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Stocks.IStockQuoteProvider, iTerminal.Presentation.Widgets.Services.Stocks.YahooStockQuoteProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Stocks.IStockService, iTerminal.Presentation.Widgets.Services.Stocks.StockService>();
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
        // Ctrl+Shift+F5: the currency converter. Rates are the European Central Bank's daily file; a test replaces
        // the provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Currency.ICurrencyRateProvider, iTerminal.Presentation.Widgets.Services.Currency.EcbCurrencyRateProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Currency.ICurrencyService, iTerminal.Presentation.Widgets.Services.Currency.CurrencyService>();
        // Tools > Weather: the forecast and place names are Open-Meteo's (no key). Places, the home place and the last forecast
        // of each are kept in the settings; a test replaces the provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Weather.IForecastProvider, iTerminal.Presentation.Widgets.Services.Weather.OpenMeteoForecastProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Weather.IForecastService, iTerminal.Presentation.Widgets.Services.Weather.ForecastService>();
        // Tools > Timetables: the next departures from the stops near home, a place or a stop name. The timetables are GTFS
        // feeds, imported into <data directory>/travel and read offline; a test replaces the downloader so no run reaches the network.
        services.AddSingleton<IGtfsDownloader, GtfsDownloader>();
        services.AddSingleton<ITravelService>(provider => new TravelService(
            provider.GetRequiredService<ISettingsService>(),
            provider.GetRequiredService<IGtfsDownloader>(),
            Path.Combine(databaseDirectory, "travel")));
        // Ctrl+Shift+W: the encyclopedia. Wikipedia and Wiktionary are read through the MediaWiki API; a test replaces the
        // provider so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Encyclopedia.IEncyclopediaProvider, iTerminal.Presentation.Widgets.Services.Encyclopedia.WikiEncyclopediaProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Encyclopedia.IEncyclopediaService, iTerminal.Presentation.Widgets.Services.Encyclopedia.EncyclopediaService>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.YouTube.IYouTubeService, iTerminal.Presentation.Widgets.Services.YouTube.YtDlpYouTubeService>();
        // Tools > Sun and Moon, Air Quality and UV: offline arithmetic, and Open-Meteo for the air and the UV index.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.AirQuality.IAirQualityProvider, iTerminal.Presentation.Widgets.Services.AirQuality.OpenMeteoAirQualityProvider>();
        // Tools > Earthquakes (and its alarm) and Tools > Swiss Alerts (and its alarm): the USGS feed and the MeteoAlarm feed for Switzerland.
        // A test replaces both providers so no run reaches the network.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Quakes.IEarthquakeProvider, iTerminal.Presentation.Widgets.Services.Quakes.UsgsEarthquakeProvider>();
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.Alerts.ISwissWarningProvider, iTerminal.Presentation.Widgets.Services.Alerts.MeteoAlarmSwissProvider>();
        services.AddSingleton<IJob, EarthquakeAlarmJob>();
        services.AddSingleton<IJob, SwissWarningAlarmJob>();
        services.AddSingleton<IJob, OnlineQuoteJob>();
        services.AddSingleton<IJob, WeatherJob>();
        services.AddSingleton<OnlineQuoteService>();
        services.AddSingleton<IRuntimeDependency, YtDlpRuntimeDependency>();
        services.AddSingleton<WeatherService>();

        // The keyboard input language, used by the menu bar's keyboard indicator (Windows only): a click switches to the next layout.
        services.AddSingleton<iTerminal.Presentation.Widgets.Services.KeyboardLayout.IKeyboardLayoutService, iTerminal.Presentation.Widgets.Services.KeyboardLayout.KeyboardLayoutService>();

        // The key map may bind this project's commands by name, so its assembly is scanned with Core's.
        services.AddSingleton<ICommandAssemblyContribution>(new WidgetsCommandAssembly(typeof(WidgetsApplicationBuilderExtension).Assembly));

        return services;
    }
}

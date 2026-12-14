using System.Globalization;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Extensions;
using iTerminal.Application.Services;
using iTerminal.Domain.Data;
using iTerminal.Presentation.Widgets.Services;
using iTerminal.Presentation.Widgets.Services.KeyboardLayout;
using iTerminal.Presentation.Widgets.Services.Weather;
using iTerminal.Presentation.Xaml.Controls;
using Microsoft.Extensions.DependencyInjection;
using Border = iConsole.Display.Border;
using Color = iConsole.Display.Color;

namespace iTerminal.Presentation.Widgets.Xaml.Application;

/// <summary>The widgets' menu bar indicators: the keyboard layout, the Ethereum and Bitcoin quotes and the weather.</summary>
internal static class WidgetIndicators
{
    private const string Cached = "[cached]";

    public static void Add(IServiceCollection services)
    {
        services.AddSingleton(Keyboard);
        services.AddSingleton(provider => Quote(provider, "Ethereum", "ETH/", Settings.IsEthereumIndicatorEnabled, 10, 17));
        services.AddSingleton(provider => Quote(provider, "Bitcoin", "BTC/", Settings.IsBitcoinIndicatorEnabled, 11, 18));
        services.AddSingleton(Weather);
    }

    private static XamlIndicator Keyboard(IServiceProvider provider)
    {
        var layouts = provider.GetRequiredService<IKeyboardLayoutService>();
        var settings = provider.GetRequiredService<ISettingsService>();
        return new XamlIndicator(provider.GetRequiredService<IThemeService>())
        {
            Width = 8,
            Order = 5,
            IsWanted = () => layouts.IsSupported && MenuBarIndicatorSettings.IsEnabled(settings, Settings.IsKeyboardLayoutIndicatorEnabled, true),
            Describe = _ => (layouts.Active() is { } active ? $"[{active.Name}]" : "[----]", null),
            Hover = () =>
            [
                string.Format(UiText.Get("Hover.Keyboard.Layout", "Input language: {0}"), layouts.Active()?.Name ?? "----"),
                UiText.Get("Hover.Keyboard.Switch", "Click to switch to the next layout."),
            ],
            Click = _ =>
            {
                var installed = layouts.Installed();
                if (installed.Count > 0)
                {
                    var active = layouts.Active();
                    var index = active is null ? -1 : installed.ToList().FindIndex(layout => layout.Handle == active.Handle);
                    layouts.Activate(installed[(index + 1) % installed.Count]);
                }
            },
        };
    }

    private static XamlIndicator Quote(IServiceProvider provider, string name, string symbol, string key, int order, int width)
    {
        var quotes = provider.GetRequiredService<OnlineQuoteService>();
        var settings = provider.GetRequiredService<ISettingsService>();
        Instrument? Find() => quotes.Instruments.TryGetValue(name, out var instrument) ? instrument
            : quotes.Instruments.Values.FirstOrDefault(item => item.Currency.StartsWith(symbol, StringComparison.OrdinalIgnoreCase))
                ?? quotes.Instruments.Values.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        return new XamlIndicator(provider.GetRequiredService<IThemeService>())
        {
            Width = width,
            Order = order,
            IsWanted = () => MenuBarIndicatorSettings.IsEnabled(settings, key, true, Settings.IsQuotesIndicatorEnabled),
            Describe = self =>
            {
                var instrument = Find();
                var last = instrument?.InstrumentValues.FirstOrDefault();
                if (instrument is null || last is null)
                {
                    // Once an attempt has failed and none is running, say so rather than turn.
                    var status = quotes.LastRefreshFailed && !quotes.IsRefreshing ? "unavailable" : self.Spinner;
                    return ($"{instrument?.Name ?? name} {status}", null);
                }
                Color? band = null;
                var arrow = string.Empty;
                if (instrument.InstrumentValues.FirstOrDefault(value => value.Value != last.Value) is { } previous)
                {
                    var up = last.Value > previous.Value;
                    band = up ? Color.Green : Color.Red;
                    arrow = (up ? Border.ArrowUp : Border.ArrowDown).ToString();
                }
                var price = last.Value.ToString("N2") + arrow;
                // The longest that fits, keeping the price; a cached value keeps at least its "*".
                string[] candidates = quotes.IsFromCache
                    ? [$"{Cached}{(quotes.IsRefreshing ? self.Spinner : string.Empty)} {instrument.Currency} {price}", $"{Cached} {price}", $"*{instrument.Currency} {price}", $"*{price}"]
                    : [$"{instrument.Currency} {price}", price];
                var text = candidates.FirstOrDefault(candidate => candidate.Length <= width) ?? candidates[^1];
                return (text.Length > width ? text[^width..] : text, band);
            },
            Hover = () =>
            {
                var instrument = Find();
                if (instrument?.InstrumentValues.FirstOrDefault() is not { } last)
                {
                    return [name, UiText.Get("Hover.Unavailable", "Not available yet.")];
                }
                List<string> lines =
                [
                    $"{instrument.Name} ({instrument.Currency})",
                    string.Format(UiText.Get("Hover.Quote.Last", "Last: {0}"), last.Value.ToString("N2", CultureInfo.CurrentCulture)),
                ];
                if (instrument.InstrumentValues.FirstOrDefault(value => value.Value != last.Value) is { Value: not 0 } previous)
                {
                    var change = last.Value - previous.Value;
                    lines.Add(string.Format(UiText.Get("Hover.Quote.Change", "Change: {0}"),
                        string.Format(CultureInfo.CurrentCulture, "{0:+0.00;-0.00} ({1:+0.00;-0.00}%)", change, change / previous.Value * 100)));
                }
                lines.Add(string.Format(UiText.Get("Hover.Updated", "Updated: {0}"), last.ValueDateTime.ToString("g", CultureInfo.CurrentCulture)));
                if (quotes.IsFromCache)
                {
                    lines.Add(UiText.Get("Hover.FromCache", "From the cache."));
                }
                return lines;
            },
        };
    }

    private static XamlIndicator Weather(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<WeatherService>();
        var settings = provider.GetRequiredService<ISettingsService>();
        return new XamlIndicator(provider.GetRequiredService<IThemeService>())
        {
            Width = 20,
            Order = 20,
            IsWanted = () => settings.GetAsBool(Settings.IsWeatherIndicatorEnabled, true) ?? true,
            Describe = self =>
            {
                if (service.CurrentWeather is not { } weather)
                {
                    return (service.LastRefreshFailed && !service.IsRefreshing
                        ? UiText.Get("Weather.Unavailable", "Weather unavailable")
                        : string.Format(UiText.Get("Weather.Loading", "Weather {0}"), self.Spinner), null);
                }
                var reading = $"{weather.LocationName} {weather.TemperatureC:0.#}°C{(service.IsRefreshing ? " " + self.Spinner : string.Empty)}";
                string[] candidates = service.IsFromCache ? [$"{Cached} {reading}", $"* {reading}"] : [reading];
                return (candidates.FirstOrDefault(candidate => candidate.Length <= 20) ?? candidates[^1], null);
            },
            Hover = () => service.CurrentWeather is not { } weather
                ? [UiText.Get("Hover.Unavailable", "Not available yet.")]
                :
                [
                    string.Format(UiText.Get("Hover.Place", "Place: {0}"), weather.LocationName),
                    string.Format(UiText.Get("Hover.Temperature", "Temperature: {0} °C"), weather.TemperatureC.ToString("0.#", CultureInfo.CurrentCulture)),
                    string.Format(UiText.Get("Hover.Condition", "Conditions: {0}"), WmoWeather.Describe(weather.WeatherCode)),
                    string.Format(UiText.Get("Hover.Updated", "Updated: {0}"), weather.SourceDateTime.ToString("g", CultureInfo.CurrentCulture)),
                ],
        };
    }
}

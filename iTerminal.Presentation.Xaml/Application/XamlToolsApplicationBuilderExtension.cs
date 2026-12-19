using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>Registers the application's own XAML tools (the calculator, ...) in the Tools dialog. Called from the XAML host and its suite.</summary>
public static class XamlToolsApplicationBuilderExtension
{
    public static IServiceCollection AddXamlTools(this IServiceCollection services)
    {
        services.AddSingleton<IXamlTool>(new XamlTool("Calculator",
            UiText.Get("Dialog.Calculator", "Calculator"),
            "Basic, scientific and programming calculator.",
            provider => new CalculatorDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.A, false, false, true)));
        services.AddSingleton<IXamlTool>(new XamlTool("UnitConverter",
            UiText.Get("Dialog.UnitConverter", "Unit Converter"),
            "Length, mass, temperature, speed, storage and more.",
            provider => new UnitConverterDialog(provider.GetRequiredService<IThemeService>(), provider),
            new iConsole.Data.Key(ConsoleKey.F5, true, true, false)));
        services.AddSingleton<IXamlTool>(new XamlTool("Stopwatch",
            "Stopwatch",
            "Start, stop and take laps.",
            provider => new StopwatchDialog(provider.GetRequiredService<IThemeService>(), provider,
                provider.GetRequiredService<iTerminal.Domain.Model.Watch.WatchStopwatch>(), provider.GetRequiredService<IDateTimeProviderService>())));
        services.AddSingleton<IXamlTool>(new XamlTool("Timers",
            "Timers",
            "Countdowns: 5 Tea, 05:00 Eggs.",
            provider => new TimersDialog(provider.GetRequiredService<IThemeService>(), provider,
                provider.GetRequiredService<iTerminal.Application.Services.Watch.WatchTimers>(), provider.GetRequiredService<IDateTimeProviderService>())));
        services.AddSingleton<IXamlTool>(new XamlTool("Alarms",
            "Alarms",
            "Daily alarms: 07:30 Wake up.",
            provider => new AlarmsDialog(provider.GetRequiredService<IThemeService>(), provider,
                provider.GetRequiredService<iTerminal.Application.Services.Watch.WatchStore>(), provider.GetRequiredService<IDateTimeProviderService>())));
        services.AddSingleton<IXamlTool>(new XamlTool("WorldClock",
            "World clock",
            "The time here and in other zones.",
            provider => new WorldClockDialog(provider.GetRequiredService<IThemeService>(), provider,
                provider.GetRequiredService<iTerminal.Application.Services.Watch.WatchStore>(), provider.GetRequiredService<IDateTimeProviderService>())));
        return services;
    }
}

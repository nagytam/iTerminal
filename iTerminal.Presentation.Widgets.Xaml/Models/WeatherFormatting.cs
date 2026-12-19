using System.Globalization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Charts;
using iConsole.Data;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Services.Weather;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class WeatherFormatting
{
    public sealed record DailyColumn(string Heading, int Width, Func<DailyPoint, string> Value);

    public const int DayWidth = 6;

    public const int NumberWidth = 6;

    public const int RainWidth = 7;

    public const int ChanceWidth = 7;

    public static readonly char[] RainLevels = ['▁', '▂', '▃', '▄', '▅', '▆', '▇', '█'];

    public static string KeyHints => UiText.Get("Hints.Weather", "a:find  d/Del:remove  h:home  v:hourly/daily  F5:refresh  Esc:close");

    /// <summary>"Name, Region, Country" for a place, leaving out an empty region.</summary>
    public static string PlaceTitle(SavedPlace place) => PlaceTitle(place.Name, place.Region, place.Country);

    public static string PlaceTitle(string name, string region, string country) =>
        string.Join(", ", new[] { name, region, country }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>The current conditions as one line: temperature, glyph and description.</summary>
    public static string CurrentLine(Forecast forecast)
    {
        var current = forecast.Current;
        return string.Format(CultureInfo.InvariantCulture, "{0:0.#}°C  {1}  {2}", current.TemperatureC, WmoWeather.Glyph(current.WeatherCode, current.IsDay), WmoWeather.Describe(current.WeatherCode));
    }

    /// <summary>
    /// The next hours as a temperature line (braille, with the range) above a rain row (one bar per hour) and an hour
    /// row. Hours are sampled when there are more than the width holds.
    /// </summary>
    public static IReadOnlyList<string> HourlyLines(IReadOnlyList<HourlyPoint> hours, int width, int height)
    {
        const int LabelWidth = 6;
        var columns = Math.Min(hours.Count, width - LabelWidth);
        if (columns <= 0 || height < 3)
        {
            return [];
        }

        var sampled = Buckets(hours, columns);
        var temperatures = sampled.Select(hour => hour.TemperatureC).ToArray();
        var minimum = temperatures.Min();
        var maximum = temperatures.Max();
        var chartHeight = Math.Max(1, height - 2);
        var lines = new List<string>();
        foreach (var row in LineChart.Render(temperatures, columns, chartHeight, minimum, maximum))
        {
            lines.Add(new string(' ', LabelWidth) + row);
        }

        var peak = Math.Max(1.0, sampled.Max(hour => hour.PrecipitationMm));
        var rain = string.Concat(sampled.Select(hour => RainLevels[Math.Clamp((int)Math.Round(hour.PrecipitationMm / peak * (RainLevels.Length - 1)), 0, RainLevels.Length - 1)]));
        lines.Add(Fit(UiText.Get("Weather.Rain.Label", "Rain").PadRight(LabelWidth), LabelWidth) + rain);

        var labels = new char[columns];
        Array.Fill(labels, ' ');
        for (var column = 0; column < columns; column++)
        {
            if (sampled[column].Time.Hour % 3 == 0 && column + 2 <= columns)
            {
                var text = sampled[column].Time.ToString("HH", CultureInfo.InvariantCulture);
                text.CopyTo(0, labels, column, 2);
            }
        }

        lines.Add(new string(' ', LabelWidth) + new string(labels));
        return lines;
    }

    /// <summary>The narrowest the weather text of a day is drawn at; below it the text goes and the numbers stay.</summary>
    public const int MinDescriptionWidth = 8;

    /// <summary>
    /// The next days as a table: day, weather, lowest and highest, rain and the chance of it. What fits decides the columns: the chance
    /// goes first when the pane is narrow, then the rain, and the weather text goes before any number. The day and the extremes stay.
    /// </summary>
    public static IReadOnlyList<string> DailyLines(IReadOnlyList<DailyPoint> days, int width, int height)
    {
        if (days.Count == 0 || height < 2 || width <= 0)
        {
            return [];
        }

        var columns = new List<DailyColumn>
        {
            new(UiText.Get("Weather.Col.Min", "Min"), NumberWidth, day => string.Format(CultureInfo.InvariantCulture, "{0:0}°", day.MinC)),
            new(UiText.Get("Weather.Col.Max", "Max"), NumberWidth, day => string.Format(CultureInfo.InvariantCulture, "{0:0}°", day.MaxC)),
            new(UiText.Get("Weather.Col.Rain", "Rain"), RainWidth, day => day.PrecipitationMm.ToString("0.0", CultureInfo.InvariantCulture)),
            new(UiText.Get("Weather.Col.Chance", "Chance"), ChanceWidth, day => $"{day.PrecipitationChanceMax}%"),
        };
        while (columns.Count > 2 && DayWidth + columns.Sum(column => column.Width) + MinDescriptionWidth > width)
        {
            columns.RemoveAt(columns.Count - 1);
        }

        var numbersWidth = columns.Sum(column => column.Width);
        var showDescription = DayWidth + numbersWidth + MinDescriptionWidth <= width;
        var descriptionWidth = showDescription ? width - DayWidth - numbersWidth : 0;
        var heading = string.Empty.PadRight(DayWidth)
            + (showDescription ? Column(UiText.Get("Weather.Col.Weather", "Weather"), descriptionWidth, right: false) : string.Empty)
            + string.Concat(columns.Select(column => Column(column.Heading, column.Width, right: true)));
        var lines = new List<string> { Fit(heading, width) };
        foreach (var day in days.Take(height - 1))
        {
            var name = day.Date.ToDateTime(TimeOnly.MinValue).ToString("ddd", CultureInfo.CurrentUICulture);
            var description = $"{WmoWeather.Glyph(day.WeatherCode)} {WmoWeather.Describe(day.WeatherCode)}";
            lines.Add(Fit(
                Column(name, DayWidth, right: false)
                + (showDescription ? Column(description, descriptionWidth, right: false) : string.Empty)
                + string.Concat(columns.Select(column => Column(column.Value(day), column.Width, right: true))),
                width));
        }

        return lines;
    }

    /// <summary>
    /// One column per bucket of hours when there are more hours than columns: the mean temperature, and the most rain and the highest
    /// chance in the bucket, so a shower in an hour that is not drawn still shows. The bucket is labelled with its first hour.
    /// </summary>
    public static IReadOnlyList<HourlyPoint> Buckets(IReadOnlyList<HourlyPoint> hours, int columns)
    {
        if (hours.Count <= columns)
        {
            return hours;
        }

        return Enumerable.Range(0, columns).Select(column =>
        {
            var from = column * hours.Count / columns;
            var to = (column + 1) * hours.Count / columns;
            var bucket = hours.Skip(from).Take(to - from).ToList();
            return new HourlyPoint(
                bucket[0].Time,
                bucket.Average(hour => hour.TemperatureC),
                bucket.Max(hour => hour.PrecipitationMm),
                bucket.Max(hour => hour.PrecipitationChance),
                bucket[0].WeatherCode);
        }).ToList();
    }

    /// <summary>A heading or value cut to its column and padded to it: right-aligned for numbers, left for text.</summary>
    public static string Column(string text, int width, bool right)
    {
        var cut = Fit(text, width);
        return right ? cut.PadLeft(width) : cut.PadRight(width);
    }

    public static string Fit(string text, int width) => text.Length <= width ? text : text[..Math.Max(0, width)];
}

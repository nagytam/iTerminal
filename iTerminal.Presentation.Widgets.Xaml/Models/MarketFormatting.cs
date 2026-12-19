using System.Globalization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Charts;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Services.Stocks;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class MarketFormatting
{
    public static string KeyHints => UiText.Get("Hints.MarketTerminal", "Enter:look up or show  ↑↓:monitor  F5:refresh  F6:watch  F8:period  Esc:close");

    public static string RangeLabel(StockHistoryRange range) => range switch
    {
        StockHistoryRange.OneMonth => "1M",
        StockHistoryRange.ThreeMonths => "3M",
        StockHistoryRange.OneYear => "1Y",
        StockHistoryRange.FiveYears => "5Y",
        _ => "1Y",
    };

    /// <summary>The chart's heading: the period, the first and last close, and how far the price moved over the period.</summary>
    public static string FormatChartHeading(StockHistoryRange range, IReadOnlyList<StockBar> bars, int width)
    {
        var first = bars[0].Close;
        var last = bars[^1].Close;
        var percent = first == 0 ? 0 : (last - first) / first * 100m;
        return Cut(string.Format(UiText.Get("Market.ChartHeading", "Chart {0}   {1} to {2}   {3} over the period"),
            RangeLabel(range), StockFormatting.FormatPrice(first), StockFormatting.FormatPrice(last), StockFormatting.FormatPercent(percent)), width);
    }

    public static string Cut(string text, int width) => text.Length <= width ? text : text[..Math.Max(0, width)];

    /// <summary>The ticker tape: every quoted stock as "SYMBOL price change %", in the order of the watchlist.</summary>
    public static string FormatTape(IEnumerable<StockQuote> quotes, int width, string waiting)
    {
        var items = quotes.Select(quote => $"{quote.Symbol} {StockFormatting.FormatPrice(quote.Price)} {StockFormatting.FormatPercent(quote.ChangePercent)}").ToList();
        var text = items.Count == 0 ? " " + waiting : " " + string.Join("   ", items);
        return Cut(text, width);
    }

    /// <summary>The security's name line: symbol, name, exchange and currency.</summary>
    public static string FormatSecurityTitle(StockQuote quote, int width) =>
        Cut($" {quote.Symbol}  {quote.Name}   {quote.Exchange}   {quote.Currency}", width);

    /// <summary>The security's price line: the last price, the change in value and in percent, the previous close and the volume.</summary>
    public static string FormatSecurityPrice(StockQuote quote, int width)
    {
        var parts = new List<string>
        {
            $"{StockFormatting.FormatPrice(quote.Price)} {quote.Currency}",
            $"{StockFormatting.FormatChange(quote.Change)} ({StockFormatting.FormatPercent(quote.ChangePercent)})",
            string.Format(UiText.Get("Stocks.PrevClose", "prev close {0} {1}"), StockFormatting.FormatPrice(quote.PreviousClose), quote.Currency),
        };
        if (quote.Volume is { } volume)
        {
            parts.Add(string.Format(UiText.Get("Stocks.Volume", "vol {0}"), volume.ToString("N0", CultureInfo.InvariantCulture)));
        }

        return Cut(" " + string.Join("   ", parts), width);
    }

    /// <summary>The security's range line: the day's range, where the price sits in the year's range, and the last trade.</summary>
    public static string FormatSecurityRange(StockQuote quote, int width)
    {
        var parts = new List<string>();
        if (quote is { DayLow: { } dayLow, DayHigh: { } dayHigh })
        {
            parts.Add(string.Format(UiText.Get("Stocks.Day", "day {0}–{1}"), StockFormatting.FormatPrice(dayLow), StockFormatting.FormatPrice(dayHigh)));
        }

        if (quote is { YearLow: { } yearLow, YearHigh: { } yearHigh })
        {
            var position = yearHigh > yearLow ? (double)((quote.Price - yearLow) / (yearHigh - yearLow)) : 0;
            parts.Add(string.Format(UiText.Get("Stocks.Year", "52w {0} ▕{1}▏ {2}"), StockFormatting.FormatPrice(yearLow), BarChart.BuildBar(position, 8), StockFormatting.FormatPrice(yearHigh)));
        }

        if (quote.MarketTime is { } last)
        {
            parts.Add(string.Format(UiText.Get("Stocks.LastTrade", "last trade {0}"), last.ToString("yyyy-MM-dd HH:mm")));
        }

        return Cut(" " + string.Join("   ", parts), width);
    }
}

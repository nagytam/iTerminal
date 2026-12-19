using iConsole.Localization;
using System.Globalization;
using iConsole.Buffers;
using iConsole.Controls.Charts;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Services.Stocks;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class StockFormatting
{
    public const int SymbolWidth = 10;

    public const int PriceWidth = 11;

    public const int ChangeWidth = 10;

    public const int PercentWidth = 9;

    public const int ExchangeWidth = 14;

    public const int MinNameWidth = 14;

    public sealed record StockRow(WatchedStock Stock, StockQuote? Quote);

    /// <summary>
    /// The parts joined by three spaces, as many as fit <paramref name="width"/>, from the first: a part is shown whole or not at all, so a line
    /// never ends in half a figure ("updated 19:0", "last tr"). The first part alone is cut, with an ellipsis, only when it is wider than the line.
    /// </summary>
    public static string FitParts(IReadOnlyList<string> parts, int width)
    {
        if (parts.Count == 0 || width <= 0)
        {
            return string.Empty;
        }

        var text = parts[0];
        if (text.Length > width)
        {
            return width <= 1 ? text[..width] : text[..(width - 1)] + "…";
        }

        for (var i = 1; i < parts.Count; i++)
        {
            var next = text + "   " + parts[i];
            if (next.Length > width)
            {
                break;
            }

            text = next;
        }

        return text;
    }

    public static string FormatPrice(decimal price) =>
        price.ToString(Math.Abs(price) >= 1000m ? "N2" : "0.00##", CultureInfo.InvariantCulture);

    public static string FormatChange(decimal value) =>
        (value > 0 ? "+" : string.Empty) + FormatPrice(value);

    public static string FormatPercent(decimal percent) =>
        (percent > 0 ? "+" : string.Empty) + percent.ToString("0.00", CultureInfo.InvariantCulture) + "%";

    /// <summary>
    /// The watchlist's columns for a line this wide. The company name takes what the others leave; the columns on the right
    /// go first when it would get fewer than <see cref="MinNameWidth"/> (the exchange, then the change in percent, then the change).
    /// The price stays.
    /// </summary>
    public static List<ColumnDefinition<StockRow>> WatchlistColumns(int width)
    {
        int[] extra = [ChangeWidth, PercentWidth, ExchangeWidth];
        var keep = extra.Length;
        // Three columns plus the kept ones, with one space between each pair.
        int Room(int kept) => width - SymbolWidth - PriceWidth - extra.Take(kept).Sum() - (2 + kept);
        while (keep > 0 && Room(keep) < MinNameWidth)
        {
            keep--;
        }

        var columns = new List<ColumnDefinition<StockRow>>
        {
            new(UiText.Get("Stocks.ColSymbol", "Symbol"), SymbolWidth, row => row.Stock.Symbol),
            new(UiText.Get("Stocks.ColName", "Name"), Math.Max(4, Room(keep)), row => row.Quote?.Name ?? row.Stock.Name),
            new(UiText.Get("Stocks.ColPrice", "Price"), PriceWidth, row => row.Quote is null ? "…" : FormatPrice(row.Quote.Price), TextAlignment.Right),
        };
        if (keep >= 1)
        {
            columns.Add(new(UiText.Get("Stocks.ColChange", "Change"), ChangeWidth, row => row.Quote is null ? string.Empty : FormatChange(row.Quote.Change), TextAlignment.Right));
        }

        if (keep >= 2)
        {
            columns.Add(new(UiText.Get("Stocks.ColChangePct", "Change %"), PercentWidth, row => row.Quote is null ? string.Empty : FormatPercent(row.Quote.ChangePercent), TextAlignment.Right));
        }

        if (keep >= 3)
        {
            columns.Add(new(UiText.Get("Stocks.ColExchange", "Exchange"), ExchangeWidth, row => row.Quote?.Exchange ?? string.Empty));
        }

        return columns;
    }

    /// <summary>The add-stock hits' columns for a line this wide: the company name takes what is left after the symbol, the exchange and the type.</summary>
    public static List<ColumnDefinition<StockSearchHit>> HitColumns(int width)
    {
        var nameWidth = Math.Max(4, width - 1 - SymbolWidth - ExchangeWidth - 6);
        return
        [
            new(UiText.Get("Stocks.ColSymbol", "Symbol"), SymbolWidth, hit => hit.Symbol),
            new(UiText.Get("Stocks.ColCompany", "Company"), nameWidth, hit => hit.Name),
            new(UiText.Get("Stocks.ColExchange", "Exchange"), ExchangeWidth, hit => hit.Exchange),
            new(UiText.Get("Stocks.ColType", "Type"), Math.Max(1, width - SymbolWidth - nameWidth - ExchangeWidth - 3), hit => hit.Type),
        ];
    }

    public static string KeyHints => iConsole.Localization.UiText.Get("Hints.StockBrowser", "a:add  d/Del:remove  r:refresh  Esc:close");

    public static string AddKeyHints => iConsole.Localization.UiText.Get("Hints.StockBrowserAdd", "Enter:search/add  ↑↓:choose  Esc:back");
}

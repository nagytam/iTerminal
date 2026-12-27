using iTerminal.Presentation.Jobs;
using iTerminal.Infrastructure.Services.RuntimeDependencies;
using iTerminal.Domain.Data;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Presentation.Widgets.Services;
﻿using iConsole.Jobs;
using TNagy.Webwright;
using System.Globalization;
#pragma warning disable S1075 // iTerminal's own URLs (not file-system paths) use '/' on every platform.

namespace iTerminal.Presentation.Widgets.Jobs;

public class OnlineQuoteJob(
    OnlineQuoteService onlineQuoteService,
    ICacheService cacheService,
    IRuntimeDependencyService runtimeDependencies) : Job
{
    internal const string BTCUrl = @"https://www.swissquote.ch/trading-platform/#fullQuote/EX0X00XBT000/31337_USD";
    internal const string ETHUrl = @"https://www.swissquote.ch/trading-platform/#fullQuote/EX0X00ETH000/31337_USD";

    private readonly OnlineQuoteService _onlineQuoteService = onlineQuoteService;
    private readonly ICacheService _cacheService = cacheService;
    private readonly IRuntimeDependencyService _runtimeDependencies = runtimeDependencies;
    private DateTime _nextChromeInstallRequest = DateTime.MinValue;

    /// <summary>How long to wait before asking again for Chrome, so a download that keeps failing is not retried every few seconds.</summary>
    internal static readonly TimeSpan ChromeInstallRetryInterval = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Starts the Chromium dependency's install when it is missing, at most once per <see cref="ChromeInstallRetryInterval"/>.
    /// The service ignores the request while an install is already running. Returns whether a request was made.
    /// </summary>
    internal bool RequestChromeInstall(DateTime utcNow)
    {
        if (utcNow < _nextChromeInstallRequest)
        {
            return false;
        }

        _nextChromeInstallRequest = utcNow + ChromeInstallRetryInterval;
        _runtimeDependencies.StartInstall([ChromiumRuntimeDependency.DependencyId]);
        return true;
    }

    /// <summary>How long after the cached quotes are shown the browser is started for the first refresh.</summary>
    public TimeSpan FirstRefreshDelay { get; init; } = StartupDelays.FirstNetworkRefresh;

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        // Load from cache if available
        var cachedInstruments = await _cacheService.GetCachedInstrumentsAsync();
        if (cachedInstruments.Count > 0)
        {
            InstrumentQuoteHelper.PrimeFromCache(_onlineQuoteService, cachedInstruments, nameof(OnlineQuoteJob));
            _onlineQuoteService.IsFromCache = true;
        }

        await Task.Delay(FirstRefreshDelay, cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            // Nothing to drive until Chrome is installed: the job asks the dependency service to download it, as it would from the dialog.
            if (!_runtimeDependencies.IsInstalled(ChromiumRuntimeDependency.DependencyId))
            {
                RequestChromeInstall(DateTime.UtcNow);
                await Task.Delay(15000, cancellationToken);
                continue;
            }

            try
            {
                _onlineQuoteService.IsRefreshing = true;
                await using var webwright = await Playwright.CreateAsync();
                await using var browser = await ChromiumRuntimeDependency.LaunchAsync(webwright, executablePath: null, cancellationToken);

                var tasks = new List<Task>();

                #region BTC
                tasks.Add(Task.Run(async () =>
                {
                    var page = await browser.NewPageAsync();
                    await page.GotoAsync(BTCUrl);
                    await ParseQuotePageAsync(page);
                    await page.CloseAsync();
                }, cancellationToken));
                #endregion

                #region ETH
                tasks.Add(Task.Run(async () =>
                {
                    var page = await browser.NewPageAsync();
                    await page.GotoAsync(ETHUrl);
                    await ParseQuotePageAsync(page);
                    await page.CloseAsync();
                }, cancellationToken));
                #endregion

                await Task.WhenAll(tasks);
                _onlineQuoteService.IsFromCache = false;
                _onlineQuoteService.LastRefreshFailed = false;
            }
            catch (Exception exception) when (exception is BrowserNotFoundException or BrowserLaunchException)
            {
                // The browser did not start: its install is no longer complete, so the dialog offers it again.
                _onlineQuoteService.LastRefreshFailed = true;
                _runtimeDependencies.InvalidateInstalled(ChromiumRuntimeDependency.DependencyId);
            }
            catch
            {
                _onlineQuoteService.LastRefreshFailed = true;
            }
            finally
            {
                _onlineQuoteService.IsRefreshing = false;
            }
            await Task.Delay(15000, cancellationToken);
        }
    }

    // Class selectors rather than exact-@class XPath: the page adds modifier classes freely, and a
    // redesign renamed the price element (FullQuote_BigPriceMainValue → FullQuote_PriceWithChange__price),
    // which left the quote indicator silently empty. Both spellings are accepted.
    internal const string NameSelector = ".FullQuote_ProductName";
    internal const string PriceSelector = ".FullQuote_PriceWithChange__price, .FullQuote_BigPriceMainValue";
    internal const string CurrencySelector = ".FullQuote_PrimaryInfo";
    internal const string TimestampSelector = ".FullQuote_Timestamp";

    internal async Task ParseQuotePageAsync(IPage page)
    {
        var name = (await page.Locator(NameSelector).First.InnerTextAsync()).Trim();
        var price = (await page.Locator(PriceSelector).First.InnerTextAsync()).Trim();
        var currency = (await page.Locator(CurrencySelector).First.InnerTextAsync()).Trim();
        var timestamp = (await page.Locator(TimestampSelector).First.InnerTextAsync()).Trim();

        await InstrumentQuoteHelper.RecordQuoteAsync(
            _onlineQuoteService,
            _cacheService,
            source: nameof(OnlineQuoteJob),
            name: name,
            currency: currency,
            instrumentType: InstrumentType.CryptoCurrency,
            value: decimal.Parse(price, new NumberFormatInfo() { NumberDecimalSeparator = ".", NumberGroupSeparator = "'" }),
            valueDateTime: DateTime.Parse(timestamp, CultureInfo.InvariantCulture),
            sourceDateTime: DateTime.UtcNow);
    }
}

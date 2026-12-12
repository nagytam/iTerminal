using iTerminal.Infrastructure.Services;
using iTerminal.Domain.Data;
using iTerminal.Presentation.Widgets.Services;

namespace iTerminal.Presentation.Widgets.Jobs;

/// <summary>
/// Shared plumbing for quote jobs (<see cref="OnlineQuoteJob"/>):
/// hydrating <see cref="OnlineQuoteService.Instruments"/> from the SQLite instrument cache at
/// startup, and recording a freshly fetched quote (get-or-create the instrument, prepend the
/// value, persist it back to the cache).
/// </summary>
internal static class InstrumentQuoteHelper
{
    /// <summary>The newest values kept per instrument: the indicator needs the last few, not every poll since the start.</summary>
    internal const int MaxValuesKept = 100;

    /// <summary>Populates <paramref name="onlineQuoteService"/> from previously cached instrument values.</summary>
    public static void PrimeFromCache(OnlineQuoteService onlineQuoteService, IEnumerable<CachedInstrumentValue> cachedInstruments, string source)
    {
        foreach (var cached in cachedInstruments)
        {
            var instrument = new Instrument
            {
                Id = Guid.NewGuid(),
                Currency = cached.Currency,
                Name = cached.InstrumentName,
                InstrumentType = (InstrumentType)cached.InstrumentType
            };
            var instrumentValue = new InstrumentValue
            {
                Id = Guid.NewGuid(),
                InstrumentId = instrument.Id,
                Source = source,
                SourceDateTime = cached.SourceDateTime,
                Value = cached.Value,
                ValueDateTime = cached.SourceDateTime,
                ValueType = (InstrumentValueType)cached.InstrumentValueType
            };
            instrument.InstrumentValues.InsertAt(0, instrumentValue);
            onlineQuoteService.Instruments[cached.InstrumentName] = instrument;
        }
    }

    /// <summary>
    /// Records a live intraday quote: gets or creates the named instrument, prepends the new
    /// value, and persists it to the instrument cache.
    /// </summary>
    public static async Task RecordQuoteAsync(
        OnlineQuoteService onlineQuoteService,
        ICacheService cacheService,
        string source,
        string name,
        string currency,
        InstrumentType instrumentType,
        decimal value,
        DateTime valueDateTime,
        DateTime sourceDateTime)
    {
        if (!onlineQuoteService.Instruments.TryGetValue(name, out Instrument? instrument))
        {
            instrument = new Instrument
            {
                Id = Guid.NewGuid(),
                Currency = currency,
                Name = name,
                InstrumentType = instrumentType
            };
            onlineQuoteService.Instruments[name] = instrument;
        }

        var instrumentValue = new InstrumentValue
        {
            Id = Guid.NewGuid(),
            InstrumentId = instrument.Id,
            Source = source,
            SourceDateTime = sourceDateTime,
            Value = value,
            ValueDateTime = valueDateTime,
            ValueType = InstrumentValueType.Intraday
        };
        instrument.InstrumentValues.InsertAt(0, instrumentValue);
        // A poll every few seconds would otherwise grow the history for as long as the app runs.
        while (instrument.InstrumentValues.Count > MaxValuesKept)
        {
            instrument.InstrumentValues.RemoveAt(instrument.InstrumentValues.Count - 1);
        }

        await cacheService.SetCachedInstrumentAsync(
            name,
            currency,
            value,
            (int)instrumentType,
            (int)InstrumentValueType.Intraday,
            valueDateTime);
    }
}
